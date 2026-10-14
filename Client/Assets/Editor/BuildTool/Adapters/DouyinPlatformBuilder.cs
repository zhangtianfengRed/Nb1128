using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BuildTool.Addressables;
using BuildTool.Core;
using BuildTool.Editor;
#if DOUYIN_MINIGAME
using TTSDK.Tool;
#endif
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Diagnostics;

namespace BuildTool.Adapters
{
    internal sealed class DouyinPlatformBuilder : IPlatformBuilder
    {
        public string Name => "Douyin";

        private const string StarkSettingAssetPath = "Assets/Editor/StarkBuilderSetting.asset";

        public bool SetupDefines(BuildContext context)
        {
            var changedWebgl = DefineSymbols.SetForBuildTargetGroup(
                BuildTargetGroup.WebGL,
                add: new[] { "DOUYIN_MINIGAME" },
                remove: new[] { "WECHAT_MINIGAME", "WEIXINMINIGAME" },
                out var beforeWebgl,
                out var afterWebgl);

            // Editor scripts compilation may still use Standalone group defines depending on project state / initial import.
            // To make CI robust across fresh projects, also set the symbol for Standalone.
            var changedStandalone = DefineSymbols.SetForBuildTargetGroup(
                BuildTargetGroup.Standalone,
                add: new[] { "DOUYIN_MINIGAME" },
                remove: new[] { "WECHAT_MINIGAME", "WEIXINMINIGAME" },
                out var beforeStandalone,
                out var afterStandalone);

            context.Meta["defines.webgl.before"] = beforeWebgl ?? string.Empty;
            context.Meta["defines.webgl.after"] = afterWebgl ?? string.Empty;
            context.Meta["defines.webgl.changed"] = changedWebgl.ToString();
            context.Meta["defines.standalone.before"] = beforeStandalone ?? string.Empty;
            context.Meta["defines.standalone.after"] = afterStandalone ?? string.Empty;
            context.Meta["defines.standalone.changed"] = changedStandalone.ToString();

            return changedWebgl || changedStandalone;
        }

        public BuildErrorCode BuildPlayer(BuildContext context)
        {
            var douyinBuildDir = ResolveDouyinProjectDir(context);
            TryCleanDouyinOutputDir(context, douyinBuildDir);
            Directory.CreateDirectory(douyinBuildDir);
            BuildLog.Info($"Douyin build output dir: {douyinBuildDir}");


#if DOUYIN_MINIGAME
            // IMPORTANT:
            // Apply Addressables RemoteLoadPath override BEFORE syncing Stark settings / generating the mini-game project,
            // so the generated StreamingAssets/aa catalog points to the correct versioned CDN (e.g. v0.0.17, not v0.0.2).
            TemporaryAddressablesRemoteOverride addrOverride = null;
            Application.LogCallback logCb = null;
            var capturedErrors = new List<string>(32);
            System.Threading.Thread heartbeatThread = null;
            System.Threading.Thread watchdogThread = null;
            var stopSignal = new System.Threading.CancellationTokenSource();
            try
            {
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                if (settings != null && !string.IsNullOrEmpty((context.Config.cdnBaseUrl ?? string.Empty).Trim()))
                    addrOverride = TemporaryAddressablesRemoteOverride.Apply(context, settings);

                TrySyncStarkCdnSettings(context, douyinBuildDir);

                // Headless CI: emit a heartbeat so Jenkins doesn't look "stuck".
                // Also provide an optional watchdog to fail-fast if TTSDK build hangs forever.
                // -douyinBuildHeartbeatSeconds  (default 60 in batchmode, 0 disables)
                // -douyinBuildWatchdogSeconds   (default 0/off; if >0, kill the Unity process after timeout)
                var heartbeatSec = 0;
                var watchdogSec = 0;
                try
                {
                    heartbeatSec = context.Args.GetInt("douyinBuildHeartbeatSeconds", Application.isBatchMode ? 60 : 0);
                    watchdogSec = context.Args.GetInt("douyinBuildWatchdogSeconds", 0);
                }
                catch
                {
                    // ignore
                }

                if (heartbeatSec > 0)
                {
                    heartbeatThread = new System.Threading.Thread(() =>
                    {
                        try
                        {
                            var startUtc = DateTime.UtcNow;
                            while (!stopSignal.IsCancellationRequested)
                            {
                                System.Threading.Thread.Sleep(TimeSpan.FromSeconds(heartbeatSec));
                                if (stopSignal.IsCancellationRequested) break;
                                var elapsed = DateTime.UtcNow - startUtc;
                                BuildLog.Info($"Douyin build heartbeat: TTSDK build still running... elapsed={elapsed:hh\\:mm\\:ss}");
                            }
                        }
                        catch { /* ignore */ }
                    })
                    { IsBackground = true };
                    heartbeatThread.Start();
                }

                if (watchdogSec > 0)
                {
                    watchdogThread = new System.Threading.Thread(() =>
                    {
                        try
                        {
                            var startUtc = DateTime.UtcNow;
                            while (!stopSignal.IsCancellationRequested)
                            {
                                System.Threading.Thread.Sleep(TimeSpan.FromSeconds(1));
                                if (stopSignal.IsCancellationRequested) return;
                                if ((DateTime.UtcNow - startUtc).TotalSeconds >= watchdogSec)
                                {
                                    // Hard exit to prevent CI from hanging indefinitely.
                                    BuildLog.Error($"Douyin build watchdog timeout after {watchdogSec}s. Killing Unity process.");
                                    try { Process.GetCurrentProcess().Kill(); } catch { /* ignore */ }
                                    return;
                                }
                            }
                        }
                        catch { /* ignore */ }
                    })
                    { IsBackground = true };
                    watchdogThread.Start();
                }

                // Capture error logs during TTSDK build to help CI diagnose "empty path" failures.
                logCb = (condition, stackTrace, type) =>
                {
                    if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                    {
                        try
                        {
                            var msg = $"[{type}] {condition}";
                            if (!string.IsNullOrEmpty(stackTrace))
                                msg += "\n" + stackTrace;
                            capturedErrors.Add(msg);
                            if (capturedErrors.Count > 20)
                                capturedErrors.RemoveAt(0);
                        }
                        catch
                        {
                            // ignore
                        }
                    }
                };
                Application.logMessageReceived += logCb;

                // Use TTSDK build tool interface:
                // public static async Task<string> Build(Framework framework, bool confirm = false)
                // Run synchronously here to fit the build pipeline.
                string resPath;
                try
                {
                    resPath = TTSDK.Tool.API.BuildManager.Build(Framework.Wasm, confirm: false).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    context.Meta["platform.playerBuild.error"] = $"Douyin StarkBuilder.Build threw exception: {ex.Message}";
                    context.Meta["platform.playerBuild.exception"] = Truncate(ex.ToString(), 8000);
                    BuildLog.Error(context.Meta["platform.playerBuild.error"]);
                    return BuildErrorCode.PlayerBuildFailed;
                }
                if (string.IsNullOrEmpty(resPath))
                {
                    // Some TTSDK versions may return empty path even if output was generated.
                    // Try best-effort sniffing under the specified output dir first.
                    var maybe = TryResolveTtMinigameRoot(douyinBuildDir) ?? (Directory.Exists(douyinBuildDir) ? douyinBuildDir : null);
                    if (!string.IsNullOrEmpty(maybe) && Directory.Exists(maybe))
                    {
                        context.Meta["platform.playerBuild.pathFallback"] = "true";
                        context.Meta["platform.playerBuild.pathFallbackDir"] = maybe;
                        BuildLog.Warn($"Douyin StarkBuilder.Build returned empty path, but output detected at: {maybe} (fallback)");
                        resPath = maybe;
                    }
                    else
                    {
                        context.Meta["platform.playerBuild.error"] = "Douyin StarkBuilder.Build returned empty path.";
                        if (capturedErrors.Count > 0)
                            context.Meta["platform.playerBuild.capturedErrors"] = Truncate(string.Join("\n\n", capturedErrors), 8000);
                        BuildLog.Error(context.Meta["platform.playerBuild.error"]);
                        return BuildErrorCode.PlayerBuildFailed;
                    }
                }

                var finalDir = EnsureProjectAtSpecifiedDir(resPath, douyinBuildDir);
                // Ensure generated tt-minigame/project.config.json uses the desired appId (avoid manual edits before upload).
                TryEnsureDouyinProjectAppId(context, finalDir);
                context.Meta["platform.projectPath"] = finalDir;
                context.Meta["platform.projectType"] = "Douyin";
                BuildLog.Info($"Douyin project created: {finalDir}");
                return BuildErrorCode.Succeeded;
            }
            finally
            {
                try { stopSignal.Cancel(); } catch { /* ignore */ }
                if (logCb != null)
                    Application.logMessageReceived -= logCb;
                addrOverride?.Restore();
            }
#else
            context.Meta["platform.playerBuild.error"] =
                "Douyin build requires define DOUYIN_MINIGAME, but it is not active in current script compilation. " +
                "This commonly happens on fresh projects / after changing defines. Please restart Unity or rerun the build once (RequiresRestart).";
            BuildLog.Error(context.Meta["platform.playerBuild.error"]);
            return BuildErrorCode.RequiresRestart;
#endif
        }

