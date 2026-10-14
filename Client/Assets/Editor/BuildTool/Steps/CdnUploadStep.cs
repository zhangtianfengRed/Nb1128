using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BuildTool.Core;
using BuildTool.Providers;

namespace BuildTool.Steps
{
    internal sealed class CdnUploadStep : IBuildStep
    {
        public string Name => "CDNUpload";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            if (!CdnProviderRegistry.TryCreate(context, out var provider, out var error))
            {
                return StepResult.Fail(Name, BuildErrorCode.CDNUploadFailed, DateTime.UtcNow - start, error);
            }

            if (provider == null)
            {
                BuildLog.Info("CDN upload skipped.");
                return StepResult.Success(Name, DateTime.UtcNow - start);
            }

            // 1) Upload Addressables output (ServerData/[BuildTarget]) to: <cdnPrefix>/ServerData/[BuildTarget]
            var addressablesTargetDir = Path.Combine(context.AddressablesOutputAbs, context.BuildTarget.ToString());
            var addressablesFolder = Directory.Exists(addressablesTargetDir) ? addressablesTargetDir : context.AddressablesOutputAbs;
            var addressablesRemotePrefix = ComposeRemotePrefix(context, addressablesFolder == addressablesTargetDir);

            var addressablesFileCount = Directory.Exists(addressablesFolder)
                ? Directory.GetFiles(addressablesFolder, "*", SearchOption.AllDirectories).Length
                : 0;

            context.Meta["cdn.upload.provider"] = provider.Name;
            context.Meta["cdn.upload.localFolder"] = addressablesFolder;
            context.Meta["cdn.upload.remotePrefix"] = addressablesRemotePrefix;
            context.Meta["cdn.upload.fileCount"] = addressablesFileCount.ToString();

            BuildLog.Info($"CDN Upload(Addressables): provider={provider.Name} local='{addressablesFolder}' remotePrefix='{addressablesRemotePrefix}' files={addressablesFileCount}");

            if (addressablesFileCount <= 0)
            {
                return StepResult.Fail(
                    Name,
                    BuildErrorCode.CDNUploadFailed,
                    DateTime.UtcNow - start,
                    $"No Addressables files to upload. localFolder='{addressablesFolder}'. Check Addressables build output path/profile.");
            }

            if (!provider.UploadFolder(addressablesFolder, addressablesRemotePrefix, out var addressablesUploadError))
            {
                return StepResult.Fail(Name, BuildErrorCode.CDNUploadFailed, DateTime.UtcNow - start, addressablesUploadError);
            }

            // 2) Upload StreamingAssets/aa from the generated mini-game project (Douyin/WeChat, etc) to: <cdnPrefix>/aa
            TryUploadAaFolder(context, provider);

            // 2.5) WeChat: runtime may request files under "<CDN>/<cdnPrefix>/StreamingAssets/*" directly.
            // Upload the whole "webgl" folder (preserve structure) to CDN root prefix so paths like
            // "<cdnPrefix>/StreamingAssets/aa/settings.json" work.
            TryUploadWeChatWebglFolder(context, provider);

            // 3) WeChat: upload main package binaries to CDN root prefix (required for WebGL data/wasm to be fetched from CDN).
            TryUploadWeChatMainPackageFiles(context, provider);

            return StepResult.Success(Name, DateTime.UtcNow - start, $"Provider={provider.Name}");
        }

        private static string ComposeRemotePrefix(BuildContext context, bool includesBuildTarget)
        {
            var addressablesFolderName = Path.GetFileName(context.AddressablesOutputAbs.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (includesBuildTarget)
                return CombinePrefix(context.Config.cdnPrefix, addressablesFolderName, context.BuildTarget.ToString());

            return CombinePrefix(context.Config.cdnPrefix, addressablesFolderName);
        }

        private static void TryUploadAaFolder(BuildContext context, ICdnProvider provider)
        {
            try
            {
                if (provider == null) return;

                // IMPORTANT:
                // For Douyin, runtime reads settings/catalog via "<DATA_CDN>/aa/*" from the generated mini-game project,
                // so we MUST upload StreamingAssets/aa from that project output.
                // (AddressablesBuild may happen later; we rely on pre-build Addressables profile override to make
                //  the generated aa point to the correct versioned CDN.)
                if (!TryResolveStreamingAssetsAaFolder(context, out var aaFolder))
                {
                    // Fallback: generate a minimal aa from ServerData/[BuildTarget] when platform output doesn't contain it.
                    if (!TryPrepareAaStagingFolder(context, out aaFolder))
                        return;
                }

                var aaRemotePrefix = CombinePrefix(context.Config.cdnPrefix, "aa");
                var aaFileCount = Directory.GetFiles(aaFolder, "*", SearchOption.AllDirectories).Length;

                context.Meta["cdn.upload.aa.localFolder"] = aaFolder;
                context.Meta["cdn.upload.aa.remotePrefix"] = aaRemotePrefix;
                context.Meta["cdn.upload.aa.fileCount"] = aaFileCount.ToString();

                BuildLog.Info($"CDN Upload(AA): local='{aaFolder}' remotePrefix='{aaRemotePrefix}' files={aaFileCount}");

                if (aaFileCount <= 0)
                {
                    BuildLog.Warn($"Skip AA upload (empty): localFolder='{aaFolder}'");
                    return;
                }

                if (!provider.UploadFolder(aaFolder, aaRemotePrefix, out var err))
                {
                    // Do not fail the whole build for AA upload by default; Addressables upload is the primary output.
                    BuildLog.Warn($"AA upload failed: {err}");
                }
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"TryUploadAaFolder failed: {ex.Message}");
            }
        }

