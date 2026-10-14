using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using Sirenix.OdinInspector;

namespace BuildTool.Tools
{
/// <summary>
/// 首包依赖分析工具（Editor）：
/// - 场景链：Build Settings 中启用的 Scenes -> AssetDatabase.GetDependencies 递归
/// - Resources：Assets/Resources/** 全量（Unity Resources 机制会打入 Player）
/// - StreamingAssets：Assets/StreamingAssets/** 全量（会跟随 Player）
/// - Addressables 本地组（启发式判断）：LoadPath/BuildPath 指向 StreamingAssets 或非 http 的本地路径
/// 
/// 输出：
/// - Markdown 报告：按“源文件大小”排序（注意：这不是最终压缩后包体大小，但足以定位大头）
/// - 反查：某个 asset 被哪些场景链拉入（仅对场景链统计）
/// </summary>
public static class InitialPackageDependencyAnalyzer
{
    [MenuItem("Tools/BuildTool/首包依赖分析（生成报告）")]
    public static void Analyze()
    {
        RunAndSave(maxAssetRows: 5000, revealInProject: true);
    }

    public static InitialPackageReportAsset RunAndSave(int maxAssetRows = 5000, bool revealInProject = false)
    {
        try
        {
            var data = BuildData(maxAssetRows);

            var outDir = "Assets/Editor/BuildTool/Reports";
            if (!AssetDatabase.IsValidFolder(outDir))
            {
                Directory.CreateDirectory(outDir);
                AssetDatabase.Refresh();
            }

            var ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            // 1) asset report
            var assetPath = $"{outDir}/InitialPackageReport_{ts}.asset";
            var asset = ScriptableObject.CreateInstance<InitialPackageReportAsset>();
            ApplyToAsset(asset, data);
            AssetDatabase.CreateAsset(asset, assetPath);

            // 2) markdown
            var mdPath = $"{outDir}/InitialPackageReport_{ts}.md";
            File.WriteAllText(mdPath, BuildMarkdown(data), System.Text.Encoding.UTF8);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[InitialPackageAnalyzer] 报告已生成：`{assetPath}` + `{mdPath}`");

            if (revealInProject)
            {
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            }

            return asset;
        }
        catch (Exception e)
        {
            Debug.LogError("[InitialPackageAnalyzer] 生成报告失败：\n" + e);
            return null;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    public static InitialPackageReportAsset FindLatestReportAsset()
    {
        string[] guids = AssetDatabase.FindAssets("t:BuildTool.Tools.InitialPackageReportAsset", new[] { "Assets/Editor/BuildTool/Reports" });
        if (guids == null || guids.Length == 0) return null;
        // 文件名含时间戳，按路径排序取最后一个即可
        var paths = guids.Select(AssetDatabase.GUIDToAssetPath).Where(p => !string.IsNullOrEmpty(p)).OrderBy(p => p).ToList();
        var last = paths.Count > 0 ? paths[paths.Count - 1] : null;
        if (string.IsNullOrEmpty(last)) return null;
        return AssetDatabase.LoadAssetAtPath<InitialPackageReportAsset>(last);
    }

    private class Data
    {
        public List<string> scenePaths = new List<string>();
        public Dictionary<string, HashSet<string>> pulledByScenes = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> sceneChainAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> resourcesAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> streamingAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<(string group, string address, string assetPath)> addrLocalEntries = new List<(string, string, string)>();
        public HashSet<string> addrLocalAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<(string path, long sizeBytes, bool fromSceneChain, bool fromResources, bool fromStreamingAssets, bool fromAddressablesLocal)> rows =
            new List<(string, long, bool, bool, bool, bool)>();
        public long totalBytes;
    }

    private static Data BuildData(int maxAssetRows)
    {
        // 1) Scenes
        var enabledScenes = EditorBuildSettings.scenes?.Where(s => s != null && s.enabled && !string.IsNullOrEmpty(s.path)).ToList()
                            ?? new List<EditorBuildSettingsScene>();

        var data = new Data();
        data.scenePaths = enabledScenes.Select(s => s.path.Replace("\\", "/")).ToList();

        for (int i = 0; i < data.scenePaths.Count; i++)
        {
            var sp = data.scenePaths[i];
            EditorUtility.DisplayProgressBar("InitialPackageAnalyzer", $"分析场景依赖：{Path.GetFileNameWithoutExtension(sp)}", (data.scenePaths.Count > 0) ? (i / (float)data.scenePaths.Count) : 0f);
            if (!File.Exists(sp)) continue;

            string[] deps;
            try { deps = AssetDatabase.GetDependencies(sp, true); }
            catch { deps = Array.Empty<string>(); }
            foreach (var d in deps)
            {
                if (string.IsNullOrEmpty(d)) continue;
                var path = d.Replace("\\", "/");
                if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                data.sceneChainAssets.Add(path);
                if (!data.pulledByScenes.TryGetValue(path, out var set))
                {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    data.pulledByScenes[path] = set;
                }
                set.Add(sp);
            }
        }

        // 2) Resources
        data.resourcesAssets = CollectAllFilesUnder("Assets/Resources");

        // 3) StreamingAssets (project)
        data.streamingAssets = CollectAllFilesUnder("Assets/StreamingAssets");

        // 4) Addressables local groups (heuristic)
        var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
        if (addrSettings != null)
        {
            foreach (var g in addrSettings.groups)
            {
                if (g == null) continue;
                var bundled = g.GetSchema<BundledAssetGroupSchema>();
                if (bundled == null) continue;

                if (!IsLocalAddressablesGroup(addrSettings, bundled))
                    continue;

                foreach (var e in g.entries)
                {
                    if (e == null) continue;
                    var ap = e.AssetPath?.Replace("\\", "/") ?? "";
                    if (string.IsNullOrEmpty(ap) || !ap.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                        continue;

                    data.addrLocalEntries.Add((g.Name, e.address, ap));
                    data.addrLocalAssets.Add(ap);

                    // 也把 entry 的依赖算进去（最终会进 bundle；如果 group 是本地，则 bundle 在首包/StreamingAssets）
                    string[] deps;
                    try { deps = AssetDatabase.GetDependencies(ap, true); }
                    catch { deps = Array.Empty<string>(); }
                    foreach (var d in deps)
                    {
                        var dp = d?.Replace("\\", "/");
                        if (string.IsNullOrEmpty(dp) || !dp.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                            continue;
                        data.addrLocalAssets.Add(dp);
                    }
                }
            }
        }

        // 5) Union
        var initialAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in data.sceneChainAssets) initialAssets.Add(a);
        foreach (var a in data.resourcesAssets) initialAssets.Add(a);
        foreach (var a in data.streamingAssets) initialAssets.Add(a);
        foreach (var a in data.addrLocalAssets) initialAssets.Add(a);

        // Build size table (source file size)
        foreach (var p in initialAssets)
        {
            long size = 0;
            try
            {
                if (File.Exists(p))
                    size = new FileInfo(p).Length;
            }
            catch { }

            data.rows.Add((
                p,
                size,
                data.sceneChainAssets.Contains(p),
                data.resourcesAssets.Contains(p),
                data.streamingAssets.Contains(p),
                data.addrLocalAssets.Contains(p)
            ));
        }

        data.rows.Sort((a, b) => b.sizeBytes.CompareTo(a.sizeBytes));
        data.totalBytes = data.rows.Sum(r => r.sizeBytes);

        // cap
        if (maxAssetRows > 0 && data.rows.Count > maxAssetRows)
        {
            data.rows = data.rows.Take(maxAssetRows).ToList();
        }

        return data;
    }

    private static void ApplyToAsset(InitialPackageReportAsset asset, Data data)
    {
        asset.generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        asset.unityVersion = Application.unityVersion;
        asset.projectPath = Directory.GetCurrentDirectory();

        asset.enabledSceneCount = data.scenePaths.Count;
        asset.sceneChainAssetCount = data.sceneChainAssets.Count;
        asset.resourcesAssetCount = data.resourcesAssets.Count;
        asset.streamingAssetsFileCount = data.streamingAssets.Count;
        asset.addressablesLocalAssetCount = data.addrLocalAssets.Count;
        asset.unionAssetCount = data.sceneChainAssets.Union(data.resourcesAssets).Union(data.streamingAssets).Union(data.addrLocalAssets).Count();
        asset.totalSourceBytes = data.totalBytes;

        asset.enabledScenes = data.scenePaths.ToList();

        asset.assets.Clear();
        foreach (var r in data.rows)
        {
            string pulled = "";
            if (data.pulledByScenes.TryGetValue(r.path, out var set) && set != null && set.Count > 0)
            {
                pulled = string.Join(", ", set.Select(s => Path.GetFileNameWithoutExtension(s)).Distinct().OrderBy(x => x).Take(8));
                if (set.Count > 8) pulled += ", ...";
            }

            asset.assets.Add(new AssetRow
            {
                path = r.path,
                sizeBytes = r.sizeBytes,
                size = InitialPackageReportAsset.FormatBytes(r.sizeBytes),
                sceneChain = r.fromSceneChain,
                resources = r.fromResources,
                streamingAssets = r.fromStreamingAssets,
                addrLocal = r.fromAddressablesLocal,
                pulledByScenes = pulled
            });
        }

        asset.addressablesLocalEntries.Clear();
        foreach (var e in data.addrLocalEntries.OrderBy(x => x.group).ThenBy(x => x.address))
        {
            asset.addressablesLocalEntries.Add(new AddressablesEntryRow
            {
                group = e.group,
                address = e.address,
                assetPath = e.assetPath
            });
        }
    }

    private static string BuildMarkdown(Data data)
    {
        var sb = new System.Text.StringBuilder(64 * 1024);
        sb.AppendLine($"# Initial Package Dependency Report");
        sb.AppendLine();
        sb.AppendLine($"- Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"- Scenes(enabled): {data.scenePaths.Count}");
        sb.AppendLine($"- Scene-chain assets: {data.sceneChainAssets.Count}");
        sb.AppendLine($"- Resources assets (Assets/Resources/**): {data.resourcesAssets.Count}");
        sb.AppendLine($"- StreamingAssets files (Assets/StreamingAssets/**): {data.streamingAssets.Count}");
        sb.AppendLine($"- Addressables local-group assets (heuristic): {data.addrLocalAssets.Count}");
        sb.AppendLine($"- Total (source file bytes): {FormatBytes(data.totalBytes)}");
        sb.AppendLine();
        sb.AppendLine("> 注意：这里统计的是 **源文件大小**（Assets 下文件大小），不是最终构建后压缩/纹理转码/Bundle 压缩后的真实包体。用于定位“大头/依赖链”依然非常有效。");
        sb.AppendLine();

        sb.AppendLine("## Enabled Scenes (Build Settings)");
        foreach (var sp in data.scenePaths)
            sb.AppendLine($"- `{sp}`");
        sb.AppendLine();

        sb.AppendLine("## Top 100 Biggest Assets (by source file size)");
        sb.AppendLine();
        sb.AppendLine("| Size | Path | Sources | Pulled By Scenes |");
        sb.AppendLine("|---:|---|---|---|");
        foreach (var r in data.rows.Take(100))
        {
            var sources = new List<string>(4);
            if (r.fromResources) sources.Add("Resources");
            if (r.fromStreamingAssets) sources.Add("StreamingAssets");
            if (r.fromAddressablesLocal) sources.Add("AddrLocal");
            if (r.fromSceneChain) sources.Add("SceneChain");
            var src = string.Join("+", sources);

            string pulled = "";
            if (data.pulledByScenes.TryGetValue(r.path, out var set) && set != null && set.Count > 0)
            {
                pulled = string.Join("<br/>", set.OrderBy(x => x).Take(6).Select(x => $"`{Path.GetFileNameWithoutExtension(x)}`"));
                if (set.Count > 6) pulled += "<br/>...";
            }

            sb.AppendLine($"| {FormatBytes(r.sizeBytes)} | `{r.path}` | {src} | {pulled} |");
        }
        sb.AppendLine();

        sb.AppendLine("## Addressables Local Groups (heuristic)");
        sb.AppendLine();
        sb.AppendLine("> 说明：这里把 **LoadPath/BuildPath 非 http 且指向 StreamingAssets 的组**视为“本地组”。该组的 bundle 通常会进入首包（StreamingAssets/aa）。");
        sb.AppendLine();
        var byGroup = data.addrLocalEntries.GroupBy(x => x.group).OrderBy(g => g.Key);
        foreach (var g in byGroup)
        {
            sb.AppendLine($"### {g.Key}");
            foreach (var e in g.OrderBy(x => x.address).Take(200))
                sb.AppendLine($"- `{e.address}` → `{e.assetPath}`");
            if (g.Count() > 200) sb.AppendLine("- ...");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static bool IsLocalAddressablesGroup(AddressableAssetSettings settings, BundledAssetGroupSchema schema)
    {
        try
        {
            var load = schema.LoadPath.GetValue(settings)?.Replace("\\", "/") ?? "";
            var build = schema.BuildPath.GetValue(settings)?.Replace("\\", "/") ?? "";

            // 远端：LoadPath 是 http(s)
            if (load.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                load.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return false;

            // 本地：LoadPath/BuildPath 指向 StreamingAssets 或包含 "Local"
            if (load.IndexOf("StreamingAssets", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (build.IndexOf("StreamingAssets", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (load.IndexOf("Local", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (build.IndexOf("Local", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        catch { }

        return false;
    }

    private static HashSet<string> CollectAllFilesUnder(string root)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(root)) return set;

        try
        {
            foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                var p = f.Replace("\\", "/");
                // 排除 meta
                if (p.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (!p.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                set.Add(p);
            }
        }
        catch { }
        return set;
    }

    private static string FormatBytes(long b)
    {
        if (b <= 0) return "0 B";
        string[] units = { "B", "KB", "MB", "GB" };
        double v = b;
        int i = 0;
        while (v >= 1024 && i < units.Length - 1)
        {
            v /= 1024;
            i++;
        }
        return $"{v:0.##} {units[i]}";
    }
}

/// <summary>
/// 首包依赖分析结果（可序列化资产，用 Odin Window 展示）。
/// </summary>
public class InitialPackageReportAsset : ScriptableObject
{
    [ReadOnly] public string generatedAt;
    [ReadOnly] public string unityVersion;
    [ReadOnly] public string projectPath;

    [ReadOnly] public int enabledSceneCount;
    [ReadOnly] public int sceneChainAssetCount;
    [ReadOnly] public int resourcesAssetCount;
    [ReadOnly] public int streamingAssetsFileCount;
    [ReadOnly] public int addressablesLocalAssetCount;
    [ReadOnly] public int unionAssetCount;

    [ReadOnly] public long totalSourceBytes;

    [Title("Enabled Scenes (Build Settings)")]
    [ReadOnly] public List<string> enabledScenes = new List<string>();

    [Title("Assets (sorted by source bytes, desc)")]
    [TableList(IsReadOnly = true, AlwaysExpanded = false, ShowIndexLabels = true)]
    public List<AssetRow> assets = new List<AssetRow>();

    [Title("Addressables Local Entries (heuristic)")]
    [TableList(IsReadOnly = true, AlwaysExpanded = false, ShowIndexLabels = true)]
    public List<AddressablesEntryRow> addressablesLocalEntries = new List<AddressablesEntryRow>();

    [ShowInInspector, ReadOnly, PropertyOrder(-10)]
    public string TotalSourceSize => FormatBytes(totalSourceBytes);

    public static string FormatBytes(long b)
    {
        if (b <= 0) return "0 B";
        string[] units = { "B", "KB", "MB", "GB" };
        double v = b;
        int i = 0;
        while (v >= 1024 && i < units.Length - 1)
        {
            v /= 1024;
            i++;
        }
        return $"{v:0.##} {units[i]}";
    }
}

[Serializable]
public class AssetRow
{
    [ReadOnly, TableColumnWidth(85, Resizable = false)]
    public string size;

    [ReadOnly, TableColumnWidth(520)]
    public string path;

    [ReadOnly, TableColumnWidth(70, Resizable = false)]
    public bool sceneChain;

    [ReadOnly, TableColumnWidth(70, Resizable = false)]
    public bool resources;

    [ReadOnly, TableColumnWidth(85, Resizable = false)]
    public bool streamingAssets;

    [ReadOnly, TableColumnWidth(85, Resizable = false)]
    public bool addrLocal;

    [ReadOnly, TableColumnWidth(220)]
    public string pulledByScenes;

    [HideInInspector]
    public long sizeBytes;

    [Button("Ping", ButtonSizes.Small), TableColumnWidth(60, Resizable = false)]
    private void Ping()
    {
        if (string.IsNullOrEmpty(path)) return;
        var obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        if (obj == null) return;
        Selection.activeObject = obj;
        EditorGUIUtility.PingObject(obj);
    }
}

[Serializable]
public class AddressablesEntryRow
{
    [ReadOnly, TableColumnWidth(180)]
    public string group;

    [ReadOnly, TableColumnWidth(360)]
    public string address;

    [ReadOnly, TableColumnWidth(420)]
    public string assetPath;

    [Button("Ping", ButtonSizes.Small), TableColumnWidth(60, Resizable = false)]
    private void Ping()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        var obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
        if (obj == null) return;
        Selection.activeObject = obj;
        EditorGUIUtility.PingObject(obj);
    }
}
}

