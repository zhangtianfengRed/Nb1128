using System;
using System.IO;
using BuildTool.Adapters;
using BuildTool.Core;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Steps
{
    internal sealed class PlayerBuildStep : IBuildStep
    {
        public string Name => "PlayerBuild";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            // Douyin: P8SDK requires its JS files to exist under StreamingAssets/__cp_js_files BEFORE exporting the mini-game project.
            // We generate them right before PlayerBuild, and always clean them up at the end of the pipeline.
            if (!TryPrepareP8StreamingAssetsForDouyin(context, out var p8PrepareError))
            {
                return StepResult.Fail(
                    Name,
                    BuildErrorCode.PlayerBuildFailed,
                    DateTime.UtcNow - start,
                    p8PrepareError);
            }

            if (!PlatformBuilderRegistry.TryCreate(context, out var builder, out var error))
                return StepResult.Fail(Name, BuildErrorCode.PlayerBuildFailed, DateTime.UtcNow - start, error);

            context.Meta.Remove("platform.playerBuild.error");
            context.Meta.Remove("platform.playerBuild.exception");

            BuildErrorCode code;
            try
            {
                code = builder.BuildPlayer(context);
            }
            catch (Exception ex)
            {
                context.Meta["platform.playerBuild.error"] = $"BuildPlayer threw exception (platform={builder.Name}): {ex.Message}";
                context.Meta["platform.playerBuild.exception"] = ex.ToString();
                return StepResult.Fail(Name, BuildErrorCode.PlayerBuildFailed, DateTime.UtcNow - start, context.Meta["platform.playerBuild.error"]);
            }

            if (code != BuildErrorCode.Succeeded)
            {
                var msg = "BuildPlayer failed.";
                if (context.Meta.TryGetValue("platform.playerBuild.error", out var detail) && !string.IsNullOrWhiteSpace(detail))
                    msg = detail;
                else
                    msg = $"BuildPlayer failed. platform={builder.Name} code={code}";

                return StepResult.Fail(Name, code, DateTime.UtcNow - start, msg);
            }

            return StepResult.Success(Name, DateTime.UtcNow - start);
        }

        private static bool TryPrepareP8StreamingAssetsForDouyin(BuildContext context, out string error)
        {
            error = null;
            if (context == null) return true;
            if (!string.Equals(context.TargetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase))
                return true;

            // Only run when the P8SDK inject step is enabled in this build.
            if (!StepUtility.IsEnabled(context, "P8SDKInject"))
                return true;

            // Register cleanup before Prepare can delete, copy, or refresh any StreamingAssets file.
            RegisterP8StreamingAssetsCleanup(context);

            // Avoid double-run in case PlayerBuildStep gets invoked more than once.
            if (context.Meta.TryGetValue("p8.streamingAssets.prepare", out var prepared) &&
                string.Equals(prepared, "1", StringComparison.Ordinal))
            {
                var priorFailed = context.Meta.TryGetValue("p8.streamingAssets.init", out var priorResult)
                    && string.Equals(priorResult, "failed", StringComparison.Ordinal);
                if (priorFailed)
                {
                    context.Meta.TryGetValue("p8.streamingAssets.initError", out var priorError);
                    error = $"P8 StreamingAssets prepare previously failed before PlayerBuild. {priorError}";
                }
                return !priorFailed;
            }

            context.Meta["p8.streamingAssets.prepare"] = "1";

            if (!P8SdkStreamingAssetsUtility.PrepareUnityStreamingAssets(out var initMsg))
            {
                // Fail before PlayerBuild so a stale StreamingAssets copy can never be embedded silently.
                context.Meta["p8.streamingAssets.init"] = "failed";
                context.Meta["p8.streamingAssets.initError"] = initMsg ?? string.Empty;
                error = $"P8 StreamingAssets prepare failed before PlayerBuild. {initMsg}";
                return false;
            }

            context.Meta["p8.streamingAssets.init"] = "ok";
            context.Meta["p8.streamingAssets.initMessage"] = initMsg ?? string.Empty;

            return true;
        }

        internal static void RegisterP8StreamingAssetsCleanup(
            BuildContext context,
            string cleanupDirOverride = null)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            if (context.Meta.TryGetValue("p8.streamingAssets.cleanupScheduled", out var scheduled)
                && string.Equals(scheduled, "1", StringComparison.Ordinal))
                return;

            var cleanupDir = string.IsNullOrEmpty(cleanupDirOverride)
                ? Path.Combine(Application.streamingAssetsPath, "__cp_js_files")
                : cleanupDirOverride;

            // Always clean up after the pipeline finishes (success or failure).
            context.Finalizers.Add(ctx =>
            {
                try
                {
                    var absDir = cleanupDir;
                    if (!Directory.Exists(absDir))
                    {
                        ctx.Meta["p8.streamingAssets.cleanup"] = "skip_not_found";
                        return;
                    }

                    var files = Directory.GetFiles(absDir, "p8sdk*.js", SearchOption.TopDirectoryOnly);
                    var deleted = 0;
                    foreach (var f in files)
                    {
                        var assetPath = ToAssetPathOrNull(f);
                        if (!string.IsNullOrEmpty(assetPath))
                        {
                            if (AssetDatabase.DeleteAsset(assetPath))
                                deleted++;
                        }
                        else
                        {
                            // Fallback: delete on disk
                            File.Delete(f);
                            deleted++;
                        }
                    }

                    // If meta files remain (rare), remove them too.
                    foreach (var m in Directory.GetFiles(absDir, "p8sdk*.js.meta", SearchOption.TopDirectoryOnly))
                    {
                        try { File.Delete(m); } catch { /* ignore */ }
                    }

                    AssetDatabase.Refresh();
                    ctx.Meta["p8.streamingAssets.cleanup"] = "ok";
                    ctx.Meta["p8.streamingAssets.cleanupDeleted"] = deleted.ToString();
                }
                catch (Exception ex)
                {
                    ctx.Meta["p8.streamingAssets.cleanup"] = "failed";
                    ctx.Meta["p8.streamingAssets.cleanupError"] = ex.Message;
                }
            });

            context.Meta["p8.streamingAssets.cleanupScheduled"] = "1";
        }

        private static string ToAssetPathOrNull(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return null;
            var fp = fullPath.Replace('\\', '/');
            var dataPath = Application.dataPath.Replace('\\', '/'); // .../<Project>/Assets
            if (!fp.StartsWith(dataPath, StringComparison.OrdinalIgnoreCase))
                return null;
            return "Assets" + fp.Substring(dataPath.Length);
        }
    }
}