        public BuildErrorCode PostProcess(BuildContext context)
        {
            // Conversion is done in BuildPlayer via StarkSDK. Keep as no-op to avoid double conversion.
            return BuildErrorCode.Succeeded;
        }

        public BuildErrorCode Upload(BuildContext context)
        {
            try
            {
                var cmd = (context.Config.douyinIdeCliCommand ?? "tmg").Trim();
                if (string.IsNullOrEmpty(cmd)) cmd = "tmg";
                cmd = ResolveTmgCommand(cmd);
                if (string.IsNullOrEmpty(cmd))
                {
                    BuildLog.Error("Douyin upload failed: 未找到 tmg（tt-minigame-ide-cli）。请先执行 Tools/BuildTool/抖音 安装IDE CLI(tmg)，或手动安装 npm 包：npm install -g tt-minigame-ide-cli");
                    return BuildErrorCode.DeployFailed;
                }

                var projectPath = ResolveDouyinProjectRoot(context);
                if (string.IsNullOrEmpty(projectPath) || !Directory.Exists(projectPath))
                {
                    BuildLog.Error($"Douyin upload failed: projectPath not found. path='{projectPath}'");
                    return BuildErrorCode.DeployFailed;
                }

                var version = (context.BuildVersion ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(version)) version = "0.0.0";
                var changelog = (context.Config.buildDesc ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(changelog)) changelog = $"BuildTool upload {version}";

                // Ensure output dir exists (Deploy-only runs without Init).
                if (!string.IsNullOrEmpty(context.OutputRootAbs))
                    Directory.CreateDirectory(context.OutputRootAbs);

                var qrPath = Path.Combine(context.OutputRootAbs, $"douyin_upload_qrcode_{version}.png");
                var channel = (context.Config.douyinUploadChannel ?? string.Empty).Trim();

                // Log appid for troubleshooting (most common reason: uploading to another app).
                TryReadDouyinAppId(projectPath, out var appIdInProject);
                if (!string.IsNullOrEmpty(appIdInProject))
                    BuildLog.Info($"Douyin tmg project appid: {appIdInProject}");

                // Optional auto-login via env vars (CI).
                // - DOUYIN_TMG_EMAIL / DOUYIN_TMG_PASSWORD
                // - DOUYIN_TMG_PROXY (optional)
                var email = Environment.GetEnvironmentVariable("DOUYIN_TMG_EMAIL");
                var password = Environment.GetEnvironmentVariable("DOUYIN_TMG_PASSWORD");
                var proxy = Environment.GetEnvironmentVariable("DOUYIN_TMG_PROXY");
                if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(password))
                {
                    var loginArgs = $"login-e \"{EscapeArg(email)}\" \"{EscapeArg(password)}\"";
                    if (!string.IsNullOrEmpty(proxy))
                        loginArgs += $" -p \"{EscapeArg(proxy)}\"";

                    BuildLog.Info($"Douyin tmg login-e ... (email={email})");
                    context.Meta["douyin.tmg.login.commandMasked"] =
                        $"login-e \"{email}\" \"{MaskSecret(password)}\"" + (string.IsNullOrEmpty(proxy) ? "" : $" -p \"{proxy}\"");
                    if (!RunCli(cmd, loginArgs, out var loginCode, out var loginStdout, out var loginStderr))
                        return BuildErrorCode.DeployFailed;
                    context.Meta["douyin.tmg.login.exitCode"] = loginCode.ToString();
                    context.Meta["douyin.tmg.login.stdout"] = Truncate(loginStdout, 4000);
                    context.Meta["douyin.tmg.login.stderr"] = Truncate(loginStderr, 4000);
                    context.Meta["douyin.tmg.login.password.len"] = (password ?? string.Empty).Length.ToString();
                    context.Meta["douyin.tmg.login.password.hasPercent"] = ((password ?? string.Empty).Contains("%")).ToString();
                    if (!string.IsNullOrWhiteSpace(loginStdout))
                        BuildLog.Info($"Douyin tmg login-e stdout:\n{loginStdout}");
                    if (!string.IsNullOrWhiteSpace(loginStderr))
                        BuildLog.Warn($"Douyin tmg login-e stderr:\n{loginStderr}");
                    if (loginCode != 0)
                    {
                        BuildLog.Error($"Douyin tmg login-e failed. code={loginCode} email={email} passwordLen={(password ?? string.Empty).Length} hasPercent={(password ?? string.Empty).Contains("%")}\n{loginStdout}\n{loginStderr}");
                        return BuildErrorCode.DeployFailed;
                    }
                }

                var uploadArgs = $"upload \"{EscapeArg(projectPath)}\" -v {EscapeArg(version)} -c \"{EscapeArg(changelog)}\" -o \"{EscapeArg(qrPath)}\"";
                if (!string.IsNullOrEmpty(proxy))
                    uploadArgs += $" -p \"{EscapeArg(proxy)}\"";
                if (!string.IsNullOrEmpty(channel))
                    uploadArgs += $" --channel {EscapeArg(channel)}";

                BuildLog.Info($"Douyin tmg upload: project='{projectPath}' version={version} channel='{channel}' qrcode='{qrPath}'");
                if (!RunCli(cmd, uploadArgs, out var code, out var stdout, out var stderr))
                    return BuildErrorCode.DeployFailed;
                context.Meta["douyin.tmg.upload.exitCode"] = code.ToString();
                if (!string.IsNullOrWhiteSpace(stdout))
                    BuildLog.Info($"Douyin tmg upload stdout:\n{stdout}");
                if (!string.IsNullOrWhiteSpace(stderr))
                    BuildLog.Warn($"Douyin tmg upload stderr:\n{stderr}");

                context.Meta["douyin.tmg.projectPath"] = projectPath;
                context.Meta["douyin.tmg.appid"] = appIdInProject ?? string.Empty;
                context.Meta["douyin.tmg.version"] = version;
                context.Meta["douyin.tmg.channel"] = channel;
                context.Meta["douyin.tmg.qrcodePath"] = qrPath;
                context.Meta["douyin.tmg.stdout"] = Truncate(stdout, 4000);
                context.Meta["douyin.tmg.stderr"] = Truncate(stderr, 4000);
                context.Meta["douyin.tmg.shortUrl"] = TryParseJsonString(stdout, "shortUrl") ?? string.Empty;
                context.Meta["douyin.tmg.originSchema"] = TryParseJsonString(stdout, "originSchema") ?? string.Empty;

                // Some tmg versions may print errors but still exit 0. Treat known error hints as failure.
                var combined = (stdout ?? string.Empty) + "\n" + (stderr ?? string.Empty);
                var hasCookieError = ContainsCookieError(combined);
                var hasErrorHint = ContainsErrorHint(combined);

                if (code != 0 || hasCookieError || hasErrorHint)
                {
                    // Do NOT retry login here: the platform may enforce rate limits.
                    // Fail fast and ask user/CI to ensure a valid session.
                    if (hasCookieError)
                        BuildLog.Error($"Douyin tmg upload failed: cookie/session invalid. 请重新登录后再上传。\ncode={code}\n{stdout}\n{stderr}");
                    else
                        BuildLog.Error($"Douyin tmg upload failed. code={code}\n{stdout}\n{stderr}");
                    return BuildErrorCode.DeployFailed;
                }

                // Best-effort: ensure qrcode file exists (common pain point).
                if (!string.IsNullOrEmpty(qrPath) && !File.Exists(qrPath))
                {
                    BuildLog.Warn($"Douyin tmg upload OK but qrcode file not found: '{qrPath}'. " +
                                  $"tmg output:\n{stdout}\n{stderr}");
                }
                else
                {
                    BuildLog.Info($"Douyin tmg upload OK. qrcode='{qrPath}'");
                }
                return BuildErrorCode.Succeeded;
            }
            catch (Exception ex)
            {
                BuildLog.Error($"Douyin upload failed: {ex.Message}");
                return BuildErrorCode.DeployFailed;
            }
        }

