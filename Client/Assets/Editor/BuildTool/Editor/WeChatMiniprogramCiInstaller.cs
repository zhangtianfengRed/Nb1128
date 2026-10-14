using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net;
using BuildTool.Core;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    internal static class WeChatMiniprogramCiInstaller
    {
        private const string NodeVersion = "v20.11.1";

        private const string NodeWinZipName = "node-v20.11.1-win-x64.zip";
        private static readonly string NodeWinZipUrl = $"https://nodejs.org/dist/{NodeVersion}/{NodeWinZipName}";

        private const string NodeMacX64TgzName = "node-v20.11.1-darwin-x64.tar.gz";
        private static readonly string NodeMacX64TgzUrl = $"https://nodejs.org/dist/{NodeVersion}/{NodeMacX64TgzName}";

        private const string NodeMacArm64TgzName = "node-v20.11.1-darwin-arm64.tar.gz";
        private static readonly string NodeMacArm64TgzUrl = $"https://nodejs.org/dist/{NodeVersion}/{NodeMacArm64TgzName}";

        [MenuItem("Tools/BuildTool/微信 安装CI(miniprogram-ci)")]
        private static async void InstallFromMenu()
        {
            try
            {
                if (!EditorUtility.DisplayDialog(
                        "BuildTool - 微信 CI 安装",
                        "将安装/配置 miniprogram-ci（用于微信小游戏自动上传）。\n\n" +
                        "优先使用系统已有的 node/npm；如果不存在，会在 UserSettings/BuildTool 下安装便携 Node.js（自带 npm），无需管理员权限。\n\n" +
                        "继续？",
                        "继续",
                        "取消"))
                    return;

                var r = await EnsureInstalledAsync(showDialogs: true);
                if (!r.ok)
                    throw new Exception(r.error);

                EditorUtility.DisplayDialog(
                    "BuildTool - 微信 CI 安装",
                    $"安装完成。\n\nnode：\n{r.nodeExe}\n\nnode_modules：\n{r.nodeModulesDir}\n\n" +
                    $"后续上传会使用私钥文件（BuildToolConfig.wechatPrivateKeyPath / -wechatPrivateKeyPath）。",
                    "OK");
            }
            catch (Exception ex)
            {
                BuildLog.Error($"WeChat miniprogram-ci install failed: {ex}");
                EditorUtility.DisplayDialog("BuildTool - 微信 CI 安装失败", ex.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        internal static bool EnsureInstalled(bool showDialogs, out string nodeExe, out string nodeModulesDir, out string error)
        {
            nodeExe = null;
            nodeModulesDir = null;
            error = string.Empty;

            try
            {
                // Prefer system node/npm if available (but still install miniprogram-ci under project UserSettings so we can control resolution).
                var hasSystemNode = TryFindInPath("node", out var existingNode);
                var hasSystemNpm = TryFindInPath("npm", out var existingNpm);

                var root = GetInstallRootAbs();
                Directory.CreateDirectory(root);

                string nodeBin;
                string npm;

                if (hasSystemNode && hasSystemNpm)
                {
                    nodeBin = existingNode;
                    npm = NormalizeWindowsCommand(existingNpm);
                }
                else
                {
                    var nodeHome = GetSharedNodeHomeAbs();
                    TryMigrateLegacyPortableNodeToShared(nodeHome, showDialogs);
                    Directory.CreateDirectory(nodeHome);

                    nodeBin = FindNodeBinary(nodeHome);
                    if (string.IsNullOrEmpty(nodeBin) || !File.Exists(nodeBin))
                    {
                        if (showDialogs && !Application.isBatchMode)
                        {
                            if (EditorUtility.DisplayCancelableProgressBar("BuildTool", "准备 Node.js...", 0.1f))
                                throw new Exception("用户取消安装。");
                        }
                        DownloadAndExtractNode(GetSharedNodeCacheRootAbs(), nodeHome, showDialogs);
                        nodeBin = FindNodeBinary(nodeHome);
                    }

                    if (string.IsNullOrEmpty(nodeBin) || !File.Exists(nodeBin))
                    {
                        error = "Node.js 安装失败：未找到 node 可执行文件。";
                        return false;
                    }

                    npm = FindNpmBinary(nodeBin);
                    if (string.IsNullOrEmpty(npm) || !File.Exists(npm))
                    {
                        error = "Node.js 安装失败：未找到 npm 可执行文件。";
                        return false;
                    }

                    npm = NormalizeWindowsCommand(npm);
                }

                var npmPrefix = Path.Combine(root, "npm-prefix");
                Directory.CreateDirectory(npmPrefix);

                var nodeModules = ResolveNpmPrefixNodeModulesDir(npmPrefix);
                var pkg = Path.Combine(nodeModules, "miniprogram-ci");
                if (Directory.Exists(pkg))
                {
                    // Even if folder exists, it may be broken (e.g. missing @babel/parser for some miniprogram-ci versions).
                    if (!EnsureMiniprogramCiReady(nodeBin, npm, npmPrefix, nodeModules, root, showDialogs, out error))
                        return false;

                    nodeExe = nodeBin;
                    nodeModulesDir = nodeModules;
                    return true;
                }

                // Install miniprogram-ci under prefix.
                var extraPath = Path.GetDirectoryName(nodeBin);
                RunNpmWithRegistryFallback(
                    npmExe: npm,
                    argsWithoutRegistry: $"install -g miniprogram-ci --prefix \"{npmPrefix}\"",
                    workingDir: root,
                    title: "安装 miniprogram-ci（npm install -g）",
                    extraPath: extraPath,
                    showDialogs: showDialogs);

                // npm --prefix behaves differently across OS:
                // - Windows: <prefix>/node_modules
                // - macOS/Linux: <prefix>/lib/node_modules
                nodeModules = ResolveNpmPrefixNodeModulesDir(npmPrefix);
                pkg = Path.Combine(nodeModules, "miniprogram-ci");
                if (!Directory.Exists(pkg))
                {
                    error = "安装完成但未找到 miniprogram-ci。\n" +
                            $"已检查：\n- {Path.Combine(npmPrefix, "node_modules")}\n- {Path.Combine(npmPrefix, "lib", "node_modules")}\n\n" +
                            "请检查 npm 输出或网络/registry。";
                    return false;
                }

                // Validate runtime deps and self-heal if needed.
                if (!EnsureMiniprogramCiReady(nodeBin, npm, npmPrefix, nodeModules, root, showDialogs, out error))
                    return false;

                nodeExe = nodeBin;
                nodeModulesDir = nodeModules;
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

        internal static async Task<(bool ok, string nodeExe, string nodeModulesDir, string error)> EnsureInstalledAsync(bool showDialogs)
        {
            string nodeExe = null;
            string nodeModulesDir = null;
            string error = string.Empty;

            try
            {
                // Prefer system node/npm if available (but still install miniprogram-ci under project UserSettings so we can control resolution).
                var hasSystemNode = TryFindInPath("node", out var existingNode);
                var hasSystemNpm = TryFindInPath("npm", out var existingNpm);

                var root = GetInstallRootAbs();
                Directory.CreateDirectory(root);

                string nodeBin;
                string npm;

                if (hasSystemNode && hasSystemNpm)
                {
                    nodeBin = existingNode;
                    npm = NormalizeWindowsCommand(existingNpm);
                }
                else
                {
                    var nodeHome = GetSharedNodeHomeAbs();
                    TryMigrateLegacyPortableNodeToShared(nodeHome, showDialogs);
                    Directory.CreateDirectory(nodeHome);

                    nodeBin = FindNodeBinary(nodeHome);
                    if (string.IsNullOrEmpty(nodeBin) || !File.Exists(nodeBin))
                    {
                        if (showDialogs && !Application.isBatchMode)
                        {
                            if (EditorUtility.DisplayCancelableProgressBar("BuildTool", "准备 Node.js...", 0.1f))
                                throw new Exception("用户取消安装。");
                        }
                        await DownloadAndExtractNodeAsync(GetSharedNodeCacheRootAbs(), nodeHome, showDialogs);
                        nodeBin = FindNodeBinary(nodeHome);
                    }

                    if (string.IsNullOrEmpty(nodeBin) || !File.Exists(nodeBin))
                    {
                        error = "Node.js 安装失败：未找到 node 可执行文件。";
                        return (false, null, null, error);
                    }

                    npm = FindNpmBinary(nodeBin);
                    if (string.IsNullOrEmpty(npm) || !File.Exists(npm))
                    {
                        error = "Node.js 安装失败：未找到 npm 可执行文件。";
                        return (false, null, null, error);
                    }

                    npm = NormalizeWindowsCommand(npm);
                }

                var npmPrefix = Path.Combine(root, "npm-prefix");
                Directory.CreateDirectory(npmPrefix);

                var nodeModules = ResolveNpmPrefixNodeModulesDir(npmPrefix);
                var pkg = Path.Combine(nodeModules, "miniprogram-ci");
                if (Directory.Exists(pkg))
                {
                    var check = await EnsureMiniprogramCiReadyAsync(nodeBin, npm, npmPrefix, nodeModules, root, showDialogs);
                    if (!check.ok)
                        return (false, null, null, check.error);

                    nodeExe = nodeBin;
                    nodeModulesDir = nodeModules;
                    return (true, nodeExe, nodeModulesDir, string.Empty);
                }

                // Install miniprogram-ci under prefix.
                var extraPath = Path.GetDirectoryName(nodeBin);
                await RunNpmWithRegistryFallbackAsync(
                    npmExe: npm,
                    argsWithoutRegistry: $"install -g miniprogram-ci --prefix \"{npmPrefix}\"",
                    workingDir: root,
                    title: "安装 miniprogram-ci（npm install -g）",
                    extraPath: extraPath,
                    showDialogs: showDialogs);

                nodeModules = ResolveNpmPrefixNodeModulesDir(npmPrefix);
                pkg = Path.Combine(nodeModules, "miniprogram-ci");
                if (!Directory.Exists(pkg))
                {
                    error = "安装完成但未找到 miniprogram-ci。\n" +
                            $"已检查：\n- {Path.Combine(npmPrefix, "node_modules")}\n- {Path.Combine(npmPrefix, "lib", "node_modules")}\n\n" +
                            "请检查 npm 输出或网络/registry。";
                    return (false, null, null, error);
                }

                var check2 = await EnsureMiniprogramCiReadyAsync(nodeBin, npm, npmPrefix, nodeModules, root, showDialogs);
                if (!check2.ok)
                    return (false, null, null, check2.error);

                nodeExe = nodeBin;
                nodeModulesDir = nodeModules;
                return (true, nodeExe, nodeModulesDir, string.Empty);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return (false, null, null, error);
            }
            finally
            {
                if (showDialogs && !Application.isBatchMode)
                    EditorUtility.ClearProgressBar();
            }
        }

        internal static string GetInstallRootAbs()
        {
            var projectRoot = Directory.GetCurrentDirectory();
            return Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "BuildTool", "WeChatCi"));
        }

        private static string GetSharedNodeHomeAbs()
        {
            try
            {
                var projectRoot = Directory.GetCurrentDirectory();
                return Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "BuildTool", "Node", NodeVersion));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string GetSharedNodeCacheRootAbs()
        {
            try
            {
                var projectRoot = Directory.GetCurrentDirectory();
                return Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "BuildTool", "Node", "_cache", NodeVersion));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void TryMigrateLegacyPortableNodeToShared(string sharedNodeHome, bool showDialogs)
        {
            try
            {
                if (string.IsNullOrEmpty(sharedNodeHome))
                    return;

                // Shared already usable -> nothing to do.
                var sharedNodeExe = FindNodeBinary(sharedNodeHome);
                if (!string.IsNullOrEmpty(sharedNodeExe) && File.Exists(sharedNodeExe))
                {
                    TryMigrateLegacyNodeArchivesToSharedCache();
                    return;
                }

                var projectRoot = Directory.GetCurrentDirectory();
                var wechatRoot = GetInstallRootAbs();
                var legacyCandidates = new[]
                {
                    Path.Combine(wechatRoot, "node"),
                    Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "BuildTool", "DouyinCli", "node")),
                };

                Directory.CreateDirectory(Path.GetDirectoryName(sharedNodeHome) ?? sharedNodeHome);

                foreach (var legacyHome in legacyCandidates)
                {
                    if (string.IsNullOrEmpty(legacyHome) || !Directory.Exists(legacyHome))
                        continue;

                    var legacyNodeExe = FindNodeBinary(legacyHome);
                    if (string.IsNullOrEmpty(legacyNodeExe) || !File.Exists(legacyNodeExe))
                        continue;

                    // If destination exists but empty, delete it first.
                    if (Directory.Exists(sharedNodeHome))
                    {
                        try
                        {
                            if (!Directory.EnumerateFileSystemEntries(sharedNodeHome).Any())
                                Directory.Delete(sharedNodeHome, true);
                            else
                                break;
                        }
                        catch
                        {
                            // If we can't inspect/delete, just stop migrating.
                            break;
                        }
                    }

                    if (Application.isBatchMode || !showDialogs)
                    {
                        BuildLog.Info("迁移已下载的 Node.js...");
                    }
                    else
                    {
                        if (EditorUtility.DisplayCancelableProgressBar("BuildTool", "迁移已下载的 Node.js...", 0.15f))
                            throw new Exception("用户取消安装。");
                    }

                    Directory.Move(legacyHome, sharedNodeHome);
                    break;
                }

                TryMigrateLegacyNodeArchivesToSharedCache();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[BuildTool] Node 迁移失败（可忽略，将自动重新下载/使用系统 Node）：{ex.Message}");
            }
            finally
            {
                if (showDialogs && !Application.isBatchMode)
                    EditorUtility.ClearProgressBar();
            }
        }

        private static void TryMigrateLegacyNodeArchivesToSharedCache()
        {
            try
            {
                var cacheRoot = GetSharedNodeCacheRootAbs();
                if (string.IsNullOrEmpty(cacheRoot))
                    return;
                Directory.CreateDirectory(cacheRoot);

                var projectRoot = Directory.GetCurrentDirectory();
                var wechatRoot = GetInstallRootAbs();
                var douyinRoot = Path.GetFullPath(Path.Combine(projectRoot, "UserSettings", "BuildTool", "DouyinCli"));

                // Move downloaded archives into shared cache (best-effort).
                TryMoveFileIfPresent(Path.Combine(wechatRoot, NodeWinZipName), Path.Combine(cacheRoot, NodeWinZipName));
                TryMoveFileIfPresent(Path.Combine(douyinRoot, NodeWinZipName), Path.Combine(cacheRoot, NodeWinZipName));
            }
            catch
            {
                // best-effort only
            }
        }

        private static void TryMoveFileIfPresent(string src, string dst)
        {
            try
            {
                if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst))
                    return;
                if (!File.Exists(src))
                    return;
                if (File.Exists(dst))
                {
                    TryDeleteFile(src);
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(dst) ?? ".");
                File.Move(src, dst);
            }
            catch
            {
                // ignore
            }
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
                    var stdoutLines = new List<string>();
                    void Push(string line)
                    {
                        if (line == null) return;
                        stdoutLines.Add(line);
                        if (stdoutLines.Count > 200) stdoutLines.RemoveAt(0);
                    }
                    p.OutputDataReceived += (_, e) => Push(e.Data);
                    p.BeginOutputReadLine();

                    const int timeoutMs = 5000;
                    if (!p.WaitForExit(timeoutMs))
                    {
                        TryKillProcessTree(p);
                        return false;
                    }
                    try { p.WaitForExit(); } catch { /* ignore */ }
                    if (p.ExitCode != 0) return false;

                    var first = stdoutLines
                        .Select(s => (s ?? string.Empty).Trim())
                        .FirstOrDefault(s => !string.IsNullOrEmpty(s));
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

            var win = Directory.GetFiles(nodeHome, "node.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (!string.IsNullOrEmpty(win)) return win;
            return Directory.GetFiles(nodeHome, "node", SearchOption.AllDirectories).FirstOrDefault();
        }

        private static string FindNpmBinary(string nodeBin)
        {
            if (string.IsNullOrEmpty(nodeBin)) return null;

            var dir = Path.GetDirectoryName(nodeBin);
            if (!string.IsNullOrEmpty(dir))
            {
                var npmCmd = Path.Combine(dir, "npm.cmd");
                if (File.Exists(npmCmd)) return npmCmd;
            }

            var binDir = dir;
            if (!string.IsNullOrEmpty(binDir))
            {
                var npm = Path.Combine(binDir, "npm");
                if (File.Exists(npm)) return npm;
            }

            return null;
        }

        private static void DownloadAndExtractNode(string root, string nodeHome, bool showDialogs)
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                var zipPath = Path.Combine(root, NodeWinZipName);
                DownloadFile(NodeWinZipUrl, zipPath, "下载 Node.js (Windows zip)");
                EnsureEmptyDirByProcess(nodeHome, root, showDialogs);
                var psArgs =
                    $"-NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -LiteralPath '{EscapeForPowershell(zipPath)}' -DestinationPath '{EscapeForPowershell(nodeHome)}' -Force\"";
                RunProcess("powershell.exe", psArgs, workingDir: root, "解压 Node.js (Expand-Archive)", extraPath: null, showDialogs: showDialogs);
                return;
            }

            var isArm = SystemInfo.processorType != null && SystemInfo.processorType.ToLowerInvariant().Contains("arm");
            var tgzName = isArm ? NodeMacArm64TgzName : NodeMacX64TgzName;
            var tgzUrl = isArm ? NodeMacArm64TgzUrl : NodeMacX64TgzUrl;
            var tgzPath = Path.Combine(root, tgzName);
            DownloadFile(tgzUrl, tgzPath, "下载 Node.js (macOS tar.gz)");

            if (Directory.Exists(nodeHome)) Directory.Delete(nodeHome, true);
            Directory.CreateDirectory(nodeHome);

            RunProcess("tar", $"-xzf \"{tgzPath}\" -C \"{nodeHome}\" --strip-components=1", nodeHome, "解压 Node.js (tar)", extraPath: null, showDialogs: false);
        }

        private static async Task DownloadAndExtractNodeAsync(string root, string nodeHome, bool showDialogs)
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                var zipPath = Path.Combine(root, NodeWinZipName);
                await DownloadFileAsync(NodeWinZipUrl, zipPath, "下载 Node.js (Windows zip)", showDialogs);
                await EnsureEmptyDirByProcessAsync(nodeHome, root, showDialogs);
                var psArgs =
                    $"-NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -LiteralPath '{EscapeForPowershell(zipPath)}' -DestinationPath '{EscapeForPowershell(nodeHome)}' -Force\"";
                await RunProcessAsync("powershell.exe", psArgs, workingDir: root, "解压 Node.js (Expand-Archive)", extraPath: null, showDialogs: showDialogs);
                return;
            }

            var isArm = SystemInfo.processorType != null && SystemInfo.processorType.ToLowerInvariant().Contains("arm");
            var tgzName = isArm ? NodeMacArm64TgzName : NodeMacX64TgzName;
            var tgzUrl = isArm ? NodeMacArm64TgzUrl : NodeMacX64TgzUrl;
            var tgzPath = Path.Combine(root, tgzName);
            await DownloadFileAsync(tgzUrl, tgzPath, "下载 Node.js (macOS tar.gz)", showDialogs);

            if (Directory.Exists(nodeHome)) Directory.Delete(nodeHome, true);
            Directory.CreateDirectory(nodeHome);

            RunProcess("tar", $"-xzf \"{tgzPath}\" -C \"{nodeHome}\" --strip-components=1", nodeHome, "解压 Node.js (tar)", extraPath: null, showDialogs: false);
        }

        private static void DownloadFile(string url, string to, string title)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to) ?? string.Empty);
            const int timeoutMs = 10 * 60 * 1000; // 10 min
            try
            {
                try
                {
                    if (File.Exists(to))
                    {
                        var len = new FileInfo(to).Length;
                        if (len > 0)
                        {
                            BuildLog.Info($"{title} cache hit: {to} ({len} bytes)");
                            return;
                        }
                    }
                }
                catch
                {
                    // ignore
                }

                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.UserAgent = "BuildTool";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var src = resp.GetResponseStream())
                using (var dst = File.Create(to))
                {
                    if (src == null)
                        throw new Exception("Empty response stream.");
                    src.CopyTo(dst);
                }
                BuildLog.Info($"{title} OK: {to}");
            }
            catch (WebException ex)
            {
                throw new Exception($"{title} failed: {ex.Message}\nurl={url}\n提示：可设置 BUILDTOOL_NPM_REGISTRY=https://registry.npmmirror.com 并检查代理/网络。");
            }
        }

        private static async Task DownloadFileAsync(string url, string to, string title, bool showDialogs)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to) ?? string.Empty);
            var canShow = showDialogs && !Application.isBatchMode;
            if (canShow)
                EditorUtility.DisplayCancelableProgressBar("BuildTool", $"{title}...\n{url}", 0.2f);

            try
            {
                if (File.Exists(to))
                {
                    var len = new FileInfo(to).Length;
                    if (len > 0)
                    {
                        BuildLog.Info($"{title} cache hit: {to} ({len} bytes)");
                        return;
                    }
                }
            }
            catch
            {
                // ignore
            }

            const int timeoutMs = 10 * 60 * 1000; // 10 min
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "BuildTool");

                int progress = 0;
                wc.DownloadProgressChanged += (_, e) =>
                {
                    try { progress = e.ProgressPercentage; } catch { /* ignore */ }
                };

                var t = wc.DownloadFileTaskAsync(new Uri(url), to);
                var startUtc = DateTime.UtcNow;
                while (!t.IsCompleted)
                {
                    if (canShow)
                    {
                        var msg = $"{title}...\n{url}\n{progress}%";
                        if (EditorUtility.DisplayCancelableProgressBar("BuildTool", msg, 0.2f + progress / 100f * 0.6f))
                        {
                            try { wc.CancelAsync(); } catch { /* ignore */ }
                            throw new Exception("用户取消安装。");
                        }
                    }

                    if ((DateTime.UtcNow - startUtc).TotalMilliseconds > timeoutMs)
                    {
                        try { wc.CancelAsync(); } catch { /* ignore */ }
                        throw new Exception($"{title} timeout after {timeoutMs / 1000}s.\nurl={url}\n提示：检查网络/代理，或更换网络环境后重试。");
                    }

                    await Task.Delay(200);
                }

                await t;
            }
            BuildLog.Info($"{title} OK: {to}");
        }

        private static void RunProcess(string fileName, string arguments, string workingDir, string progressTitle, string extraPath, bool showDialogs)
        {
            if (showDialogs && !Application.isBatchMode)
                EditorUtility.DisplayCancelableProgressBar("BuildTool", progressTitle, 0.6f);

            var isWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

            var effectiveFileName = fileName;
            var effectiveArguments = arguments;
            if (isWindows)
            {
                var ext = (Path.GetExtension(fileName) ?? string.Empty).ToLowerInvariant();
                var isDirectRunnable = ext == ".exe" || ext == ".cmd" || ext == ".bat";
                if (!isDirectRunnable)
                {
                    effectiveFileName = "cmd.exe";
                    effectiveArguments = BuildCmdExeArgs(fileName, arguments);
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = effectiveFileName,
                Arguments = effectiveArguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(extraPath))
            {
                var key = Environment.OSVersion.Platform == PlatformID.Win32NT ? "Path" : "PATH";
                var cur = psi.EnvironmentVariables[key] ?? string.Empty;
                psi.EnvironmentVariables[key] = extraPath + Path.PathSeparator + cur;
            }

            using (var p = Process.Start(psi))
            {
                if (p == null)
                    throw new Exception($"RunProcess failed: {fileName}");

                var stdoutLines = new List<string>();
                var stderrLines = new List<string>();
                void Push(List<string> list, string line)
                {
                    if (line == null) return;
                    list.Add(line);
                    if (list.Count > 500) list.RemoveAt(0);
                }

                string lastLine = string.Empty;
                void PushWithLast(List<string> list, string line)
                {
                    if (line == null) return;
                    Push(list, line);
                    lastLine = line;
                }

                p.OutputDataReceived += (_, e) => PushWithLast(stdoutLines, e.Data);
                p.ErrorDataReceived += (_, e) => PushWithLast(stderrLines, e.Data);
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                const int timeoutMs = 20 * 60 * 1000; // 20 min
                var startUtc = DateTime.UtcNow;

                while (!p.HasExited)
                {
                    if (showDialogs && !Application.isBatchMode)
                    {
                        var elapsed = DateTime.UtcNow - startUtc;
                        var msg = $"{progressTitle}\n(elapsed {elapsed:mm\\:ss})\n{(string.IsNullOrEmpty(lastLine) ? "等待进程输出..." : lastLine)}";
                        if (EditorUtility.DisplayCancelableProgressBar("BuildTool", msg, 0.8f))
                        {
                            TryKillProcessTree(p);
                            throw new Exception("用户取消安装。");
                        }
                    }

                    if ((DateTime.UtcNow - startUtc).TotalMilliseconds > timeoutMs)
                    {
                        TryKillProcessTree(p);
                        throw new Exception($"Command timeout after {timeoutMs / 1000}s: {fileName} {arguments}\n\n" +
                                            $"Last stdout:\n{Tail(stdoutLines, 80)}\n\nLast stderr:\n{Tail(stderrLines, 80)}\n\n" +
                                            $"提示：如果网络较慢/被墙，可设置环境变量 BUILDTOOL_NPM_REGISTRY=https://registry.npmmirror.com 后重试。");
                    }

                    System.Threading.Thread.Sleep(200);
                }

                if (p.ExitCode != 0)
                {
                    throw new Exception($"Command failed: {fileName} {arguments}\n\nstdout(last):\n{Tail(stdoutLines, 200)}\n\nstderr(last):\n{Tail(stderrLines, 200)}");
                }
            }
        }

        private static async Task RunProcessAsync(string fileName, string arguments, string workingDir, string progressTitle, string extraPath, bool showDialogs)
        {
            var isWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

            var effectiveFileName = fileName;
            var effectiveArguments = arguments;
            if (isWindows)
            {
                var ext = (Path.GetExtension(fileName) ?? string.Empty).ToLowerInvariant();
                var isDirectRunnable = ext == ".exe" || ext == ".cmd" || ext == ".bat";
                if (!isDirectRunnable)
                {
                    effectiveFileName = "cmd.exe";
                    effectiveArguments = BuildCmdExeArgs(fileName, arguments);
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = effectiveFileName,
                Arguments = effectiveArguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (!string.IsNullOrEmpty(extraPath))
            {
                var key = Environment.OSVersion.Platform == PlatformID.Win32NT ? "Path" : "PATH";
                var cur = psi.EnvironmentVariables[key] ?? string.Empty;
                psi.EnvironmentVariables[key] = extraPath + Path.PathSeparator + cur;
            }

            using (var p = Process.Start(psi))
            {
                if (p == null)
                    throw new Exception($"RunProcess failed: {fileName}");

                var stdoutLines = new List<string>();
                var stderrLines = new List<string>();
                string lastLine = string.Empty;
                void Push(List<string> list, string line)
                {
                    if (line == null) return;
                    list.Add(line);
                    if (list.Count > 500) list.RemoveAt(0);
                    lastLine = line;
                }

                p.OutputDataReceived += (_, e) => Push(stdoutLines, e.Data);
                p.ErrorDataReceived += (_, e) => Push(stderrLines, e.Data);
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                const int timeoutMs = 20 * 60 * 1000; // 20 min
                var startUtc = DateTime.UtcNow;

                while (!p.HasExited)
                {
                    if (showDialogs && !Application.isBatchMode)
                    {
                        var elapsed = DateTime.UtcNow - startUtc;
                        var msg = $"{progressTitle}\n(elapsed {elapsed:mm\\:ss})\n{(string.IsNullOrEmpty(lastLine) ? "等待 npm 输出..." : lastLine)}";
                        if (EditorUtility.DisplayCancelableProgressBar("BuildTool", msg, 0.8f))
                        {
                            TryKillProcessTree(p);
                            throw new Exception("用户取消安装。");
                        }
                    }

                    if ((DateTime.UtcNow - startUtc).TotalMilliseconds > timeoutMs)
                    {
                        TryKillProcessTree(p);
                        throw new Exception($"Command timeout after {timeoutMs / 1000}s: {fileName} {arguments}\n\n" +
                                            $"Last stdout:\n{Tail(stdoutLines, 80)}\n\nLast stderr:\n{Tail(stderrLines, 80)}\n\n" +
                                            $"提示：如果网络较慢/被墙，可设置环境变量 BUILDTOOL_NPM_REGISTRY=https://registry.npmmirror.com 后重试。");
                    }

                    await Task.Delay(200);
                }

                if (p.ExitCode != 0)
                {
                    throw new Exception($"Command failed: {fileName} {arguments}\n\nstdout(last):\n{Tail(stdoutLines, 200)}\n\nstderr(last):\n{Tail(stderrLines, 200)}\n\n" +
                                        $"提示：如果网络较慢/被墙，可设置环境变量 BUILDTOOL_NPM_REGISTRY=https://registry.npmmirror.com 后重试。");
                }
            }
        }

        private static string Tail(List<string> lines, int maxLines)
        {
            if (lines == null || lines.Count == 0) return string.Empty;
            var start = Math.Max(0, lines.Count - Math.Max(1, maxLines));
            var sb = new StringBuilder();
            for (var i = start; i < lines.Count; i++)
                sb.AppendLine(lines[i]);
            return sb.ToString();
        }

        private static void TryKillProcessTree(Process p)
        {
            if (p == null) return;
            try
            {
                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                {
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = $"/c taskkill /PID {p.Id} /T /F",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
                        using (var killer = Process.Start(psi))
                        {
                            if (killer != null) killer.WaitForExit(5000);
                        }
                    }
                    catch
                    {
                        // ignore and fallback
                    }
                }

                if (!p.HasExited)
                    p.Kill();
            }
            catch
            {
                // ignore
            }
        }

        private static string NormalizeWindowsCommand(string path)
        {
            try
            {
                if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                    return path;

                var p = (path ?? string.Empty).Trim().Trim('"');
                if (string.IsNullOrEmpty(p)) return p;

                var ext = Path.GetExtension(p) ?? string.Empty;
                if (!string.IsNullOrEmpty(ext))
                    return p;

                var cmd = p + ".cmd";
                if (File.Exists(cmd)) return cmd;

                var bat = p + ".bat";
                if (File.Exists(bat)) return bat;

                var exe = p + ".exe";
                if (File.Exists(exe)) return exe;

                return p;
            }
            catch
            {
                return path ?? string.Empty;
            }
        }

        private static string BuildCmdExeArgs(string cmd, string args)
        {
            var c = (cmd ?? string.Empty).Trim().Trim('"');
            var a = (args ?? string.Empty).Trim();
            return string.IsNullOrEmpty(a)
                ? $"/c \"\"{c}\"\""
                : $"/c \"\"{c}\" {a}\"\"";
        }

        private static string EscapeForPowershell(string s)
        {
            return (s ?? string.Empty).Replace("'", "''");
        }

        private static string MaybeAppendRegistryArg(string args)
        {
            var r = GetPreferredRegistryFromEnv();
            if (string.IsNullOrEmpty(r)) return args;
            return AppendRegistryArg(args, r);
        }

        private const string DefaultFallbackRegistry = "https://registry.npmmirror.com";

        private static string GetPreferredRegistryFromEnv()
        {
            return (Environment.GetEnvironmentVariable("BUILDTOOL_NPM_REGISTRY") ??
                    Environment.GetEnvironmentVariable("NPM_CONFIG_REGISTRY") ?? string.Empty).Trim().TrimEnd('/');
        }

        private static string AppendRegistryArg(string args, string registry)
        {
            if (string.IsNullOrEmpty(registry)) return args;
            if (!string.IsNullOrEmpty(args) && args.Contains("--registry")) return args;
            return $"{args} --registry \"{registry}\"";
        }

        private static string ResolveNpmPrefixNodeModulesDir(string npmPrefix)
        {
            try
            {
                if (string.IsNullOrEmpty(npmPrefix)) return string.Empty;

                var p1 = Path.Combine(npmPrefix, "node_modules");
                if (Directory.Exists(p1)) return p1;

                var p2 = Path.Combine(npmPrefix, "lib", "node_modules");
                if (Directory.Exists(p2)) return p2;

                return p1;
            }
            catch
            {
                return Path.Combine(npmPrefix ?? string.Empty, "node_modules");
            }
        }

        private static void RunNpmWithRegistryFallback(string npmExe, string argsWithoutRegistry, string workingDir, string title, string extraPath, bool showDialogs)
        {
            var configured = GetPreferredRegistryFromEnv();
            if (!string.IsNullOrEmpty(configured))
            {
                RunProcess(npmExe, AppendRegistryArg(argsWithoutRegistry, configured), workingDir: workingDir, progressTitle: title, extraPath: extraPath, showDialogs: showDialogs);
                return;
            }

            try
            {
                RunProcess(npmExe, argsWithoutRegistry, workingDir: workingDir, progressTitle: title, extraPath: extraPath, showDialogs: showDialogs);
            }
            catch (Exception ex1)
            {
                try
                {
                    RunProcess(
                        npmExe,
                        AppendRegistryArg(argsWithoutRegistry, DefaultFallbackRegistry),
                        workingDir: workingDir,
                        progressTitle: title + $"（自动切换 registry: {DefaultFallbackRegistry}）",
                        extraPath: extraPath,
                        showDialogs: showDialogs);
                }
                catch (Exception ex2)
                {
                    throw new Exception(
                        $"{title} 失败。\n\n" +
                        $"第一次（默认 registry）错误：{ex1.Message}\n\n" +
                        $"第二次（{DefaultFallbackRegistry}）错误：{ex2.Message}\n\n" +
                        $"你也可以手动设置环境变量 BUILDTOOL_NPM_REGISTRY={DefaultFallbackRegistry} 后重试。");
                }
            }
        }

        private static async Task RunNpmWithRegistryFallbackAsync(string npmExe, string argsWithoutRegistry, string workingDir, string title, string extraPath, bool showDialogs)
        {
            var configured = GetPreferredRegistryFromEnv();
            if (!string.IsNullOrEmpty(configured))
            {
                await RunProcessAsync(npmExe, AppendRegistryArg(argsWithoutRegistry, configured), workingDir: workingDir, progressTitle: title, extraPath: extraPath, showDialogs: showDialogs);
                return;
            }

            try
            {
                await RunProcessAsync(npmExe, argsWithoutRegistry, workingDir: workingDir, progressTitle: title, extraPath: extraPath, showDialogs: showDialogs);
            }
            catch (Exception ex1)
            {
                try
                {
                    await RunProcessAsync(
                        npmExe,
                        AppendRegistryArg(argsWithoutRegistry, DefaultFallbackRegistry),
                        workingDir: workingDir,
                        progressTitle: title + $"（自动切换 registry: {DefaultFallbackRegistry}）",
                        extraPath: extraPath,
                        showDialogs: showDialogs);
                }
                catch (Exception ex2)
                {
                    throw new Exception(
                        $"{title} 失败。\n\n" +
                        $"第一次（默认 registry）错误：{ex1.Message}\n\n" +
                        $"第二次（{DefaultFallbackRegistry}）错误：{ex2.Message}\n\n" +
                        $"你也可以手动设置环境变量 BUILDTOOL_NPM_REGISTRY={DefaultFallbackRegistry} 后重试。");
                }
            }
        }

        private static bool EnsureMiniprogramCiReady(
            string nodeExe,
            string npmExe,
            string npmPrefix,
            string nodeModulesDir,
            string workingDir,
            bool showDialogs,
            out string error)
        {
            error = string.Empty;

            var babelParserDir = Path.Combine(nodeModulesDir ?? string.Empty, "@babel", "parser");
            if (!Directory.Exists(babelParserDir))
            {
                try
                {
                    RunNpmWithRegistryFallback(
                        npmExe: npmExe,
                        argsWithoutRegistry: $"install -g @babel/parser --prefix \"{npmPrefix}\"",
                        workingDir: workingDir,
                        title: "修复依赖：安装 @babel/parser",
                        extraPath: Path.GetDirectoryName(nodeExe),
                        showDialogs: showDialogs);
                }
                catch (Exception ex)
                {
                    if (IsUserCancelled(ex))
                    {
                        error = ex.Message;
                        return false;
                    }
                }
            }

            var attempted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < 3; i++)
            {
                if (TryRequireMiniprogramCi(nodeExe, nodeModulesDir, out var requireError))
                    return true;

                if (TryParseMissingModule(requireError, out var missing) &&
                    IsSafeNpmPackageName(missing) &&
                    attempted.Add(missing))
                {
                    try
                    {
                        RunNpmWithRegistryFallback(
                            npmExe: npmExe,
                            argsWithoutRegistry: $"install -g {missing} --prefix \"{npmPrefix}\"",
                            workingDir: workingDir,
                            title: $"修复依赖：安装 {missing}",
                            extraPath: Path.GetDirectoryName(nodeExe),
                            showDialogs: showDialogs);
                        continue;
                    }
                    catch (Exception ex)
                    {
                        error = $"自动修复依赖失败：{missing}\n{ex.Message}\n\n原始错误：\n{requireError}";
                        return false;
                    }
                }

                error = "miniprogram-ci 无法加载（可能依赖缺失或安装损坏）。\n\n" + requireError;
                return false;
            }

            error = "miniprogram-ci 依赖修复重试次数耗尽。请检查 npm/网络环境，或删除 UserSettings/BuildTool/WeChatCi/npm-prefix 后重试安装。";
            return false;
        }

        private static async Task<(bool ok, string error)> EnsureMiniprogramCiReadyAsync(
            string nodeExe,
            string npmExe,
            string npmPrefix,
            string nodeModulesDir,
            string workingDir,
            bool showDialogs)
        {
            var error = string.Empty;

            var babelParserDir = Path.Combine(nodeModulesDir ?? string.Empty, "@babel", "parser");
            if (!Directory.Exists(babelParserDir))
            {
                try
                {
                    await RunNpmWithRegistryFallbackAsync(
                        npmExe: npmExe,
                        argsWithoutRegistry: $"install -g @babel/parser --prefix \"{npmPrefix}\"",
                        workingDir: workingDir,
                        title: "修复依赖：安装 @babel/parser",
                        extraPath: Path.GetDirectoryName(nodeExe),
                        showDialogs: showDialogs);
                }
                catch (Exception ex)
                {
                    if (IsUserCancelled(ex))
                        return (false, ex.Message);
                }
            }

            var attempted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < 3; i++)
            {
                if (TryRequireMiniprogramCi(nodeExe, nodeModulesDir, out var requireError))
                    return (true, string.Empty);

                if (TryParseMissingModule(requireError, out var missing) &&
                    IsSafeNpmPackageName(missing) &&
                    attempted.Add(missing))
                {
                    try
                    {
                        await RunNpmWithRegistryFallbackAsync(
                            npmExe: npmExe,
                            argsWithoutRegistry: $"install -g {missing} --prefix \"{npmPrefix}\"",
                            workingDir: workingDir,
                            title: $"修复依赖：安装 {missing}",
                            extraPath: Path.GetDirectoryName(nodeExe),
                            showDialogs: showDialogs);
                        continue;
                    }
                    catch (Exception ex)
                    {
                        error = $"自动修复依赖失败：{missing}\n{ex.Message}\n\n原始错误：\n{requireError}";
                        return (false, error);
                    }
                }

                error = "miniprogram-ci 无法加载（可能依赖缺失或安装损坏）。\n\n" + requireError;
                return (false, error);
            }

            error = "miniprogram-ci 依赖修复重试次数耗尽。请检查 npm/网络环境，或删除 UserSettings/BuildTool/WeChatCi/npm-prefix 后重试安装。";
            return (false, error);
        }

        private static bool IsUserCancelled(Exception ex)
        {
            var msg = ex?.Message ?? string.Empty;
            if (msg.IndexOf("用户取消", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (msg.IndexOf("cancel", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        private static bool TryRequireMiniprogramCi(string nodeExe, string nodeModulesDir, out string error)
        {
            error = string.Empty;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = nodeExe,
                    Arguments = "-e \"require('miniprogram-ci')\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                if (!string.IsNullOrEmpty(nodeModulesDir))
                    psi.EnvironmentVariables["NODE_PATH"] = nodeModulesDir;

                using (var p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        error = "启动 node 失败。";
                        return false;
                    }

                    var stdoutLines = new List<string>();
                    var stderrLines = new List<string>();
                    void Push(List<string> list, string line)
                    {
                        if (line == null) return;
                        list.Add(line);
                        if (list.Count > 200) list.RemoveAt(0);
                    }
                    p.OutputDataReceived += (_, e) => Push(stdoutLines, e.Data);
                    p.ErrorDataReceived += (_, e) => Push(stderrLines, e.Data);
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();

                    const int timeoutMs = 20 * 1000; // 20s should be enough for a simple require()
                    if (!p.WaitForExit(timeoutMs))
                    {
                        TryKillProcessTree(p);
                        error = $"node require timeout after {timeoutMs / 1000}s";
                        return false;
                    }
                    try { p.WaitForExit(); } catch { /* ignore */ }
                    if (p.ExitCode == 0) return true;

                    var stderr = Tail(stderrLines, 200);
                    var stdout = Tail(stdoutLines, 200);
                    error = string.IsNullOrWhiteSpace(stderr) ? (stdout ?? string.Empty).Trim() : stderr.Trim();
                    if (string.IsNullOrWhiteSpace(error))
                        error = $"node require failed (exit={p.ExitCode})";
                    return false;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void EnsureEmptyDirByProcess(string dir, string workingDir, bool showDialogs)
        {
            if (string.IsNullOrEmpty(dir)) return;
            try
            {
                var psArgs =
                    $"-NoProfile -ExecutionPolicy Bypass -Command \"if (Test-Path -LiteralPath '{EscapeForPowershell(dir)}') {{ Remove-Item -LiteralPath '{EscapeForPowershell(dir)}' -Recurse -Force -ErrorAction SilentlyContinue }}; New-Item -ItemType Directory -Path '{EscapeForPowershell(dir)}' -Force | Out-Null\"";
                RunProcess("powershell.exe", psArgs, workingDir: workingDir, "准备目录", extraPath: null, showDialogs: showDialogs);
            }
            catch
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
            }
        }

        private static async Task EnsureEmptyDirByProcessAsync(string dir, string workingDir, bool showDialogs)
        {
            if (string.IsNullOrEmpty(dir)) return;
            try
            {
                var psArgs =
                    $"-NoProfile -ExecutionPolicy Bypass -Command \"if (Test-Path -LiteralPath '{EscapeForPowershell(dir)}') {{ Remove-Item -LiteralPath '{EscapeForPowershell(dir)}' -Recurse -Force -ErrorAction SilentlyContinue }}; New-Item -ItemType Directory -Path '{EscapeForPowershell(dir)}' -Force | Out-Null\"";
                await RunProcessAsync("powershell.exe", psArgs, workingDir: workingDir, "准备目录", extraPath: null, showDialogs: showDialogs);
            }
            catch
            {
                await Task.Run(() =>
                {
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                    Directory.CreateDirectory(dir);
                });
            }
        }

        private static bool TryParseMissingModule(string requireError, out string missing)
        {
            missing = null;
            var s = requireError ?? string.Empty;

            const string m1 = "Cannot find module '";
            const string m2 = "Cannot find module \"";

            var i = s.IndexOf(m1, StringComparison.OrdinalIgnoreCase);
            var quote = '\'';
            var markerLen = m1.Length;
            if (i < 0)
            {
                i = s.IndexOf(m2, StringComparison.OrdinalIgnoreCase);
                quote = '"';
                markerLen = m2.Length;
            }

            if (i < 0) return false;
            var start = i + markerLen;
            var end = s.IndexOf(quote, start);
            if (end <= start) return false;

            missing = s.Substring(start, end - start).Trim();
            return !string.IsNullOrEmpty(missing);
        }

        private static bool IsSafeNpmPackageName(string name)
        {
            var n = (name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(n)) return false;
            if (n.Contains("\\") || n.Contains(":")) return false;
            if (n.Contains(" ") || n.Contains("\r") || n.Contains("\n") || n.Contains("\t")) return false;
            if (n.StartsWith(".") || n.StartsWith("/")) return false;

            if (n.StartsWith("@"))
            {
                var slash = n.IndexOf("/", StringComparison.Ordinal);
                if (slash <= 1) return false;
                if (n.IndexOf("/", slash + 1, StringComparison.Ordinal) >= 0) return false;
                return true;
            }

            return n.IndexOf("/", StringComparison.Ordinal) < 0;
        }
    }
}

