using System;
using System.IO;
using BuildTool.Core;
using UnityEditor;
using UnityEngine;
using System.Text.RegularExpressions;

namespace BuildTool.Config
{
    internal static class BuildConfigResolver
    {
        internal static bool TryResolve(out BuildContext context, out BuildErrorCode errorCode, out string errorMessage)
        {
            var args = CommandLineArgs.ParseCurrentProcess();
            return TryResolve(args, out context, out errorCode, out errorMessage);
        }

        internal static bool TryResolve(CommandLineArgs args, out BuildContext context, out BuildErrorCode errorCode, out string errorMessage)
        {
            context = null;
            errorCode = BuildErrorCode.InvalidConfiguration;
            errorMessage = string.Empty;

            var configPath = args.GetString("configPath", BuildToolConfig.DefaultAssetPath);
            var configAsset = BuildToolConfigProvider.LoadOrNull(configPath);
            if (configAsset == null)
            {
                errorMessage = $"Config asset not found: {configPath}";
                return false;
            }

            // IMPORTANT: do not mutate the asset in-memory (CLI overrides should not "stick" in editor).
            var config = ScriptableObject.Instantiate(configAsset);
            ApplyOverrides(config, args);

            if (!Validate(config, out errorMessage))
            {
                errorCode = BuildErrorCode.InvalidArguments;
                return false;
            }

            if (!TryMapBuildTarget(config.targetPlatform, out var buildTarget))
            {
                errorMessage = $"Unsupported targetPlatform: {config.targetPlatform}";
                errorCode = BuildErrorCode.InvalidArguments;
                return false;
            }

            var outputRootCfg = NormalizeCrossPlatformPath(config.outputRoot, fallbackRelative: "BuildOutput", out var outputWarn);
            var addressablesCfg = NormalizeCrossPlatformPath(config.addressablesBuildPath, fallbackRelative: "ServerData", out var addressablesWarn);
            var douyinOutCfg = NormalizeCrossPlatformPath(config.douyinProjectOutputDir, fallbackRelative: string.Empty, out var douyinWarn);
            var prevStateCfg = NormalizeCrossPlatformPath(config.previousContentStatePath, fallbackRelative: string.Empty, out var prevStateWarn);

            config.outputRoot = outputRootCfg;
            config.addressablesBuildPath = addressablesCfg;
            config.douyinProjectOutputDir = douyinOutCfg;
            config.previousContentStatePath = prevStateCfg;

            var outputRootAbs = ToAbsolutePath(config.outputRoot);
            var addressablesOutputAbs = ToAbsolutePath(config.addressablesBuildPath);
            var playerOutputAbs = Path.Combine(outputRootAbs, config.targetPlatform, config.buildVersion);
            var cdnRemote = ComposeCdnRemoteBase(config.cdnBaseUrl, config.cdnPrefix);
            var addressablesFolderName = Path.GetFileName(addressablesOutputAbs.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var cdnAddressablesBase = ComposeCdnRemoteBase(cdnRemote, addressablesFolderName);

            context = new BuildContext(config, args, buildTarget, config.targetPlatform, outputRootAbs, addressablesOutputAbs, playerOutputAbs, cdnRemote, cdnAddressablesBase);
            if (!string.IsNullOrEmpty(outputWarn)) context.Meta["path.normalize.outputRoot"] = outputWarn;
            if (!string.IsNullOrEmpty(addressablesWarn)) context.Meta["path.normalize.addressablesBuildPath"] = addressablesWarn;
            if (!string.IsNullOrEmpty(douyinWarn)) context.Meta["path.normalize.douyinProjectOutputDir"] = douyinWarn;
            if (!string.IsNullOrEmpty(prevStateWarn)) context.Meta["path.normalize.previousContentStatePath"] = prevStateWarn;
            return true;
        }

        private static void ApplyOverrides(BuildToolConfig config, CommandLineArgs args)
        {
            config.targetPlatform = args.GetString("targetPlatform", config.targetPlatform);
            config.cdnProvider = args.GetString("cdnProvider", config.cdnProvider);
            config.buildVersion = args.GetString("buildVersion", config.buildVersion);
            config.isDebug = args.GetBool("isDebug", config.isDebug);
            config.outputRoot = args.GetString("outputRoot", config.outputRoot);
            config.addressablesBuildPath = args.GetString("addressablesBuildPath", config.addressablesBuildPath);
            config.addressablesLoadMode = args.GetString("addressablesLoadMode", config.addressablesLoadMode);
            config.addressablesBuildMode = args.GetString("addressablesBuildMode", config.addressablesBuildMode);
            config.contentMode = args.GetString("contentMode", config.contentMode);
            config.previousContentStatePath = args.GetString("previousContentStatePath", config.previousContentStatePath);
            config.archiveContentStateFile = args.GetBool("archiveContentStateFile", config.archiveContentStateFile);
            // Legacy (kept for backward compatibility; no longer gates behavior).
            config.addressablesPersistRemoteProfile = args.GetBool("addressablesPersistRemoteProfile", config.addressablesPersistRemoteProfile);
            config.cdnBaseUrl = args.GetString("cdnBaseUrl", config.cdnBaseUrl);
            config.cdnAutoPrefixByVersion = args.GetBool("cdnAutoPrefixByVersion", config.cdnAutoPrefixByVersion);
            config.cdnPrefixPattern = args.GetString("cdnPrefixPattern", config.cdnPrefixPattern);
            config.cdnPrefix = args.GetString("cdnPrefix", config.cdnPrefix);
            config.cdnLocalFolder = args.GetString("cdnLocalFolder", config.cdnLocalFolder);
            config.cdnUseMd5 = args.GetBool("cdnUseMd5", config.cdnUseMd5);
            config.aliyunEndpoint = args.GetString("aliyunEndpoint", config.aliyunEndpoint);
            config.aliyunBucket = args.GetString("aliyunBucket", config.aliyunBucket);
            config.tencentCosRegion = args.GetString("tencentCosRegion", config.tencentCosRegion);
            config.tencentCosBucket = args.GetString("tencentCosBucket", config.tencentCosBucket);
            config.tencentCosAppId = args.GetString("tencentCosAppId", config.tencentCosAppId);
            config.tencentCosIsHttps = args.GetBool("tencentCosIsHttps", config.tencentCosIsHttps);
            config.tencentCosEndpointSuffix = args.GetString("tencentCosEndpointSuffix", config.tencentCosEndpointSuffix);
            config.tencentCosHost = args.GetString("tencentCosHost", config.tencentCosHost);
            config.appId = args.GetString("appId", config.appId);
            config.buildDesc = args.GetString("buildDesc", config.buildDesc);
            config.devtoolsPath = args.GetString("devtoolsPath", config.devtoolsPath);
            config.douyinProjectOutputDir = args.GetString("douyinProjectOutputDir", config.douyinProjectOutputDir);
            config.douyinIdeCliCommand = args.GetString("douyinIdeCliCommand", config.douyinIdeCliCommand);
            config.douyinUploadChannel = args.GetString("douyinUploadChannel", config.douyinUploadChannel);
            config.douyinDebugSymbolMode = args.GetInt("douyinDebugSymbolMode", config.douyinDebugSymbolMode);
            config.douyinProfiling = args.GetBool("douyinProfiling", config.douyinProfiling);
            config.douyinDevelopmentBuild = args.GetBool("douyinDevelopmentBuild", config.douyinDevelopmentBuild);
            config.douyinConnectProfiler = args.GetBool("douyinConnectProfiler", config.douyinConnectProfiler);
            config.douyinAllowDebugging = args.GetBool("douyinAllowDebugging", config.douyinAllowDebugging);
            config.douyinDeepProfiling = args.GetBool("douyinDeepProfiling", config.douyinDeepProfiling);
            config.douyinBrotliCompression = args.GetInt("douyinBrotliCompression", config.douyinBrotliCompression);
            config.douyinBuildOptionsOverride = args.GetInt("douyinBuildOptionsOverride", config.douyinBuildOptionsOverride);
            config.wechatProjectOutputDir = args.GetString("wechatProjectOutputDir", config.wechatProjectOutputDir);
            config.wechatAppId = args.GetString("wechatAppId", config.wechatAppId);
            config.wechatMemorySizeMb = args.GetInt("wechatMemorySizeMb", config.wechatMemorySizeMb);
            config.wechatPrivateKeyPath = args.GetString("wechatPrivateKeyPath", config.wechatPrivateKeyPath);
            config.wechatRobot = args.GetInt("wechatRobot", config.wechatRobot);
            config.wechatUploadVersion = args.GetString("wechatUploadVersion", config.wechatUploadVersion);
            config.wechatUploadDesc = args.GetString("wechatUploadDesc", config.wechatUploadDesc);
            config.tencentAdsUserActionSetId = args.GetString("tencentAdsUserActionSetId", config.tencentAdsUserActionSetId);
            config.douyinRewardedAdId = args.GetString("douyinRewardedAdId", config.douyinRewardedAdId);
            config.douyinInterstitialAdId = args.GetString("douyinInterstitialAdId", config.douyinInterstitialAdId);
            config.douyinBannerAdId = args.GetString("douyinBannerAdId", config.douyinBannerAdId);
            config.wechatRewardedAdId = args.GetString("wechatRewardedAdId", config.wechatRewardedAdId);
            config.wechatInterstitialAdId = args.GetString("wechatInterstitialAdId", config.wechatInterstitialAdId);
            config.wechatBannerAdId = args.GetString("wechatBannerAdId", config.wechatBannerAdId);
            config.wechatNativeAdId = args.GetString("wechatNativeAdId", config.wechatNativeAdId);
            config.stripPlatformUiNodes = args.GetBool("stripPlatformUiNodes", config.stripPlatformUiNodes);
            config.steps = args.GetString("steps", config.steps);
            config.uploadToPlatform = args.GetBool("uploadToPlatform", config.uploadToPlatform);
            config.resourcesOnly = args.GetBool("resourcesOnly", config.resourcesOnly);
            config.autoInstallDeps = args.GetBool("autoInstallDeps", config.autoInstallDeps);

            // If explicitly requested, force resource-only pipeline (avoid needing -steps).
            if (config.resourcesOnly)
            {
                config.steps = "Init,AddressablesBuild,CDNUpload";
                config.uploadToPlatform = false;
            }

            // Auto version-isolated prefix (computed at build time; does not write back to asset).
            // Manual override: if user explicitly passed -cdnPrefix, we respect it.
            if (config.cdnAutoPrefixByVersion && !args.Has("cdnPrefix"))
            {
                var version = (config.buildVersion ?? string.Empty).Trim();
                var platform = (config.targetPlatform ?? string.Empty).Trim().ToLowerInvariant();
                var pattern = string.IsNullOrEmpty(config.cdnPrefixPattern) ? "v{version}/{platform}" : config.cdnPrefixPattern;
                var computed = pattern.Replace("{version}", version).Replace("{platform}", platform).Trim().Trim('/');
                config.cdnPrefix = computed;
            }
            else if (args.Has("cdnPrefix") && !string.IsNullOrEmpty(config.cdnPrefix))
            {
                // Allow placeholder expansion when user explicitly overrides prefix.
                config.cdnPrefix = ExpandPrefixPlaceholders(config.cdnPrefix, config.buildVersion, config.targetPlatform);
            }
        }

        private static string ExpandPrefixPlaceholders(string prefix, string version, string platform)
        {
            var v = (version ?? string.Empty).Trim();
            var p = (platform ?? string.Empty).Trim().ToLowerInvariant();
            var s = (prefix ?? string.Empty);
            s = s.Replace("{version}", v).Replace("{platform}", p);
            return s.Trim().Trim('/');
        }

        private static bool Validate(BuildToolConfig config, out string error)
        {
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(config.targetPlatform))
            {
                error = "targetPlatform is required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(config.buildVersion))
            {
                error = "buildVersion is required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(config.outputRoot))
            {
                error = "outputRoot is required.";
                return false;
            }

            var contentMode = (config.contentMode ?? string.Empty).Trim();
            if (string.Equals(contentMode, "Update", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(config.previousContentStatePath))
                {
                    error = "previousContentStatePath is required when contentMode=Update.";
                    return false;
                }
            }

            return true;
        }

        private static bool TryMapBuildTarget(string targetPlatform, out BuildTarget buildTarget)
        {
            if (string.Equals(targetPlatform, "WebGL", StringComparison.OrdinalIgnoreCase))
            {
                buildTarget = BuildTarget.WebGL;
                return true;
            }

            // MiniGame variants (still WebGL build target).
            if (string.Equals(targetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(targetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase))
            {
                buildTarget = BuildTarget.WebGL;
                return true;
            }

            if (string.Equals(targetPlatform, "Android", StringComparison.OrdinalIgnoreCase))
            {
                buildTarget = BuildTarget.Android;
                return true;
            }

            if (string.Equals(targetPlatform, "iOS", StringComparison.OrdinalIgnoreCase))
            {
                buildTarget = BuildTarget.iOS;
                return true;
            }

            buildTarget = BuildTarget.NoTarget;
            return false;
        }

        private static string ToAbsolutePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            if (Path.IsPathRooted(path))
                return path;

            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return Path.GetFullPath(Path.Combine(projectRoot, path));
        }

        private static string NormalizeCrossPlatformPath(string path, string fallbackRelative, out string warning)
        {
            warning = string.Empty;
            var p = (path ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(p)) return p;

            var isWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

            // Windows drive abs: C:\... or C:/...
            var isWinDriveAbs = Regex.IsMatch(p, "^[A-Za-z]:[\\\\/].+");
            // Unix abs: /Users/... (also used on macOS/Linux)
            var isUnixAbs = p.StartsWith("/", StringComparison.Ordinal);

            if (!isWindows && isWinDriveAbs)
            {
                var fallback = (fallbackRelative ?? string.Empty).Trim();
                warning = $"Detected Windows absolute path on non-Windows OS: '{p}'. Fallback to '{fallback}'.";
                return fallback;
            }

            if (isWindows && isUnixAbs)
            {
                var fallback = (fallbackRelative ?? string.Empty).Trim();
                warning = $"Detected Unix absolute path on Windows: '{p}'. Fallback to '{fallback}'.";
                return fallback;
            }

            return p;
        }

        private static string ComposeCdnRemoteBase(string baseUrl, string prefix)
        {
            var trimmedBase = (baseUrl ?? string.Empty).Trim().TrimEnd('/');
            var trimmedPrefix = (prefix ?? string.Empty).Trim().Trim('/');

            if (string.IsNullOrEmpty(trimmedBase))
                return string.Empty;

            if (string.IsNullOrEmpty(trimmedPrefix))
                return trimmedBase;

            return $"{trimmedBase}/{trimmedPrefix}";
        }
    }
}
