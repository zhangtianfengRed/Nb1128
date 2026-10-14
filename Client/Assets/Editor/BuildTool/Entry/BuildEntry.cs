using System.Collections.Generic;
using BuildTool.Adapters;
using BuildTool.Config;
using BuildTool.Core;
using BuildTool.Editor;
using BuildTool.Steps;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Entry
{
    public static class BuildEntry
    {
        private static void ExitProcess(BuildErrorCode code)
        {
            var exitCode = (int)code;

            // Best-effort: propagate custom exit codes to CI.
            // Some Unity versions/platforms may normalize the process exit code unless we explicitly set it.
            try { System.Environment.ExitCode = exitCode; } catch { /* ignore */ }

            // Request Unity Editor to quit.
            EditorApplication.Exit(exitCode);

            // Hard fallback for CI/headless: ensure the host process exits with the desired code.
            // NOTE: This is only intended for batchmode; GUI usage should never call this.
            try
            {
                if (Application.isBatchMode)
                    System.Environment.Exit(exitCode);
            }
            catch
            {
                // ignore
            }
        }

        public static void Build()
        {
            RunPipelineInternal(exitOnFinish: Application.isBatchMode, showDialogs: !Application.isBatchMode, argsOverride: null);
        }

        /// <summary>
        /// Headless-friendly dependency installer (no build steps).
        /// Usage:
        /// -executeMethod BuildTool.Entry.BuildEntry.InstallDeps -autoInstallDeps true
        /// Optional:
        /// -installAllDeps true | -installTmg true | -installAliyun true
        /// </summary>
        public static void InstallDeps()
        {
            RunInstallDepsInternal(exitOnFinish: Application.isBatchMode, showDialogs: !Application.isBatchMode);
        }

        internal static BuildErrorCode RunForGui(CommandLineArgs argsOverride)
        {
            return RunPipelineInternal(exitOnFinish: false, showDialogs: true, argsOverride: argsOverride);
        }

        internal static BuildErrorCode RunPipelineInternal(bool exitOnFinish, bool showDialogs, CommandLineArgs argsOverride = null)
        {
            var args = argsOverride ?? CommandLineArgs.ParseCurrentProcess();
            if (!BuildConfigResolver.TryResolve(args, out var context, out var errorCode, out var errorMessage))
            {
                BuildLog.Error(errorMessage);
                if (exitOnFinish)
                    ExitProcess(errorCode);
                else if (showDialogs)
                    BuildLog.NotifyGuiOnly("BuildTool - Failed", errorMessage);
                return errorCode;
            }

            if (!TryPreflight(context, showDialogs, out var preflightCode, out var preflightError))
            {
                BuildLog.Error(preflightError);
                if (exitOnFinish)
                    ExitProcess(preflightCode);
                else if (showDialogs)
                    BuildLog.NotifyGuiOnly("BuildTool - Preflight Failed", preflightError);
                return preflightCode;
            }

            // IMPORTANT:
            // - Execution order is defined here (NOT by config.steps order; config.steps only controls enable/disable).
            // - Douyin: build mini-game project first (to get StreamingAssets/aa), then build Addressables, then upload both.
            // - Others: keep the historical order.
            List<IBuildStep> steps;
            if (string.Equals(context.TargetPlatform, "Douyin", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(context.TargetPlatform, "WeChat", System.StringComparison.OrdinalIgnoreCase))
            {
                // MiniGame platforms: build platform project first (so we can upload StreamingAssets/aa), then build Addressables, then upload.
                steps = new List<IBuildStep>
                {
                    new InitStep(),
                    new PerformancePreprocessStep(),
                    new PlayerBuildStep(),
                    new UmengInjectStep(),
                    new TencentAdsInjectStep(),
                    new JLGameInjectStep(),
                    new AddressablesBuildStep(),
                    new CdnUploadStep(),
                    new PostProcessStep(),
                    new P8SdkInjectStep(),
                    new DeployStep()
                };
            }
            else
            {
                steps = new List<IBuildStep>
                {
                    new InitStep(),
                    new PerformancePreprocessStep(),
                    new AddressablesBuildStep(),
                    new CdnUploadStep(),
                    new PlayerBuildStep(),
                    new UmengInjectStep(),
                    new TencentAdsInjectStep(),
                    new JLGameInjectStep(),
                    new PostProcessStep(),
                    new DeployStep()
                };
            }

            var runner = new PipelineRunner(steps);
            var result = runner.Run(context);

            if (exitOnFinish)
                ExitProcess(result);
            else if (showDialogs)
                ShowResultDialog(result, context.OutputRootAbs);

            return result;
        }

        private static void RunInstallDepsInternal(bool exitOnFinish, bool showDialogs)
        {
            var args = CommandLineArgs.ParseCurrentProcess();

            // Decide what to install.
            var installAll = args.GetBool("installAllDeps", false);
            var explicitInstallTmg = args.Has("installTmg") && args.GetBool("installTmg", false);
            var explicitInstallAliyun = args.Has("installAliyun") && args.GetBool("installAliyun", false);
            var explicitInstallTencent = args.Has("installTencent") && args.GetBool("installTencent", false);
            var explicitInstallWeChat = args.Has("installWeChat") && args.GetBool("installWeChat", false);

            var installTmg = explicitInstallTmg;
            var installAliyun = explicitInstallAliyun;
            var installTencent = explicitInstallTencent;
            var installWeChat = explicitInstallWeChat;

            // If user didn't specify, try infer from config (best-effort, no strict validation).
            if (!installTmg && !installAliyun && !installTencent && !installWeChat)
            {
                var configPath = args.GetString("configPath", BuildToolConfig.DefaultAssetPath);
                var cfgAsset = BuildToolConfigProvider.LoadOrNull(configPath);
                if (cfgAsset != null)
                {
                    var cfg = ScriptableObject.Instantiate(cfgAsset);
                    cfg.targetPlatform = args.GetString("targetPlatform", cfg.targetPlatform);
                    cfg.cdnProvider = args.GetString("cdnProvider", cfg.cdnProvider);
                    cfg.uploadToPlatform = args.GetBool("uploadToPlatform", cfg.uploadToPlatform);
                    cfg.steps = args.GetString("steps", cfg.steps);

                    installTmg = cfg.uploadToPlatform &&
                                 StepNameExists(cfg.steps, "Deploy") &&
                                 string.Equals(cfg.targetPlatform, "Douyin", System.StringComparison.OrdinalIgnoreCase);

                    installAliyun = string.Equals(cfg.cdnProvider, "Aliyun", System.StringComparison.OrdinalIgnoreCase);
                    installTencent = string.Equals(cfg.cdnProvider, "TencentCos", System.StringComparison.OrdinalIgnoreCase);

                    installWeChat = cfg.uploadToPlatform &&
                                    StepNameExists(cfg.steps, "Deploy") &&
                                    string.Equals(cfg.targetPlatform, "WeChat", System.StringComparison.OrdinalIgnoreCase);
                }
                else
                {
                    // No config asset available (common in CI when default asset isn't committed).
                    // Infer from CLI hints only.
                    var tp = args.GetString("targetPlatform", string.Empty);
                    var cp = args.GetString("cdnProvider", string.Empty);
                    var upload = args.GetBool("uploadToPlatform", false);
                    var steps = args.GetString("steps", string.Empty);
                    var deployEnabled = StepNameExists(steps, "Deploy");

                    installTmg = upload && deployEnabled && string.Equals(tp, "Douyin", System.StringComparison.OrdinalIgnoreCase);
                    installWeChat = upload && deployEnabled && string.Equals(tp, "WeChat", System.StringComparison.OrdinalIgnoreCase);
                    installAliyun = string.Equals(cp, "Aliyun", System.StringComparison.OrdinalIgnoreCase);
                    installTencent = string.Equals(cp, "TencentCos", System.StringComparison.OrdinalIgnoreCase);
                }
            }

            // installAllDeps: install deps required by the resolved target/platform, NOT literally "install everything".
            if (installAll)
            {
                var inferredTp = args.GetString("targetPlatform", string.Empty);
                var inferredCp = args.GetString("cdnProvider", string.Empty);
                var inferredUpload = args.GetBool("uploadToPlatform", false);
                var inferredSteps = args.GetString("steps", string.Empty);
                var inferredDeployEnabled = StepNameExists(inferredSteps, "Deploy");

                var configPath = args.GetString("configPath", BuildToolConfig.DefaultAssetPath);
                var cfgAsset = BuildToolConfigProvider.LoadOrNull(configPath);
                if (cfgAsset != null)
                {
                    var cfg = ScriptableObject.Instantiate(cfgAsset);
                    cfg.targetPlatform = args.GetString("targetPlatform", cfg.targetPlatform);
                    cfg.cdnProvider = args.GetString("cdnProvider", cfg.cdnProvider);
                    cfg.uploadToPlatform = args.GetBool("uploadToPlatform", cfg.uploadToPlatform);
                    cfg.steps = args.GetString("steps", cfg.steps);
                    inferredTp = cfg.targetPlatform ?? inferredTp;
                    inferredCp = cfg.cdnProvider ?? inferredCp;
                    inferredUpload = cfg.uploadToPlatform;
                    inferredDeployEnabled = StepNameExists(cfg.steps, "Deploy");
                }

                var inferredTmg = inferredUpload && inferredDeployEnabled && string.Equals(inferredTp, "Douyin", System.StringComparison.OrdinalIgnoreCase);
                var inferredWeChat = inferredUpload && inferredDeployEnabled && string.Equals(inferredTp, "WeChat", System.StringComparison.OrdinalIgnoreCase);
                var inferredAliyun = string.Equals(inferredCp, "Aliyun", System.StringComparison.OrdinalIgnoreCase);
                var inferredTencent = string.Equals(inferredCp, "TencentCos", System.StringComparison.OrdinalIgnoreCase);

                installTmg = installTmg || inferredTmg;
                installAliyun = installAliyun || inferredAliyun;
                installTencent = installTencent || inferredTencent;

                // Critical: do NOT install WeChat CI during Douyin builds unless explicitly requested.
                if (!string.Equals(inferredTp, "Douyin", System.StringComparison.OrdinalIgnoreCase) || explicitInstallWeChat)
                    installWeChat = installWeChat || inferredWeChat;
            }

            var needsRestart = false;
            try
            {
                if (installTmg)
                {
                    if (!DouyinIdeCliInstaller.EnsureInstalled(showDialogs: !Application.isBatchMode && showDialogs, out var tmg, out var err))
                        throw new System.Exception("Install tmg failed: " + err);
                    BuildLog.Info($"Deps: tmg ready: {tmg}");
                }

                if (installAliyun)
                {
                    var had = AliyunOssSdkInstaller.IsInstalled();
                    var ok = AliyunOssSdkInstaller.EnsureInstalled("Aliyun.OSS.SDK", "2.14.1", showDialogs: !Application.isBatchMode && showDialogs);
                    if (!ok)
                        throw new System.Exception("Install Aliyun OSS SDK failed.");
                    if (!had && AliyunOssSdkInstaller.IsInstalled())
                        needsRestart = true;
                }

                if (installTencent)
                {
                    var had = TencentCosSdkInstaller.IsInstalled();
                    var ok = TencentCosSdkInstaller.EnsureInstalled("Tencent.QCloud.Cos.Sdk", "5.4.49", showDialogs: !Application.isBatchMode && showDialogs);
                    if (!ok)
                        throw new System.Exception("Install Tencent COS SDK failed.");
                    if (!had && TencentCosSdkInstaller.IsInstalled())
                        needsRestart = true;
                }

                if (installWeChat)
                {
                    var ok = WeChatMiniprogramCiInstaller.EnsureInstalled(showDialogs: !Application.isBatchMode && showDialogs, out _, out _, out var installErr);
                    if (!ok)
                        throw new System.Exception("Install WeChat miniprogram-ci failed: " + installErr);
                }

                var exit = needsRestart ? BuildErrorCode.RequiresRestart : BuildErrorCode.Succeeded;
                if (exitOnFinish)
                    ExitProcess(exit);
                else if (showDialogs && !Application.isBatchMode)
                    EditorUtility.DisplayDialog("BuildTool - InstallDeps", needsRestart ? "依赖已安装，建议重启 Unity 再进行构建。" : "依赖已就绪。", "OK");
            }
            catch (System.Exception ex)
            {
                BuildLog.Error(ex.Message);
                if (exitOnFinish)
                    ExitProcess(BuildErrorCode.InvalidConfiguration);
                else if (showDialogs && !Application.isBatchMode)
                    EditorUtility.DisplayDialog("BuildTool - InstallDeps Failed", ex.Message, "OK");
            }
        }

        private static bool StepNameExists(string stepsCsv, string stepName)
        {
            if (string.IsNullOrWhiteSpace(stepsCsv)) return true;
            var parts = stepsCsv.Split(new[] { ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                if (string.Equals(p.Trim(), stepName, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool TryPreflight(BuildContext context, bool showDialogs, out BuildErrorCode code, out string error)
        {
            code = BuildErrorCode.Succeeded;
            error = string.Empty;

            // Auto-install software deps in headless/CI if requested.
            // Credentials are NOT auto-installed/configured here.
            if (context.Config.autoInstallDeps)
            {
                // Aliyun OSS SDK (for CDNUpload)
                if (string.Equals(context.CdnProvider, "Aliyun", System.StringComparison.OrdinalIgnoreCase) &&
                    StepUtility.IsEnabled(context, "CDNUpload"))
                {
                    var wasInstalled = AliyunOssSdkInstaller.IsInstalled();
                    if (!wasInstalled)
                    {
                        var ok = AliyunOssSdkInstaller.EnsureInstalled("Aliyun.OSS.SDK", "2.14.1", showDialogs: !Application.isBatchMode && showDialogs);
                        if (!ok)
                        {
                            code = BuildErrorCode.InvalidConfiguration;
                            error = "Preflight: 自动安装 Aliyun OSS SDK 失败。请检查网络/代理或手动导入 DLL。";
                            return false;
                        }

                        // Importing DLLs + setting define usually requires a domain reload.
                        // In BatchMode we fail-fast and ask CI to rerun the build in a fresh Unity process.
                        if (Application.isBatchMode)
                        {
                            code = BuildErrorCode.RequiresRestart;
                            error = "Preflight: 已自动安装 Aliyun OSS SDK（导入 DLL + 设置 Define）。需要重启 Unity 再执行一次构建。";
                            return false;
                        }
                    }
                }

                // Tencent COS SDK (for CDNUpload)
                if (string.Equals(context.CdnProvider, "TencentCos", System.StringComparison.OrdinalIgnoreCase) &&
                    StepUtility.IsEnabled(context, "CDNUpload"))
                {
                    var wasInstalled = TencentCosSdkInstaller.IsInstalled();
                    if (!wasInstalled)
                    {
                        var ok = TencentCosSdkInstaller.EnsureInstalled("Tencent.QCloud.Cos.Sdk", "5.4.49", showDialogs: !Application.isBatchMode && showDialogs);
                        if (!ok)
                        {
                            code = BuildErrorCode.InvalidConfiguration;
                            error = "Preflight: 自动安装 Tencent COS SDK 失败。请检查网络/代理或手动导入 DLL。";
                            return false;
                        }

                        if (Application.isBatchMode)
                        {
                            code = BuildErrorCode.RequiresRestart;
                            error = "Preflight: 已自动安装 Tencent COS SDK（导入 DLL + 设置 Define）。需要重启 Unity 再执行一次构建。";
                            return false;
                        }
                    }
                }
            }

            // Only check upload-related requirements when Deploy step is enabled and uploadToPlatform is true.
            if (!context.UploadToPlatform) return true;
            if (!StepUtility.IsEnabled(context, "Deploy")) return true;

            if (!string.Equals(context.TargetPlatform, "Douyin", System.StringComparison.OrdinalIgnoreCase))
            {
                // WeChat: require private key file and miniprogram-ci for auto upload.
                if (string.Equals(context.TargetPlatform, "WeChat", System.StringComparison.OrdinalIgnoreCase))
                {
                    var pk = (context.Config.wechatPrivateKeyPath ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(pk))
                        pk = (System.Environment.GetEnvironmentVariable("WECHAT_CI_PRIVATE_KEY_PATH") ?? string.Empty).Trim();

                    if (string.IsNullOrEmpty(pk))
                    {
                        code = BuildErrorCode.DeployFailed;
                        error = "Preflight: 微信自动上传需要私钥文件路径。\n\n" +
                                "请设置 BuildToolConfig.wechatPrivateKeyPath 或环境变量 WECHAT_CI_PRIVATE_KEY_PATH。";
                        if (showDialogs && !Application.isBatchMode)
                            EditorUtility.DisplayDialog("BuildTool - Preflight", error, "OK");
                        return false;
                    }

                    if (!System.IO.File.Exists(pk))
                    {
                        code = BuildErrorCode.DeployFailed;
                        error = $"Preflight: 微信私钥文件不存在：{pk}\n\n" +
                                "请在微信公众平台下载“代码上传密钥”，并确保构建机可访问该文件。";
                        if (showDialogs && !Application.isBatchMode)
                            EditorUtility.DisplayDialog("BuildTool - Preflight", error, "OK");
                        return false;
                    }

                    if (context.Config.autoInstallDeps)
                    {
                        if (!WeChatMiniprogramCiInstaller.EnsureInstalled(showDialogs: !Application.isBatchMode && showDialogs, out _, out _, out var installErr))
                        {
                            code = BuildErrorCode.DeployFailed;
                            error = "Preflight: 自动安装 miniprogram-ci 失败。\n\n" + installErr;
                            return false;
                        }
                    }

                    return true;
                }

                return true;
            }

            // 1) Ensure tmg exists (avoid wasting build time and failing at Deploy).
            var resolvedTmg = DouyinPlatformBuilder.ResolveTmgCommand(context.Config.douyinIdeCliCommand ?? "tmg");
            if (string.IsNullOrEmpty(resolvedTmg))
            {
                if (context.Config.autoInstallDeps)
                {
                    if (!DouyinIdeCliInstaller.EnsureInstalled(showDialogs: !Application.isBatchMode && showDialogs, out var tmg, out var installErr))
                    {
                        code = BuildErrorCode.DeployFailed;
                        error = "Preflight: 未找到 tmg 且自动安装失败。\n\n" + installErr;
                        return false;
                    }

                    // Use installed tmg for this run (config is a cloned instance).
                    context.Config.douyinIdeCliCommand = tmg;
                    resolvedTmg = DouyinPlatformBuilder.ResolveTmgCommand(context.Config.douyinIdeCliCommand ?? "tmg");
                }

                if (string.IsNullOrEmpty(resolvedTmg))
                {
                    code = BuildErrorCode.DeployFailed;
                    error = "Preflight: 未找到 tmg（tt-minigame-ide-cli）。\n\n" +
                            "GUI：请先执行 Tools/BuildTool/抖音 安装IDE CLI(tmg)，或手动安装：npm install -g tt-minigame-ide-cli。\n" +
                            "无头/CI：请确保 tmg 在 PATH 中，或在配置/CLI 参数中指定 douyinIdeCliCommand 为 tmg 的绝对路径。";
                    if (showDialogs && !Application.isBatchMode)
                        EditorUtility.DisplayDialog("BuildTool - Preflight", error, "OK");
                    return false;
                }
            }

            // 2) Ensure login creds are present in headless; GUI will prompt user to fill env vars.
            if (!DouyinTmgCredentials.HasProcessCredentials())
            {
                code = BuildErrorCode.DeployFailed;
                error = "Preflight: 需要抖音 tmg 登录邮箱/密码（用于 tmg login-e）。\n\n" +
                        "请设置环境变量：DOUYIN_TMG_EMAIL / DOUYIN_TMG_PASSWORD（可选 DOUYIN_TMG_PROXY）。";

                if (Application.isBatchMode || !showDialogs)
                    return false;

                var choice = EditorUtility.DisplayDialogComplex(
                    "BuildTool - Preflight",
                    error + "\n\n是否打开填写窗口？（填写后需重新点击构建）",
                    "打开填写窗口",
                    "取消",
                    string.Empty);
                if (choice == 0)
                    DouyinTmgCredentialsWindow.Open();
                return false;
            }

            return true;
        }

        private static void ShowResultDialog(BuildErrorCode result, string outputRootAbs)
        {
            var manifestPath = System.IO.Path.Combine(outputRootAbs ?? string.Empty, "build-manifest.json");

            if (result == BuildErrorCode.Succeeded)
            {
                EditorUtility.DisplayDialog("BuildTool - Success", "构建成功。", "OK");
                return;
            }

            var choice = EditorUtility.DisplayDialogComplex(
                "BuildTool - Failed",
                $"构建失败：{result}\n\n请查看 build-manifest.json 和 Console 日志。",
                "打开 manifest",
                "关闭",
                string.Empty);

            if (choice == 0)
            {
                if (!string.IsNullOrEmpty(manifestPath))
                    EditorUtility.RevealInFinder(manifestPath);
            }
        }
    }
}
