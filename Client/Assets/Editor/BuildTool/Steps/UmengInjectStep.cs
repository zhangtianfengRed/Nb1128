using System;
using System.IO;
using BuildTool.Core;
using BuildTool.Editor;

namespace BuildTool.Steps
{
    /// <summary>
    /// Inject Umeng SDK into ByteGame mini-game build outputs.
    /// Works on game.js or zip build outputs.
    /// </summary>
    internal sealed class UmengInjectStep : IBuildStep
    {
        public string Name => "UmengInject";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            if (!TryResolveTarget(context, out var targetPath, out var resolveMessage))
            {
                var isDouyin = string.Equals(context.TargetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase);
                if (isDouyin)
                {
                    context.Meta["umeng.inject.error"] = resolveMessage ?? "Douyin target not found.";
                    return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start,
                        "Umeng inject failed: " + (resolveMessage ?? "target not found"));
                }

                return StepResult.Success(Name, DateTime.UtcNow - start, "Skip: " + (resolveMessage ?? "no target found"));
            }

            var showDialogs = !UnityEngine.Application.isBatchMode;
            var platform = context.TargetPlatform ?? string.Empty;
            if (!UmengInjectorApi.TryInject(targetPath, platform, showDialogs: showDialogs, out var err))
            {
                context.Meta["umeng.inject.error"] = err ?? string.Empty;
                context.Meta["umeng.inject.target"] = targetPath ?? string.Empty;
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, "Umeng inject failed: " + err);
            }

            context.Meta["umeng.inject.target"] = targetPath;
            return StepResult.Success(Name, DateTime.UtcNow - start);
        }

        private static bool TryResolveTarget(BuildContext context, out string targetPath, out string message)
        {
            targetPath = null;
            message = string.Empty;

            // Douyin: resolve tt-minigame root under douyinProjectOutputDir, then inject its game.js.
            if (string.Equals(context.TargetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase))
            {
                var projDir = ResolveDouyinProjectOutputDirAbs(context);
                if (string.IsNullOrEmpty(projDir))
                {
                    message = "douyinProjectOutputDir is empty.";
                    return false;
                }

                if (!Directory.Exists(projDir))
                {
                    message = $"Douyin project output dir not found: {projDir}";
                    return false;
                }

                var ttRoot = TryResolveTtMinigameRoot(projDir);
                if (string.IsNullOrEmpty(ttRoot) || !Directory.Exists(ttRoot))
                {
                    message = $"Douyin tt-minigame dir not found under: {projDir}";
                    return false;
                }

                if (!TryFindGameJsInFolder(ttRoot, out var gameJs))
                {
                    message = $"Douyin game.js not found under: {ttRoot}";
                    return false;
                }

                targetPath = gameJs;
                return true;
            }

            // Prefer platform-specific project root if available.
            if (context.Meta != null &&
                context.Meta.TryGetValue("platform.projectPath", out var projectPath) &&
                !string.IsNullOrEmpty(projectPath) &&
                Directory.Exists(projectPath))
            {
                if (TryFindGameJsInFolder(projectPath, out targetPath))
                    return true;
            }

            // Fallback to PlayerOutputAbs (BuildOutput/<platform>/<version>)
            var root = context.PlayerOutputAbs;
            if (string.IsNullOrEmpty(root))
            {
                message = "PlayerOutputAbs is empty.";
                return false;
            }

            if (File.Exists(root))
            {
                targetPath = root;
                return true;
            }

            if (!Directory.Exists(root))
            {
                message = $"PlayerOutputAbs dir not found: {root}";
                return false;
            }

            if (TryFindGameJsInFolder(root, out targetPath))
                return true;

            message = $"game.js not found under: {root}";
            return false;
        }

        private static string ResolveDouyinProjectOutputDirAbs(BuildContext context)
        {
            try
            {
                var p = (context?.Config?.douyinProjectOutputDir ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(p)) return string.Empty;
                if (Path.IsPathRooted(p)) return p;
                return Path.GetFullPath(Path.Combine(context.ProjectPath ?? string.Empty, p));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string TryResolveTtMinigameRoot(string projectOutputDir)
        {
            try
            {
                if (string.IsNullOrEmpty(projectOutputDir) || !Directory.Exists(projectOutputDir))
                    return null;

                var root = Path.GetFullPath(projectOutputDir);

                var direct = Path.Combine(root, "tt-minigame");
                if (LooksLikeTtMinigameRoot(direct))
                    return direct;

                if (LooksLikeTtMinigameRoot(root))
                    return root;

                // Search (new export formats may nest)
                var candidates = Directory.GetDirectories(root, "tt-minigame", SearchOption.AllDirectories);
                if (candidates == null || candidates.Length == 0) return null;

                string best = null;
                DateTime bestTime = DateTime.MinValue;
                foreach (var c in candidates)
                {
                    if (!LooksLikeTtMinigameRoot(c)) continue;
                    DateTime t;
                    try { t = Directory.GetLastWriteTimeUtc(c); }
                    catch { continue; }
                    if (best == null || t > bestTime)
                    {
                        best = c;
                        bestTime = t;
                    }
                }
                return best;
            }
            catch
            {
                return null;
            }
        }

        private static bool LooksLikeTtMinigameRoot(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
                return File.Exists(Path.Combine(dir, "project.config.json")) &&
                       File.Exists(Path.Combine(dir, "game.json"));
            }
            catch
            {
                return false;
            }
        }

        private static bool TryFindGameJsInFolder(string folder, out string gameJsPath)
        {
            gameJsPath = null;
            try
            {
                var p = Path.Combine(folder, "game.js");
                if (File.Exists(p))
                {
                    gameJsPath = p;
                    return true;
                }

                var subDirs = Directory.GetDirectories(folder);
                if (subDirs.Length == 1)
                {
                    var p2 = Path.Combine(subDirs[0], "game.js");
                    if (File.Exists(p2))
                    {
                        gameJsPath = p2;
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

