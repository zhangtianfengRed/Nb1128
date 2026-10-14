using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Config
{
    internal static class BuildToolConfigProvider
    {
        internal static BuildToolConfig LoadOrNull(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                assetPath = BuildToolConfig.DefaultAssetPath;

            return AssetDatabase.LoadAssetAtPath<BuildToolConfig>(assetPath);
        }

        internal static BuildToolConfig LoadOrCreateDefault()
        {
            var cfg = LoadOrNull(BuildToolConfig.DefaultAssetPath);
            if (cfg != null)
                return cfg;

            var dir = Path.GetDirectoryName(BuildToolConfig.DefaultAssetPath);
            if (!string.IsNullOrEmpty(dir) && !AssetDatabase.IsValidFolder(dir))
            {
                // Ensure parent folders exist under Assets/
                var parts = dir.Replace("\\", "/").Split('/');
                var cur = parts[0];
                for (var i = 1; i < parts.Length; i++)
                {
                    var next = $"{cur}/{parts[i]}";
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    cur = next;
                }
            }

            cfg = ScriptableObject.CreateInstance<BuildToolConfig>();
            AssetDatabase.CreateAsset(cfg, BuildToolConfig.DefaultAssetPath);
            AssetDatabase.SaveAssets();
            return cfg;
        }
    }
}

