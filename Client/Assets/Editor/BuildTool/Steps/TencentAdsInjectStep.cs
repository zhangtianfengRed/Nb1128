using System;
using System.IO;
using BuildTool.Core;
using BuildTool.Editor;

namespace BuildTool.Steps
{
    internal sealed class TencentAdsInjectStep : IBuildStep
    {
        public string Name => "TencentAdsInject";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            if (!string.Equals(context.TargetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase))
            {
                return StepResult.Success(Name, DateTime.UtcNow - start, "Skip: not WeChat.");
            }

            var userActionSetId = (context.Config.tencentAdsUserActionSetId ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(userActionSetId))
            {
                context.Meta["tencentads.inject.skipped"] = "DataNexus user action set id is not configured.";
                return StepResult.Success(Name, DateTime.UtcNow - start,
                    "Skip: DataNexus user action set id is not configured for this build.");
            }

            if (!DataNexusSecretEnvironment.TryResolve(context.Config, out var secretKey, out var secretEnvVarName, out var secretError))
            {
                context.Meta["tencentads.inject.error"] = secretError;
                context.Meta["tencentads.secretEnvVarName"] = secretEnvVarName;
                return StepResult.Fail(Name, BuildErrorCode.InvalidConfiguration, DateTime.UtcNow - start,
                    "Tencent Ads inject failed: " + secretError);
            }

            if (!TryResolveTarget(context, out var gameJsPath, out var resolveMessage))
            {
                context.Meta["tencentads.inject.error"] = resolveMessage ?? "game.js not found.";
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start,
                    "Tencent Ads inject failed: " + (resolveMessage ?? "game.js not found"));
            }

            var showDialogs = !UnityEngine.Application.isBatchMode;
            var fallbackAppId = (context.Config.wechatAppId ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(fallbackAppId))
            {
                fallbackAppId = (context.Config.appId ?? string.Empty).Trim();
            }
            if (!TencentAdsInjectorApi.TryInject(gameJsPath, fallbackAppId, userActionSetId, secretKey, showDialogs, out var error,
                autoTrack: context.Config.tencentAdsAutoTrack))
            {
                context.Meta["tencentads.inject.error"] = error ?? string.Empty;
                context.Meta["tencentads.inject.target"] = gameJsPath ?? string.Empty;
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, "Tencent Ads inject failed: " + error);
            }

            context.Meta["tencentads.inject.target"] = gameJsPath;
            context.Meta["tencentads.userActionSetId"] = userActionSetId;
            context.Meta["tencentads.secretEnvVarName"] = secretEnvVarName;
            context.Meta["tencentads.autoTrack"] = context.Config.tencentAdsAutoTrack ? "true" : "false";
            return StepResult.Success(Name, DateTime.UtcNow - start);
        }

        private static bool TryResolveTarget(BuildContext context, out string gameJsPath, out string message)
        {
            gameJsPath = null;
            message = string.Empty;

            if (context.Meta != null &&
                context.Meta.TryGetValue("platform.projectPath", out var projectPath) &&
                !string.IsNullOrEmpty(projectPath) &&
                Directory.Exists(projectPath) &&
                TryFindGameJsInFolder(projectPath, out gameJsPath))
            {
                return true;
            }

            var root = context.PlayerOutputAbs;
            if (string.IsNullOrEmpty(root))
            {
                message = "PlayerOutputAbs is empty.";
                return false;
            }

            if (File.Exists(root) && string.Equals(Path.GetFileName(root), "game.js", StringComparison.OrdinalIgnoreCase))
            {
                gameJsPath = root;
                return true;
            }

            if (!Directory.Exists(root))
            {
                message = $"PlayerOutputAbs dir not found: {root}";
                return false;
            }

            if (TryFindGameJsInFolder(root, out gameJsPath))
            {
                return true;
            }

            message = $"game.js not found under: {root}";
            return false;
        }

        private static bool TryFindGameJsInFolder(string folder, out string gameJsPath)
        {
            gameJsPath = null;
            try
            {
                var direct = Path.Combine(folder, "game.js");
                if (File.Exists(direct))
                {
                    gameJsPath = direct;
                    return true;
                }

                var subDirs = Directory.GetDirectories(folder);
                if (subDirs.Length == 1)
                {
                    var nested = Path.Combine(subDirs[0], "game.js");
                    if (File.Exists(nested))
                    {
                        gameJsPath = nested;
                        return true;
                    }
                }

                var any = Directory.GetFiles(folder, "game.js", SearchOption.AllDirectories);
                if (any.Length > 0)
                {
                    gameJsPath = any[0];
                    return true;
                }
            }
            catch
            {
                // ignore
            }

            return false;
        }
    }
}