        private static bool TryPrepareAaStagingFolder(BuildContext context, out string stagingFolder)
        {
            stagingFolder = null;
            try
            {
                var addrOut = Path.Combine(context.AddressablesOutputAbs, context.BuildTarget.ToString());
                if (!Directory.Exists(addrOut))
                    return false;

                var catalog = Path.Combine(addrOut, "catalog.json");
                var settings = Path.Combine(addrOut, "settings.json");
                var linkDir = Path.Combine(addrOut, "AddressablesLink");

                if (!File.Exists(catalog) || !File.Exists(settings))
                    return false;

                var root = Path.Combine(context.OutputRootAbs ?? string.Empty, "_cdn_upload", "aa");
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
                Directory.CreateDirectory(root);

                File.Copy(catalog, Path.Combine(root, "catalog.json"), overwrite: true);
                File.Copy(settings, Path.Combine(root, "settings.json"), overwrite: true);

                if (Directory.Exists(linkDir))
                {
                    CopyDirectory(linkDir, Path.Combine(root, "AddressablesLink"));
                }

                stagingFolder = root;
                return true;
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Prepare AA staging failed: {ex.Message}");
                stagingFolder = null;
                return false;
            }
        }

        private static bool TryResolveStreamingAssetsAaFolder(BuildContext context, out string aaFolder)
        {
            aaFolder = null;

            // Prefer platform project output folder produced by platform builder.
            context.Meta.TryGetValue("platform.projectPath", out var projectPath);
            projectPath = (projectPath ?? string.Empty).Trim().TrimEnd('\\', '/');

            // Common outputs:
            // - <projectPath>/tt-minigame/StreamingAssets/aa
            // - <projectPath>/minigame/StreamingAssets/aa (WeChat WASM SDK)
            // - <projectPath>/StreamingAssets/aa
            // - <projectPath> might itself be the 'tt-minigame' folder
            var candidates = new[]
            {
                string.IsNullOrEmpty(projectPath) ? null : Path.Combine(projectPath, "tt-minigame", "StreamingAssets", "aa"),
                string.IsNullOrEmpty(projectPath) ? null : Path.Combine(projectPath, "minigame", "StreamingAssets", "aa"),
                string.IsNullOrEmpty(projectPath) ? null : Path.Combine(projectPath, "StreamingAssets", "aa"),
            };

            foreach (var c in candidates)
            {
                if (string.IsNullOrEmpty(c)) continue;
                if (Directory.Exists(c))
                {
                    aaFolder = c;
                    return true;
                }
            }

            return false;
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

        private static string CombinePrefix(params string[] parts)
        {
            var combined = string.Empty;
            foreach (var p in parts)
            {
                var trimmed = (p ?? string.Empty).Trim().Trim('/');
                if (string.IsNullOrEmpty(trimmed))
                    continue;

                combined = string.IsNullOrEmpty(combined) ? trimmed : $"{combined}/{trimmed}";
            }

            return combined;
        }

        private static void TryUploadWeChatMainPackageFiles(BuildContext context, ICdnProvider provider)
        {
            try
            {
                if (provider == null) return;
                if (!string.Equals(context.TargetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase))
                    return;

                // Only meaningful when CDN base url is configured.
                if (string.IsNullOrWhiteSpace(context.Config.cdnBaseUrl))
                    return;

                if (!TryPrepareWeChatMainPackageStagingFolder(context, out var stagingFolder, out var matchedFiles))
                {
                    if (matchedFiles == 0)
                        BuildLog.Warn("WeChat main package files not found; skip uploading webgl.data/bin.txt and wasm.br.");
                    return;
                }

                var remotePrefix = (context.Config.cdnPrefix ?? string.Empty).Trim().Trim('/');
                var fileCount = Directory.GetFiles(stagingFolder, "*", SearchOption.AllDirectories).Length;

                context.Meta["cdn.upload.wechatMain.localFolder"] = stagingFolder;
                context.Meta["cdn.upload.wechatMain.remotePrefix"] = remotePrefix;
                context.Meta["cdn.upload.wechatMain.fileCount"] = fileCount.ToString();

                BuildLog.Info($"CDN Upload(WeChatMain): local='{stagingFolder}' remotePrefix='{remotePrefix}' files={fileCount}");

                if (fileCount <= 0) return;

                if (!provider.UploadFolder(stagingFolder, remotePrefix, out var err))
                {
                    BuildLog.Warn($"WeChat main package upload failed: {err}");
                }
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"TryUploadWeChatMainPackageFiles failed: {ex.Message}");
            }
        }