        internal static string ResolveTmgCommand(string configured)
        {
            var cmd = (configured ?? string.Empty).Trim().Trim('"');
            if (string.IsNullOrEmpty(cmd)) cmd = "tmg";

            // Absolute/relative path specified by user.
            if (cmd.Contains("\\") || cmd.Contains("/") || cmd.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || cmd.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                var p = cmd;
                if (File.Exists(p))
                {
                    // On Windows, user may point to the npm-generated "tmg" (a sh script for Git Bash):
                    //   UserSettings/.../npm-prefix/tmg
                    // That file is NOT runnable via cmd.exe. Prefer sibling tmg.cmd / tmg.ps1 / node+bin/tmg.js instead.
                    if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                    {
                        try
                        {
                            var ext = Path.GetExtension(p) ?? string.Empty;
                            if (string.IsNullOrEmpty(ext))
                            {
                                var firstLine = ReadFirstLine(p);
                                if (!string.IsNullOrEmpty(firstLine) && firstLine.StartsWith("#!/bin/sh", StringComparison.OrdinalIgnoreCase))
                                {
                                    var dir = Path.GetDirectoryName(p) ?? string.Empty;
                                    var cmdPath = Path.Combine(dir, "tmg.cmd");
                                    if (File.Exists(cmdPath)) return cmdPath;
                                    var ps1Path = Path.Combine(dir, "tmg.ps1");
                                    if (File.Exists(ps1Path)) return ps1Path;

                                    // fallback: if we have portable node + tmg.js we can still run via node (RunCli ignores cmd).
                                    if (TryResolvePortableTmgNodeEntrypoint(out _, out _))
                                        return p;

                                    // Not runnable on Windows without cmd/ps1/node.
                                    return null;
                                }
                            }
                        }
                        catch
                        {
                            // ignore
                        }
                    }

                    return p;
                }
                try
                {
                    var full = Path.GetFullPath(p);
                    if (File.Exists(full)) return full;
                }
                catch { /* ignore */ }
            }

            // Try PATH (where).
            var fromPath = TryWhere(cmd);
            if (!string.IsNullOrEmpty(fromPath)) return fromPath;

            // Fallback to our project-local installer location.
            var local = TryFindLocalInstalledTmgCmd();
            if (!string.IsNullOrEmpty(local)) return local;

            // Not found.
            return null;
        }

