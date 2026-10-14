using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using UnityEngine;

namespace BuildTool.Editor
{
    /// <summary>
    /// Umeng SDK injector that lives inside BuildTool.Editor asmdef so build steps can call it.
    /// </summary>
    public static class UmengInjectorApi
    {
        public static bool TryInject(string zipOrGameJsPath, bool showDialogs, out string error)
        {
            return TryInject(zipOrGameJsPath, null, showDialogs, out error);
        }

        public static bool TryInject(string zipOrGameJsPath, string platform, bool showDialogs, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrEmpty(zipOrGameJsPath))
            {
                error = "Path is empty.";
                return false;
            }

            try
            {
                // Auto-detect platform from path if not provided
                if (string.IsNullOrEmpty(platform))
                {
                    platform = DetectPlatformFromPath(zipOrGameJsPath);
                }

                if (Path.GetExtension(zipOrGameJsPath).ToLower() == ".zip")
                    return InjectZip(zipOrGameJsPath, platform, out error);

                if (Path.GetFileName(zipOrGameJsPath) == "game.js")
                    return InjectFile(zipOrGameJsPath, platform, out error);

                error = "Please select a .zip file or 'game.js' file.";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string DetectPlatformFromPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "WeChat";
            
            var normalizedPath = path.Replace('\\', '/').ToLower();
            if (normalizedPath.Contains("douyin") || normalizedPath.Contains("tt-minigame"))
                return "Douyin";
            if (normalizedPath.Contains("wechat") || normalizedPath.Contains("wx") || normalizedPath.Contains("minigame"))
                return "WeChat";
            
            return "WeChat"; // Default to WeChat
        }

