using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using BuildTool.Core;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    internal static class AliyunOssSdkInstaller
    {
        private const string DefineSymbol = "ALIYUN_OSS";
        private const string DefaultPackageId = "Aliyun.OSS.SDK";
        private const string DefaultPackageVersion = "2.14.1";

        private static string ProjectRoot => Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;

        private static string NugetCacheDir => Path.Combine(ProjectRoot, "UserSettings", "BuildTool", "nuget-cache");
        private static string NupkgCacheDir => Path.Combine(NugetCacheDir, "nupkgs");

        private static string AliyunPluginsDirAbs => Path.Combine(Application.dataPath, "Plugins", "AliyunOSS");

        [MenuItem("Tools/BuildTool/阿里云 安装OSS SDK")]
        public static void InstallFromMenu()
        {
            EnsureInstalled(DefaultPackageId, DefaultPackageVersion, showDialogs: true);
        }

        internal static bool IsInstalled()
        {
            // Cheap check: dll exists in our expected folder.
            var dll = Path.Combine(AliyunPluginsDirAbs, "Aliyun.OSS.dll");
            if (File.Exists(dll)) return true;

            // Fallback: any dll containing Aliyun.OSS in folder.
            if (Directory.Exists(AliyunPluginsDirAbs))
            {
                var any = Directory.GetFiles(AliyunPluginsDirAbs, "*Aliyun.OSS*.dll", SearchOption.TopDirectoryOnly);
                if (any.Length > 0) return true;
            }

            return false;
        }

        internal static bool EnsureInstalled(string packageId, string version, bool showDialogs)
        {
            try
            {
                if (IsInstalled())
                {
                    EnsureDefine();
                    return true;
                }

                EditorUtility.DisplayProgressBar("BuildTool", $"下载 NuGet 包 {packageId} {version} ...", 0.25f);
                var nupkgs = DownloadNupkgRecursive(packageId, version);

                EditorUtility.DisplayProgressBar("BuildTool", "导入 DLL 到 Unity...", 0.7f);
                ImportDllsFromNupkgs(nupkgs);

                // Only add define after we actually have DLLs in project.
                if (!IsInstalled())
                    throw new InvalidOperationException("已下载 NuGet 包，但未成功导入 DLL（Assets/Plugins/AliyunOSS 为空）。请重试安装。");

                EnsureDefine();

                EditorUtility.DisplayProgressBar("BuildTool", "刷新资源...", 0.95f);
                AssetDatabase.Refresh();

                if (showDialogs)
                    EditorUtility.DisplayDialog("BuildTool", $"已安装 {packageId} {version} 到 Assets/Plugins/AliyunOSS", "OK");

                return true;
            }
            catch (Exception ex)
            {
                BuildLog.Error($"Aliyun OSS SDK install failed: {ex.Message}");
                if (showDialogs && !Application.isBatchMode)
                    EditorUtility.DisplayDialog("BuildTool", $"安装失败：{ex.Message}\n\n请检查网络/代理，或手动导入 DLL。", "OK");
                return false;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static List<string> DownloadNupkgRecursive(string packageId, string version)
        {
            Directory.CreateDirectory(NupkgCacheDir);
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var results = new List<string>();
            DownloadNupkgRecursiveInternal(packageId, version, visited, results);
            return results;
        }

        private static void DownloadNupkgRecursiveInternal(string packageId, string version, HashSet<string> visited, List<string> results)
        {
            var key = $"{packageId}@{version}";
            if (!visited.Add(key))
                return;

            var nupkgPath = DownloadNupkg(packageId, version);
            results.Add(nupkgPath);

            // Parse nuspec for dependencies (best-effort).
            foreach (var dep in ReadDependenciesFromNupkg(nupkgPath))
            {
                var depVersion = PickVersionFromRange(dep.version);
                if (string.IsNullOrEmpty(dep.id) || string.IsNullOrEmpty(depVersion))
                    continue;
                DownloadNupkgRecursiveInternal(dep.id, depVersion, visited, results);
            }
        }

        private static string DownloadNupkg(string packageId, string version)
        {
            var idLower = (packageId ?? string.Empty).Trim().ToLowerInvariant();
            var verLower = (version ?? string.Empty).Trim().ToLowerInvariant();
            var fileName = $"{idLower}.{verLower}.nupkg";
            var to = Path.Combine(NupkgCacheDir, fileName);
            if (File.Exists(to))
                return to;

            var url = $"https://api.nuget.org/v3-flatcontainer/{idLower}/{verLower}/{fileName}";
            Directory.CreateDirectory(Path.GetDirectoryName(to) ?? NupkgCacheDir);
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "BuildTool");
                wc.DownloadFile(url, to);
            }
            return to;
        }

        private struct NugetDependency
        {
            public string id;
            public string version;
        }

        private static List<NugetDependency> ReadDependenciesFromNupkg(string nupkgPath)
        {
            var deps = new List<NugetDependency>();
            try
            {
                using (var zip = ZipFile.OpenRead(nupkgPath))
                {
                    var nuspec = zip.Entries.FirstOrDefault(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
                    if (nuspec == null) return deps;

                    string xml;
                    using (var s = nuspec.Open())
                    using (var sr = new StreamReader(s))
                        xml = sr.ReadToEnd();

                    if (string.IsNullOrEmpty(xml)) return deps;
                    var doc = XDocument.Parse(xml);
                    // dependencies may appear under <package><metadata><dependencies>...</dependencies>
                    var dependencyEls = doc.Descendants().Where(x => string.Equals(x.Name.LocalName, "dependency", StringComparison.OrdinalIgnoreCase));
                    foreach (var el in dependencyEls)
                    {
                        var id = el.Attribute("id")?.Value ?? string.Empty;
                        var ver = el.Attribute("version")?.Value ?? string.Empty;
                        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(ver)) continue;
                        deps.Add(new NugetDependency { id = id, version = ver });
                    }
                }
            }
            catch
            {
                // ignore
            }
            return deps;
        }

        private static string PickVersionFromRange(string range)
        {
            var r = (range ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(r)) return string.Empty;

            // Common cases:
            // - "1.2.3"
            // - "[1.2.3]" exact
            // - "[1.2.3, )" lower bound
            // - "(, 1.2.3]" upper bound (we can't pick; fallback to 1.2.3)
            r = r.Trim().TrimStart('[').TrimStart('(').TrimEnd(']').TrimEnd(')');
            var parts = r.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return string.Empty;
            var v = parts[0].Trim();
            if (string.IsNullOrEmpty(v) && parts.Length > 1) v = parts[1].Trim();
            return v;
        }

        private static void ImportDllsFromNupkgs(List<string> nupkgPaths)
        {
            if (nupkgPaths == null || nupkgPaths.Count == 0)
                throw new InvalidOperationException("No nupkg to import.");

            Directory.CreateDirectory(AliyunPluginsDirAbs);

            // Clean old dlls we previously imported.
            foreach (var f in Directory.GetFiles(AliyunPluginsDirAbs, "*.dll", SearchOption.TopDirectoryOnly))
            {
                try { File.Delete(f); } catch { /* ignore */ }
            }

            // Prefer .NET 4.x compatible builds first (Unity 2020+), then older fallbacks.
            // NOTE: Aliyun.OSS.SDK 2.14.1 provides net461/net35 (no netstandard), so we must include them.
            var frameworks = new[]
            {
                "net481","net48","net472","net471","net47","net462","net461","net46","net452","net45",
                "netstandard2.1","netstandard2.0",
                "net40","net35"
            };

            var copied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var nupkg in nupkgPaths)
            {
                if (string.IsNullOrEmpty(nupkg) || !File.Exists(nupkg)) continue;
                ImportDllsFromSingleNupkg(nupkg, frameworks, copied);
            }
        }

        private static void ImportDllsFromSingleNupkg(string nupkgPath, string[] frameworks, HashSet<string> copied)
        {
            using (var zip = ZipFile.OpenRead(nupkgPath))
            {
                foreach (var fw in frameworks)
                {
                    var prefix = $"lib/{fw}/";
                    var entries = zip.Entries
                        .Where(e => e.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                                    e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    if (entries.Count == 0) continue;

                    foreach (var entry in entries)
                    {
                        var name = Path.GetFileName(entry.FullName);
                        if (string.IsNullOrEmpty(name)) continue;
                        if (!copied.Add(name)) continue;

                        var to = Path.Combine(AliyunPluginsDirAbs, name);
                        using (var input = entry.Open())
                        using (var output = new FileStream(to, FileMode.Create, FileAccess.Write, FileShare.Read))
                        {
                            input.CopyTo(output);
                        }
                    }

                    // stop at first matched framework for this package
                    break;
                }
            }
        }

        private static void EnsureDefine()
        {
            // Ensure define is present for editor compilation.
            DefineSymbols.SetForBuildTargetGroup(BuildTargetGroup.Standalone, add: new[] { DefineSymbol }, remove: null);
            DefineSymbols.SetForBuildTargetGroup(BuildTargetGroup.WebGL, add: new[] { DefineSymbol }, remove: null);
        }
    }
}


