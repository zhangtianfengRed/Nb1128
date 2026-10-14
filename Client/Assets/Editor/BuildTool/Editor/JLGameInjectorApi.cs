using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using UnityEngine;

namespace BuildTool.Editor
{
    /// <summary>
    /// JL Game SDK injector that lives inside BuildTool.Editor asmdef so build steps can call it.
    /// </summary>
    public static class JLGameInjectorApi
    {
        public static bool TryInject(string zipOrGameJsPath, bool showDialogs, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrEmpty(zipOrGameJsPath))
            {
                error = "Path is empty.";
                return false;
            }

            try
            {
                if (Path.GetExtension(zipOrGameJsPath).ToLower() == ".zip")
                    return InjectZip(zipOrGameJsPath, out error);

                if (Path.GetFileName(zipOrGameJsPath) == "game.js")
                    return InjectFile(zipOrGameJsPath, out error);

                error = "Please select a .zip file or 'game.js' file.";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool InjectZip(string zipPath, out string error)
        {
            error = string.Empty;
            var dir = Path.GetDirectoryName(zipPath) ?? string.Empty;
            var tempDir = Path.Combine(dir, "JLGameInject_Temp_" + Path.GetFileNameWithoutExtension(zipPath));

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

                if (!InjectFile(gameJsPath, out error))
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

        private static bool InjectFile(string gameJsPath, out string error)
        {
            error = string.Empty;
            var sourceJLGamePath = Path.Combine(Application.dataPath,
                "Plugins/ByteGame/com.bytedance.starksdk/DefaultTemplate/jl_game_douyin/jl_game.douyin.umd.js");

            if (!File.Exists(sourceJLGamePath))
            {
                error = "[JLGameInjector] SDK source file not found in project.";
                return false;
            }

            // Wait for stable, non-trivial file content before injecting (avoid overwriting a partially generated game.js).
            var originalBytes = ReadStableFileBytes(gameJsPath, minBytes: 1024, retries: 10, delayMs: 300, out error);
            if (originalBytes == null) return false;

            var encoding = DetectTextEncoding(originalBytes) ?? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var gameJsContent = encoding.GetString(originalBytes);
            if (string.IsNullOrWhiteSpace(gameJsContent) || !LooksLikeGameJs(gameJsContent))
            {
                error = "[JLGameInjector] game.js content is empty/invalid (possibly still being generated). Abort injection to avoid corrupting output.";
                return false;
            }

            if (gameJsContent.Contains("[JL_GAME] Injected successfully"))
                return true;

            var sdkContent = File.ReadAllText(sourceJLGamePath);

            var injectionTemplate = @"
// [JL_GAME INJECT START]
var jlGameModule = (function() {
    var module = { exports: {} };
    var exports = module.exports;
    
    // --- JL_GAME SDK CONTENT START ---
    /*JL_GAME_SDK_CONTENT_PLACEHOLDER*/
    // --- JL_GAME SDK CONTENT END ---

    return module.exports;
})();

var jl_game = jlGameModule.default || jlGameModule;
GameGlobal.jl_game = jl_game;
var g_jl_game = (typeof globalThis !== 'undefined') ? globalThis : (typeof window !== 'undefined' ? window : global);
g_jl_game.jl_game = jl_game;
console.log('[JL_GAME] Injected successfully (Inlined).');
// [JL_GAME INJECT END]
";

            var injectionCode = injectionTemplate.Replace("/*JL_GAME_SDK_CONTENT_PLACEHOLDER*/", sdkContent);
            var newContent = injectionCode + "\n" + gameJsContent;
            if (!WriteTextSafely(gameJsPath, originalBytes, newContent, encoding, out error))
                return false;

            return true;
        }

        private static Encoding DetectTextEncoding(byte[] bytes)
        {
            try
            {
                if (bytes == null || bytes.Length < 2) return null;
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                    return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
                if (bytes[0] == 0xFF && bytes[1] == 0xFE)
                    return Encoding.Unicode;
                if (bytes[0] == 0xFE && bytes[1] == 0xFF)
                    return Encoding.BigEndianUnicode;
                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }
            catch
            {
                return null;
            }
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
                            error = $"[JLGameInjector] game.js not found: {path}";
                            return null;
                        }

                        var fi = new FileInfo(path);
                        var len = fi.Length;
                        if (len >= minBytes && len == lastLen)
                            return File.ReadAllBytes(path);
                        lastLen = len;
                    }
                    catch
                    {
                        // ignore and retry
                    }

                    Thread.Sleep(Math.Max(50, delayMs));
                }

                var bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
                if (bytes == null)
                {
                    error = $"[JLGameInjector] game.js not found: {path}";
                    return null;
                }
                if (bytes.Length < minBytes)
                {
                    error = $"[JLGameInjector] game.js too small ({bytes.Length} bytes). It may still be generating. Abort injection.";
                    return null;
                }
                return bytes;
            }
            catch (Exception ex)
            {
                error = $"[JLGameInjector] Read game.js failed: {ex.Message}";
                return null;
            }
        }

        private static bool LooksLikeGameJs(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (text.IndexOf("GameGlobal", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (text.IndexOf("require(", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (text.IndexOf("function", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return text.Length > 1024;
        }

        private static bool WriteTextSafely(string path, byte[] originalBytes, string newContent, Encoding encoding, out string error)
        {
            error = string.Empty;
            try
            {
                var originalLen = originalBytes?.Length ?? 0;
                var newBytes = encoding.GetBytes(newContent ?? string.Empty);
                if (newBytes.Length < originalLen)
                {
                    error = $"[JLGameInjector] Refuse to write: new content is smaller than original (new={newBytes.Length}, old={originalLen}).";
                    return false;
                }
                if (originalLen < 1024)
                {
                    error = $"[JLGameInjector] Refuse to write: original game.js too small (old={originalLen}). This usually means generation is incomplete.";
                    return false;
                }

                var backup = path + ".jlgame.bak";
                var tmp = path + ".jlgame.tmp";

                try
                {
                    if (File.Exists(backup)) File.Delete(backup);
                    if (File.Exists(path)) File.Copy(path, backup, overwrite: true);
                }
                catch { /* ignore */ }

                File.WriteAllBytes(tmp, newBytes);

                try
                {
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                }
                catch (Exception ex)
                {
                    try
                    {
                        if (File.Exists(backup))
                        {
                            if (File.Exists(path)) File.Delete(path);
                            File.Move(backup, path);
                        }
                    }
                    catch { /* ignore */ }

                    error = $"[JLGameInjector] Write failed (rolled back): {ex.Message}";
                    return false;
                }
                finally
                {
                    try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* ignore */ }
                }

                var written = File.ReadAllText(path, encoding);
                if (string.IsNullOrEmpty(written) ||
                    !written.Contains("[JL_GAME INJECT START]") ||
                    !written.Contains("[JL_GAME INJECT END]"))
                {
                    error = "[JLGameInjector] Post-check failed: injected markers missing (file may be incomplete).";
                    return false;
                }

                var originalPrefix = encoding.GetString(originalBytes, 0, Math.Min(originalBytes.Length, 64));
                if (!string.IsNullOrEmpty(originalPrefix) && written.IndexOf(originalPrefix, StringComparison.Ordinal) < 0)
                {
                    error = "[JLGameInjector] Post-check failed: original content not found after injection (file may be corrupted).";
                    return false;
                }

                try { if (File.Exists(backup)) File.Delete(backup); } catch { /* ignore */ }
                return true;
            }
            catch (Exception ex)
            {
                error = $"[JLGameInjector] Unexpected error writing file: {ex.Message}";
                return false;
            }
        }
    }
}