        private static bool InjectZip(string zipPath, string platform, out string error)
        {
            error = string.Empty;
            var dir = Path.GetDirectoryName(zipPath) ?? string.Empty;
            var tempDir = Path.Combine(dir, "UmengInject_Temp_" + Path.GetFileNameWithoutExtension(zipPath));

            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            Directory.CreateDirectory(tempDir);

            try
            {
                ZipFile.ExtractToDirectory(zipPath, tempDir);

                var gameJsPath = Path.Combine(tempDir, "game.js");
                if (!File.Exists(gameJsPath))
                {
                    var subDirs = Directory.GetDirectories(tempDir);
                    if (subDirs.Length == 1)
                    {
                        var subGameJsPath = Path.Combine(subDirs[0], "game.js");
                        if (File.Exists(subGameJsPath))
                            gameJsPath = subGameJsPath;
                    }
                }

                if (!File.Exists(gameJsPath))
                {
                    error = "Could not find game.js in the zip file.";
                    return false;
                }

                if (!InjectFile(gameJsPath, platform, out error))
                    return false;

                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(tempDir, zipPath);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        private static bool InjectFile(string gameJsPath, string platform, out string error)
        {
            error = string.Empty;
            
            // Resolve SDK path based on platform
            string sourceUmasdkPath = null;
            if (string.Equals(platform, "Douyin", StringComparison.OrdinalIgnoreCase))
            {
                // 抖音小游戏使用 uma.min.js
                sourceUmasdkPath = Path.Combine(Application.dataPath, "UmengSDK/umtrack-tt-game/lib/uma.min.js");
            }
            else
            {
                // 微信小游戏使用 index.js (默认)
                sourceUmasdkPath = Path.Combine(Application.dataPath, "UmengSDK/umtrack-wx-game/lib/index.js");
            }
            
            if (!File.Exists(sourceUmasdkPath))
            {
                error = $"[UmengInjector] SDK source file not found in project: {sourceUmasdkPath}";
                return false;
            }

            // IMPORTANT:
            // CI/Build pipelines may still be writing game.js when this step runs.
            // If we read during write, we may get empty/partial bytes and then overwrite the file with only injected block.
            // So we wait for a stable, non-trivial file size before injecting.
            var originalBytes = ReadStableFileBytes(gameJsPath, minBytes: 1024, retries: 10, delayMs: 300, out error);
            if (originalBytes == null) return false;
            var encoding = DetectTextEncoding(originalBytes) ?? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var gameJsContent = encoding.GetString(originalBytes);
            if (string.IsNullOrWhiteSpace(gameJsContent) || !LooksLikeGameJs(gameJsContent))
            {
                error = "[UmengInjector] game.js content is empty/invalid (possibly still being generated). Abort injection to avoid corrupting output.";
                return false;
            }
            if (gameJsContent.Contains("[UMENG] Injected successfully"))
                return true;

            var sdkContent = File.ReadAllText(sourceUmasdkPath);

            var injectionTemplate = @"
// [UMENG INJECT START]
var umengModule = (function() {
    var module = { exports: {} };
    var exports = module.exports;
    
    // --- SDK CONTENT START ---
    /*SDK_CONTENT_PLACEHOLDER*/
    // --- SDK CONTENT END ---

    return module.exports;
})();

var umeng = umengModule.default || umengModule;
GameGlobal.umeng = umeng;
var g_umeng = (typeof globalThis !== 'undefined') ? globalThis : (typeof window !== 'undefined' ? window : global);
g_umeng.umeng = umeng;
console.log('[UMENG] Injected successfully (Inlined).');
// [UMENG INJECT END]
";

            var injectionCode = injectionTemplate.Replace("/*SDK_CONTENT_PLACEHOLDER*/", sdkContent);
            var newContent = injectionCode + "\n" + gameJsContent;
            if (!WriteTextSafely(gameJsPath, originalBytes, newContent, encoding, out error))
                return false;
            return true;
        }

        private static byte[] ReadStableFileBytes(string path, int minBytes, int retries, int delayMs, out string error)
        {
            error = string.Empty;
            try
            {
                long lastLen = -1;
                for (var i = 0; i < Math.Max(1, retries); i++)
                {
                    try
                    {
                        if (!File.Exists(path))
                        {
                            error = $"[UmengInjector] game.js not found: {path}";
                            return null;
                        }

                        var fi = new FileInfo(path);
                        var len = fi.Length;
                        if (len >= minBytes && len == lastLen)
                        {
                            return File.ReadAllBytes(path);
                        }
                        lastLen = len;
                    }
                    catch
                    {
                        // ignore and retry
                    }

                    Thread.Sleep(Math.Max(50, delayMs));
                }

                // Last attempt
                var bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
                if (bytes == null)
                {
                    error = $"[UmengInjector] game.js not found: {path}";
                    return null;
                }
                if (bytes.Length < minBytes)
                {
                    error = $"[UmengInjector] game.js too small ({bytes.Length} bytes). It may still be generating. Abort injection.";
                    return null;
                }
                return bytes;
            }
            catch (Exception ex)
            {
                error = $"[UmengInjector] Read game.js failed: {ex.Message}";
                return null;
            }
        }

        private static bool LooksLikeGameJs(string text)
        {
            // Very lightweight heuristics: avoid false positives but catch empty/corrupted files.
            if (string.IsNullOrEmpty(text)) return false;
            if (text.IndexOf("GameGlobal", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (text.IndexOf("require(", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (text.IndexOf("function", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return text.Length > 1024;
        }

        private static Encoding DetectTextEncoding(byte[] bytes)
        {
            try
            {
                if (bytes == null || bytes.Length < 2) return null;
                // UTF-8 BOM
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                    return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
                // UTF-16 LE BOM
                if (bytes[0] == 0xFF && bytes[1] == 0xFE)
                    return Encoding.Unicode;
                // UTF-16 BE BOM
                if (bytes[0] == 0xFE && bytes[1] == 0xFF)
                    return Encoding.BigEndianUnicode;
                // Default: UTF-8 without BOM (most JS builds)
                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }
            catch
            {
                return null;
            }
        }

        private static bool WriteTextSafely(string path, byte[] originalBytes, string newContent, Encoding encoding, out string error)
        {
            error = string.Empty;
            try
            {
                // Safety checks before writing
                var originalLen = originalBytes?.Length ?? 0;
                var newBytes = encoding.GetBytes(newContent ?? string.Empty);
                if (newBytes.Length < originalLen)
                {
                    error = $"[UmengInjector] Refuse to write: new content is smaller than original (new={newBytes.Length}, old={originalLen}).";
                    return false;
                }
                if (originalLen < 1024)
                {
                    error = $"[UmengInjector] Refuse to write: original game.js too small (old={originalLen}). This usually means generation is incomplete.";
                    return false;
                }

                var backup = path + ".umeng.bak";
                var tmp = path + ".umeng.tmp";

                // Prepare backup (best-effort)
                try
                {
                    if (File.Exists(backup)) File.Delete(backup);
                    if (File.Exists(path)) File.Copy(path, backup, overwrite: true);
                }
                catch { /* ignore */ }

                // Write temp
                File.WriteAllBytes(tmp, newBytes);

                // Move into place with rollback
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                }
                catch (Exception ex)
                {
                    // Restore from backup
                    try
                    {
                        if (File.Exists(backup))
                        {
                            if (File.Exists(path)) File.Delete(path);
                            File.Move(backup, path);
                        }
                    }
                    catch { /* ignore */ }

                    error = $"[UmengInjector] Write failed (rolled back): {ex.Message}";
                    return false;
                }
                finally
                {
                    try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* ignore */ }
                }

                // Post-validate: file exists, contains markers and original start.
                var written = File.ReadAllText(path, encoding);
                if (string.IsNullOrEmpty(written) ||
                    !written.Contains("[UMENG INJECT START]") ||
                    !written.Contains("[UMENG INJECT END]"))
                {
                    error = "[UmengInjector] Post-check failed: injected markers missing (file may be incomplete).";
                    return false;
                }

                // Ensure we didn't lose the original prefix (cheap integrity check)
                var originalPrefix = encoding.GetString(originalBytes, 0, Math.Min(originalBytes.Length, 64));
                if (!string.IsNullOrEmpty(originalPrefix) && written.IndexOf(originalPrefix, StringComparison.Ordinal) < 0)
                {
                    error = "[UmengInjector] Post-check failed: original content not found after injection (file may be corrupted).";
                    return false;
                }

                // Cleanup backup (keep if validation fails)
                try { if (File.Exists(backup)) File.Delete(backup); } catch { /* ignore */ }
                return true;
            }
            catch (Exception ex)
            {
                error = $"[UmengInjector] Unexpected error writing file: {ex.Message}";
                return false;
            }
        }
    }
}

