using System;
using System.Collections.Generic;
using BuildTool.Core;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace BuildTool.Addressables
{
    /// <summary>
    /// Temporarily forces all bundled groups and catalog to use Local.BuildPath + Local.LoadPath (builtin / same-origin),
    /// so WebGL can load bundles without CORS (e.g. from "/ServerData/WebGL/...").
    /// Restores settings after operation to avoid polluting project config.
    /// </summary>
    internal sealed class TemporaryAddressablesBuiltinOverride
    {
        private readonly AddressableAssetSettings _settings;
        private readonly string _profileId;

        private readonly bool _oldBuildRemoteCatalog;
        private readonly ProfileValueReference _oldRemoteCatalogBuildPath;
        private readonly ProfileValueReference _oldRemoteCatalogLoadPath;

        private readonly string _oldRemoteBuildPathValue;
        private readonly string _oldRemoteLoadPathValue;

        private readonly string _oldLocalBuildPathValue;
        private readonly string _oldLocalLoadPathValue;

        private readonly List<GroupBackup> _groupBackups = new List<GroupBackup>();

        private TemporaryAddressablesBuiltinOverride(AddressableAssetSettings settings)
        {
            _settings = settings;
            _profileId = settings.activeProfileId;

            _oldBuildRemoteCatalog = settings.BuildRemoteCatalog;
            _oldRemoteCatalogBuildPath = settings.RemoteCatalogBuildPath;
            _oldRemoteCatalogLoadPath = settings.RemoteCatalogLoadPath;

            _oldRemoteBuildPathValue = settings.profileSettings.GetValueByName(_profileId, AddressableAssetSettings.kRemoteBuildPath);
            _oldRemoteLoadPathValue = settings.profileSettings.GetValueByName(_profileId, AddressableAssetSettings.kRemoteLoadPath);

            _oldLocalBuildPathValue = settings.profileSettings.GetValueByName(_profileId, AddressableAssetSettings.kLocalBuildPath);
            _oldLocalLoadPathValue = settings.profileSettings.GetValueByName(_profileId, AddressableAssetSettings.kLocalLoadPath);
        }

        internal static TemporaryAddressablesBuiltinOverride Apply(BuildContext context, AddressableAssetSettings settings)
        {
            var o = new TemporaryAddressablesBuiltinOverride(settings);
            o.ApplyInternal(context);
            return o;
        }

        private void ApplyInternal(BuildContext context)
        {
            const string buildTargetToken = "[BuildTarget]";
            var buildTargetStr = context.BuildTarget.ToString();

            // Builtin mode goal:
            // - Runtime loads bundles via same-origin URL (no CORS), so LoadPath must resolve to a URL.
            // - Addressables validates BuildPath/LoadPath: either both use dynamic-lookup tokens, or both do not.
            //
            // Strategy:
            // - Use dynamic BuildPath token for BuildPath (output location can be sniffed & moved by BuildTool later).
            // - Use RuntimePath token for LoadPath. NOTE: Addressables.RuntimePath typically points to "StreamingAssets/aa",
            //   and local bundles are expected under "<RuntimePath>/<BuildTarget>" => "StreamingAssets/aa/WebGL".
            // IMPORTANT:
            // Addressables validation checks BuildPath token by looking for:
            //   "[UnityEngine.AddressableAssets.Addressables.BuildPath]"
            // (square brackets). Using "{...BuildPath}" will NOT be recognized and will fail ErrorCheckBundleSettings.
            var buildPathToken = "[UnityEngine.AddressableAssets.Addressables.BuildPath]".TrimEnd('/');
            var runtimePathToken = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}".TrimEnd('/');

            // Build output (dynamic lookup):
            var localBuildPath = $"{buildPathToken}/{buildTargetToken}";

            // Runtime load URL (dynamic lookup, same-origin):
            // RuntimePath typically resolves to "<origin>/StreamingAssets/aa" in WebGL.
            // Example: "{RuntimePath}/[BuildTarget]" -> "<origin>/StreamingAssets/aa/WebGL"
            var localLoadPath = $"{runtimePathToken}/{buildTargetToken}";

            _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kLocalBuildPath, localBuildPath);
            _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kLocalLoadPath, localLoadPath);

            // IMPORTANT (CORS safety):
            // Some projects/groups may still end up referencing Remote.* variables (historical config / schema variations).
            // To guarantee Builtin mode never emits cross-domain URLs, we also override Remote.* values to the same local paths.
            _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteBuildPath, localBuildPath);
            _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteLoadPath, localLoadPath);

            // Use local catalog (no remote hash) in builtin mode.
            _settings.BuildRemoteCatalog = false;
            // Also point catalog path variables to Local.* just in case a build pipeline still consults them.
            _settings.RemoteCatalogBuildPath.SetVariableByName(_settings, AddressableAssetSettings.kLocalBuildPath);
            _settings.RemoteCatalogLoadPath.SetVariableByName(_settings, AddressableAssetSettings.kLocalLoadPath);

            // Force all bundled groups to use Local.BuildPath + Local.LoadPath.
            foreach (var g in _settings.groups)
            {
                if (g == null) continue;
                var schema = g.GetSchema<BundledAssetGroupSchema>();
                if (schema == null) continue;

                _groupBackups.Add(new GroupBackup(g, schema.BuildPath, schema.LoadPath));
                schema.BuildPath.SetVariableByName(_settings, AddressableAssetSettings.kLocalBuildPath);
                schema.LoadPath.SetVariableByName(_settings, AddressableAssetSettings.kLocalLoadPath);
            }

            EditorUtility.SetDirty(_settings);
            TrySaveAssets("apply");
            BuildLog.Info($"Addressables Builtin override applied: Local.BuildPath='{localBuildPath.Replace(buildTargetToken, buildTargetStr)}' Local.LoadPath='{localLoadPath.Replace(buildTargetToken, buildTargetStr)}' groups={_groupBackups.Count}");
        }

        internal void Restore()
        {
            try
            {
                for (var i = 0; i < _groupBackups.Count; i++)
                {
                    var b = _groupBackups[i];
                    if (b == null || b.group == null) continue;
                    var schema = b.group.GetSchema<BundledAssetGroupSchema>();
                    if (schema == null) continue;
                    if (!string.IsNullOrEmpty(b.buildPathId))
                        schema.BuildPath.SetVariableById(_settings, b.buildPathId);
                    if (!string.IsNullOrEmpty(b.loadPathId))
                        schema.LoadPath.SetVariableById(_settings, b.loadPathId);
                }

                _settings.BuildRemoteCatalog = _oldBuildRemoteCatalog;
                _settings.RemoteCatalogBuildPath = _oldRemoteCatalogBuildPath;
                _settings.RemoteCatalogLoadPath = _oldRemoteCatalogLoadPath;

                _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kLocalBuildPath, _oldLocalBuildPathValue);
                _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kLocalLoadPath, _oldLocalLoadPathValue);

                _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteBuildPath, _oldRemoteBuildPathValue);
                _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteLoadPath, _oldRemoteLoadPathValue);

                EditorUtility.SetDirty(_settings);
                TrySaveAssets("restore");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Addressables Builtin override restore failed: {ex.Message}");
            }
        }

        private static void TrySaveAssets(string phase)
        {
            try
            {
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Addressables Builtin override SaveAssets failed (phase={phase}): {ex.Message}");
            }
        }

        private sealed class GroupBackup
        {
            internal readonly AddressableAssetGroup group;
            internal readonly string buildPathId;
            internal readonly string loadPathId;

            internal GroupBackup(AddressableAssetGroup group, ProfileValueReference buildPath, ProfileValueReference loadPath)
            {
                this.group = group;
                buildPathId = buildPath != null ? buildPath.Id : null;
                loadPathId = loadPath != null ? loadPath.Id : null;
            }
        }
    }
}

