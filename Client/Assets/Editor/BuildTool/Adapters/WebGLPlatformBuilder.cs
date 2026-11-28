using System.IO;
using BuildTool.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System;
using System.Text.RegularExpressions;

namespace BuildTool.Adapters
{
    internal sealed class WebGLPlatformBuilder : IPlatformBuilder
    {
        public string Name => "WebGL";

        public bool SetupDefines(BuildContext context)
        {
            // Align with RuinSurvivor behavior: WebGL builds do not auto-mutate scripting define symbols by default.
            // Optional safety switch (useful on CI/workspaces that reuse PlayerSettings between platform builds):
            // -webglCleanMiniGameDefines true
            var clean = false;
            try { clean = context?.Args?.GetBool("webglCleanMiniGameDefines", false) ?? false; } catch { /* ignore */ }
            if (!clean) return false;

            // When enabled, ensure plain WebGL doesn't carry mini-game symbols that may "leak" from prior builds.
            var changedWebgl = DefineSymbols.SetForBuildTargetGroup(
                BuildTargetGroup.WebGL,
                add: null,
                remove: new[] { "DOUYIN_MINIGAME", "WECHAT_MINIGAME", "WEIXINMINIGAME" },
                out var beforeWebgl,
                out var afterWebgl);

            // Keep Standalone clean as well (some editor compilation paths may consult it depending on project state).
            var changedStandalone = DefineSymbols.SetForBuildTargetGroup(
                BuildTargetGroup.Standalone,
                add: null,
                remove: new[] { "DOUYIN_MINIGAME", "WECHAT_MINIGAME", "WEIXINMINIGAME" },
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
            Directory.CreateDirectory(context.PlayerOutputAbs);

            var scenes = EditorBuildSettings.scenes;
            var scenePaths = new string[scenes.Length];
            for (var i = 0; i < scenes.Length; i++)
            {
                scenePaths[i] = scenes[i].path;
            }

            var options = context.IsDebug ? BuildOptions.Development : BuildOptions.None;
            var previousTemplate = PlayerSettings.WebGL.template;
            BuildReport report;
            try
            {
                PlayerSettings.WebGL.template = "PROJECT:NumberBattlePortrait";
                report = BuildPipeline.BuildPlayer(scenePaths, context.PlayerOutputAbs, context.BuildTarget, options);
            }
            finally
            {
                PlayerSettings.WebGL.template = previousTemplate;
            }
            if (report.summary.result != BuildResult.Succeeded)
            {
                context.Meta["platform.playerBuild.error"] =
                    $"BuildPlayer failed: {report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings}";
                BuildLog.Error(context.Meta["platform.playerBuild.error"]);
                return BuildErrorCode.PlayerBuildFailed;
            }

            // Sanity check: ensure the built player embeds the expected CDN prefix in Addressables catalog URLs.
            // (This helps catch cases where Addressables remote paths were not updated and the output still points to an old/default CDN path.)
            TryCaptureBuiltAddressablesCatalogUrl(context);
            return BuildErrorCode.Succeeded;
        }

        private static void TryCaptureBuiltAddressablesCatalogUrl(BuildContext context)
        {
            try
            {
                var loadMode = (context.Config.addressablesLoadMode ?? "Remote").Trim();
                if (string.Equals(loadMode, "Builtin", StringComparison.OrdinalIgnoreCase))
                    return;

                var cdnBase = (context.Config.cdnBaseUrl ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(cdnBase))
                    return;

                var catalog = Path.Combine(context.PlayerOutputAbs ?? string.Empty, "StreamingAssets", "aa", "catalog.json");
                if (!File.Exists(catalog))
                    return;

                var text = File.ReadAllText(catalog);
                var m = Regex.Match(text, "https?://[^\"\\s\\\\]+");
                if (!m.Success)
                    return;

                var firstUrl = m.Value;
                context.Meta["webgl.aa.catalog.firstUrl"] = firstUrl;
                context.Meta["webgl.aa.catalog.expectedBase"] = context.CdnRemoteBaseUrl ?? string.Empty;

                var expectedBase = (context.CdnRemoteBaseUrl ?? string.Empty).Trim().TrimEnd('/');
                if (!string.IsNullOrEmpty(expectedBase) && !firstUrl.StartsWith(expectedBase, StringComparison.OrdinalIgnoreCase))
                {
                    BuildLog.Warn($"WebGL Addressables catalog URL base mismatch: firstUrl='{firstUrl}' expectedBase='{expectedBase}'. This usually means Addressables remote path override did not take effect.");
                }
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"TryCaptureBuiltAddressablesCatalogUrl failed: {ex.Message}");
            }
        }

        public BuildErrorCode PostProcess(BuildContext context)
        {
            return BuildErrorCode.Succeeded;
        }

        public BuildErrorCode Upload(BuildContext context)
        {
            BuildLog.Warn("UploadToPlatform requested, but WebGL platform has no upload implementation.");
            return BuildErrorCode.DeployFailed;
        }
    }
}

