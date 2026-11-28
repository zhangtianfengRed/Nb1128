using System;
using System.IO;
using BuildTool.Addressables;
using BuildTool.Config;
using BuildTool.Core;
using minihost.editor;
using TapTapMiniGame;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuildTool.Entry
{
    public static class TapTapMiniGameBuild
    {
        public static void Verify()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TapTapConvertCore).Assembly);
            if (package == null || package.name != "com.taptap.minigame")
                throw new InvalidOperationException("The TapTap mini-game package did not resolve.");
            Debug.Log($"[TapTapMiniGame][VERIFIED] SDK {package.version}, active target {EditorUserBuildSettings.activeBuildTarget}");
        }

        public static void Build()
        {
            string appId = RequireEnvironment("NB_TAPTAP_APP_ID");
            string cdn = RequireEnvironment("NB_TAPTAP_CDN");
            string output = RequireEnvironment("NB_TAPTAP_EXPORT");
            string version = RequireEnvironment("NB_TAPTAP_VERSION");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("TapTap requires the WebGL build target.");

            Directory.CreateDirectory(output);
            var tapConfig = TapTapUtil.GetEditorConf();
            tapConfig.ProjectConf.Appid = appId;
            tapConfig.ProjectConf.CDN = cdn;
            tapConfig.ProjectConf.DST = output;
            tapConfig.ProjectConf.assetLoadType = 0;
            tapConfig.ProjectConf.compressDataPackage = true;
            tapConfig.ProjectConf.Orientation = (TJScreenOritation)0;
            tapConfig.ProjectConf.buildVersion = version;
            tapConfig.ProjectConf.MemorySize = 496;
            tapConfig.CompileOptions.Webgl2 = true;
            tapConfig.CompileOptions.DeleteStreamingAssets = false;

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                throw new InvalidOperationException("Addressables settings are missing.");

            var config = ScriptableObject.CreateInstance<BuildToolConfig>();
            var context = new BuildContext(config, null, BuildTarget.WebGL, "WebGL", output, output, output, null, null);
            var previousBuildOption = settings.BuildAddressablesWithPlayerBuild;
            var previousVersion = PlayerSettings.bundleVersion;
            var previousGraphics = PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL);
            var previousDefaultGraphics = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.WebGL);
            var addressables = TemporaryAddressablesBuiltinOverride.Apply(context, settings);
            try
            {
                PlayerSettings.bundleVersion = version;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
                AddressableAssetSettings.BuildPlayerContent(out var result);
                if (result == null || !string.IsNullOrEmpty(result.Error))
                    throw new InvalidOperationException($"TapTap Addressables build failed: {result?.Error}");

                settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
                if (!TapTapBuildWindowHelper.BuildTapTapMiniGame(false))
                    throw new InvalidOperationException("TapTap's Unity exporter did not start.");
            }
            finally
            {
                PlayerSettings.bundleVersion = previousVersion;
                PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, previousGraphics);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, previousDefaultGraphics);
                settings.BuildAddressablesWithPlayerBuild = previousBuildOption;
                addressables.Restore();
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static string RequireEnvironment(string key)
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Missing {key}.");
            return value;
        }
    }
}