        private static void TryUploadWeChatWebglFolder(BuildContext context, ICdnProvider provider)
        {
            try
            {
                if (provider == null) return;
                if (!string.Equals(context.TargetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase))
                    return;

                if (string.IsNullOrWhiteSpace(context.Config.cdnBaseUrl))
                    return;

                if (!TryResolveWeChatProjectContainer(context, out var containerAbs))
                    return;

                var webglFolder = Path.Combine(containerAbs, "webgl");
                if (!Directory.Exists(webglFolder))
                {
                    BuildLog.Warn($"WeChat webgl folder not found; skip uploading full webgl folder. path='{webglFolder}'");
                    return;
                }

                var remotePrefix = (context.Config.cdnPrefix ?? string.Empty).Trim().Trim('/');
                var fileCount = Directory.GetFiles(webglFolder, "*", SearchOption.AllDirectories).Length;
                if (fileCount <= 0) return;

                context.Meta["cdn.upload.wechatWebgl.localFolder"] = webglFolder;
                context.Meta["cdn.upload.wechatWebgl.remotePrefix"] = remotePrefix;
                context.Meta["cdn.upload.wechatWebgl.fileCount"] = fileCount.ToString();

                BuildLog.Info($"CDN Upload(WeChatWebgl): local='{webglFolder}' remotePrefix='{remotePrefix}' files={fileCount}");

                if (!provider.UploadFolder(webglFolder, remotePrefix, out var err))
                {
                    BuildLog.Warn($"WeChat webgl folder upload failed: {err}");
                }
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"TryUploadWeChatWebglFolder failed: {ex.Message}");
            }
        }

        private static bool TryResolveWeChatProjectContainer(BuildContext context, out string containerAbs)
        {
            containerAbs = null;
            try
            {
                if (context?.Meta == null) return false;

                context.Meta.TryGetValue("platform.projectContainerPath", out var container);
                container = (container ?? string.Empty).Trim().TrimEnd('\\', '/');
                if (!string.IsNullOrEmpty(container) && Directory.Exists(container))
                {
                    containerAbs = container;
                    return true;
                }

                context.Meta.TryGetValue("platform.projectPath", out var projectPath);
                projectPath = (projectPath ?? string.Empty).Trim().TrimEnd('\\', '/');
                if (!string.IsNullOrEmpty(projectPath))
                {
                    var parent = Path.GetDirectoryName(projectPath);
                    if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                    {
                        containerAbs = parent;
                        return true;
                    }
                }

                return false;
            }
            catch
            {
                containerAbs = null;
                return false;
            }
        }

        private static bool TryPrepareWeChatMainPackageStagingFolder(BuildContext context, out string stagingFolder, out int matchedFiles)
        {
            stagingFolder = null;
            matchedFiles = 0;

            try
            {
                if (context?.Meta == null) return false;

                if (!TryResolveWeChatProjectContainer(context, out var container))
                    return false;

                // Candidates based on WXConvertCore:
                // - <DST>/webgl  (Build output)
                // - <DST>/minigame/wasmcode (wasm br)
                // - <DST>/minigame/data-package (data bin.txt / br)
                var candidates = new[]
                {
                    Path.Combine(container, "webgl"),
                    Path.Combine(container, "minigame", "wasmcode"),
                    Path.Combine(container, "minigame", "data-package"),
                };

                var patterns = new[]
                {
                    "*.webgl.data.unityweb.bin.txt",
                    "*.webgl.data.unityweb.bin.br",
                    "*.webgl.wasm.code.unityweb.wasm.br",
                };

                var found = new List<string>();
                foreach (var dir in candidates)
                {
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                    foreach (var pat in patterns)
                    {
                        try
                        {
                            var files = Directory.GetFiles(dir, pat, SearchOption.AllDirectories);
                            if (files != null && files.Length > 0)
                                found.AddRange(files);
                        }
                        catch
                        {
                            // ignore per-dir failures
                        }
                    }
                }

                // Deduplicate by full path
                var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var list = new List<string>();
                foreach (var f in found)
                {
                    if (string.IsNullOrEmpty(f)) continue;
                    if (unique.Add(f))
                        list.Add(f);
                }

                matchedFiles = list.Count;
                if (matchedFiles <= 0)
                    return false;

                var root = Path.Combine(context.OutputRootAbs ?? string.Empty, "_cdn_upload", "wechat_main");
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
                Directory.CreateDirectory(root);

                // Upload to CDN root prefix (cdnPrefix/<fileName>), stage flat.
                foreach (var src in list)
                {
                    var name = Path.GetFileName(src);
                    if (string.IsNullOrEmpty(name)) continue;
                    File.Copy(src, Path.Combine(root, name), overwrite: true);
                }

                stagingFolder = root;
                return true;
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Prepare WeChat main package staging failed: {ex.Message}");
                stagingFolder = null;
                matchedFiles = 0;
                return false;
            }
        }
    }
}

