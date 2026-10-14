using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 全工程音频压缩工具：
/// 1) 自动安装/使用便携 ffmpeg（无需管理员权限）
/// 2) 根据参数（是否有损、压缩率/质量）批量压缩工程内所有 AudioClip
/// 3) 支持改扩展名并迁移 .meta（保持 GUID 不变，避免引用断裂）
/// 4) 自动备份原始文件（到 Project/UserSettings/...，不会进版本库）
/// </summary>
public sealed class AudioCompressionWindow : EditorWindow
{
    private const string MenuPath = "Tools/音频工具/全工程音频压缩";
    private const string InstallMenuPath = "Tools/音频工具/安装/更新 ffmpeg";

    private enum OutputFormat
    {
        OggVorbis,
        Mp3,
        Flac,
        KeepOriginal
    }

    private string customFfmpegPath = string.Empty;
    private bool useCustomFfmpeg = false;

    private bool lossy = true;
    private OutputFormat outputFormat = OutputFormat.OggVorbis;
    private int compressionRate = 60; // 0..100 (越大 = 越小体积/更高压缩)

    private bool keepMetadata = false;
    private bool backupOriginal = true;
    private bool dryRun = false;

    private string includePathPrefix = "Assets"; // allow filter: "Assets/Resources/Audio"
    private bool includePackages = false;

    private Vector2 scroll;

    [MenuItem(MenuPath, priority = 2200)]
    public static void Open()
    {
        var win = GetWindow<AudioCompressionWindow>("音频压缩");
        win.minSize = new Vector2(760, 520);
        win.Show();
    }

    [MenuItem(InstallMenuPath, priority = 2201)]
    private static void InstallFfmpegFromMenu()
    {
        try
        {
            if (!EditorUtility.DisplayDialog(
                    "音频工具 - 安装/更新 ffmpeg",
                    "将下载并安装便携版 ffmpeg（存放在 UserSettings/AudioCompression/ffmpeg/ 下，不会提交到版本库）。\n\n继续？",
                    "继续",
                    "取消"))
                return;

            if (!FFmpegInstaller.EnsureInstalled(showDialogs: true, out var ffmpeg, out var err))
                throw new Exception(err);

            EditorUtility.DisplayDialog("音频工具", $"ffmpeg 已就绪：\n{ffmpeg}", "OK");
        }
        catch (Exception ex)
        {
            EditorUtility.DisplayDialog("音频工具 - 安装失败", ex.Message, "OK");
        }
    }

