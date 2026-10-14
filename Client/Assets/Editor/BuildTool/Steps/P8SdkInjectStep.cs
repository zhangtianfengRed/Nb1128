using System;
using System.IO;
using BuildTool.Core;
using UnityEngine;

namespace BuildTool.Steps
{
    /// <summary>
    /// P8SDK 注入：
     /// 调整为“官方链路”：
     /// - 不再手动移动/注入 JS
     /// - 仅确保抖音导出工程的 game.json 中声明 StreamingAssets 分包：
     ///   { "name": "StreamingAssets", "root": "StreamingAssets/" }
    /// </summary>
    internal sealed class P8SdkInjectStep : IBuildStep
    {
        public string Name => "P8SDKInject";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            if (!string.Equals(context.TargetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase))
                return StepResult.Success(Name, DateTime.UtcNow - start, "Skip: not Douyin.");

            if (!context.Meta.TryGetValue("platform.projectPath", out var projectPath) ||
                string.IsNullOrEmpty(projectPath) ||
                !Directory.Exists(projectPath))
            {
                return StepResult.Success(Name, DateTime.UtcNow - start, "Skip: platform.projectPath missing.");
            }

            var tmgRoot = ResolveTtMinigameRoot(projectPath) ?? projectPath;

            // Ensure P8SDK StreamingAssets JS files exist in Unity project, then copy them into the exported Douyin project
            // BEFORE doing the inject/patch operations.
            if (!P8SdkStreamingAssetsUtility.PrepareUnityStreamingAssets(out var prepareMsg))
            {
                context.Meta["p8.inject.prepareStreamingAssets"] = "failed";
                context.Meta["p8.inject.prepareStreamingAssets.message"] = prepareMsg ?? string.Empty;
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, $"P8 StreamingAssets prepare failed. {prepareMsg}");
            }
            context.Meta["p8.inject.prepareStreamingAssets"] = "ok";
            context.Meta["p8.inject.prepareStreamingAssets.message"] = prepareMsg ?? string.Empty;

            var copyResult = P8SdkStreamingAssetsUtility.CopyUnityStreamingAssetsToDouyinProject(tmgRoot, out var copyMessage);
            context.Meta["p8.inject.copyStreamingAssets"] = copyResult ? "ok" : "failed";
            if (!string.IsNullOrEmpty(copyMessage))
                context.Meta["p8.inject.copyStreamingAssets.message"] = copyMessage;
            if (!copyResult)
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, $"P8 StreamingAssets copy failed. {copyMessage}");

            var gameJson = Path.Combine(tmgRoot, "game.json");
            if (!File.Exists(gameJson))
                return StepResult.Success(Name, DateTime.UtcNow - start, $"Skip: game.json not found: {gameJson}");

            var json = File.ReadAllText(gameJson);
            if (json.Contains("\"name\"") && json.Contains("StreamingAssets") && json.Contains("\"root\"") && json.Contains("StreamingAssets/"))
            {
                context.Meta["p8.inject.streamingAssetsSubpackage"] = "already_present";
                return StepResult.Success(Name, DateTime.UtcNow - start, "StreamingAssets subpackage already present.");
            }

            // Insert into subpackages array. Best-effort text patch (keep user JSON formatting mostly intact).
            // We insert as the first element so it is available early.
            const string subpackagesKey = "\"subpackages\"";
            var idx = json.IndexOf(subpackagesKey, StringComparison.Ordinal);
            if (idx < 0)
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, "game.json missing 'subpackages' field.");

            // Find the '[' after "subpackages"
            var bracket = json.IndexOf('[', idx);
            if (bracket < 0)
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, "game.json invalid 'subpackages' array.");

            var insert =
                "\n    {\n" +
                "      \"name\" : \"StreamingAssets\",\n" +
                "      \"root\" : \"StreamingAssets/\"\n" +
                "    },";

            json = json.Insert(bracket + 1, insert);
            File.WriteAllText(gameJson, json);

            context.Meta["p8.inject.tmgRoot"] = tmgRoot;
            context.Meta["p8.inject.streamingAssetsSubpackage"] = "inserted";
            return StepResult.Success(Name, DateTime.UtcNow - start, "Patched game.json: added StreamingAssets subpackage.");
        }

        private static string ResolveTtMinigameRoot(string projectPath)
        {
            if (string.IsNullOrEmpty(projectPath)) return null;
            projectPath = projectPath.Trim().TrimEnd('\\', '/');

            // Common outputs:
            // - <projectPath>/tt-minigame
            // - <projectPath> itself is tt-minigame
            var direct = Path.Combine(projectPath, "tt-minigame");
            if (Directory.Exists(direct) && File.Exists(Path.Combine(direct, "game.js")))
                return direct;
            if (File.Exists(Path.Combine(projectPath, "game.js")) && File.Exists(Path.Combine(projectPath, "game.json")))
                return projectPath;
            return null;
        }
    }
}

