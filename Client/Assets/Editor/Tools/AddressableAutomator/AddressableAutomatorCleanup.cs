using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;

namespace AddressableAutomator
{
    public static class AddressableAutomatorCleanup
    {
        public static int CleanupEmptyGroups(AddressableAssetSettings settings)
        {
            if (settings == null) return 0;
            int removed = 0;
            var groups = new List<AddressableAssetGroup>(settings.groups);
            foreach (var g in groups)
            {
                if (g == null) continue;
                if (g.ReadOnly) continue;
                if (g == settings.DefaultGroup) continue;
                if (g.entries != null && g.entries.Count > 0) continue;
                settings.RemoveGroup(g);
                removed++;
            }
            if (removed > 0)
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            return removed;
        }

        public static int CleanupUnusedLabels(AddressableAssetSettings settings)
        {
            if (settings == null) return 0;

            var used = new HashSet<string>();
            foreach (var group in settings.groups)
            {
                if (group == null) continue;
                foreach (var entry in group.entries)
                {
                    if (entry == null) continue;
                    foreach (var label in entry.labels)
                        used.Add(label);
                }
            }

            int removed = 0;
            var labels = new List<string>(settings.GetLabels());
            foreach (var label in labels)
            {
                if (!used.Contains(label))
                {
                    settings.RemoveLabel(label);
                    removed++;
                }
            }

            if (removed > 0)
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            return removed;
        }
    }
}

