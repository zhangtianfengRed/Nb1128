using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace AddressableAutomator
{
    public static class AddressableAutomatorPaths
    {
        public const string SettingsAssetPath = "Assets/Editor/Tools/AddressableAutomator/AddressableAutomatorSettings.asset";
    }

    public static class AddressableAutomatorSettingsUtility
    {
        public static AddressableAutomatorSettings GetOrCreateSettings()
        {
            var settings = TryGetSettings();
            if (settings != null) return settings;

            string dir = Path.GetDirectoryName(AddressableAutomatorPaths.SettingsAssetPath);
            if (!string.IsNullOrEmpty(dir) && !AssetDatabase.IsValidFolder(dir))
            {
                CreateFoldersRecursively(dir);
            }

            settings = ScriptableObject.CreateInstance<AddressableAutomatorSettings>();
            AssetDatabase.CreateAsset(settings, AddressableAutomatorPaths.SettingsAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return settings;
        }

        public static AddressableAutomatorSettings TryGetSettings()
        {
            return AssetDatabase.LoadAssetAtPath<AddressableAutomatorSettings>(AddressableAutomatorPaths.SettingsAssetPath);
        }

        private static void CreateFoldersRecursively(string assetPath)
        {
            assetPath = assetPath.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(assetPath)) return;

            string parent = Path.GetDirectoryName(assetPath);
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                CreateFoldersRecursively(parent);
            }
            if (!string.IsNullOrEmpty(parent))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }

    public static class AddressableAutomatorFormat
    {
        private static readonly Regex TokenRegex = new Regex(@"\{([^\{\}]+)\}", RegexOptions.Compiled);

        public static string FormatAddress(string format, string assetPath, string ruleFolderPath)
        {
            if (string.IsNullOrEmpty(format))
                return string.Empty;

            string normalizedAssetPath = NormalizePath(assetPath);
            string normalizedRulePath = NormalizePath(ruleFolderPath);

            string fileName = Path.GetFileNameWithoutExtension(normalizedAssetPath);
            string ext = Path.GetExtension(normalizedAssetPath);
            if (ext.StartsWith(".")) ext = ext.Substring(1);

            string relPathExt = GetRelativePath(normalizedRulePath, normalizedAssetPath);
            string relPath = string.IsNullOrEmpty(relPathExt) ? string.Empty : Path.ChangeExtension(relPathExt, null);
            string relDir = string.IsNullOrEmpty(relPathExt) ? string.Empty : NormalizePath(Path.GetDirectoryName(relPathExt) ?? string.Empty);

            string assetPathExt = normalizedAssetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                ? normalizedAssetPath.Substring("Assets/".Length)
                : normalizedAssetPath;
            string assetPathNoExt = string.IsNullOrEmpty(assetPathExt) ? string.Empty : Path.ChangeExtension(assetPathExt, null);

            string folderName = string.IsNullOrEmpty(normalizedRulePath) ? string.Empty : Path.GetFileName(normalizedRulePath.TrimEnd('/'));
            string guid = AssetDatabase.AssetPathToGUID(normalizedAssetPath);
            string typeName = "Object";
            var t = AssetDatabase.GetMainAssetTypeAtPath(normalizedAssetPath);
            if (t != null) typeName = t.Name;

            var tokenMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "relPath", NormalizePath(relPath ?? string.Empty) },
                { "relPathExt", NormalizePath(relPathExt ?? string.Empty) },
                { "relDir", NormalizePath(relDir ?? string.Empty) },
                { "fileName", fileName ?? string.Empty },
                { "ext", ext ?? string.Empty },
                { "folderName", folderName ?? string.Empty },
                { "assetPath", NormalizePath(assetPathNoExt ?? string.Empty) },
                { "assetPathExt", NormalizePath(assetPathExt ?? string.Empty) },
                { "guid", guid ?? string.Empty },
                { "type", typeName ?? string.Empty }
            };

            string result = TokenRegex.Replace(format, m =>
            {
                string raw = m.Groups[1].Value;
                if (string.IsNullOrEmpty(raw)) return m.Value;

                string key = raw;
                bool toLower = false;
                bool toUpper = false;

                if (raw.StartsWith("lower:", StringComparison.OrdinalIgnoreCase))
                {
                    toLower = true;
                    key = raw.Substring("lower:".Length);
                }
                else if (raw.StartsWith("upper:", StringComparison.OrdinalIgnoreCase))
                {
                    toUpper = true;
                    key = raw.Substring("upper:".Length);
                }

                if (!tokenMap.TryGetValue(key, out string value))
                    return m.Value;

                if (toLower) value = value.ToLowerInvariant();
                if (toUpper) value = value.ToUpperInvariant();
                return value;
            });

            return NormalizeAddress(result);
        }

        public static bool IsPathUnderFolder(string assetPath, string folderPath, bool includeSubfolders)
        {
            if (string.IsNullOrEmpty(assetPath) || string.IsNullOrEmpty(folderPath))
                return false;

            string a = NormalizePath(assetPath);
            string f = NormalizePath(folderPath).TrimEnd('/');

            if (!a.StartsWith(f, StringComparison.OrdinalIgnoreCase))
                return false;

            if (includeSubfolders)
                return true;

            string dir = NormalizePath(Path.GetDirectoryName(a) ?? string.Empty);
            return string.Equals(dir, f, StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeAddress(string address)
        {
            if (string.IsNullOrEmpty(address)) return string.Empty;
            string v = address.Replace("\\", "/");
            v = Regex.Replace(v, "/{2,}", "/");
            v = v.Trim('/');
            return v;
        }

        public static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            return path.Replace("\\", "/");
        }

        private static string GetRelativePath(string root, string fullPath)
        {
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(fullPath))
                return fullPath ?? string.Empty;

            string r = NormalizePath(root).TrimEnd('/');
            string f = NormalizePath(fullPath);

            if (!f.StartsWith(r, StringComparison.OrdinalIgnoreCase))
                return f;

            string rel = f.Substring(r.Length).TrimStart('/');
            return rel;
        }
    }

    public static class AddressableAutomatorFilter
    {
        public static bool IsValidAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) return false;
            if (path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) return false;
            if (AssetDatabase.IsValidFolder(path)) return false;
            return true;
        }

        public static bool MatchRegex(string input, string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return true;
            try
            {
                return Regex.IsMatch(input ?? string.Empty, pattern, RegexOptions.IgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static bool MatchGlobs(string input, List<string> globs, bool defaultIfEmpty = true)
        {
            if (globs == null || globs.Count == 0) return defaultIfEmpty;
            string p = AddressableAutomatorFormat.NormalizePath(input ?? string.Empty);
            foreach (var g in globs)
            {
                if (string.IsNullOrEmpty(g)) continue;
                if (GlobMatch(p, g)) return true;
            }
            return false;
        }

        public static bool GlobMatch(string input, string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return false;
            string p = "^" + Regex.Escape(AddressableAutomatorFormat.NormalizePath(pattern))
                .Replace(@"\*\*", ".*")
                .Replace(@"\*", "[^/]*")
                .Replace(@"\?", ".") + "$";
            return Regex.IsMatch(AddressableAutomatorFormat.NormalizePath(input ?? string.Empty), p, RegexOptions.IgnoreCase);
        }

        public static bool MatchExtension(string assetPath, List<string> includeExts, List<string> excludeExts)
        {
            string ext = Path.GetExtension(assetPath);
            if (ext.StartsWith(".")) ext = ext.Substring(1);
            ext = ext.ToLowerInvariant();

            if (excludeExts != null && excludeExts.Count > 0)
            {
                foreach (var e in excludeExts)
                {
                    if (string.IsNullOrEmpty(e)) continue;
                    string v = e.StartsWith(".") ? e.Substring(1) : e;
                    if (string.Equals(v, ext, StringComparison.OrdinalIgnoreCase))
                        return false;
                }
            }

            if (includeExts != null && includeExts.Count > 0)
            {
                foreach (var e in includeExts)
                {
                    if (string.IsNullOrEmpty(e)) continue;
                    string v = e.StartsWith(".") ? e.Substring(1) : e;
                    if (string.Equals(v, ext, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }

            return true;
        }

        public static bool MatchType(string assetPath, List<string> includeTypeNames, List<string> excludeTypeNames)
        {
            string typeName = "Object";
            var t = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            if (t != null) typeName = t.Name;

            if (excludeTypeNames != null && excludeTypeNames.Count > 0)
            {
                foreach (var n in excludeTypeNames)
                {
                    if (string.IsNullOrEmpty(n)) continue;
                    if (string.Equals(n, typeName, StringComparison.OrdinalIgnoreCase))
                        return false;
                }
            }

            if (includeTypeNames != null && includeTypeNames.Count > 0)
            {
                foreach (var n in includeTypeNames)
                {
                    if (string.IsNullOrEmpty(n)) continue;
                    if (string.Equals(n, typeName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }

            return true;
        }

        public static bool MatchFileSize(string assetPath, long minBytes, long maxBytes)
        {
            long size = GetFileSizeBytes(assetPath);
            if (minBytes > 0 && size >= 0 && size < minBytes) return false;
            if (maxBytes > 0 && size >= 0 && size > maxBytes) return false;
            return true;
        }

        public static long GetFileSizeBytes(string assetPath)
        {
            try
            {
                string full = Path.GetFullPath(assetPath);
                if (File.Exists(full))
                {
                    return new FileInfo(full).Length;
                }
            }
            catch { }
            return -1;
        }

        public static bool PassesFilters(
            string assetPath,
            string assetPathRegex,
            List<string> includeGlobs,
            List<string> excludeGlobs,
            List<string> includeExts,
            List<string> excludeExts,
            List<string> includeTypeNames,
            List<string> excludeTypeNames,
            long minBytes,
            long maxBytes)
        {
            if (!IsValidAssetPath(assetPath)) return false;
            if (!MatchRegex(assetPath, assetPathRegex)) return false;
            if (!MatchGlobs(assetPath, includeGlobs, true)) return false;
            if (MatchGlobs(assetPath, excludeGlobs, false)) return false;
            if (!MatchExtension(assetPath, includeExts, excludeExts)) return false;
            if (!MatchType(assetPath, includeTypeNames, excludeTypeNames)) return false;
            if (!MatchFileSize(assetPath, minBytes, maxBytes)) return false;
            return true;
        }
    }

    public static class AddressableAutomatorAddress
    {
        public static string ResolveConflict(
            string desiredAddress,
            string guid,
            Dictionary<string, UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> addressMap,
            AddressConflictStrategy strategy,
            out string conflictReason)
        {
            conflictReason = null;
            if (addressMap == null || string.IsNullOrEmpty(desiredAddress))
                return desiredAddress;

            if (!addressMap.TryGetValue(desiredAddress, out var existing))
                return desiredAddress;

            if (existing != null && string.Equals(existing.guid, guid, StringComparison.OrdinalIgnoreCase))
                return desiredAddress;

            switch (strategy)
            {
                case AddressConflictStrategy.AppendGuid:
                {
                    string suffix = string.IsNullOrEmpty(guid) ? "guid" : guid.Substring(0, Math.Min(8, guid.Length));
                    string addr = $"{desiredAddress}_{suffix}";
                    conflictReason = $"Conflict with '{existing?.AssetPath}', resolved by AppendGuid.";
                    return MakeUnique(addr, addressMap);
                }
                case AddressConflictStrategy.AppendIndex:
                {
                    conflictReason = $"Conflict with '{existing?.AssetPath}', resolved by AppendIndex.";
                    return MakeUnique(desiredAddress, addressMap);
                }
                case AddressConflictStrategy.Skip:
                default:
                    conflictReason = $"Conflict with '{existing?.AssetPath}', skipped.";
                    return null;
            }
        }

        public static string MakeUnique(string baseAddress, Dictionary<string, UnityEditor.AddressableAssets.Settings.AddressableAssetEntry> addressMap)
        {
            if (addressMap == null) return baseAddress;
            if (!addressMap.ContainsKey(baseAddress)) return baseAddress;

            for (int i = 1; i < 10000; i++)
            {
                string candidate = $"{baseAddress}_{i}";
                if (!addressMap.ContainsKey(candidate))
                    return candidate;
            }
            return baseAddress;
        }
    }
}

