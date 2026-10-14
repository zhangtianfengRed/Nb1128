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
    /// Temporarily forces all bundled groups and remote catalog to use Remote.BuildPath + Remote.LoadPath,
    /// and sets Remote.LoadPath to a version-isolated CDN URL (based on config.cdnBaseUrl + config.cdnPrefix).
    /// Restores settings after operation to avoid polluting project config.
    /// </summary>
    internal sealed class TemporaryAddressablesRemoteOverride
    {
        private readonly AddressableAssetSettings _settings;
        private readonly string _profileId;

        private readonly bool _oldBuildRemoteCatalog;
        private readonly ProfileValueReference _oldRemoteCatalogBuildPath;
        private readonly ProfileValueReference _oldRemoteCatalogLoadPath;

        private readonly string _oldRemoteBuildPathValue;
        private readonly string _oldRemoteLoadPathValue;

        private readonly List<GroupBackup> _groupBackups = new List<GroupBackup>();

        private TemporaryAddressablesRemoteOverride(AddressableAssetSettings settings)
        {
            _settings = settings;
            _profileId = settings.activeProfileId;
            _oldBuildRemoteCatalog = settings.BuildRemoteCatalog;
            _oldRemoteCatalogBuildPath = settings.RemoteCatalogBuildPath;
            _oldRemoteCatalogLoadPath = settings.RemoteCatalogLoadPath;

            _oldRemoteBuildPathValue = settings.profileSettings.GetValueByName(_profileId, AddressableAssetSettings.kRemoteBuildPath);
            _oldRemoteLoadPathValue = settings.profileSettings.GetValueByName(_profileId, AddressableAssetSettings.kRemoteLoadPath);
        }

        internal static TemporaryAddressablesRemoteOverride Apply(BuildContext context, AddressableAssetSettings settings)
        {
            var o = new TemporaryAddressablesRemoteOverride(settings);
            o.ApplyInternal(context);
            return o;
        }

        private void ApplyInternal(BuildContext context)
        {
            const string buildTargetToken = "[BuildTarget]";
            var buildTargetStr = context.BuildTarget.ToString();

            // Build bundles into a stable folder: <addressablesBuildPath>/[BuildTarget]
            var remoteBuildPath = $"{(context.Config.addressablesBuildPath ?? "ServerData").Trim().TrimEnd('/', '\\')}/{buildTargetToken}";

            // Load bundles/catalog from CDN: <cdnBaseUrl>/<cdnPrefix>/<addressablesBuildPath>/[BuildTarget]
            var remoteLoadPath = $"{context.CdnAddressablesBaseUrl}/{buildTargetToken}".TrimEnd('/');

            // Keep BuildPath/LoadPath pairs consistent to avoid Addressables validation errors.
            _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteBuildPath, remoteBuildPath);
            _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteLoadPath, remoteLoadPath);

            // Make catalog remote too (Definition A).
            _settings.BuildRemoteCatalog = true;
            _settings.RemoteCatalogBuildPath.SetVariableByName(_settings, AddressableAssetSettings.kRemoteBuildPath);
            _settings.RemoteCatalogLoadPath.SetVariableByName(_settings, AddressableAssetSettings.kRemoteLoadPath);

            // Force all bundled groups to use Remote.BuildPath + Remote.LoadPath.
            foreach (var g in _settings.groups)
            {
                if (g == null) continue;
                var schema = g.GetSchema<BundledAssetGroupSchema>();
                if (schema == null) continue;

                _groupBackups.Add(new GroupBackup(g, schema.BuildPath, schema.LoadPath));
                schema.BuildPath.SetVariableByName(_settings, AddressableAssetSettings.kRemoteBuildPath);
                schema.LoadPath.SetVariableByName(_settings, AddressableAssetSettings.kRemoteLoadPath);
            }

            EditorUtility.SetDirty(_settings);
            TrySaveAssets("apply");
            BuildLog.Info($"Addressables Remote override applied: Remote.BuildPath='{remoteBuildPath.Replace(buildTargetToken, buildTargetStr)}' Remote.LoadPath='{remoteLoadPath.Replace(buildTargetToken, buildTargetStr)}' groups={_groupBackups.Count}");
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
                    // BundledAssetGroupSchema.BuildPath/LoadPath are read-only properties; restore by resetting the referenced variable id.
                    if (!string.IsNullOrEmpty(b.buildPathId))
                        schema.BuildPath.SetVariableById(_settings, b.buildPathId);
                    if (!string.IsNullOrEmpty(b.loadPathId))
                        schema.LoadPath.SetVariableById(_settings, b.loadPathId);
                }

                _settings.BuildRemoteCatalog = _oldBuildRemoteCatalog;
                _settings.RemoteCatalogBuildPath = _oldRemoteCatalogBuildPath;
                _settings.RemoteCatalogLoadPath = _oldRemoteCatalogLoadPath;

                _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteBuildPath, _oldRemoteBuildPathValue);
                _settings.profileSettings.SetValue(_profileId, AddressableAssetSettings.kRemoteLoadPath, _oldRemoteLoadPathValue);

                EditorUtility.SetDirty(_settings);
                TrySaveAssets("restore");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Addressables Remote override restore failed: {ex.Message}");
            }
        }

        private static void TrySaveAssets(string phase)
        {
            try
            {
                // Some Addressables versions/build paths appear to read profile values from disk during the build.
                // Persist the temporary override so BuildPlayerContent sees it, then Restore() will persist the original values back.
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Addressables Remote override SaveAssets failed (phase={phase}): {ex.Message}");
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

