using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuildTool.Entry
{
    public static class AndroidApkBuild
    {
        // Stable deployment namespace; independent of the display product name.
        private const string GameId = "numberBattle";
        private const string DownloadBaseUrl = "https://gamecasual.redtianfeng.xyz/Android";
        private const int MaxAndroidVersionCode = 2100000000;

        // The generic preprocessing hook already increments the mini-game config version.
        public static bool IsBuilding { get; private set; }

        [MenuItem("Tools/BuildTool/Android/Build APK and Addressables")]
        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            BuildRelease(args.Contains("-androidDebugSigning"));
        }

        [MenuItem("Tools/BuildTool/Android/Build APK and Addressables (Debug Signing)")]
        private static void BuildWithDebugSigning()
        {
            BuildRelease(true);
        }

        private static void BuildRelease(bool debugSigning)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("请先将 Unity 构建平台切换为 Android。批处理请传入 -buildTarget Android。");

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("当前 Unity 编辑器缺少 Android Build Support。");

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                throw new BuildFailedException("找不到 AddressableAssetSettings。");

            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("Build Settings 中没有启用的场景。");

            ValidateSigning(debugSigning);

            var project = Directory.GetParent(Application.dataPath).FullName;
            var output = Path.Combine(project, "BuildOutput", "Android");
            var state = Path.Combine(project, "UserSettings", "AndroidApkBuild");
            var versionFile = Path.Combine(state, "last-version-code");
            Directory.CreateDirectory(output);
            Directory.CreateDirectory(state);

            using (File.Open(Path.Combine(state, "build.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                var originalVersion = PlayerSettings.bundleVersion;
                if (!Version.TryParse(originalVersion, out var projectVersion) || projectVersion.Build < 0 || projectVersion.Revision >= 0)
                    throw new BuildFailedException($"PlayerSettings.bundleVersion 必须使用三段版本号（如 0.0.8），当前为 {originalVersion}。");

                var projectCode = Math.Max(projectVersion.Build, PlayerSettings.Android.bundleVersionCode);
                var versionCode = NextVersionCode(output, versionFile, projectCode);
                var version = new Version(projectVersion.Major, projectVersion.Minor, versionCode).ToString();
                var release = Path.Combine(output, versionCode.ToString(CultureInfo.InvariantCulture));
                var staging = Path.Combine(output, ".building-" + Guid.NewGuid().ToString("N"));
                var remote = Path.Combine(staging, "Upload", "Android", GameId, version);
                var url = $"{DownloadBaseUrl}/{GameId}/{version}";
                var apkName = $"NumberBattle-{version}.apk";
                var apkPath = Path.Combine(staging, apkName);

                Directory.CreateDirectory(staging);
                try
                {
                    BuildArtifacts(settings, scenes, staging, remote, url, version, versionCode, apkPath, debugSigning);
                    File.WriteAllText(Path.Combine(staging, "build-info.txt"),
                        $"version={version}\nversionCode={versionCode}\napk={apkName}\ngameId={GameId}\nuploadRoot=Upload\nremoteDirectory=/Android/{GameId}/{version}/\naddressablesUrl={url}/\ndebugSigning={debugSigning}\n");
                    // The final folder is also a recovery record if the editor exits before recording the version.
                    Directory.Move(staging, release);
                    try
                    {
                        SaveVersionCode(versionFile, versionCode);
                    }
                    catch
                    {
                        Directory.Move(release, staging);
                        throw;
                    }
                }
                finally
                {
                    if (Directory.Exists(staging))
                        FileUtil.DeleteFileOrDirectory(staging);
                }

                Debug.Log($"[AndroidApkBuild] 构建完成 {version}：{release}\n上传根目录（将其全部内容上传到网站根目录）：{Path.Combine(release, "Upload")}\n服务器资源目录：/Android/{GameId}/{version}/\n下载路径：{url}/");
            }
        }

        private static int NextVersionCode(string output, string versionFile, int projectCode)
        {
            var last = projectCode;
            if (File.Exists(versionFile))
            {
                if (!int.TryParse(File.ReadAllText(versionFile).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var saved))
                    throw new BuildFailedException($"Android 本地构建版本文件无效：{versionFile}");
                last = Math.Max(last, saved);
            }

            foreach (var directory in Directory.EnumerateDirectories(output))
            {
                if (int.TryParse(Path.GetFileName(directory), NumberStyles.None, CultureInfo.InvariantCulture, out var code))
                    last = Math.Max(last, code);
            }

            if (last >= MaxAndroidVersionCode)
                throw new BuildFailedException("已达到 Android versionCode 上限。");
            return last + 1;
        }

        private static void SaveVersionCode(string versionFile, int versionCode)
        {
            var temp = versionFile + ".tmp";
            File.WriteAllText(temp, versionCode.ToString(CultureInfo.InvariantCulture));
            if (File.Exists(versionFile))
                File.Replace(temp, versionFile, null);
            else
                File.Move(temp, versionFile);
        }

        private static void ValidateSigning(bool debugSigning)
        {
            if (debugSigning)
                return;

            if (!PlayerSettings.Android.useCustomKeystore)
                throw new BuildFailedException("请在 Player Settings 配置 Android 签名，或选用 Debug Signing 构建测试包。");

            if (!File.Exists(PlayerSettings.Android.keystoreName))
                throw new BuildFailedException("找不到 Player Settings 中配置的 Android Keystore，请检查 Publishing Settings。");
        }

        private static void BuildArtifacts(AddressableAssetSettings settings, string[] scenes, string staging,
            string remote, string url, string version, int versionCode, string apkPath, bool debugSigning)
        {
            var profile = settings.activeProfileId;
            var profiles = settings.profileSettings;
            var oldRemoteBuildPath = profiles.GetValueByName(profile, AddressableAssetSettings.kRemoteBuildPath);
            var oldRemoteLoadPath = profiles.GetValueByName(profile, AddressableAssetSettings.kRemoteLoadPath);
            if (string.IsNullOrEmpty(oldRemoteBuildPath) || string.IsNullOrEmpty(oldRemoteLoadPath))
                throw new BuildFailedException("当前 Addressables Profile 缺少 Remote.BuildPath 或 Remote.LoadPath。");

            var originalCatalogBuildPath = settings.RemoteCatalogBuildPath;
            var originalCatalogLoadPath = settings.RemoteCatalogLoadPath;
            var catalogBuildPath = new ProfileValueReference();
            var catalogLoadPath = new ProfileValueReference();
            if (!catalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath) ||
                !catalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath))
                throw new BuildFailedException("无法为远程 Addressables catalog 配置路径。");
            var oldRemoteCatalog = settings.BuildRemoteCatalog;
            var oldBuildWithPlayer = settings.BuildAddressablesWithPlayerBuild;
            var oldCatalogVersion = settings.OverridePlayerVersion;
            var oldVersion = PlayerSettings.bundleVersion;
            var oldVersionCode = PlayerSettings.Android.bundleVersionCode;
            var oldUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            var oldBuildBundle = EditorUserBuildSettings.buildAppBundle;
            var oldExportProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            // The public setter also changes m_CustomContentStateBuildPath. Preserve that serialized preference.
            var oldContentStatePath = new SerializedObject(settings).FindProperty("m_ContentStateBuildPath").stringValue;

            try
            {
                IsBuilding = true;
                PlayerSettings.bundleVersion = version;
                PlayerSettings.Android.bundleVersionCode = versionCode;
                if (debugSigning)
                    PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

                profiles.SetValue(profile, AddressableAssetSettings.kRemoteBuildPath, remote.Replace('\\', '/'));
                profiles.SetValue(profile, AddressableAssetSettings.kRemoteLoadPath, url);
                settings.BuildRemoteCatalog = true;
                settings.RemoteCatalogBuildPath = catalogBuildPath;
                settings.RemoteCatalogLoadPath = catalogLoadPath;
                settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
                settings.OverridePlayerVersion = version;
                SetContentStatePath(settings, Path.Combine(staging, "ContentState").Replace('\\', '/'));

                AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult addressables);
                if (addressables == null || !string.IsNullOrEmpty(addressables.Error))
                    throw new BuildFailedException($"Addressables 构建失败：{addressables?.Error}");

                var catalog = Path.Combine(remote, $"catalog_{version}");
                if (!File.Exists(catalog + ".json") || !File.Exists(catalog + ".hash") ||
                    !Directory.EnumerateFiles(remote, "*.bundle", SearchOption.AllDirectories).Any())
                    throw new BuildFailedException($"Addressables 目录缺少 catalog JSON、hash 或 bundle：{remote}");

                var report = BuildPipeline.BuildPlayer(scenes, apkPath, BuildTarget.Android, BuildOptions.None);
                if (report == null || report.summary.result != BuildResult.Succeeded || !File.Exists(apkPath))
                    throw new BuildFailedException($"APK 构建失败：{report?.summary.result}，请查看 Unity Console 或构建日志。");
            }
            finally
            {
                IsBuilding = false;
                PlayerSettings.bundleVersion = oldVersion;
                PlayerSettings.Android.bundleVersionCode = oldVersionCode;
                PlayerSettings.Android.useCustomKeystore = oldUseCustomKeystore;
                EditorUserBuildSettings.buildAppBundle = oldBuildBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = oldExportProject;

                profiles.SetValue(profile, AddressableAssetSettings.kRemoteBuildPath, oldRemoteBuildPath);
                profiles.SetValue(profile, AddressableAssetSettings.kRemoteLoadPath, oldRemoteLoadPath);
                settings.BuildRemoteCatalog = oldRemoteCatalog;
                settings.RemoteCatalogBuildPath = originalCatalogBuildPath;
                settings.RemoteCatalogLoadPath = originalCatalogLoadPath;
                settings.BuildAddressablesWithPlayerBuild = oldBuildWithPlayer;
                settings.OverridePlayerVersion = oldCatalogVersion;
                SetContentStatePath(settings, oldContentStatePath);
                AssetDatabase.SaveAssetIfDirty(settings);
            }
        }

        private static void SetContentStatePath(AddressableAssetSettings settings, string path)
        {
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("m_ContentStateBuildPath").stringValue = path;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
