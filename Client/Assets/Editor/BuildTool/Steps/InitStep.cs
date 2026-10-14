using System;
using System.IO;
using BuildTool.Adapters;
using BuildTool.Core;
using UnityEditor;

namespace BuildTool.Steps
{
    internal sealed class InitStep : IBuildStep
    {
        public string Name => "Init";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            try
            {
                // CI requirement:
                // Always start from a clean output directory. Jenkins will archive artifacts remotely, so we should not
                // keep previous local build results (stale outputs can cause confusing package contents and uploads).
                //
                // Safety rule: we only auto-delete directories UNDER the Unity project root (context.ProjectPath).
                TryClearDirectoryUnderProject(context, "outputRoot", context.OutputRootAbs);
                TryClearDirectoryUnderProject(context, "playerOutput", context.PlayerOutputAbs);

                // Addressables output is cleared in AddressablesBuildStep for Full builds.
                // We can also clear the expected target folder early here to reduce confusion.
                var contentMode = (context.Config.contentMode ?? string.Empty).Trim();
                if (!string.Equals(contentMode, "Update", StringComparison.OrdinalIgnoreCase))
                {
                    var addrTarget = Path.Combine(context.AddressablesOutputAbs ?? string.Empty, context.BuildTarget.ToString());
                    TryClearDirectoryUnderProject(context, "addressablesTarget", addrTarget);
                }

                // Ensure Application.version (PlayerSettings.bundleVersion) matches build version for this pipeline run.
                // This will write ProjectSettings/ProjectSettings.asset and persist in the project.
                var desiredVersion = (context.BuildVersion ?? string.Empty).Trim();
                if (!string.IsNullOrEmpty(desiredVersion) && !string.Equals(PlayerSettings.bundleVersion, desiredVersion, StringComparison.Ordinal))
                {
                    var before = PlayerSettings.bundleVersion;
                    PlayerSettings.bundleVersion = desiredVersion;
                    BuildLog.Info($"PlayerSettings.bundleVersion: '{before}' -> '{desiredVersion}'");
                    context.Meta["playersettings.bundleVersion.before"] = before ?? string.Empty;
                    context.Meta["playersettings.bundleVersion.after"] = desiredVersion;
                    AssetDatabase.SaveAssets();
                }

                if (EditorUserBuildSettings.activeBuildTarget != context.BuildTarget)
                {
                    BuildLog.Info($"Switch build target: {EditorUserBuildSettings.activeBuildTarget} -> {context.BuildTarget}");
                    if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(context.BuildTarget), context.BuildTarget))
                    {
                        return StepResult.Fail(Name, BuildErrorCode.InitFailed, DateTime.UtcNow - start, "Failed to switch build target.");
                    }
                }

                Directory.CreateDirectory(context.OutputRootAbs);
                Directory.CreateDirectory(context.AddressablesOutputAbs);
                Directory.CreateDirectory(context.PlayerOutputAbs);

                if (!PlatformBuilderRegistry.TryCreate(context, out var builder, out var error))
                {
                    return StepResult.Fail(Name, BuildErrorCode.InitFailed, DateTime.UtcNow - start, error);
                }

                var definesChanged = builder.SetupDefines(context);
                if (definesChanged)
                {
                    context.Meta["defines.changed.platform"] = builder.Name ?? string.Empty;
                    // Define changes require a script recompilation + domain reload before platform-specific code paths are available.
                    // In CI/batchmode, the most reliable strategy is to restart Unity and re-run the build.
                    var msg = $"Scripting define symbols changed for platform '{builder.Name}'. Please restart Unity and re-run the build (RequiresRestart).";
                    BuildLog.Warn(msg);
                    return StepResult.Fail(Name, BuildErrorCode.RequiresRestart, DateTime.UtcNow - start, msg);
                }

                // Inject runtime ad-id config from BuildToolConfig for this build.
                AdRuntimeConfigSync.Prepare(context);
                return StepResult.Success(Name, DateTime.UtcNow - start);
            }
            catch (Exception ex)
            {
                return StepResult.Fail(Name, BuildErrorCode.InitFailed, DateTime.UtcNow - start, ex.Message);
            }
        }

        private static void TryClearDirectoryUnderProject(BuildContext context, string tag, string folder)
        {
            try
            {
                var raw = (folder ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(raw))
                    return;

                var full = Path.GetFullPath(raw).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (!Directory.Exists(full))
                    return;

                var projectRoot = Path.GetFullPath(context.ProjectPath ?? string.Empty)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                if (string.IsNullOrEmpty(projectRoot) || string.IsNullOrEmpty(full))
                    return;

                // Never delete the project root itself.
                if (string.Equals(full, projectRoot, StringComparison.OrdinalIgnoreCase))
                {
                    context.Meta[$"clean.{tag}.skipped"] = "true";
                    context.Meta[$"clean.{tag}.reason"] = "Refuse to delete project root.";
                    return;
                }

                // Safety: only delete folders under project root.
                var rootPrefix = projectRoot + Path.DirectorySeparatorChar;
                if (!full.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    context.Meta[$"clean.{tag}.skipped"] = "true";
                    context.Meta[$"clean.{tag}.reason"] = $"Path is outside project root. folder='{full}' projectRoot='{projectRoot}'";
                    BuildLog.Warn($"Skip cleaning '{tag}' (outside project root): {full}");
                    return;
                }

                Directory.Delete(full, recursive: true);
                context.Meta[$"clean.{tag}.deleted"] = "true";
                context.Meta[$"clean.{tag}.path"] = full;
                BuildLog.Info($"Cleaned '{tag}': {full}");
            }
            catch (Exception ex)
            {
                context.Meta[$"clean.{tag}.failed"] = "true";
                context.Meta[$"clean.{tag}.error"] = ex.Message;
                BuildLog.Warn($"Clean '{tag}' failed: {ex.Message}");
            }
        }
    }
}

