using System;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace BuildTool.Editor
{
    /// <summary>
    /// Inject Tencent Ads SDK into WeChat mini-game game.js.
    /// </summary>
    public static class TencentAdsInjectorApi
    {
        private const string InjectionStartMarker = "// [TENCENT ADS INJECT START]";
        private const string InjectionEndMarker = "// [TENCENT ADS INJECT END]";

        public static bool TryInject(
            string gameJsPath,
            string fallbackAppId,
            string userActionSetId,
            string secretKey,
            bool showDialogs,
            out string error,
            bool autoTrack = false)
        {
            error = string.Empty;
            if (string.IsNullOrEmpty(gameJsPath))
            {
                error = "Path is empty.";
                return false;
            }

            if (!string.Equals(Path.GetFileName(gameJsPath), "game.js", StringComparison.OrdinalIgnoreCase))
            {
                error = "Please select game.js.";
                return false;
            }

            if (!long.TryParse((userActionSetId ?? string.Empty).Trim(), out var parsedUserActionSetId) || parsedUserActionSetId <= 0)
            {
                error = "[TencentAdsInjector] DataNexus user action set id is missing or invalid.";
                return false;
            }

            if (!DataNexusSecretEnvironment.IsValidSecretKey(secretKey))
            {
                error = "[TencentAdsInjector] DATANEXUS_SECRET_KEY is missing or invalid; refusing to inject an unusable credential.";
                return false;
            }

            try
            {
                return InjectFile(gameJsPath, fallbackAppId, parsedUserActionSetId.ToString(), secretKey.Trim(), autoTrack, out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool InjectFile(string gameJsPath, string fallbackAppId, string userActionSetId, string secretKey, bool autoTrack, out string error)
        {
            error = string.Empty;
            var sdkPath = ResolveSdkPath();
            if (!File.Exists(sdkPath))
            {
                error = $"[TencentAdsInjector] SDK source file not found: {sdkPath}";
                return false;
            }

            var originalBytes = ReadStableFileBytes(gameJsPath, minBytes: 1024, retries: 10, delayMs: 300, out error);
            if (originalBytes == null)
            {
                return false;
            }

            var encoding = DetectTextEncoding(originalBytes) ?? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var gameJsContent = encoding.GetString(originalBytes);
            if (string.IsNullOrWhiteSpace(gameJsContent) || !LooksLikeGameJs(gameJsContent))
            {
                error = "[TencentAdsInjector] game.js content is empty/invalid. Abort injection to avoid corrupting output.";
                return false;
            }

            if (!TryStripExistingInjection(gameJsContent, out var preservedGameJsContent, out var replacedExisting, out error))
            {
                return false;
            }

            var sdkContent = File.ReadAllText(sdkPath);
            var injectionCode = BuildInjectionCode(sdkContent, fallbackAppId, userActionSetId, secretKey, autoTrack);
            var newContent = injectionCode + "\n" + preservedGameJsContent;
            return WriteTextSafely(gameJsPath, originalBytes, newContent, encoding, preservedGameJsContent, replacedExisting, out error);
        }

        private static bool TryStripExistingInjection(
            string content,
            out string preservedContent,
            out bool replacedExisting,
            out string error)
        {
            preservedContent = content ?? string.Empty;
            replacedExisting = false;
            error = string.Empty;

            var start = preservedContent.IndexOf(InjectionStartMarker, StringComparison.Ordinal);
            var end = preservedContent.IndexOf(InjectionEndMarker, StringComparison.Ordinal);
            if (start < 0 && end < 0) return true;

            if (start < 0 || end < start ||
                preservedContent.IndexOf(InjectionStartMarker, start + InjectionStartMarker.Length, StringComparison.Ordinal) >= 0 ||
                preservedContent.IndexOf(InjectionEndMarker, end + InjectionEndMarker.Length, StringComparison.Ordinal) >= 0)
            {
                error = "[TencentAdsInjector] Existing injection markers are malformed or duplicated; refusing to reuse a potentially stale configuration.";
                return false;
            }

            var afterEnd = end + InjectionEndMarker.Length;
            preservedContent = preservedContent.Remove(start, afterEnd - start).TrimStart('\r', '\n');
            replacedExisting = true;
            return true;
        }

        private static string ResolveSdkPath()
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return Path.Combine(projectRoot, "ThirdParty", "TencentAdsSDK", "index.umd.js");
        }

        private static string BuildInjectionCode(string sdkContent, string fallbackAppId, string userActionSetId, string secretKey, bool autoTrack)
        {
            var escapedFallbackAppId = EscapeJsString(fallbackAppId ?? string.Empty);
            var escapedSecretKey = EscapeJsString(secretKey ?? string.Empty);
            var template = @"
// [TENCENT ADS INJECT START]
(function () {
    var __dnGlobal = (typeof globalThis !== 'undefined') ? globalThis : (typeof window !== 'undefined' ? window : (typeof global !== 'undefined' ? global : {}));
    var __dnHost = (typeof GameGlobal !== 'undefined' && GameGlobal) ? GameGlobal : __dnGlobal;

    if (__dnHost.__TENCENT_ADS_SDK_INJECTED__) {
        return;
    }
    __dnHost.__TENCENT_ADS_SDK_INJECTED__ = true;

    var module = { exports: {} };
    var exports = module.exports;

    // --- SDK CONTENT START ---
    /*SDK_CONTENT_PLACEHOLDER*/
    // --- SDK CONTENT END ---

    var dnModule = module.exports;
    var dnNamespace = dnModule && dnModule.default ? dnModule.default : dnModule;
    var sdkCtor = dnNamespace && dnNamespace.SDK ? dnNamespace.SDK : null;
    if (!sdkCtor && __dnGlobal.DN_SDK_MINIGAME && __dnGlobal.DN_SDK_MINIGAME.SDK) {
        sdkCtor = __dnGlobal.DN_SDK_MINIGAME.SDK;
    }

    if (!sdkCtor) {
        console.error('[TencentAdsSDK] SDK constructor not found after injection.');
        return;
    }

    var appId = '';
    try {
        if (typeof wx !== 'undefined' && wx && typeof wx.getAccountInfoSync === 'function') {
            var accountInfo = wx.getAccountInfoSync();
            appId = accountInfo && accountInfo.miniProgram ? (accountInfo.miniProgram.appId || '') : '';
        }
    } catch (e) {
        console.warn('[DataNexus] account_info_failed');
    }

    if (!appId) {
        appId = '/*FALLBACK_APP_ID_PLACEHOLDER*/';
    }

    function logResult(stage, name, result) {
        var safeName = typeof name === 'string' && /^[A-Z_]{1,64}$/.test(name) ? name : 'UNKNOWN';
        var code = result && typeof result.code === 'number' ? result.code : -1;
        console.log('[DataNexus] ' + stage + ' event=' + safeName + ' code=' + code);
    }
    function onReportComplete(result) {
        var actions = result && result.data && result.data.actions;
        if (!Array.isArray(actions)) { logResult('report_complete', 'UNKNOWN', result); return; }
        actions.forEach(function (action) {
            logResult(result.code === 0 ? 'delivered' : 'delivery_failed', action && action.action_type, result);
        });
    }
    function trackLifecycle(name) {
        try {
            var sdk = __dnHost.dnSDK;
            var result = name === 'START_APP' ? sdk.onAppStart() : sdk.track(name, {});
            logResult(result && result.code === 0 ? 'accepted' : 'rejected', name, result);
            return !!(result && result.code === 0);
        } catch (e) { logResult('rejected', name, null); return false; }
    }
    try {
        __dnHost.dnSDK = new sdkCtor({
            user_action_set_id: /*USER_ACTION_SET_ID*/,
            secret_key: '/*SECRET_KEY*/',
            appid: appId,
            // Product-scoped: SDK auto mode also instruments platform interactions.
            auto_track: /*AUTO_TRACK*/,
            on_report_complete: onReportComplete
        });
        __dnGlobal.dnSDK = __dnHost.dnSDK;
        var initResult = __dnHost.dnSDK.getInitResult();
        if (!initResult || !initResult.inited) {
            console.error('[DataNexus] init_failed');
            return;
        }
        // Auto mode owns these events and its background flush. Do not double-report.
        if (!/*AUTO_TRACK*/) {
            if (!__dnHost.__TENCENT_ADS_APPSTART_REPORTED__) {
                __dnHost.__TENCENT_ADS_APPSTART_REPORTED__ = trackLifecycle('START_APP');
            }
            if (typeof wx !== 'undefined' && wx) {
                if (typeof wx.onShow === 'function') wx.onShow(function () { trackLifecycle('ENTER_FOREGROUND'); });
                if (typeof wx.onHide === 'function') wx.onHide(function () {
                    trackLifecycle('ENTER_BACKGROUND');
                    if (typeof __dnHost.dnSDK.flush === 'function') __dnHost.dnSDK.flush();
                });
            }
        }
        console.log('[DataNexus] initialized; accepted does not mean delivered');
    } catch (e) {
        console.error('[DataNexus] bootstrap_failed');
    }
})();
// [TENCENT ADS INJECT END]
";

            return template
                .Replace("/*SDK_CONTENT_PLACEHOLDER*/", sdkContent)
                .Replace("/*FALLBACK_APP_ID_PLACEHOLDER*/", escapedFallbackAppId)
                .Replace("/*USER_ACTION_SET_ID*/", userActionSetId)
                .Replace("/*AUTO_TRACK*/", autoTrack ? "true" : "false")
                .Replace("/*SECRET_KEY*/", escapedSecretKey);
        }

        private static string EscapeJsString(string value)
        {
            return (value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("'", "\\'");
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
                            error = $"[TencentAdsInjector] game.js not found: {path}";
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

                var bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
                if (bytes == null)
                {
                    error = $"[TencentAdsInjector] game.js not found: {path}";
                    return null;
                }

                if (bytes.Length < minBytes)
                {
                    error = $"[TencentAdsInjector] game.js too small ({bytes.Length} bytes). It may still be generating. Abort injection.";
                    return null;
                }

                return bytes;
            }
            catch (Exception ex)
            {
                error = $"[TencentAdsInjector] Read game.js failed: {ex.Message}";
                return null;
            }
        }

        private static bool LooksLikeGameJs(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            if (text.IndexOf("GameGlobal", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (text.IndexOf("require(", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (text.IndexOf("function", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return text.Length > 1024;
        }

        private static Encoding DetectTextEncoding(byte[] bytes)
        {
            try
            {
                if (bytes == null || bytes.Length < 2)
                {
                    return null;
                }

                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
                }

                if (bytes[0] == 0xFF && bytes[1] == 0xFE)
                {
                    return Encoding.Unicode;
                }

                if (bytes[0] == 0xFE && bytes[1] == 0xFF)
                {
                    return Encoding.BigEndianUnicode;
                }

                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }
            catch
            {
                return null;
            }
        }

        private static bool WriteTextSafely(
            string path,
            byte[] originalBytes,
            string newContent,
            Encoding encoding,
            string preservedContent,
            bool replacedExisting,
            out string error)
        {
            error = string.Empty;
            try
            {
                var originalLen = originalBytes?.Length ?? 0;
                var newBytes = encoding.GetBytes(newContent ?? string.Empty);
                var preservedBytes = encoding.GetBytes(preservedContent ?? string.Empty);
                if (!replacedExisting && newBytes.Length < originalLen)
                {
                    error = $"[TencentAdsInjector] Refuse to write: new content is smaller than original (new={newBytes.Length}, old={originalLen}).";
                    return false;
                }

                if (replacedExisting && newBytes.Length < preservedBytes.Length)
                {
                    error = $"[TencentAdsInjector] Refuse to replace: new content does not preserve the original game.js payload (new={newBytes.Length}, payload={preservedBytes.Length}).";
                    return false;
                }

                if (originalLen < 1024)
                {
                    error = $"[TencentAdsInjector] Refuse to write: original game.js too small (old={originalLen}).";
                    return false;
                }

                var backup = path + ".tencentads.bak";
                var tmp = path + ".tencentads.tmp";

                try
                {
                    if (File.Exists(backup))
                    {
                        File.Delete(backup);
                    }

                    if (File.Exists(path))
                    {
                        File.Copy(path, backup, overwrite: true);
                    }
                }
                catch
                {
                    // ignore
                }

                File.WriteAllBytes(tmp, newBytes);

                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }

                    File.Move(tmp, path);
                }
                catch (Exception ex)
                {
                    try
                    {
                        if (File.Exists(backup))
                        {
                            if (File.Exists(path))
                            {
                                File.Delete(path);
                            }

                            File.Move(backup, path);
                        }
                    }
                    catch
                    {
                        // ignore
                    }

                    error = $"[TencentAdsInjector] Write failed (rolled back): {ex.Message}";
                    return false;
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tmp))
                        {
                            File.Delete(tmp);
                        }
                    }
                    catch
                    {
                        // ignore
                    }
                }

                var written = File.ReadAllText(path, encoding);
                if (string.IsNullOrEmpty(written) ||
                    !written.Contains("[TENCENT ADS INJECT START]") ||
                    !written.Contains("[TENCENT ADS INJECT END]"))
                {
                    error = "[TencentAdsInjector] Post-check failed: injected markers missing.";
                    return false;
                }

                var preservedProbe = (preservedContent ?? string.Empty).Substring(0, Math.Min((preservedContent ?? string.Empty).Length, 64));
                if (!string.IsNullOrEmpty(preservedProbe) && written.IndexOf(preservedProbe, StringComparison.Ordinal) < 0)
                {
                    error = "[TencentAdsInjector] Post-check failed: original content not found after injection.";
                    return false;
                }

                try
                {
                    if (File.Exists(backup))
                    {
                        File.Delete(backup);
                    }
                }
                catch
                {
                    // ignore
                }

                return true;
            }
            catch (Exception ex)
            {
                error = $"[TencentAdsInjector] Unexpected error writing file: {ex.Message}";
                return false;
            }
        }
    }
}
