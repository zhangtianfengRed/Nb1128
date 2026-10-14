using System.Collections.Generic;
using UnityEditor;

namespace AddressableAutomator
{
    public class AddressableAutoImporterPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            var settings = AddressableAutomatorSettingsUtility.TryGetSettings();
            if (settings == null || !settings.enableAutoImporter)
                return;

            if (!settings.applyOnImport && !settings.applyOnMove)
                return;

            var paths = new List<string>();
            if (settings.applyOnImport && importedAssets != null)
                paths.AddRange(importedAssets);
            if (settings.applyOnMove && movedAssets != null)
                paths.AddRange(movedAssets);

            if (paths.Count == 0)
                return;

            AddressableAutoImporter.ApplyToPaths(settings, paths, false);
        }
    }
}

