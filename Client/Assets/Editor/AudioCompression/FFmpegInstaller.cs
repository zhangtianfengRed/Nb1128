using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only: Download & install a portable ffmpeg (no admin rights, stored under UserSettings).
/// 当前实现优先支持 Windows（win64）。macOS/Linux 可按需补充下载/解压逻辑。
/// </summary>
internal static class FFmpegInstaller
{
    // Windows: stable "release essentials" zip (contains ffmpeg.exe).
    // Ref: https://www.gyan.dev/ffmpeg/builds/
    private const string WinZipUrl = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip";

    internal static string GetInstallRootAbs()
    {
        // Keep everything under UserSettings so it won't be committed.
        var projectRoot = Directory.GetCurrentDirectory();
        return Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "AudioCompression", "ffmpeg"));
    }

    internal static string GetFfmpegExeAbs()
    {
        var root = GetInstallRootAbs();
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            return Path.Combine(root, "win64", "ffmpeg.exe");

        // Placeholder for mac/linux
        return Path.Combine(root, "unknown", "ffmpeg");
    }

    internal static bool IsInstalled(out string ffmpegExeAbs)
    {
        ffmpegExeAbs = GetFfmpegExeAbs();
        return !string.IsNullOrEmpty(ffmpegExeAbs) && File.Exists(ffmpegExeAbs);
    }

    internal static bool EnsureInstalled(bool showDialogs, out string ffmpegExeAbs, out string error)
    {
        ffmpegExeAbs = null;
        error = string.Empty;

        try
        {
            if (IsInstalled(out ffmpegExeAbs))
                return true;

            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            {
                error = "当前自动安装仅支持 Windows。请手动安装 ffmpeg 并在工具窗口里指定路径。";
                return false;
            }

            var root = GetInstallRootAbs();
            var winDir = Path.Combine(root, "win64");
            Directory.CreateDirectory(winDir);

            var cacheDir = Path.Combine(root, "_cache");
            Directory.CreateDirectory(cacheDir);

            var zipPath = Path.Combine(cacheDir, "ffmpeg-release-essentials.zip");
            DownloadFileWithProgress(WinZipUrl, zipPath, "下载 ffmpeg");

            var extractDir = Path.Combine(cacheDir, "extract");
            if (Directory.Exists(extractDir))
                Directory.Delete(extractDir, recursive: true);
            Directory.CreateDirectory(extractDir);

            if (showDialogs && !Application.isBatchMode)
                EditorUtility.DisplayProgressBar("AudioCompression", "解压 ffmpeg...", 0.7f);
            ZipFile.ExtractToDirectory(zipPath, extractDir);

            // Locate ffmpeg.exe inside extracted folder.
            var found = Directory.GetFiles(extractDir, "ffmpeg.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            if (string.IsNullOrEmpty(found) || !File.Exists(found))
            {
                error = "ffmpeg 解压完成，但未找到 ffmpeg.exe。可能是下载包结构变化，请重试或手动配置。";
                return false;
            }

            // Copy bin/* to win64/
            var binDir = Directory.GetParent(found)?.FullName ?? string.Empty;
            if (string.IsNullOrEmpty(binDir) || !Directory.Exists(binDir))
            {
                error = "ffmpeg 解压路径异常（bin 目录不存在）。";
                return false;
            }

            CopyFile(Path.Combine(binDir, "ffmpeg.exe"), Path.Combine(winDir, "ffmpeg.exe"));
            CopyFileIfExists(Path.Combine(binDir, "ffprobe.exe"), Path.Combine(winDir, "ffprobe.exe"));
            CopyFileIfExists(Path.Combine(binDir, "ffplay.exe"), Path.Combine(winDir, "ffplay.exe"));

            ffmpegExeAbs = Path.Combine(winDir, "ffmpeg.exe");
            if (!File.Exists(ffmpegExeAbs))
            {
                error = "安装完成但 ffmpeg.exe 不存在，请重试。";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
        finally
        {
            if (showDialogs && !Application.isBatchMode)
                EditorUtility.ClearProgressBar();
        }
    }

    private static void CopyFile(string from, string to)
    {
        if (string.IsNullOrEmpty(from) || !File.Exists(from))
            throw new FileNotFoundException("File not found", from);

        Directory.CreateDirectory(Path.GetDirectoryName(to) ?? string.Empty);
        File.Copy(from, to, overwrite: true);
    }

    private static void CopyFileIfExists(string from, string to)
    {
        if (!string.IsNullOrEmpty(from) && File.Exists(from))
            CopyFile(from, to);
    }

    private static void DownloadFileWithProgress(string url, string to, string title)
    {
        if (string.IsNullOrEmpty(url))
            throw new ArgumentException("url is null/empty");
        if (string.IsNullOrEmpty(to))
            throw new ArgumentException("to is null/empty");

        Directory.CreateDirectory(Path.GetDirectoryName(to) ?? string.Empty);

        using (var wc = new WebClient())
        {
            wc.Headers.Add("User-Agent", "AudioCompressionTool");

            // Best-effort progress bar (WebClient doesn't easily expose total before download in sync mode).
            if (!Application.isBatchMode)
                EditorUtility.DisplayProgressBar("AudioCompression", $"{title}...\n{url}", 0.2f);

            wc.DownloadFile(url, to);
        }
    }
}

