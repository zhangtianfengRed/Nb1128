using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using BuildTool.Config;
using BuildTool.Core;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    internal static class DouyinIdeCliInstaller
    {
        // NOTE:
        // We intentionally do NOT install system-wide Node/npm.
        // Instead we install a portable Node.js (includes npm) under UserSettings/BuildTool/,
        // so the project can run on CI/clean machines without admin rights.
        //
        // If you want to bump Node, update these two constants.
        private const string NodeVersion = "v20.11.1";

        private const string NodeWinZipName = "node-v20.11.1-win-x64.zip";
        private static readonly string NodeWinZipUrl = $"https://nodejs.org/dist/{NodeVersion}/{NodeWinZipName}";

        private const string NodeMacX64TgzName = "node-v20.11.1-darwin-x64.tar.gz";
        private static readonly string NodeMacX64TgzUrl = $"https://nodejs.org/dist/{NodeVersion}/{NodeMacX64TgzName}";

        private const string NodeMacArm64TgzName = "node-v20.11.1-darwin-arm64.tar.gz";
        private static readonly string NodeMacArm64TgzUrl = $"https://nodejs.org/dist/{NodeVersion}/{NodeMacArm64TgzName}";

        [MenuItem("Tools/BuildTool/抖音 安装IDE CLI(tmg)")]
        private static void Install()
        {
            try
            {
                if (!EditorUtility.DisplayDialog(
                        "BuildTool - 抖音 CLI 安装",
                        "将安装/配置 tt-minigame-ide-cli（命令：tmg）。\n\n" +
                        "优先使用系统已有的 tmg/npm；如果不存在，会在 UserSettings/BuildTool 下安装便携 Node.js（自带 npm），无需管理员权限。\n\n" +
                        "继续？",
                        "继续",
                        "取消"))
                    return;

                if (!EnsureInstalled(showDialogs: true, out var tmg, out var err))
                    throw new Exception(err);

                ApplyToSelectedConfig(tmg);

                EditorUtility.DisplayDialog(
                    "BuildTool - 抖音 CLI 安装",
                    $"安装完成。\n\n" +
                    $"tmg 路径：\n{tmg}\n\n" +
                    $"已写入 BuildToolConfig.douyinIdeCliCommand。\n\n" +
                    $"文档：\nhttps://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/dev-tools/development-assistance/ide-cli",
                    "OK");
            }
            catch (Exception ex)
            {
                BuildLog.Error($"Douyin IDE CLI install failed: {ex}");
                EditorUtility.DisplayDialog("BuildTool - 抖音 CLI 安装失败", ex.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        internal static bool EnsureInstalled(bool showDialogs, out string tmgPath, out string error)
        {
            tmgPath = null;
            error = string.Empty;

            try
            {
                if (TryFindInPath("tmg", out var existingTmg))
                {
                    tmgPath = existingTmg;
                    return true;
                }

                var root = GetInstallRootAbs();
                Directory.CreateDirectory(root);

                var nodeHome = Path.Combine(root, "node");
                Directory.CreateDirectory(nodeHome);

                var nodeBin = FindNodeBinary(nodeHome);
                if (string.IsNullOrEmpty(nodeBin) || !File.Exists(nodeBin))
                {
                    if (showDialogs && !Application.isBatchMode)
                        EditorUtility.DisplayProgressBar("BuildTool", "准备 Node.js...", 0.1f);
                    DownloadAndExtractNode(root, nodeHome);
                    nodeBin = FindNodeBinary(nodeHome);
                }

                if (string.IsNullOrEmpty(nodeBin) || !File.Exists(nodeBin))
                {
                    error = "Node.js 安装失败：未找到 node 可执行文件。";
                    return false;
                }

                var npm = FindNpmBinary(nodeBin);
                if (string.IsNullOrEmpty(npm) || !File.Exists(npm))
                {
                    error = "Node.js 安装失败：未找到 npm 可执行文件。";
                    return false;
                }

                var npmPrefix = Path.Combine(root, "npm-prefix");
                Directory.CreateDirectory(npmPrefix);

                var installArgs = $"install -g tt-minigame-ide-cli --prefix \"{npmPrefix}\"";
                var extraPath = Path.GetDirectoryName(nodeBin);
                RunProcess(npm, installArgs, nodeHome, "安装 tt-minigame-ide-cli（npm install -g）", extraPath);

                var tmg = FindTmgExecutable(npmPrefix);
                if (string.IsNullOrEmpty(tmg))
                {
                    error = "安装完成但未找到 tmg 可执行文件，请检查 npm 输出。";
                    return false;
                }

                tmgPath = tmg;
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

        private static string GetInstallRootAbs()
        {
            // Keep everything under UserSettings so it won't be committed.
            var projectRoot = Directory.GetCurrentDirectory();
            return Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "BuildTool", "DouyinCli"));
        }

        private static bool TryFindInPath(string exeName, out string fullPath)
        {
            fullPath = null;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = Environment.OSVersion.Platform == PlatformID.Win32NT ? "cmd.exe" : "/usr/bin/which",
                    Arguments = Environment.OSVersion.Platform == PlatformID.Win32NT ? $"/c where {exeName}" : exeName,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return false;
                    var stdout = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode != 0) return false;

                    var first = (stdout ?? string.Empty)
                        .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .FirstOrDefault();
                    if (string.IsNullOrEmpty(first)) return false;
                    fullPath = first;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string FindNodeBinary(string nodeHome)
        {
            if (string.IsNullOrEmpty(nodeHome) || !Directory.Exists(nodeHome))
                return null;

            // Windows zip: .../node.exe
            // macOS tar: .../bin/node
            var win = Directory.GetFiles(nodeHome, "node.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (!string.IsNullOrEmpty(win)) return win;
            return Directory.GetFiles(nodeHome, "node", SearchOption.AllDirectories).FirstOrDefault();
        }

        private static string FindNpmBinary(string nodeBin)
        {
            if (string.IsNullOrEmpty(nodeBin)) return null;

            // node.exe dir: contains npm.cmd on Windows.
            var dir = Path.GetDirectoryName(nodeBin);
            if (!string.IsNullOrEmpty(dir))
            {
                var npmCmd = Path.Combine(dir, "npm.cmd");
                if (File.Exists(npmCmd)) return npmCmd;
            }

            // macOS tar: node under .../bin/node and npm under .../bin/npm
            var binDir = dir;
            if (!string.IsNullOrEmpty(binDir))
            {
                var npm = Path.Combine(binDir, "npm");
                if (File.Exists(npm)) return npm;
            }

            return null;
        }

        private static string FindTmgExecutable(string npmPrefix)
        {
            if (string.IsNullOrEmpty(npmPrefix) || !Directory.Exists(npmPrefix))
                return null;

            // Windows: tmg.cmd/tmg.ps1/tmg
            var p1 = Path.Combine(npmPrefix, "tmg.cmd");
            if (File.Exists(p1)) return p1;
            var p1ps = Path.Combine(npmPrefix, "tmg.ps1");
            if (File.Exists(p1ps)) return p1ps;
            var p1sh = Path.Combine(npmPrefix, "tmg");
            if (File.Exists(p1sh)) return p1sh;

            // npm --prefix usually puts binaries under prefix/bin (macOS/Linux)
            var bin = Path.Combine(npmPrefix, "bin");
            if (Directory.Exists(bin))
            {
                var tmg = Path.Combine(bin, "tmg");
                if (File.Exists(tmg)) return tmg;
            }

            // node_modules/.bin
            var p2 = Path.Combine(npmPrefix, "node_modules", ".bin");
            if (Directory.Exists(p2))
            {
                var cmd = Path.Combine(p2, "tmg.cmd");
                if (File.Exists(cmd)) return cmd;
                var tmg = Path.Combine(p2, "tmg");
                if (File.Exists(tmg)) return tmg;
            }

            // Fallback search (prefer cmd on Windows).
            var all = Directory.GetFiles(npmPrefix, "tmg*", SearchOption.AllDirectories);
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                return all.FirstOrDefault(f => f.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase)) ?? all.FirstOrDefault();
            return all.FirstOrDefault(f => Path.GetFileName(f) == "tmg") ?? all.FirstOrDefault();
        }

        private static void DownloadFileWithProgress(string url, string to, string title)
        {
            EditorUtility.DisplayProgressBar("BuildTool", $"{title}...\n{url}", 0.1f);
            Directory.CreateDirectory(Path.GetDirectoryName(to) ?? ".");

            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "BuildTool");
                wc.DownloadFile(url, to);
            }
        }

        private static void ExtractZip(string zipPath, string destDir, string title)
        {
            EditorUtility.DisplayProgressBar("BuildTool", $"{title}...\n{zipPath}", 0.5f);
            if (!File.Exists(zipPath))
                throw new FileNotFoundException(zipPath);

            Directory.CreateDirectory(destDir);

            // Extract with overwrite (Unity's profile may not support ZipFile.ExtractToDirectory(overwriteFiles: true)).
            using (var archive = System.IO.Compression.ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    var fullPath = Path.Combine(destDir, entry.FullName);
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(fullPath);
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? destDir);
                    // Unity may not provide ZipArchiveEntry.ExtractToFile; do a manual copy instead.
                    using (var input = entry.Open())
                    using (var output = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.Read))
                    {
                        input.CopyTo(output);
                    }
                }
            }
        }

        private static void DownloadAndExtractNode(string root, string nodeHome)
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                var zipPath = Path.Combine(root, NodeWinZipName);
                DownloadFileWithProgress(NodeWinZipUrl, zipPath, "下载 Node.js");
                ExtractZip(zipPath, nodeHome, "解压 Node.js");
                return;
            }

            // macOS: download tar.gz and extract by calling system tar.
            var isArm64 = IsMacArm64();
            var url = isArm64 ? NodeMacArm64TgzUrl : NodeMacX64TgzUrl;
            var name = isArm64 ? NodeMacArm64TgzName : NodeMacX64TgzName;
            var tgzPath = Path.Combine(root, name);
            DownloadFileWithProgress(url, tgzPath, "下载 Node.js");
            ExtractTarGzWithSystemTar(tgzPath, nodeHome, "解压 Node.js");
        }

        private static bool IsMacArm64()
        {
            try
            {
                if (Environment.OSVersion.Platform != PlatformID.Unix)
                    return false;

                // Try reflection on System.Runtime.InteropServices.RuntimeInformation (if available).
                var t = Type.GetType("System.Runtime.InteropServices.RuntimeInformation, System.Runtime.InteropServices.RuntimeInformation", throwOnError: false);
                if (t == null)
                    t = Type.GetType("System.Runtime.InteropServices.RuntimeInformation", throwOnError: false);

                if (t != null)
                {
                    var p = t.GetProperty("ProcessArchitecture", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    var arch = p?.GetValue(null, null);
                    if (arch != null && string.Equals(arch.ToString(), "Arm64", StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                // Fallback: uname -m
                var psi = new ProcessStartInfo
                {
                    FileName = "/usr/bin/uname",
                    Arguments = "-m",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p2 = Process.Start(psi))
                {
                    if (p2 == null) return false;
                    var stdout = (p2.StandardOutput.ReadToEnd() ?? string.Empty).Trim();
                    p2.WaitForExit();
                    return stdout.Contains("arm64") || stdout.Contains("aarch64");
                }
            }
            catch
            {
                return false;
            }
        }

        private static void ExtractTarGzWithSystemTar(string tgzPath, string destDir, string title)
        {
            EditorUtility.DisplayProgressBar("BuildTool", $"{title}...\n{tgzPath}", 0.5f);
            Directory.CreateDirectory(destDir);

            // tar -xzf <tgz> -C <dest>
            var psi = new ProcessStartInfo
            {
                FileName = "/usr/bin/tar",
                Arguments = $"-xzf \"{tgzPath}\" -C \"{destDir}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var p = Process.Start(psi))
            {
                if (p == null) throw new Exception("启动 tar 失败。");
                var stdout = p.StandardOutput.ReadToEnd();
                var stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0)
                    throw new Exception($"tar 解压失败（exit={p.ExitCode}）。\n{stderr}\n{stdout}");
            }
        }

        private static void RunProcess(string fileName, string args, string workingDir, string title, string extraPath = null)
        {
            EditorUtility.DisplayProgressBar("BuildTool", $"{title}...\n{fileName} {args}", 0.8f);

            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                WorkingDirectory = string.IsNullOrEmpty(workingDir) ? Directory.GetCurrentDirectory() : workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(extraPath))
            {
                var old = psi.EnvironmentVariables["PATH"] ?? string.Empty;
                var sep = Path.PathSeparator.ToString();
                if (string.IsNullOrEmpty(old))
                    psi.EnvironmentVariables["PATH"] = extraPath;
                else if (!old.Split(new[] { Path.PathSeparator }, StringSplitOptions.RemoveEmptyEntries).Contains(extraPath))
                    psi.EnvironmentVariables["PATH"] = extraPath + sep + old;
            }

            using (var p = Process.Start(psi))
            {
                if (p == null) throw new Exception("启动进程失败。");
                var stdout = p.StandardOutput.ReadToEnd();
                var stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0)
                    throw new Exception($"命令执行失败（ExitCode={p.ExitCode}）\n\nSTDOUT:\n{stdout}\n\nSTDERR:\n{stderr}");
            }
        }

        private static void ApplyToSelectedConfig(string tmgCommandPathOrName)
        {
            try
            {
                // Prefer the config currently selected in BuildToolWindow.
                var activePath = BuildToolWindow.GetActiveConfigPathFromPrefs();
                BuildToolConfig config = null;
                if (!string.IsNullOrEmpty(activePath))
                    config = BuildToolConfigProvider.LoadOrNull(activePath);
                if (config == null)
                    config = BuildToolConfigProvider.LoadOrCreateDefault();
                if (config == null) return;

                config.douyinIdeCliCommand = tmgCommandPathOrName ?? "tmg";
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"写入 BuildToolConfig.douyinIdeCliCommand 失败：{ex.Message}");
            }
        }
    }
}

