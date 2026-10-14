using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.AddressableAssets.Build.Layout;
using UnityEngine.AddressableAssets;

namespace AddressableAutomator
{
    public static class AddressableAutomatorAnalyzer
    {
        public class BundleInfo
        {
            public string GroupName;
            public string BundleName;
            public string InternalName;
            public ulong SizeBytes;
        }

        public static bool TryLoadLatestBuildLayout(out BuildLayout layout, out string reportPath)
        {
            layout = null;
            reportPath = null;

            if (!Directory.Exists(Addressables.BuildReportPath))
                return false;

            string[] files = Directory.GetFiles(Addressables.BuildReportPath, "*.json", SearchOption.TopDirectoryOnly);
            if (files == null || files.Length == 0)
                return false;

            Array.Sort(files, (a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));
            reportPath = files[0];
            return TryLoadBuildLayout(reportPath, out layout);
        }

        public static bool TryLoadBuildLayout(string reportPath, out BuildLayout layout)
        {
            layout = null;
            if (string.IsNullOrEmpty(reportPath) || !File.Exists(reportPath))
                return false;

            layout = BuildLayout.Open(reportPath, readHeader: true, readFullFile: true);
            if (layout == null)
                return false;

            layout.ReadFull();
            return true;
        }

        public static List<BundleInfo> CollectBundles(BuildLayout layout)
        {
            var list = new List<BundleInfo>();
            if (layout == null) return list;

            foreach (var group in layout.Groups)
            {
                if (group == null || group.Bundles == null) continue;
                foreach (var b in group.Bundles)
                {
                    if (b == null) continue;
                    list.Add(new BundleInfo
                    {
                        GroupName = group.Name ?? "(Group)",
                        BundleName = b.Name ?? string.Empty,
                        InternalName = b.InternalName ?? string.Empty,
                        SizeBytes = b.FileSize
                    });
                }
            }

            if (layout.BuiltInBundles != null)
            {
                foreach (var b in layout.BuiltInBundles)
                {
                    if (b == null) continue;
                    list.Add(new BundleInfo
                    {
                        GroupName = "BuiltIn",
                        BundleName = b.Name ?? string.Empty,
                        InternalName = b.InternalName ?? string.Empty,
                        SizeBytes = b.FileSize
                    });
                }
            }

            return list;
        }
    }
}