        internal static string TryWhere(string exeName)
        {
            try
            {
                var isWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;
                var psi = new ProcessStartInfo
                {
                    FileName = isWindows ? "cmd.exe" : "/usr/bin/which",
                    Arguments = isWindows ? $"/c where {exeName}" : exeName,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var p = Process.Start(psi))
                {
                    if (p == null) return null;
                    var stdout = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode != 0) return null;
                    var first = (stdout ?? string.Empty)
                        .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .FirstOrDefault();
                    return string.IsNullOrEmpty(first) ? null : first;
                }
            }
            catch
            {
                return null;
            }
        }

        internal static string TryFindLocalInstalledTmgCmd()
        {
            try
            {
                // Same location as DouyinIdeCliInstaller: UserSettings/BuildTool/DouyinCli/npm-prefix/...
                var root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "UserSettings", "BuildTool", "DouyinCli", "npm-prefix"));
                if (!Directory.Exists(root)) return null;

                // Windows
                var p1 = Path.Combine(root, "tmg.cmd");
                if (File.Exists(p1)) return p1;
                var p1ps = Path.Combine(root, "tmg.ps1");
                if (File.Exists(p1ps)) return p1ps;

                // macOS/Linux (npm creates a 'tmg' shell script)
                var p1sh = Path.Combine(root, "tmg");
                if (File.Exists(p1sh)) return p1sh;

                var bin = Path.Combine(root, "bin");
                if (Directory.Exists(bin))
                {
                    var tmg = Path.Combine(bin, "tmg");
                    if (File.Exists(tmg)) return tmg;
                }

                var p2 = Path.Combine(root, "node_modules", ".bin");
                if (Directory.Exists(p2))
                {
                    var cmd = Path.Combine(p2, "tmg.cmd");
                    if (File.Exists(cmd)) return cmd;
                    var tmg = Path.Combine(p2, "tmg");
                    if (File.Exists(tmg)) return tmg;
                }

                // Fallback search.
                var all = Directory.GetFiles(root, "tmg*", SearchOption.AllDirectories);
                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                    return all.FirstOrDefault(f => f.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase)) ?? all.FirstOrDefault();
                return all.FirstOrDefault(f => Path.GetFileName(f) == "tmg") ?? all.FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }

        private static void TryReadDouyinAppId(string ttMinigameRoot, out string appid)
        {
            appid = null;
            try
            {
                if (string.IsNullOrEmpty(ttMinigameRoot)) return;
                var cfg = Path.Combine(ttMinigameRoot, "project.config.json");
                if (!File.Exists(cfg)) return;
                var json = File.ReadAllText(cfg, Encoding.UTF8);
                if (string.IsNullOrEmpty(json)) return;

                // Lightweight parse to avoid JSON deps: find "appid":"..."
                const string key = "\"appid\"";
                var i = json.IndexOf(key, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return;
                var colon = json.IndexOf(':', i);
                if (colon < 0) return;
                var q1 = json.IndexOf('"', colon + 1);
                if (q1 < 0) return;
                var q2 = json.IndexOf('"', q1 + 1);
                if (q2 < 0) return;
                var val = json.Substring(q1 + 1, q2 - q1 - 1).Trim();
                if (!string.IsNullOrEmpty(val))
                    appid = val;
            }
            catch
            {
                // ignore
            }
        }

        private static void TryEnsureDouyinProjectAppId(BuildContext context, string projectDir)
        {
            try
            {
                var desired = (context?.Config?.appId ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(projectDir)) return;

                var ttRoot = TryResolveTtMinigameRoot(projectDir);
                if (string.IsNullOrEmpty(ttRoot)) return;

                var cfg = Path.Combine(ttRoot, "project.config.json");
                if (!File.Exists(cfg)) return;

                TryReadDouyinAppId(ttRoot, out var current);
                context.Meta["douyin.project.appid.before"] = current ?? string.Empty;

                if (string.IsNullOrEmpty(desired))
                {
                    if (!string.IsNullOrEmpty(current))
                        BuildLog.Warn($"Douyin appId not specified in BuildToolConfig.appId; keep generated appid='{current}'.");
                    else
                        BuildLog.Warn("Douyin appId not specified in BuildToolConfig.appId; and generated project.config.json has no appid.");
                    return;
                }

                if (string.Equals(current, desired, StringComparison.OrdinalIgnoreCase))
                {
                    context.Meta["douyin.project.appid.after"] = desired;
                    return;
                }

                var json = File.ReadAllText(cfg, Encoding.UTF8);
                if (string.IsNullOrEmpty(json)) return;

                // Replace "appid": "xxx"
                var replaced = Regex.Replace(
                    json,
                    "\"appid\"\\s*:\\s*\"[^\"]*\"",
                    $"\"appid\": \"{desired}\"",
                    RegexOptions.IgnoreCase);

                if (string.Equals(replaced, json, StringComparison.Ordinal))
                {
                    // If appid field not found, insert near beginning.
                    var idx = json.IndexOf('{');
                    if (idx >= 0)
                        replaced = json.Insert(idx + 1, $"\n  \"appid\": \"{desired}\",");
                }

                File.WriteAllText(cfg, replaced, Encoding.UTF8);
                context.Meta["douyin.project.appid.after"] = desired;
                BuildLog.Info($"Douyin project appid updated: '{current}' -> '{desired}' ({cfg})");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Ensure Douyin appid failed: {ex.Message}");
            }
        }

        private static string Truncate(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            if (s.Length <= maxLen) return s;
            return s.Substring(0, maxLen) + "\n...(truncated)";
        }

        private static string MaskSecret(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            if (s.Length <= 2) return "**";
            if (s.Length <= 6) return s.Substring(0, 1) + "***" + s.Substring(s.Length - 1, 1);
            return s.Substring(0, 2) + "***" + s.Substring(s.Length - 2, 2);
        }

        private static string TryParseJsonString(string text, string key)
        {
            try
            {
                if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(key)) return null;
                var m = Regex.Match(text, $"\"{Regex.Escape(key)}\"\\s*:\\s*\"(?<v>[^\"]+)\"", RegexOptions.IgnoreCase);
                return m.Success ? m.Groups["v"].Value : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool ContainsCookieError(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            // Typical messages:
            // - 检测到本地无 Cookie，请重新登录
            // - No cookie / cookie not found
            var t = text.ToLowerInvariant();
            return t.Contains("无 cookie") || t.Contains("无cookie") || t.Contains("no cookie") || t.Contains("cookie") && t.Contains("登录");
        }

        private static bool ContainsErrorHint(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            var t = text.ToLowerInvariant();
            // Keep it conservative to avoid false positives.
            if (t.Contains("检测到本地无 cookie") || t.Contains("检测到本地无cookie")) return true;
            if (t.Contains("请重新登录")) return true;
            if (t.Contains("login") && t.Contains("failed")) return true;
            if (t.Contains("upload") && t.Contains("failed")) return true;
            if (t.Contains("[error]") || t.Contains(" error:") || t.Contains("\nerror")) return true;
            return false;
        }

        private static string ResolveDouyinProjectRoot(BuildContext context)
        {
            // Prefer path recorded by build.
            if (context.Meta != null &&
                context.Meta.TryGetValue("platform.projectPath", out var p) &&
                !string.IsNullOrEmpty(p))
            {
                var root = TryResolveTtMinigameRoot(p);
                if (!string.IsNullOrEmpty(root))
                    return root;
                return p;
            }

            // Fallback: use configured output dir.
            var cfg = (context.Config.douyinProjectOutputDir ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(cfg))
                return TryResolveTtMinigameRoot(cfg) ?? cfg;

            return null;
        }

        private static string TryResolveTtMinigameRoot(string projectDir)
        {
            if (string.IsNullOrEmpty(projectDir)) return null;
            var p = Path.GetFullPath(projectDir);

            var sub = Path.Combine(p, "tt-minigame");
            if (Directory.Exists(sub) && File.Exists(Path.Combine(sub, "project.config.json")) && File.Exists(Path.Combine(sub, "game.json")))
                return sub;

            // Fallback: allow passing the tt-minigame root directly.
            if (File.Exists(Path.Combine(p, "project.config.json")) && File.Exists(Path.Combine(p, "game.json")))
                return p;

            return null;
        }

        private static bool RunCli(string cmd, string args, out int exitCode, out string stdout, out string stderr)
        {
            stdout = string.Empty;
            stderr = string.Empty;
            exitCode = -1;

            var isWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

            // Prefer running tt-minigame-ide-cli via portable node (no shell quoting/expansion issues).
            // This is especially important for passwords containing special chars like %, &, ^, |, etc.
            if (TryResolvePortableTmgNodeEntrypoint(out var nodeExe, out var cliJs))
            {
                var fileName = nodeExe;
                var arguments = $"\"{cliJs}\" {args}";
                return RunProcess(fileName, arguments, out exitCode, out stdout, out stderr);
            }

            // Fallback: Windows via cmd.exe to run tmg.cmd from PATH or an absolute tmg.cmd.
            var fallbackFileName = isWindows ? "cmd.exe" : cmd;
            var fallbackArguments = isWindows
                ? BuildCmdExeArgs(cmd, args)
                : args;

            return RunProcess(fallbackFileName, fallbackArguments, out exitCode, out stdout, out stderr);
        }

        private static bool RunProcess(string fileName, string arguments, out int exitCode, out string stdout, out string stderr)
        {
            stdout = string.Empty;
            stderr = string.Empty;
            exitCode = -1;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var p = Process.Start(psi))
                {
                    if (p == null) return false;
                    stdout = p.StandardOutput.ReadToEnd();
                    stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                    return true;
                }
            }
            catch (Exception ex)
            {
                // Do NOT log arguments here (may contain secrets like passwords).
                BuildLog.Error($"Run process failed: file='{fileName}' err={ex.Message}");
                return false;
            }
        }

        private static bool TryResolvePortableTmgNodeEntrypoint(out string nodeExe, out string cliJs)
        {
            nodeExe = null;
            cliJs = null;
            try
            {
                var projectRoot = Directory.GetCurrentDirectory();
                var baseRoot = Path.Combine(projectRoot, "UserSettings", "BuildTool", "DouyinCli");
                if (!Directory.Exists(baseRoot)) return false;

                // node under .../node/...
                var nodeRoot = Path.Combine(baseRoot, "node");
                if (Directory.Exists(nodeRoot))
                {
                    nodeExe = Directory.GetFiles(nodeRoot, "node.exe", SearchOption.AllDirectories).FirstOrDefault();
                    if (string.IsNullOrEmpty(nodeExe))
                        nodeExe = Directory.GetFiles(nodeRoot, "node", SearchOption.AllDirectories).FirstOrDefault();
                }
                if (string.IsNullOrEmpty(nodeExe) || !File.Exists(nodeExe))
                    return false;

                // tt-minigame-ide-cli location differs:
                // - Windows (npm.cmd --prefix): <prefix>/node_modules/tt-minigame-ide-cli
                // - macOS/Linux (npm --prefix): <prefix>/lib/node_modules/tt-minigame-ide-cli
                var npmPrefix = Path.Combine(baseRoot, "npm-prefix");
                var pkgRoot = Path.Combine(npmPrefix, "node_modules", "tt-minigame-ide-cli");
                if (!Directory.Exists(pkgRoot))
                    pkgRoot = Path.Combine(npmPrefix, "lib", "node_modules", "tt-minigame-ide-cli");
                if (!Directory.Exists(pkgRoot))
                    return false;

                // Known entry candidates (varies across versions)
                var candidates = new[]
                {
                    Path.Combine(pkgRoot, "bin", "tmg.js"),
                    Path.Combine(pkgRoot, "dist", "index.js"),
                    Path.Combine(pkgRoot, "dist", "cli.js"),
                    Path.Combine(pkgRoot, "bin", "index.js"),
                    Path.Combine(pkgRoot, "index.js"),
                };

                cliJs = candidates.FirstOrDefault(File.Exists);
                if (string.IsNullOrEmpty(cliJs))
                {
                    // fallback search (bounded)
                    var dist = Path.Combine(pkgRoot, "dist");
                    if (Directory.Exists(dist))
                    {
                        cliJs = Directory.GetFiles(dist, "*.js", SearchOption.TopDirectoryOnly).FirstOrDefault();
                    }
                }

                return !string.IsNullOrEmpty(cliJs) && File.Exists(cliJs);
            }
            catch
            {
                nodeExe = null;
                cliJs = null;
                return false;
            }
        }

        private static string ReadFirstLine(string filePath)
        {
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
                {
                    return sr.ReadLine() ?? string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string EscapeArg(string s)
        {
            var v = s ?? string.Empty;
            // Windows cmd.exe escaping: use doubled quotes inside a quoted string.
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                // IMPORTANT:
                // When we invoke via cmd.exe /c, '%' will be treated as env-var expansion even inside quotes.
                // This can silently corrupt passwords like "abc%123" -> "abc123" and cause "账号或密码错误".
                // Escape by doubling: % -> %%.
                return v.Replace("%", "%%").Replace("\"", "\"\"");
            }
            return v.Replace("\"", "\\\"");
        }

        private static string BuildCmdExeArgs(string cmd, string args)
        {
            // Use the canonical cmd.exe /c ""<cmd>" <args>"" pattern so absolute paths with spaces work.
            var c = (cmd ?? string.Empty).Trim().Trim('"');
            var a = (args ?? string.Empty).Trim();
            return string.IsNullOrEmpty(a)
                ? $"/c \"\"{c}\"\""
                : $"/c \"\"{c}\" {a}\"\"";
        }

        private static string ResolveDouyinProjectDir(BuildContext context)
        {
            var p = (context.Config.douyinProjectOutputDir ?? string.Empty).Trim().TrimEnd('/', '\\');
            if (!string.IsNullOrEmpty(p))
                return Path.GetFullPath(p);

            // Default: under this build output so it's easy to locate next to WebGL output.
            return Path.Combine(context.PlayerOutputAbs, "DouyinProject");
        }

        private static void TryCleanDouyinOutputDir(BuildContext context, string douyinBuildDir)
        {
            try
            {
                if (string.IsNullOrEmpty(douyinBuildDir))
                    return;

                var dir = Path.GetFullPath(douyinBuildDir);
                if (!Directory.Exists(dir))
                    return;

                // Safety heuristics: only delete when it looks like a previous Douyin output.
                var hasTtMinigame = Directory.Exists(Path.Combine(dir, "tt-minigame"));
                var looksLikeTtRoot = File.Exists(Path.Combine(dir, "project.config.json")) && File.Exists(Path.Combine(dir, "game.json"));

                if (!hasTtMinigame && !looksLikeTtRoot)
                {
                    BuildLog.Warn($"Douyin output dir not cleaned (doesn't look like a Douyin project dir): '{dir}'");
                    return;
                }

                // Prefer deleting the container directory (fast, avoids stale files).
                Directory.Delete(dir, recursive: true);
                context.Meta["douyin.output.cleaned"] = "true";
                context.Meta["douyin.output.cleanedPath"] = dir;
                BuildLog.Info($"Douyin output dir cleaned: {dir}");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Douyin output dir clean failed: {ex.Message}");
            }
        }

        private static string EnsureProjectAtSpecifiedDir(string actualProjectDir, string specifiedDir)
        {
            try
            {
                if (string.IsNullOrEmpty(specifiedDir))
                    return actualProjectDir;

                var actualFull = Path.GetFullPath(actualProjectDir ?? string.Empty).TrimEnd('\\', '/');
                var specifiedFull = Path.GetFullPath(specifiedDir ?? string.Empty).TrimEnd('\\', '/');

                if (string.Equals(actualFull, specifiedFull, StringComparison.OrdinalIgnoreCase))
                    return actualProjectDir;

                // Copy/mirror to specified dir (do not delete original; plugin might reference it).
                CopyDirectory(actualFull, specifiedFull);
                BuildLog.Info($"Douyin project copied to specified dir: {specifiedFull}");
                return specifiedFull;
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"EnsureProjectAtSpecifiedDir failed: {ex.Message}");
                return actualProjectDir;
            }
        }

        private static void CopyDirectory(string src, string dst)
        {
            if (string.IsNullOrEmpty(src) || !Directory.Exists(src))
                return;

            if (!Directory.Exists(dst))
                Directory.CreateDirectory(dst);

            foreach (var dir in Directory.GetDirectories(src, "*", SearchOption.AllDirectories))
            {
                var rel = dir.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                Directory.CreateDirectory(Path.Combine(dst, rel));
            }

            foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                var rel = file.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var to = Path.Combine(dst, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(to) ?? dst);
                File.Copy(file, to, overwrite: true);
            }
        }

        private static void TrySyncStarkCdnSettings(BuildContext context, string douyinBuildDir)
        {
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(StarkSettingAssetPath);
                if (asset == null)
                {
                    BuildLog.Warn($"StarkBuilderSetting not found: {StarkSettingAssetPath} (skip CDN sync)");
                    context.Meta["stark.setting.found"] = "false";
                    return;
                }
                context.Meta["stark.setting.found"] = "true";

                // BuildTool's editor assembly must not reference Assembly-CSharp runtime classes.
                bool standaloneNao = string.Equals(context.Config.appId, "ttd651a0ec4837399007", StringComparison.OrdinalIgnoreCase);
                if (standaloneNao)
                {
                    // Product-scoped overrides must not persist into the next game's build.
                    string originalSettings = EditorJsonUtility.ToJson(asset);
                    string originalProductName = PlayerSettings.productName;
                    context.Finalizers.Add(_ =>
                    {
                        EditorJsonUtility.FromJsonOverwrite(originalSettings, asset);
                        PlayerSettings.productName = originalProductName;
                        EditorUtility.SetDirty(asset);
                        AssetDatabase.SaveAssets();
                    });
                    PlayerSettings.productName = "脑子跟不上";
                }

                // Compose CDN root for StarkSDK (base + prefix).
                var cdnBase = (context.Config.cdnBaseUrl ?? string.Empty).Trim().TrimEnd('/');
                var cdnPrefix = (context.Config.cdnPrefix ?? string.Empty).Trim().Trim('/');
                var cdn = string.IsNullOrEmpty(cdnBase) ? string.Empty : (string.IsNullOrEmpty(cdnPrefix) ? cdnBase : $"{cdnBase}/{cdnPrefix}");

                var so = new SerializedObject(asset);

                if (standaloneNao)
                {
                    var versionProp = so.FindProperty("version");
                    if (versionProp != null && versionProp.propertyType == SerializedPropertyType.String)
                        versionProp.stringValue = context.Config.buildVersion;
                }

                // AppId: keep Stark settings aligned with BuildToolConfig so TTSDK generates correct project.config.json.
                var desiredAppId = (context.Config.appId ?? string.Empty).Trim();
                var appIdProp = so.FindProperty("_appId");
                if (appIdProp != null && appIdProp.propertyType == SerializedPropertyType.String)
                {
                    var before = appIdProp.stringValue ?? string.Empty;
                    context.Meta["stark.appid.before"] = before;
                    if (!string.IsNullOrEmpty(desiredAppId) && !string.Equals(before, desiredAppId, StringComparison.Ordinal))
                    {
                        appIdProp.stringValue = desiredAppId;
                        context.Meta["stark.appid.after"] = desiredAppId;
                        BuildLog.Info($"Stark _appId synced: '{before}' -> '{desiredAppId}'");
                    }
                    else
                    {
                        context.Meta["stark.appid.after"] = before;
                    }
                }

                // Douyin build options (debug symbols / profiling / buildOptions flags).
                var symbolProp = so.FindProperty("symbolMode");
                if (symbolProp != null && symbolProp.propertyType == SerializedPropertyType.Integer)
                {
                    context.Meta["stark.symbolMode.before"] = symbolProp.intValue.ToString();
                    symbolProp.intValue = context.Config.douyinDebugSymbolMode;
                    context.Meta["stark.symbolMode.after"] = symbolProp.intValue.ToString();
                }

                var profilingProp = so.FindProperty("profiling");
                if (profilingProp != null)
                {
                    context.Meta["stark.profiling.before"] = profilingProp.propertyType == SerializedPropertyType.Boolean
                        ? profilingProp.boolValue.ToString()
                        : profilingProp.intValue.ToString();
                    if (profilingProp.propertyType == SerializedPropertyType.Boolean)
                        profilingProp.boolValue = context.Config.douyinProfiling;
                    else if (profilingProp.propertyType == SerializedPropertyType.Integer)
                        profilingProp.intValue = context.Config.douyinProfiling ? 1 : 0;
                    context.Meta["stark.profiling.after"] = profilingProp.propertyType == SerializedPropertyType.Boolean
                        ? profilingProp.boolValue.ToString()
                        : profilingProp.intValue.ToString();
                }

                var buildOptionsProp = so.FindProperty("buildOptions");
                if (buildOptionsProp != null && buildOptionsProp.propertyType == SerializedPropertyType.Integer)
                {
                    var before = buildOptionsProp.intValue;
                    context.Meta["stark.buildOptions.before"] = before.ToString();

                    var overrideMask = context.Config.douyinBuildOptionsOverride;
                    int mask;
                    if (overrideMask >= 0)
                    {
                        mask = overrideMask;
                    }
                    else
                    {
                        var opt = BuildOptions.None;
                        if (context.Config.douyinDevelopmentBuild) opt |= BuildOptions.Development;
                        if (context.Config.douyinConnectProfiler) opt |= BuildOptions.ConnectWithProfiler;
                        if (context.Config.douyinAllowDebugging) opt |= BuildOptions.AllowDebugging;
                        if (context.Config.douyinDeepProfiling) opt |= BuildOptions.EnableDeepProfilingSupport;
                        mask = (int)opt;
                    }

                    buildOptionsProp.intValue = mask;
                    context.Meta["stark.buildOptions.after"] = buildOptionsProp.intValue.ToString();
                }

                // Brotli compression: tri-state override (-1=keep, 0=off, 1=on).
                // Different TTSDK versions may use different field names/types; do best-effort.
                var brotliOverride = context.Config.douyinBrotliCompression;
                if (brotliOverride >= 0)
                {
                    var brotliProp =
                        so.FindProperty("brotli") ??
                        so.FindProperty("useBrotli") ??
                        so.FindProperty("enableBrotli") ??
                        so.FindProperty("brotliCompression") ??
                        so.FindProperty("useBrotliCompression") ??
                        so.FindProperty("enableBrotliCompression");

                    if (brotliProp != null)
                    {
                        context.Meta["stark.brotli.prop"] = brotliProp.propertyPath ?? brotliProp.name ?? "brotli";
                        if (brotliProp.propertyType == SerializedPropertyType.Boolean)
                        {
                            context.Meta["stark.brotli.before"] = brotliProp.boolValue.ToString();
                            brotliProp.boolValue = brotliOverride == 1;
                            context.Meta["stark.brotli.after"] = brotliProp.boolValue.ToString();
                        }
                        else if (brotliProp.propertyType == SerializedPropertyType.Integer)
                        {
                            context.Meta["stark.brotli.before"] = brotliProp.intValue.ToString();
                            brotliProp.intValue = brotliOverride;
                            context.Meta["stark.brotli.after"] = brotliProp.intValue.ToString();
                        }
                        else
                        {
                            context.Meta["stark.brotli.before"] = "(unsupported type)";
                            context.Meta["stark.brotli.after"] = "(unsupported type)";
                        }
                    }
                    else
                    {
                        context.Meta["stark.brotli.prop"] = "(not found)";
                    }
                }

                // Ensure output directory is the build path we pass to TTSDK builder.
                var outDirBefore = string.Empty;
                var outDirAfter = douyinBuildDir ?? string.Empty;
                var outProp =
                    so.FindProperty("OutputDir") ??
                    so.FindProperty("outputDir") ??
                    so.FindProperty("outputDirPath") ??
                    so.FindProperty("outputPath");

                if (outProp != null && outProp.propertyType == SerializedPropertyType.String)
                {
                    outDirBefore = outProp.stringValue ?? string.Empty;
                    outProp.stringValue = outDirAfter;
                    context.Meta["stark.outputDir.prop"] = outProp.propertyPath ?? outProp.name ?? "OutputDir";
                    context.Meta["stark.outputDir.before"] = outDirBefore;
                    context.Meta["stark.outputDir.after"] = outDirAfter;
                }
                else
                {
                    context.Meta["stark.outputDir.prop"] = "(not found)";
                }

                var cdnProp = so.FindProperty("CDN");
                if (cdnProp != null && cdnProp.propertyType == SerializedPropertyType.String)
                    cdnProp.stringValue = cdn;

                var useCdnAsStreamingProp = so.FindProperty("useDataCDNAsStreamingAssetsUrl");
                if (useCdnAsStreamingProp != null && useCdnAsStreamingProp.propertyType == SerializedPropertyType.Boolean)
                    useCdnAsStreamingProp.boolValue = !string.IsNullOrEmpty(cdn);

                // urlCacheList: best-effort set to CDN base to improve caching behavior.
                var cacheListProp = so.FindProperty("urlCacheList");
                if (!string.IsNullOrEmpty(cdn) && cacheListProp != null && cacheListProp.isArray &&
                    (standaloneNao || cacheListProp.arraySize == 0))
                {
                    cacheListProp.arraySize = 1;
                    var elem = cacheListProp.GetArrayElementAtIndex(0);
                    if (elem != null && elem.propertyType == SerializedPropertyType.String)
                        elem.stringValue = cdnBase;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();

                BuildLog.Info($"Stark CDN synced: CDN='{cdn}' useDataCDNAsStreamingAssetsUrl={(!string.IsNullOrEmpty(cdn))}");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Sync Stark CDN failed: {ex.Message}");
            }
        }

        // Intentionally no post-process modifications to generated Douyin project output.
    }
}