    private void OnGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("全工程音频压缩（ffmpeg）", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "说明：本工具会遍历工程内所有 AudioClip 并用 ffmpeg 重新编码。\n" +
                "为避免资源引用断裂：如果输出格式导致扩展名变化，会同时迁移 .meta 文件（GUID 保持不变）。\n" +
                "强烈建议勾选“备份原始文件”。",
                MessageType.Info);
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);

        DrawFfmpegSection();
        EditorGUILayout.Space(6);
        DrawParamsSection();
        EditorGUILayout.Space(6);
        DrawScopeSection();
        EditorGUILayout.Space(10);
        DrawActionsSection();

        EditorGUILayout.EndScrollView();
    }

    private void DrawFfmpegSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("1) ffmpeg", EditorStyles.boldLabel);

            var autoPath = FFmpegInstaller.GetFfmpegExeAbs();
            var autoOk = File.Exists(autoPath);
            EditorGUILayout.LabelField("自动安装路径", autoPath);
            EditorGUILayout.LabelField("状态", autoOk ? "已安装" : "未安装");

            useCustomFfmpeg = EditorGUILayout.ToggleLeft("使用自定义 ffmpeg 路径（不走自动安装）", useCustomFfmpeg);
            using (new EditorGUI.DisabledScope(!useCustomFfmpeg))
            {
                customFfmpegPath = EditorGUILayout.TextField("ffmpeg 路径", customFfmpegPath ?? string.Empty);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("安装/更新 ffmpeg", GUILayout.Width(160)))
                {
                    InstallFfmpegFromMenu();
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("打开安装目录", GUILayout.Width(160)))
                {
                    var root = FFmpegInstaller.GetInstallRootAbs();
                    if (!Directory.Exists(root)) Directory.CreateDirectory(root);
                    EditorUtility.RevealInFinder(root);
                }
            }
        }
    }

    private void DrawParamsSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("2) 压缩参数", EditorStyles.boldLabel);

            lossy = EditorGUILayout.ToggleLeft("有损压缩", lossy);
            using (new EditorGUI.DisabledScope(!lossy))
            {
                outputFormat = (OutputFormat)EditorGUILayout.EnumPopup("输出格式（有损）", outputFormat);
            }
            using (new EditorGUI.DisabledScope(lossy))
            {
                outputFormat = (OutputFormat)EditorGUILayout.EnumPopup("输出格式（无损）", outputFormat);
            }

            compressionRate = EditorGUILayout.IntSlider("压缩率（0=最保真，100=体积最小）", compressionRate, 0, 100);
            keepMetadata = EditorGUILayout.ToggleLeft("保留音频元数据（部分情况下会增加体积）", keepMetadata);
            backupOriginal = EditorGUILayout.ToggleLeft("备份原始文件（推荐）", backupOriginal);
            dryRun = EditorGUILayout.ToggleLeft("DryRun：只预览/打印，不实际写文件", dryRun);

            var preview = BuildCodecPreview(lossy, outputFormat, compressionRate);
            EditorGUILayout.HelpBox($"将使用参数：{preview}", MessageType.None);
        }
    }

    private void DrawScopeSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("3) 范围/过滤", EditorStyles.boldLabel);
            includePathPrefix = EditorGUILayout.TextField("包含路径前缀（例如 Assets/Resources/Audio）", includePathPrefix ?? "Assets");
            includePackages = EditorGUILayout.ToggleLeft("包含 Packages（一般不建议）", includePackages);
        }
    }

    private void DrawActionsSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("4) 执行", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("统计待处理音频", GUILayout.Width(160), GUILayout.Height(28)))
                {
                    var list = CollectAudioAssetPaths();
                    EditorUtility.DisplayDialog("音频工具", $"找到 AudioClip：{list.Count} 个", "OK");
                }

                if (GUILayout.Button("开始压缩（全工程）", GUILayout.Width(200), GUILayout.Height(28)))
                {
                    RunCompress();
                }
            }
        }
    }

    private void RunCompress()
    {
        try
        {
            var ffmpeg = ResolveFfmpegPath();
            if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(ffmpeg))
            {
                EditorUtility.DisplayDialog(
                    "音频工具",
                    "未找到 ffmpeg。\n\n请先点击“安装/更新 ffmpeg”，或勾选“使用自定义 ffmpeg 路径”。",
                    "OK");
                return;
            }

            var assets = CollectAudioAssetPaths();
            if (assets.Count == 0)
            {
                EditorUtility.DisplayDialog("音频工具", "未找到任何符合范围的 AudioClip。", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "确认开始",
                    $"即将处理 {assets.Count} 个 AudioClip。\n\n" +
                    $"模式：{(lossy ? "有损" : "无损")}\n" +
                    $"输出：{outputFormat}\n" +
                    $"压缩率：{compressionRate}\n" +
                    $"备份：{(backupOriginal ? "是" : "否")}\n" +
                    $"DryRun：{(dryRun ? "是" : "否")}\n\n继续？",
                    "继续",
                    "取消"))
                return;

            var backupRoot = backupOriginal ? CreateBackupRoot() : string.Empty;

            AssetDatabase.StartAssetEditing();
            int ok = 0, fail = 0, skip = 0;

            for (int i = 0; i < assets.Count; i++)
            {
                var assetPath = assets[i];
                var p = (i + 1f) / Mathf.Max(1f, assets.Count);

                if (!Application.isBatchMode)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("音频压缩", $"{i + 1}/{assets.Count}\n{assetPath}", p))
                        throw new Exception("用户取消。");
                }

                var r = CompressOne(ffmpeg, assetPath, lossy, outputFormat, compressionRate, keepMetadata, backupRoot, dryRun);
                if (r == CompressResult.Ok) ok++;
                else if (r == CompressResult.Skip) skip++;
                else fail++;
            }

            AssetDatabase.StopAssetEditing();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "音频工具",
                $"完成。\n\n成功：{ok}\n跳过：{skip}\n失败：{fail}\n\n" +
                (backupOriginal ? $"备份目录：\n{backupRoot}" : "未备份原始文件。"),
                "OK");
        }
        catch (Exception ex)
        {
            EditorUtility.DisplayDialog("音频工具 - 失败", ex.Message, "OK");
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            if (!Application.isBatchMode)
                EditorUtility.ClearProgressBar();
        }
    }

    private enum CompressResult { Ok, Skip, Fail }

    private CompressResult CompressOne(
        string ffmpegExe,
        string assetPath,
        bool isLossy,
        OutputFormat fmt,
        int rate,
        bool keepMeta,
        string backupRootAbs,
        bool isDryRun)
    {
        // Resolve absolute paths
        var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
        var srcAbs = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        var srcMetaAbs = srcAbs + ".meta";

        if (!File.Exists(srcAbs))
            return CompressResult.Skip;

        var srcExt = Path.GetExtension(srcAbs).ToLowerInvariant();
        var targetExt = ResolveTargetExtension(srcExt, isLossy, fmt);
        var dstAbs = Path.ChangeExtension(srcAbs, targetExt);
        var dstMetaAbs = dstAbs + ".meta";

        // If KeepOriginal but extension differs (e.g. no extension), just skip.
        if (string.IsNullOrEmpty(targetExt))
            return CompressResult.Skip;

        // Build a temp output path to avoid partial overwrite.
        // IMPORTANT: ffmpeg chooses muxer by file extension; so temp file MUST keep the real extension at the end.
        // Bad:  xxx.flac.tmp (extension becomes .tmp)
        // Good: xxx.__tmp.flac
        var dstDir = Path.GetDirectoryName(dstAbs) ?? string.Empty;
        var dstNameNoExt = Path.GetFileNameWithoutExtension(dstAbs);
        var dstExt = Path.GetExtension(dstAbs); // includes dot
        var tmpAbs = Path.Combine(dstDir, $"{dstNameNoExt}.__tmp{dstExt}");
        TryDeleteFile(tmpAbs);

        var args = BuildFfmpegArgs(srcAbs, tmpAbs, isLossy, fmt, rate, keepMeta);

        if (isDryRun)
        {
            UnityEngine.Debug.Log($"[AudioCompression][DryRun] {assetPath}\nffmpeg {args}");
            return CompressResult.Ok;
        }

        // Backup (src and possible existing dst) before mutation
        if (!string.IsNullOrEmpty(backupRootAbs))
        {
            BackupFileIfExists(srcAbs, backupRootAbs, projectRoot);
            BackupFileIfExists(srcMetaAbs, backupRootAbs, projectRoot);

            if (!string.Equals(dstAbs, srcAbs, StringComparison.OrdinalIgnoreCase))
            {
                BackupFileIfExists(dstAbs, backupRootAbs, projectRoot);
                BackupFileIfExists(dstMetaAbs, backupRootAbs, projectRoot);
            }
        }

        var (exitCode, stdout, stderr) = RunProcess(ffmpegExe, args, workingDir: Path.GetDirectoryName(srcAbs));
        if (exitCode != 0 || !File.Exists(tmpAbs))
        {
            var msg = BuildProcessError(exitCode, stdout, stderr);
            UnityEngine.Debug.LogError($"[AudioCompression] ffmpeg 失败：{assetPath}\n{msg}");
            TryDeleteFile(tmpAbs);
            return CompressResult.Fail;
        }

        // If extension changed: move meta to new name to keep GUID
        try
        {
            // Ensure dst directory
            Directory.CreateDirectory(Path.GetDirectoryName(dstAbs) ?? string.Empty);

            // Remove existing dst before moving tmp
            if (File.Exists(dstAbs))
                File.Delete(dstAbs);

            File.Move(tmpAbs, dstAbs);

            // If dst != src, delete old src and migrate meta
            if (!string.Equals(dstAbs, srcAbs, StringComparison.OrdinalIgnoreCase))
            {
                // Move meta (preserve GUID)
                if (File.Exists(srcMetaAbs))
                {
                    if (File.Exists(dstMetaAbs))
                        File.Delete(dstMetaAbs);
                    File.Move(srcMetaAbs, dstMetaAbs);
                }

                // Delete source audio
                TryDeleteFile(srcAbs);
            }
            else
            {
                // In-place overwrite: keep meta as-is
                TryDeleteFile(tmpAbs);
            }

            return CompressResult.Ok;
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogError($"[AudioCompression] 替换文件失败：{assetPath}\n{ex}");
            // Best-effort cleanup
            TryDeleteFile(tmpAbs);
            return CompressResult.Fail;
        }
    }

    private string ResolveFfmpegPath()
    {
        if (useCustomFfmpeg)
            return (customFfmpegPath ?? string.Empty).Trim();

        if (FFmpegInstaller.IsInstalled(out var auto))
            return auto;

        if (FFmpegInstaller.EnsureInstalled(showDialogs: true, out var ffmpeg, out var err))
            return ffmpeg;

        UnityEngine.Debug.LogError($"[AudioCompression] ffmpeg 自动安装失败：{err}");
        return string.Empty;
    }

    private List<string> CollectAudioAssetPaths()
    {
        var list = new List<string>();
        var guids = AssetDatabase.FindAssets("t:AudioClip");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;

            if (!includePackages)
            {
                if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(path, "Assets", StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            var prefix = (includePathPrefix ?? "Assets").Trim();
            if (!string.IsNullOrEmpty(prefix))
            {
                // Normalize to forward slashes.
                prefix = prefix.Replace('\\', '/');
                if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            list.Add(path);
        }

        // Stable order for reproducibility
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    private static string ResolveTargetExtension(string srcExtWithDot, bool isLossy, OutputFormat fmt)
    {
        if (fmt == OutputFormat.KeepOriginal)
            return srcExtWithDot.StartsWith(".") ? srcExtWithDot : "." + srcExtWithDot;

        if (isLossy)
        {
            if (fmt == OutputFormat.OggVorbis) return ".ogg";
            if (fmt == OutputFormat.Mp3) return ".mp3";
            // if user selected Flac while lossy => still allow, but it's lossless; keep as flac.
            if (fmt == OutputFormat.Flac) return ".flac";
        }
        else
        {
            if (fmt == OutputFormat.Flac) return ".flac";
            // If user chose OGG/MP3 in lossless mode, fallback to FLAC to keep expectation.
            return ".flac";
        }

        return ".ogg";
    }

    private static string BuildCodecPreview(bool isLossy, OutputFormat fmt, int rate)
    {
        if (!isLossy)
        {
            var lvl = Mathf.RoundToInt(Mathf.Lerp(0f, 12f, rate / 100f));
            return $"无损 FLAC，compression_level={lvl}";
        }

        if (fmt == OutputFormat.Mp3)
        {
            var kbps = Mathf.RoundToInt(Mathf.Lerp(256f, 64f, rate / 100f));
            return $"有损 MP3，b:a={kbps}k";
        }

        // Default: Vorbis quality (0..10, higher = better quality)
        var q = Mathf.Lerp(8f, 2f, rate / 100f);
        return $"有损 OGG(Vorbis)，q:a={q:0.0}";
    }

    private static string BuildFfmpegArgs(string inputAbs, string outputAbs, bool isLossy, OutputFormat fmt, int rate, bool keepMeta)
    {
        var sb = new StringBuilder();
        sb.Append("-y ");
        sb.Append("-hide_banner ");
        sb.Append("-loglevel error ");
        sb.Append("-vn ");
        sb.Append($"-i \"{inputAbs}\" ");

        if (!keepMeta)
            sb.Append("-map_metadata -1 ");

        if (!isLossy)
        {
            var lvl = Mathf.RoundToInt(Mathf.Lerp(0f, 12f, rate / 100f));
            sb.Append($"-c:a flac -compression_level {lvl} ");
        }
        else
        {
            if (fmt == OutputFormat.Mp3)
            {
                var kbps = Mathf.RoundToInt(Mathf.Lerp(256f, 64f, rate / 100f));
                sb.Append($"-c:a libmp3lame -b:a {kbps}k ");
            }
            else if (fmt == OutputFormat.Flac)
            {
                // Allow user to output FLAC even if lossy flag is on (treat as lossless).
                var lvl = Mathf.RoundToInt(Mathf.Lerp(0f, 12f, rate / 100f));
                sb.Append($"-c:a flac -compression_level {lvl} ");
            }
            else
            {
                var q = Mathf.Lerp(8f, 2f, rate / 100f);
                sb.Append($"-c:a libvorbis -q:a {q:0.0} ");
            }
        }

        sb.Append($"\"{outputAbs}\"");
        return sb.ToString();
    }

    private static (int exitCode, string stdout, string stderr) RunProcess(string exe, string args, string workingDir)
    {
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = args,
            WorkingDirectory = string.IsNullOrEmpty(workingDir) ? Directory.GetCurrentDirectory() : workingDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using (var p = Process.Start(psi))
        {
            if (p == null) return (-1, string.Empty, "Process.Start returned null.");
            var stdout = p.StandardOutput.ReadToEnd();
            var stderr = p.StandardError.ReadToEnd();
            p.WaitForExit();
            return (p.ExitCode, stdout ?? string.Empty, stderr ?? string.Empty);
        }
    }

    private static string BuildProcessError(int exitCode, string stdout, string stderr)
    {
        string Tail(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            var lines = s.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var take = Mathf.Min(20, lines.Length);
            return string.Join("\n", lines.Skip(lines.Length - take));
        }

        var sb = new StringBuilder();
        sb.AppendLine($"exitCode={exitCode}");
        var o = Tail(stdout);
        var e = Tail(stderr);
        if (!string.IsNullOrEmpty(o)) sb.AppendLine("stdout:\n" + o);
        if (!string.IsNullOrEmpty(e)) sb.AppendLine("stderr:\n" + e);
        return sb.ToString();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // ignore
        }
    }

    private static string CreateBackupRoot()
    {
        var projectRoot = Directory.GetCurrentDirectory();
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var dir = Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "AudioCompression", "Backups", stamp));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void BackupFileIfExists(string absPath, string backupRootAbs, string projectRootAbs)
    {
        try
        {
            if (string.IsNullOrEmpty(absPath) || !File.Exists(absPath)) return;
            if (string.IsNullOrEmpty(backupRootAbs) || !Directory.Exists(backupRootAbs)) return;

            var rel = MakeRelativePath(projectRootAbs, absPath);
            rel = (rel ?? string.Empty).Replace('\\', '/');

            var to = Path.Combine(backupRootAbs, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(to) ?? string.Empty);
            File.Copy(absPath, to, overwrite: true);
        }
        catch
        {
            // ignore backup failure
        }
    }

    private static string MakeRelativePath(string baseDirAbs, string fileAbs)
    {
        try
        {
            var baseUri = new Uri(AppendDirSeparator(Path.GetFullPath(baseDirAbs)));
            var fileUri = new Uri(Path.GetFullPath(fileAbs));
            return Uri.UnescapeDataString(baseUri.MakeRelativeUri(fileUri).ToString());
        }
        catch
        {
            return Path.GetFileName(fileAbs);
        }
    }

    private static string AppendDirSeparator(string p)
    {
        if (string.IsNullOrEmpty(p)) return p;
        if (p.EndsWith("/") || p.EndsWith("\\"))
            return p;
        return p + Path.DirectorySeparatorChar;
    }
}

