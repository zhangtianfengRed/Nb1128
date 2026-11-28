using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using BuildTool.Addressables;
using BuildTool.Core;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Build;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace BuildTool.Steps
{
    internal sealed class AddressablesBuildStep : IBuildStep
    {
        public string Name => "AddressablesBuild";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            try
            {
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                if (settings == null)
                    return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start, "AddressableAssetSettings not found.");

                // Addressables output folder we expect (and where manual build puts bundles):
                // <addressablesBuildPath>/<BuildTarget> e.g. ServerData/WebGL
                var target = Path.Combine(context.AddressablesOutputAbs, context.BuildTarget.ToString());
                // Ensure base output folder exists even if Init is disabled.
                if (!string.IsNullOrEmpty(context.AddressablesOutputAbs))
                    Directory.CreateDirectory(context.AddressablesOutputAbs);

                // Addressables load mode:
                // - Remote: force Remote.* and remote catalog when cdnBaseUrl is set.
                // - Builtin: force Local.* (same-origin) and local catalog, to avoid WebGL CORS issues.
                TemporaryAddressablesRemoteOverride remoteOverride = null;
                TemporaryAddressablesBuiltinOverride builtinOverride = null;
                var cdnBase = (context.Config.cdnBaseUrl ?? string.Empty).Trim();
                var loadMode = (context.Config.addressablesLoadMode ?? "Remote").Trim();
                var contentMode = (context.Config.contentMode ?? string.Empty).Trim();
                if (string.Equals(loadMode, "Builtin", StringComparison.OrdinalIgnoreCase))
                {
                    builtinOverride = TemporaryAddressablesBuiltinOverride.Apply(context, settings);
                    context.Meta["addressables.loadMode"] = "Builtin";
                    try
                    {
                        var pid = settings.activeProfileId;
                        context.Meta["addressables.local.buildPath"] = settings.profileSettings.GetValueByName(pid, AddressableAssetSettings.kLocalBuildPath) ?? string.Empty;
                        context.Meta["addressables.local.loadPath"] = settings.profileSettings.GetValueByName(pid, AddressableAssetSettings.kLocalLoadPath) ?? string.Empty;
                        context.Meta["addressables.local.buildRemoteCatalog"] = settings.BuildRemoteCatalog.ToString();

                        // Also capture Remote.* values to ensure Builtin mode does not accidentally emit cross-domain URLs.
                        // (Some Addressables runtime data still consults RemoteCatalogLoadPath for catalog hash locations.)
                        var rb = settings.profileSettings.GetValueByName(pid, AddressableAssetSettings.kRemoteBuildPath) ?? string.Empty;
                        var rl = settings.profileSettings.GetValueByName(pid, AddressableAssetSettings.kRemoteLoadPath) ?? string.Empty;
                        context.Meta["addressables.builtin.remoteBuildPath"] = rb;
                        context.Meta["addressables.builtin.remoteLoadPath"] = rl;

                        // Builtin mode may legitimately contain an absolute URL token via RuntimePath (WebGL needs URL).
                        // Fail only when it's an absolute URL that is NOT based on RuntimePath token (i.e. stale CDN/base URL).
                        if (rl.IndexOf("://", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            rl.IndexOf("Addressables.RuntimePath", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            return StepResult.Fail(
                                Name,
                                BuildErrorCode.AddressablesBuildFailed,
                                DateTime.UtcNow - start,
                                $"Builtin mode expects Remote.LoadPath to be same-origin (relative). But got: '{rl}'. This usually means the build used stale Addressables profile values.");
                        }
                    }
                    catch (Exception ex)
                    {
                        BuildLog.Warn($"Failed to capture Addressables builtin meta: {ex.Message}");
                    }

                    // Keep the override through PlayerBuild, then restore it when the whole pipeline finishes.
                    // Restoring at the end of this step is too early because PlayerBuild generates StreamingAssets/aa
                    // from the active Addressables settings.
                    var builtinRestore = builtinOverride;
                    context.Finalizers.Add(ctx =>
                    {
                        builtinRestore.Restore();
                        ctx.Meta["addressables.builtin.restore.completed"] = "true";
                    });
                    builtinOverride = null; // the pipeline finalizer owns restoration
                }
                else if (!string.IsNullOrEmpty(cdnBase))
                {
                    remoteOverride = TemporaryAddressablesRemoteOverride.Apply(context, settings);
                    context.Meta["addressables.loadMode"] = "Remote";

                    // Capture effective remote settings used for this build (helps debug "still default CDN path" issues).
                    try
                    {
                        var pid = settings.activeProfileId;
                        context.Meta["addressables.remote.buildPath"] = settings.profileSettings.GetValueByName(pid, AddressableAssetSettings.kRemoteBuildPath) ?? string.Empty;
                        context.Meta["addressables.remote.loadPath"] = settings.profileSettings.GetValueByName(pid, AddressableAssetSettings.kRemoteLoadPath) ?? string.Empty;
                        context.Meta["addressables.remote.buildRemoteCatalog"] = settings.BuildRemoteCatalog.ToString();
                    }
                    catch (Exception ex)
                    {
                        BuildLog.Warn($"Failed to capture Addressables remote meta: {ex.Message}");
                    }
                    
                    // Keep the build-specific URL active through PlayerBuild, but do not leave one product's
                    // CDN/profile values in the shared project after the pipeline completes.
                    var remoteRestore = remoteOverride;
                    context.Finalizers.Add(ctx =>
                    {
                        remoteRestore.Restore();
                        ctx.Meta["addressables.remote.restore.completed"] = "true";
                    });
                    remoteOverride = null; // the pipeline finalizer owns restoration
                    BuildLog.Info("Addressables remote profile override will be restored after the pipeline finishes.");
                }

                try
                {
                    if (string.Equals(contentMode, "Update", StringComparison.OrdinalIgnoreCase))
                    {
                        var prevPath = ResolvePreviousContentStatePath(context, settings);
                        if (string.IsNullOrEmpty(prevPath) || !File.Exists(prevPath))
                            return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start, $"previousContentStatePath not found: {prevPath}");

                        var updateResult = ContentUpdateScript.BuildContentUpdate(settings, prevPath);
                        if (updateResult == null || !string.IsNullOrEmpty(updateResult.Error))
                            return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start, updateResult?.Error ?? "BuildContentUpdate failed.");
                    }
                    else
                    {
                        // IMPORTANT:
                        // To avoid leftover/stale bundles being mixed into the next build (and then uploaded),
                        // we clear the expected output folder before starting a full build.
                        // For Update mode we intentionally do NOT clear, to avoid deleting previously deployed bundles.
                        TryClearDirectory(target);

                        var mode = (context.Config.addressablesBuildMode ?? string.Empty).Trim();
                        if (string.Equals(mode, "CleanBuild", StringComparison.OrdinalIgnoreCase))
                            AddressableAssetSettings.CleanPlayerContent();

                        AddressableAssetSettings.BuildPlayerContent();

                        // CI requirement:
                        // Do NOT archive/copy content-state file locally. Jenkins/remote side handles archival.
                        // Keeping old content-state files locally can also confuse downstream steps/artifact pickers.
                        if (context.Config.archiveContentStateFile)
                        {
                            context.Meta["addressables.contentState.archiveLocal.disabled"] = "true";
                            BuildLog.Info("archiveContentStateFile=true but local archiving is disabled; skipping.");
                        }
                    }
                }
                finally
                {
                    // Always restore (even on early returns/exceptions) to avoid polluting project settings.
                    remoteOverride?.Restore();
                    builtinOverride?.Restore();
                }

                // Unity's player build processor reads the built-in catalog, bundles and
                // linker descriptor from the Addressables build directory.
                var preservePlayerData = context.BuildTarget == BuildTarget.WebGL &&
                    string.Equals(context.TargetPlatform, "WebGL", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(loadMode, "Builtin", StringComparison.OrdinalIgnoreCase);
                var actual = preservePlayerData
                    ? Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName,
                        "Library", "com.unity.addressables", "aa", context.BuildTarget.ToString())
                    : TrySniffAddressablesOutputFolder(context);
                if (preservePlayerData && !LooksLikeAddressablesOutput(actual))
                    return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start,
                        $"Built-in WebGL Addressables player data is missing: {actual}");

                if (!string.IsNullOrEmpty(actual) && !string.Equals(Path.GetFullPath(actual).TrimEnd('\\', '/'), Path.GetFullPath(target).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                {
                    if (preservePlayerData)
                    {
                        if (!string.Equals(contentMode, "Update", StringComparison.OrdinalIgnoreCase))
                            TryClearDirectory(target);
                        CopyDirectory(actual, target);
                        BuildLog.Info($"Addressables output copied for staging; player data retained at '{actual}'.");
                    }
                    else
                    {
                        EnsureMovedToTarget(actual, target);
                    }
                }

                context.Meta["addressables.outputFolder"] = target;
                context.Meta["addressables.bundleCount"] = CountBundleFiles(target).ToString();

                // Validate output exists. If not, Addressables build likely went to an unexpected place (sniff failed).
                if (!Directory.Exists(target))
                    return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start, $"Addressables output folder not found: {target}. (Sniff failed)");

                // For Full builds we expect at least one bundle in the output folder.
                if (!string.Equals(contentMode, "Update", StringComparison.OrdinalIgnoreCase) && CountBundleFiles(target) <= 0)
                    return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start, $"No *.bundle found under: {target}. Check Addressables build path/profile.");

                return StepResult.Success(Name, DateTime.UtcNow - start);
            }
            catch (Exception ex)
            {
                return StepResult.Fail(Name, BuildErrorCode.AddressablesBuildFailed, DateTime.UtcNow - start, ex.Message);
            }
        }

        private static void TryClearDirectory(string folder)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    return;
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Failed to clear Addressables output folder: {folder} err={ex.Message}");
            }
        }

        private static string ResolvePreviousContentStatePath(BuildContext context, AddressableAssetSettings settings)
        {
            var p = (context.Config.previousContentStatePath ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(p))
                return p;

            if (Path.IsPathRooted(p))
                return p;

            // Relative to project root.
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName ?? string.Empty;
            return Path.GetFullPath(Path.Combine(projectRoot, p));
        }

        private static void TryArchiveContentState(BuildContext context, AddressableAssetSettings settings)
        {
            try
            {
                var path = GetContentStateDataPathCompat(settings);
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    return;

                Directory.CreateDirectory(context.OutputRootAbs);
                var fileName = $"addressables_content_state_{context.BuildTarget}_{context.BuildVersion}.bin";
                var dest = Path.Combine(context.OutputRootAbs, fileName);
                File.Copy(path, dest, true);
                BuildLog.Info($"Archived content state: {dest}");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Failed to archive content state file: {ex.Message}");
            }
        }

        /// <summary>
        /// Addressables API compatibility:
        /// - Some versions expose ContentUpdateScript.GetContentStateDataPath(AddressableAssetSettings)
        /// - Some expose ContentUpdateScript.GetContentStateDataPath(bool, AddressableAssetSettings)
        /// The overload set varies by package version; use reflection to avoid compile breaks when migrating projects.
        /// </summary>
        private static string GetContentStateDataPathCompat(AddressableAssetSettings settings)
        {
            try
            {
                if (settings == null) return null;

                var t = typeof(ContentUpdateScript);

                // Overload: GetContentStateDataPath(AddressableAssetSettings)
                var m1 = t.GetMethod(
                    "GetContentStateDataPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                    null,
                    new[] { typeof(AddressableAssetSettings) },
                    null);
                if (m1 != null)
                    return m1.Invoke(null, new object[] { settings }) as string;

                // Overload: GetContentStateDataPath(bool, AddressableAssetSettings)
                var m2 = t.GetMethod(
                    "GetContentStateDataPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                    null,
                    new[] { typeof(bool), typeof(AddressableAssetSettings) },
                    null);
                if (m2 != null)
                    return m2.Invoke(null, new object[] { false, settings }) as string;
            }
            catch
            {
                // ignore
            }

            // Fallback (best-effort): usually under Addressables config folder.
            try
            {
                var configFolder = (settings.ConfigFolder ?? string.Empty).Trim();
                if (!string.IsNullOrEmpty(configFolder))
                    return Path.Combine(configFolder, "addressables_content_state.bin");
            }
            catch
            {
                // ignore
            }

            return null;
        }

        private static string TrySniffAddressablesOutputFolder(BuildContext context)
        {
            try
            {
                var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName ?? string.Empty;
                var buildTarget = context.BuildTarget.ToString();

                // Candidate 1: <project>/<addressablesBuildPath>/<BuildTarget> (user target)
                var cfgTarget = Path.Combine(context.AddressablesOutputAbs, buildTarget);
                if (LooksLikeAddressablesOutput(cfgTarget))
                    return cfgTarget;

                // Candidate 2: <project>/ServerData/<BuildTarget>
                var serverData = Path.Combine(projectRoot, "ServerData", buildTarget);
                if (LooksLikeAddressablesOutput(serverData))
                    return serverData;

                // Candidate 3: Addressables default output (avoid referencing runtime assembly in editor asmdef)
                // <project>/Library/com.unity.addressables/aa/<platformSubFolder>
                var aaRoot = Path.Combine(projectRoot, "Library/com.unity.addressables/aa");
                if (Directory.Exists(aaRoot))
                {
                    // Fallback: search for catalog.json under aaRoot, pick the folder with most files.
                    var catalogs = Directory.GetFiles(aaRoot, "catalog.json", SearchOption.AllDirectories);
                    var best = string.Empty;
                    var bestCount = -1;
                    foreach (var c in catalogs)
                    {
                        var dir = Path.GetDirectoryName(c);
                        if (string.IsNullOrEmpty(dir)) continue;
                        var count = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length;
                        if (count > bestCount)
                        {
                            bestCount = count;
                            best = dir;
                        }
                    }
                    if (!string.IsNullOrEmpty(best) && LooksLikeAddressablesOutput(best))
                        return best;
                }
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Sniff Addressables output failed: {ex.Message}");
            }

            return null;
        }

        private static bool LooksLikeAddressablesOutput(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return false;

            // Must have a catalog AND at least one bundle somewhere.
            // We intentionally do NOT treat "catalog-only" folders as valid, because that can cause us to clobber
            // the real build output (bundles) when we later move/copy to the target.
            var hasCatalog = File.Exists(Path.Combine(folder, "catalog.json")) ||
                             (Directory.GetFiles(folder, "catalog.json", SearchOption.AllDirectories)?.Length > 0);
            if (!hasCatalog)
                return false;

            return CountBundleFiles(folder) > 0;
        }

        private static void EnsureMovedToTarget(string sourceFolder, string targetFolder)
        {
            try
            {
                var src = Path.GetFullPath(sourceFolder ?? string.Empty).TrimEnd('\\', '/');
                var dst = Path.GetFullPath(targetFolder ?? string.Empty).TrimEnd('\\', '/');
                if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst))
                    return;

                if (string.Equals(src, dst, StringComparison.OrdinalIgnoreCase))
                    return;

                // Ensure dst parent exists.
                Directory.CreateDirectory(Path.GetDirectoryName(dst) ?? dst);

                // Safety guard:
                // If src looks incomplete (no bundles) but dst already has bundles, do NOT overwrite dst.
                var srcBundles = CountBundleFiles(src);
                var dstBundles = Directory.Exists(dst) ? CountBundleFiles(dst) : 0;
                if (srcBundles <= 0 && dstBundles > 0)
                {
                    BuildLog.Warn($"Skip replacing Addressables output: src has 0 bundles but dst has {dstBundles}. src='{src}' dst='{dst}'");
                    return;
                }

                // If target exists, clear it first.
                if (Directory.Exists(dst))
                    Directory.Delete(dst, recursive: true);

                // Prefer move; if it fails (cross-device/locked), fallback to copy.
                try
                {
                    Directory.Move(src, dst);
                    BuildLog.Info($"Addressables output moved: '{src}' -> '{dst}'");
                    return;
                }
                catch (Exception moveEx)
                {
                    BuildLog.Warn($"Move failed, fallback to copy: {moveEx.Message}");
                }

                CopyDirectory(src, dst);
                BuildLog.Info($"Addressables output copied: '{src}' -> '{dst}'");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"EnsureMovedToTarget failed: {ex.Message}");
            }
        }

        private static int CountBundleFiles(string folder)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    return 0;
                // Addressables bundles are typically "*.bundle" for WebGL.
                // Use recursive search to be resilient to nested output structures.
                return Directory.GetFiles(folder, "*.bundle", SearchOption.AllDirectories).Length;
            }
            catch
            {
                return 0;
            }
        }

        private static void CopyDirectory(string src, string dst)
        {
            if (!Directory.Exists(dst))
                Directory.CreateDirectory(dst);

            foreach (var dir in Directory.GetDirectories(src, "*", SearchOption.AllDirectories))
            {
                var rel = dir.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                Directory.CreateDirectory(Path.Combine(dst, rel));
            }

            foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                var rel = file.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var to = Path.Combine(dst, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(to) ?? dst);
                File.Copy(file, to, overwrite: true);
            }
        }

    }
}
