using System;
using System.Diagnostics;
using System.IO;
using BuildTool.Addressables;
using BuildTool.Core;
using BuildTool.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace BuildTool.Adapters
{
    internal sealed class WeChatPlatformBuilder : IPlatformBuilder
    {
        public string Name => "WeChat";

        public bool SetupDefines(BuildContext context)
        {
            if (!Directory.Exists(Path.Combine(Application.dataPath, "WX-WASM-SDK-V2")))
                throw new InvalidOperationException("WeChat export requires its SDK in a separate Unity project without the TapTap SDK.");

            var changedWebgl = DefineSymbols.SetForBuildTargetGroup(
                BuildTargetGroup.WebGL,
                // Align with RuinSurvivor scheme:
                // - WX-WASM-SDK-V2 asmdef constraints are `WECHAT_MINIGAME` (Wx/WxEditor)
                // - Keep WeChat macro control single-source (avoid dual defines).
                add: new[] { "WECHAT_MINIGAME" },
                remove: new[] { "DOUYIN_MINIGAME", "WEIXINMINIGAME" },
                out var beforeWebgl,
                out var afterWebgl);

            // Also set for Standalone to make Editor compilation robust in fresh projects/CI.
            var changedStandalone = DefineSymbols.SetForBuildTargetGroup(
                BuildTargetGroup.Standalone,
                add: new[] { "WECHAT_MINIGAME" },
                remove: new[] { "DOUYIN_MINIGAME", "WEIXINMINIGAME" },
                out var beforeStandalone,
                out var afterStandalone);

            context.Meta["defines.webgl.before"] = beforeWebgl ?? string.Empty;
            context.Meta["defines.webgl.after"] = afterWebgl ?? string.Empty;
            context.Meta["defines.webgl.changed"] = changedWebgl.ToString();
            context.Meta["defines.standalone.before"] = beforeStandalone ?? string.Empty;
            context.Meta["defines.standalone.after"] = afterStandalone ?? string.Empty;
            context.Meta["defines.standalone.changed"] = changedStandalone.ToString();
            return changedWebgl || changedStandalone;
        }

        public BuildErrorCode BuildPlayer(BuildContext context)
        {
            string originalProductName = PlayerSettings.productName;
            bool productNameChanged = false;
            try
            {
                string appId = string.IsNullOrWhiteSpace(context.Config.wechatAppId) ? context.Config.appId : context.Config.wechatAppId;
                string ownName = GetIndependentProductName((appId ?? string.Empty).Trim());
                if (!string.IsNullOrEmpty(ownName))
                {
                    PlayerSettings.productName = ownName;
                    productNameChanged = true;
                }
                var container = ResolveWeChatProjectContainerDirAbs(context);
                Directory.CreateDirectory(container);

                // Ensure Addressables remote profile is correct BEFORE export generates StreamingAssets/aa.
                TemporaryAddressablesRemoteOverride addrOverride = null;
                try
                {
                    var settings = AddressableAssetSettingsDefaultObject.Settings;
                    if (settings != null && !string.IsNullOrEmpty((context.Config.cdnBaseUrl ?? string.Empty).Trim()))
                        addrOverride = TemporaryAddressablesRemoteOverride.Apply(context, settings);

                    if (!TryExportWeChatProject(context, container, out var err))
                    {
                        context.Meta["platform.playerBuild.error"] = err ?? "WeChat export failed.";
                        BuildLog.Error(context.Meta["platform.playerBuild.error"]);
                        return BuildErrorCode.PlayerBuildFailed;
                    }
                }
                finally
                {
                    addrOverride?.Restore();
                }

                var minigameRoot = Path.Combine(container, "minigame");
                if (!Directory.Exists(minigameRoot))
                {
                    context.Meta["platform.playerBuild.error"] = $"WeChat export succeeded but minigame folder not found: {minigameRoot}";
                    BuildLog.Error(context.Meta["platform.playerBuild.error"]);
                    return BuildErrorCode.PlayerBuildFailed;
                }

                context.Meta["platform.projectContainerPath"] = container;
                context.Meta["platform.projectPath"] = minigameRoot;
                context.Meta["platform.projectType"] = "WeChat";
                return BuildErrorCode.Succeeded;
            }
            catch (Exception ex)
            {
                var inner = ex;
                context.Meta["platform.playerBuild.error"] = "WeChat BuildPlayer exception: " + inner.Message;
                context.Meta["platform.playerBuild.exception"] = inner.ToString();
                UnityEngine.Debug.LogException(inner);
                BuildLog.Error(context.Meta["platform.playerBuild.error"]);
                return BuildErrorCode.PlayerBuildFailed;
            }
            finally
            {
                if (productNameChanged) PlayerSettings.productName = originalProductName;
            }
        }

        public BuildErrorCode PostProcess(BuildContext context)
        {
            // Export already generates a valid minigame project.
            return BuildErrorCode.Succeeded;
        }

        // BuildTool lives in its own asmdef: do not reference Assembly-CSharp runtime helpers.
        private static string GetIndependentProductName(string appId)
        {
            if (string.Equals(appId, "wx875db20ecac366b9", StringComparison.OrdinalIgnoreCase)) return "天穹防线";
            if (string.Equals(appId, "wx4acbd76678156d21", StringComparison.OrdinalIgnoreCase)) return "攻城小分队";
            if (string.Equals(appId, "wx56ffd5735d49973a", StringComparison.OrdinalIgnoreCase)) return "谁能站上顶峰";
            if (string.Equals(appId, "wx2ae6ef6b52a007d8", StringComparison.OrdinalIgnoreCase)) return "一齐冲";
            if (string.Equals(appId, "wx879a5d90c8a4c94b", StringComparison.OrdinalIgnoreCase)) return "阵前对决";
            if (string.Equals(appId, "wx6fa25d2079a71097", StringComparison.OrdinalIgnoreCase)) return "强者的试炼";
            if (string.Equals(appId, "wx1e40d5c4672b1012", StringComparison.OrdinalIgnoreCase)) return "步步过险关";
            if (string.Equals(appId, "wx7386ffedabfcb4d0", StringComparison.OrdinalIgnoreCase)) return "向着最强出发";
            return string.Empty;
        }

        public BuildErrorCode Upload(BuildContext context)
        {
            try
            {
                var projectPath = ResolveWeChatMinigameRoot(context);
                if (string.IsNullOrEmpty(projectPath) || !Directory.Exists(projectPath))
                {
                    BuildLog.Error($"WeChat upload failed: projectPath not found. path='{projectPath}'");
                    return BuildErrorCode.DeployFailed;
                }

                var appid = (context.Config.wechatAppId ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(appid))
                    appid = (context.Config.appId ?? string.Empty).Trim();

                if (string.IsNullOrEmpty(appid))
                {
                    BuildLog.Error("WeChat upload failed: wechatAppId/appId is empty.");
                    return BuildErrorCode.DeployFailed;
                }

                var pk = (context.Config.wechatPrivateKeyPath ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(pk))
                    pk = (Environment.GetEnvironmentVariable("WECHAT_CI_PRIVATE_KEY_PATH") ?? string.Empty).Trim();

                if (string.IsNullOrEmpty(pk) || !File.Exists(pk))
                {
                    BuildLog.Error($"WeChat upload failed: private key not found. path='{pk}' (set BuildToolConfig.wechatPrivateKeyPath or env WECHAT_CI_PRIVATE_KEY_PATH)");
                    return BuildErrorCode.DeployFailed;
                }

                if (!WeChatMiniprogramCiInstaller.EnsureInstalled(
                        showDialogs: !UnityEngine.Application.isBatchMode,
                        out var nodeExe,
                        out var nodeModulesDir,
                        out var installErr))
                {
                    BuildLog.Error("WeChat upload failed: miniprogram-ci not ready. " + installErr);
                    return BuildErrorCode.DeployFailed;
                }

                var version = (context.Config.wechatUploadVersion ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(version)) version = (context.BuildVersion ?? "0.0.0").Trim();
                var desc = (context.Config.wechatUploadDesc ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(desc)) desc = (context.Config.buildDesc ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(desc)) desc = $"BuildTool upload {version}";

                var robot = Math.Max(0, Math.Min(context.Config.wechatRobot, 30));

                var script = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "Editor", "BuildTool", "Editor", "WeChatMiniprogramCiUploader.js"));
                if (!File.Exists(script))
                {
                    BuildLog.Error($"WeChat upload failed: uploader script not found: {script}");
                    return BuildErrorCode.DeployFailed;
                }

                var args =
                    $"\"{script}\" --appid \"{EscapeArg(appid)}\" --projectPath \"{EscapeArg(projectPath)}\" --privateKeyPath \"{EscapeArg(pk)}\" " +
                    $"--version \"{EscapeArg(version)}\" --desc \"{EscapeArg(desc)}\" --robot {robot} --type miniGame --es6 1";

                BuildLog.Info($"WeChat miniprogram-ci upload: appid={appid} project='{projectPath}' version={version} robot={robot}");

                if (!RunNode(nodeExe, args, nodeModulesDir, out var exitCode, out var stdout, out var stderr))
                {
                    BuildLog.Error($"WeChat upload failed: node process failed to start.");
                    return BuildErrorCode.DeployFailed;
                }

                context.Meta["wechat.ci.exitCode"] = exitCode.ToString();
                context.Meta["wechat.ci.stdout"] = Truncate(stdout, 4000);
                context.Meta["wechat.ci.stderr"] = Truncate(stderr, 4000);
                context.Meta["wechat.ci.projectPath"] = projectPath;
                context.Meta["wechat.ci.version"] = version;
                context.Meta["wechat.ci.robot"] = robot.ToString();

                if (!string.IsNullOrWhiteSpace(stdout))
                    BuildLog.Info($"WeChat miniprogram-ci stdout:\n{stdout}");
                if (!string.IsNullOrWhiteSpace(stderr))
                    BuildLog.Warn($"WeChat miniprogram-ci stderr:\n{stderr}");

                if (exitCode != 0)
                {
                    BuildLog.Error($"WeChat upload failed. code={exitCode}");
                    return BuildErrorCode.DeployFailed;
                }

                return BuildErrorCode.Succeeded;
            }
            catch (Exception ex)
            {
                BuildLog.Error($"WeChat upload failed: {ex.Message}");
                return BuildErrorCode.DeployFailed;
            }
        }

        private static string ResolveWeChatProjectContainerDirAbs(BuildContext context)
        {
            try
            {
                var p = (context?.Config?.wechatProjectOutputDir ?? string.Empty).Trim().TrimEnd('/', '\\');
                if (!string.IsNullOrEmpty(p))
                {
                    if (Path.IsPathRooted(p)) return Path.GetFullPath(p);
                    return Path.GetFullPath(Path.Combine(context.ProjectPath ?? string.Empty, p));
                }

                return Path.Combine(context.PlayerOutputAbs, "WeChatProj");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Resolve WeChat output dir failed: {ex.Message}");
                return Path.Combine(context.PlayerOutputAbs, "WeChatProj");
            }
        }

        private static string ResolveWeChatMinigameRoot(BuildContext context)
        {
            if (context.Meta != null &&
                context.Meta.TryGetValue("platform.projectPath", out var p) &&
                !string.IsNullOrEmpty(p))
                return p;

            var container = ResolveWeChatProjectContainerDirAbs(context);
            return Path.Combine(container, "minigame");
        }

        private static bool TryExportWeChatProject(BuildContext context, string dst, out string error)
        {
            error = string.Empty;

            var cfgAssetPath = "Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset";
            var cfgObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(cfgAssetPath);
            if (cfgObj == null)
            {
                error = $"WeChat export config asset not found: {cfgAssetPath}";
                return false;
            }

            var appid = (context.Config.wechatAppId ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(appid))
                appid = (context.Config.appId ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(appid))
            {
                error = "WeChat export requires wechatAppId/appId.";
                return false;
            }

            string beforeDst = null;
            string beforeAppid = null;
            bool? beforeDev = null;
            int? beforeMemorySize = null;
            string beforeCdn = null;
            string beforeStreamCdn = null;
            bool exportSucceeded = false;

            try
            {
                var so = new SerializedObject(cfgObj);
                var dstProp = so.FindProperty("ProjectConf.DST");
                var appidProp = so.FindProperty("ProjectConf.Appid");
                var devProp = so.FindProperty("CompileOptions.DevelopBuild");
                var memorySizeProp = so.FindProperty("ProjectConf.MemorySize");
                var nodeProp = so.FindProperty("CompileOptions.CustomNodePath");
                var cdnProp = so.FindProperty("ProjectConf.CDN");
                var streamCdnProp = so.FindProperty("ProjectConf.StreamCDN");

                if (dstProp == null || dstProp.propertyType != SerializedPropertyType.String)
                {
                    error = $"WeChat export config property not found: ProjectConf.DST ({cfgAssetPath})";
                    return false;
                }

                if (appidProp == null || appidProp.propertyType != SerializedPropertyType.String)
                {
                    error = $"WeChat export config property not found: ProjectConf.Appid ({cfgAssetPath})";
                    return false;
                }

                beforeDst = dstProp.stringValue;
                dstProp.stringValue = dst;

                beforeAppid = appidProp.stringValue;
                appidProp.stringValue = appid;

                var desiredMemorySizeMb = context.Config.wechatMemorySizeMb;
                if (desiredMemorySizeMb > 0)
                {
                    if (desiredMemorySizeMb >= 1024)
                    {
                        error = $"WeChat Unity heap must be less than 1024MB, actual={desiredMemorySizeMb}MB.";
                        return false;
                    }

                    if (memorySizeProp == null || memorySizeProp.propertyType != SerializedPropertyType.Integer)
                    {
                        error = $"WeChat export config property not found: ProjectConf.MemorySize ({cfgAssetPath})";
                        return false;
                    }

                    beforeMemorySize = memorySizeProp.intValue;
                    memorySizeProp.intValue = desiredMemorySizeMb;
                    context.Meta["wechat.export.memorySizeMb"] = desiredMemorySizeMb.ToString();
                }

                var desiredCdn = (context.CdnRemoteBaseUrl ?? string.Empty).Trim().TrimEnd('/');
                if (!string.IsNullOrEmpty(desiredCdn))
                {
                    if (cdnProp != null && cdnProp.propertyType == SerializedPropertyType.String)
                    {
                        beforeCdn = cdnProp.stringValue;
                        cdnProp.stringValue = desiredCdn;
                    }

                    if (streamCdnProp != null && streamCdnProp.propertyType == SerializedPropertyType.String)
                    {
                        beforeStreamCdn = streamCdnProp.stringValue;
                        streamCdnProp.stringValue = desiredCdn;
                    }
                }

                if (devProp != null && devProp.propertyType == SerializedPropertyType.Boolean)
                {
                    beforeDev = devProp.boolValue;
                    devProp.boolValue = context.IsDebug;
                }
                else if (devProp != null && devProp.propertyType == SerializedPropertyType.Integer)
                {
                    beforeDev = devProp.intValue != 0;
                    devProp.intValue = context.IsDebug ? 1 : 0;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();

#if WECHAT_MINIGAME
                object ret;
                try
                {
                    ret = WeChatWASM.WXConvertCore.DoExport(true);
                }
                catch (Exception invokeEx)
                {
                    var inner = invokeEx;
                    error = $"WeChat export threw exception: {inner.Message}";
                    context.Meta["wechat.export.exception"] = inner.ToString();
                    UnityEngine.Debug.LogException(inner);
                    ret = null;
                }

                if (ret != null)
                {
                    var code = 0;
                    try { code = (int)Convert.ChangeType(ret, typeof(int)); } catch { code = ret is int i ? i : 0; }

                    context.Meta["wechat.export.dst"] = dst;
                    context.Meta["wechat.export.appid"] = appid;
                    context.Meta["wechat.export.code"] = code.ToString();
                    if (nodeProp != null && nodeProp.propertyType == SerializedPropertyType.String)
                        context.Meta["wechat.export.customNodePath"] = (nodeProp.stringValue ?? string.Empty).Trim();

                    if (code != 0)
                    {
                        error = $"WeChat export failed: code={code}";
                    }
                    else
                    {
                        exportSucceeded = true;
                    }
                }
#else
                error = "WeChat SDK 未启用（缺少 WECHAT_MINIGAME 宏）。请先执行 BuildTool 的 Init（会设置宏并提示重启 Unity），重启后再构建微信。";
#endif
            }
            catch (Exception ex)
            {
                var inner = ex;
                error = inner.Message;
                context.Meta["wechat.export.exception"] = inner.ToString();
                UnityEngine.Debug.LogException(inner);
                exportSucceeded = false;
            }
            finally
            {
                try
                {
                    var so = new SerializedObject(cfgObj);
                    var dstProp = so.FindProperty("ProjectConf.DST");
                    var appidProp = so.FindProperty("ProjectConf.Appid");
                    var devProp = so.FindProperty("CompileOptions.DevelopBuild");
                    var memorySizeProp = so.FindProperty("ProjectConf.MemorySize");
                    var cdnProp = so.FindProperty("ProjectConf.CDN");
                    var streamCdnProp = so.FindProperty("ProjectConf.StreamCDN");

                    if (beforeDst != null && dstProp != null && dstProp.propertyType == SerializedPropertyType.String)
                        dstProp.stringValue = beforeDst;
                    if (beforeAppid != null && appidProp != null && appidProp.propertyType == SerializedPropertyType.String)
                        appidProp.stringValue = beforeAppid;
                    if (beforeMemorySize != null && memorySizeProp != null && memorySizeProp.propertyType == SerializedPropertyType.Integer)
                        memorySizeProp.intValue = beforeMemorySize.Value;
                    if (beforeCdn != null && cdnProp != null && cdnProp.propertyType == SerializedPropertyType.String)
                        cdnProp.stringValue = beforeCdn;
                    if (beforeStreamCdn != null && streamCdnProp != null && streamCdnProp.propertyType == SerializedPropertyType.String)
                        streamCdnProp.stringValue = beforeStreamCdn;
                    if (beforeDev != null && devProp != null)
                    {
                        if (devProp.propertyType == SerializedPropertyType.Boolean)
                            devProp.boolValue = beforeDev.Value;
                        else if (devProp.propertyType == SerializedPropertyType.Integer)
                            devProp.intValue = beforeDev.Value ? 1 : 0;
                    }

                    so.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();

                    var verify = new SerializedObject(cfgObj);
                    var verifyDst = verify.FindProperty("ProjectConf.DST");
                    var verifyAppid = verify.FindProperty("ProjectConf.Appid");
                    var verifyDev = verify.FindProperty("CompileOptions.DevelopBuild");
                    var verifyMemory = verify.FindProperty("ProjectConf.MemorySize");
                    var verifyCdn = verify.FindProperty("ProjectConf.CDN");
                    var verifyStreamCdn = verify.FindProperty("ProjectConf.StreamCDN");

                    bool? actualDev = null;
                    if (verifyDev != null && verifyDev.propertyType == SerializedPropertyType.Boolean)
                        actualDev = verifyDev.boolValue;
                    else if (verifyDev != null && verifyDev.propertyType == SerializedPropertyType.Integer)
                        actualDev = verifyDev.intValue != 0;

                    var restored = RestoredValuesMatch(
                        verifyDst?.stringValue, beforeDst,
                        verifyAppid?.stringValue, beforeAppid,
                        actualDev, beforeDev,
                        verifyMemory != null && verifyMemory.propertyType == SerializedPropertyType.Integer ? (int?)verifyMemory.intValue : null, beforeMemorySize,
                        verifyCdn?.stringValue, beforeCdn,
                        verifyStreamCdn?.stringValue, beforeStreamCdn);
                    context.Meta["wechat.export.restore.verified"] = restored.ToString();
                    if (!restored)
                        throw new InvalidOperationException("WeChat export config restore verification failed after SaveAssets.");
                }
                catch (Exception restoreEx)
                {
                    exportSucceeded = false;
                    var restoreError = "WeChat export config restore failed: " + restoreEx.Message;
                    context.Meta["wechat.export.restore.verified"] = false.ToString();
                    context.Meta["wechat.export.restore.error"] = restoreEx.ToString();
                    BuildLog.Error(restoreError);
                    error = string.IsNullOrEmpty(error) ? restoreError : error + " | " + restoreError;
                }
            }

            return exportSucceeded;
        }

        internal static bool RestoredValuesMatch(
            string actualDst, string expectedDst,
            string actualAppid, string expectedAppid,
            bool? actualDev, bool? expectedDev,
            int? actualMemorySize, int? expectedMemorySize,
            string actualCdn, string expectedCdn,
            string actualStreamCdn, string expectedStreamCdn)
        {
            return (expectedDst == null || actualDst == expectedDst)
                && (expectedAppid == null || actualAppid == expectedAppid)
                && (expectedDev == null || actualDev == expectedDev)
                && (expectedMemorySize == null || actualMemorySize == expectedMemorySize)
                && (expectedCdn == null || actualCdn == expectedCdn)
                && (expectedStreamCdn == null || actualStreamCdn == expectedStreamCdn);
        }

        private static bool RunNode(string nodeExe, string arguments, string nodeModulesDir, out int exitCode, out string stdout, out string stderr)
        {
            stdout = string.Empty;
            stderr = string.Empty;
            exitCode = -1;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = nodeExe,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                if (!string.IsNullOrEmpty(nodeModulesDir))
                {
                    psi.EnvironmentVariables["NODE_PATH"] = nodeModulesDir;
                }

                using (var p = Process.Start(psi))
                {
                    if (p == null) return false;
                    stdout = p.StandardOutput.ReadToEnd();
                    stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                    return true;
                }
            }
            catch (Exception ex)
            {
                BuildLog.Error($"Run node failed: {ex.Message}");
                return false;
            }
        }

        private static string EscapeArg(string s)
        {
            return (s ?? string.Empty).Replace("\"", "\\\"");
        }

        private static string Truncate(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            if (s.Length <= maxLen) return s;
            return s.Substring(0, maxLen) + "\n...(truncated)";
        }
    }
}

