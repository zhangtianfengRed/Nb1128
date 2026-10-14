using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Core
{
    /// <summary>
    /// P8SDK requires its JS files to exist under StreamingAssets/__cp_js_files.
    /// The upstream P8SDK editor initializer assumes there is only one "P8SDK" folder in the whole Assets,
    /// which is not true for this project (we have Assets/P8SDK and Assets/Editor/P8SDK).
    ///
    /// This utility performs a deterministic, build-friendly copy from known source paths.
    /// </summary>
    internal static class P8SdkStreamingAssetsUtility
    {
        private const string SubDir = "__cp_js_files";
        private const string BuildInputsDirName = "BuildInputs";
        private const string DerivedDirName = "P8SdkDerived";
        private const string KnownTtSdkFileName = "p8sdk-tt-2.0.33.js";
        private const string KnownTtSdkVersion = "2.0.33";
        private const string KnownSourceSha256 = "AF8C7D9C36438419FF35C035A93FF273C4FE9BB828B860E76A6A6B041FB7D477";
        private const string KnownGeneratedSha256 = "E7D5AA1A0E68B8E5E9505AF87EE6163BAEADCE15828444F175FD0FAAF00E20BF";

        internal static bool PrepareUnityStreamingAssets(out string message)
        {
            try
            {
                var destDir = Path.Combine(Application.streamingAssetsPath, SubDir);
                Directory.CreateDirectory(destDir);

                // Never allow a failed validation to leave an older SDK copy available to PlayerBuild.
                DeleteFiles(destDir, "p8sdk*.js");
                DeleteFiles(destDir, "p8sdk*.js.meta");

                var srcScriptsDir = Path.Combine(Application.dataPath, "P8SDK", "Scripts");
                var srcBridgeAbs = Path.Combine(srcScriptsDir, "p8sdk-bridge.js");
                var projectDir = Directory.GetParent(Application.dataPath)?.FullName;
                if (string.IsNullOrEmpty(projectDir))
                {
                    message = $"Could not resolve Unity project directory from dataPath={Application.dataPath}";
                    return false;
                }
                var generatedDir = Path.Combine(projectDir, BuildInputsDirName, DerivedDirName);

                if (!File.Exists(srcBridgeAbs))
                {
                    message = $"P8SDK bridge source missing: {srcBridgeAbs}";
                    return false;
                }

                if (!TryResolveValidatedTtSdkPath(srcScriptsDir, generatedDir, out var selectedTtAbs, out var resolveMessage))
                {
                    message = resolveMessage;
                    return false;
                }

                CopySelectedFiles(srcBridgeAbs, selectedTtAbs, destDir);

                AssetDatabase.Refresh();
                message = $"Prepared Unity StreamingAssets from validated generated SDK. dest={destDir} tt={Path.GetFileName(selectedTtAbs)}; {resolveMessage}";
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool CopyUnityStreamingAssetsToDouyinProject(string tmgRoot, out string message)
        {
            try
            {
                if (string.IsNullOrEmpty(tmgRoot) || !Directory.Exists(tmgRoot))
                {
                    message = $"tmgRoot invalid: {tmgRoot}";
                    return false;
                }

                var unitySrcDir = Path.Combine(Application.streamingAssetsPath, SubDir);
                if (!Directory.Exists(unitySrcDir))
                {
                    message = $"Unity src dir not found: {unitySrcDir}";
                    return false;
                }

                var files = Directory.GetFiles(unitySrcDir, "p8sdk*.js", SearchOption.TopDirectoryOnly);
                if (files.Length == 0)
                {
                    message = $"No p8sdk*.js found in Unity StreamingAssets: {unitySrcDir}";
                    return false;
                }

                var destDir = Path.Combine(tmgRoot, "StreamingAssets", SubDir);
                Directory.CreateDirectory(destDir);

                var copied = 0;
                foreach (var f in files)
                {
                    var dest = Path.Combine(destDir, Path.GetFileName(f));
                    File.Copy(f, dest, true);
                    copied++;
                }

                message = $"Copied {copied} files. src={unitySrcDir} dest={destDir}";
                return copied > 0;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        private static void DeleteFiles(string dir, string pattern)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var f in Directory.GetFiles(dir, pattern, SearchOption.TopDirectoryOnly))
            {
                File.Delete(f);
            }
        }

        internal static bool TryResolveValidatedTtSdkPath(
            string scriptsDir,
            string generatedDir,
            out string selectedPath,
            out string message)
        {
            selectedPath = null;
            var sourcePath = ResolveBestTtSdkPath(scriptsDir);
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                message = $"P8SDK versioned source missing: {scriptsDir}";
                return false;
            }

            var sourceFileName = Path.GetFileName(sourcePath);
            if (!TryParseTtSdkVersion(sourceFileName, out var sourceVersion))
            {
                message = $"P8SDK source filename has no valid SDK version: {sourceFileName}";
                return false;
            }

            if (!string.Equals(sourceFileName, KnownTtSdkFileName, StringComparison.Ordinal)
                || !string.Equals(sourceVersion, KnownTtSdkVersion, StringComparison.Ordinal))
            {
                message = $"P8SDK source version is not approved for generated substitution. selected={sourceFileName} version={sourceVersion} expected={KnownTtSdkFileName}";
                return false;
            }

            var sourceHash = ComputeSha256(sourcePath);
            if (!string.Equals(sourceHash, KnownSourceSha256, StringComparison.OrdinalIgnoreCase))
            {
                message = $"P8SDK source SHA256 mismatch. file={sourceFileName} expected={KnownSourceSha256} actual={sourceHash}";
                return false;
            }

            var generatedPath = Path.Combine(generatedDir ?? string.Empty, sourceFileName);
            if (!File.Exists(generatedPath))
            {
                message = $"P8SDK generated derivative missing for approved source: {generatedPath}";
                return false;
            }

            var generatedFileName = Path.GetFileName(generatedPath);
            if (!TryParseTtSdkVersion(generatedFileName, out var generatedVersion)
                || !string.Equals(generatedFileName, sourceFileName, StringComparison.Ordinal)
                || !string.Equals(generatedVersion, sourceVersion, StringComparison.Ordinal))
            {
                message = $"P8SDK generated derivative basename/version mismatch. source={sourceFileName} generated={generatedFileName}";
                return false;
            }

            var generatedHash = ComputeSha256(generatedPath);
            if (!string.Equals(generatedHash, KnownGeneratedSha256, StringComparison.OrdinalIgnoreCase))
            {
                message = $"P8SDK generated derivative SHA256 mismatch. file={generatedFileName} expected={KnownGeneratedSha256} actual={generatedHash}";
                return false;
            }

            selectedPath = generatedPath;
            message = $"source={sourceFileName} version={sourceVersion} sourceSha256={sourceHash} generatedSha256={generatedHash}";
            return true;
        }

        internal static void CopySelectedFiles(string bridgePath, string ttSdkPath, string destDir)
        {
            if (!File.Exists(bridgePath)) throw new FileNotFoundException("P8SDK bridge source missing.", bridgePath);
            if (!File.Exists(ttSdkPath)) throw new FileNotFoundException("P8SDK TT source missing.", ttSdkPath);
            if (string.IsNullOrEmpty(destDir)) throw new ArgumentException("Destination is required.", nameof(destDir));

            Directory.CreateDirectory(destDir);
            DeleteFiles(destDir, "p8sdk*.js");
            DeleteFiles(destDir, "p8sdk*.js.meta");
            File.Copy(bridgePath, Path.Combine(destDir, "p8sdk-bridge.js"), true);
            File.Copy(ttSdkPath, Path.Combine(destDir, Path.GetFileName(ttSdkPath)), true);
        }

        private static string ResolveBestTtSdkPath(string scriptsDir)
        {
            try
            {
                if (string.IsNullOrEmpty(scriptsDir) || !Directory.Exists(scriptsDir))
                    return null;

                // Prefer p8sdk-tt-<version>.js (pick highest semantic-ish version if multiple).
                var files = Directory.GetFiles(scriptsDir, "p8sdk-tt-*.js", SearchOption.TopDirectoryOnly);
                if (files == null || files.Length == 0)
                    return null;

                string best = null;
                Version bestVer = null;
                foreach (var f in files)
                {
                    var name = Path.GetFileNameWithoutExtension(f); // p8sdk-tt-2.0.33
                    var idx = name.IndexOf("p8sdk-tt-", StringComparison.OrdinalIgnoreCase);
                    var verStr = idx >= 0 ? name.Substring(idx + "p8sdk-tt-".Length) : null;
                    if (!string.IsNullOrEmpty(verStr) && Version.TryParse(verStr, out var v))
                    {
                        if (bestVer == null || v > bestVer)
                        {
                            bestVer = v;
                            best = f;
                        }
                    }
                    else if (best == null)
                    {
                        // fallback: keep the first one if we cannot parse version
                        best = f;
                    }
                }

                return best ?? files[0];
            }
            catch
            {
                return null;
            }
        }

        private static bool TryParseTtSdkVersion(string fileName, out string version)
        {
            const string prefix = "p8sdk-tt-";
            const string suffix = ".js";
            version = null;
            if (string.IsNullOrEmpty(fileName)
                || !fileName.StartsWith(prefix, StringComparison.Ordinal)
                || !fileName.EndsWith(suffix, StringComparison.Ordinal))
                return false;

            version = fileName.Substring(prefix.Length, fileName.Length - prefix.Length - suffix.Length);
            return Version.TryParse(version, out _);
        }

        private static string ComputeSha256(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
            }
        }
    }
}

