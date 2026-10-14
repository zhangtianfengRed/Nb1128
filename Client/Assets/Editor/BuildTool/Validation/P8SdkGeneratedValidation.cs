using System;
using System.Collections.Generic;
using System.IO;
using BuildTool.Config;
using BuildTool.Core;
using BuildTool.Steps;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Validation
{
    public static class P8SdkGeneratedValidation
    {
        public static void Run()
        {
            var scriptsDir = Path.Combine(Application.dataPath, "P8SDK", "Scripts");
            var projectDir = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrEmpty(projectDir))
                throw new InvalidOperationException($"Could not resolve project root from {Application.dataPath}");
            var generatedDir = Path.Combine(projectDir, "BuildInputs", "P8SdkDerived");
            if (!P8SdkStreamingAssetsUtility.TryResolveValidatedTtSdkPath(
                    scriptsDir,
                    generatedDir,
                    out var selectedPath,
                    out var selectionMessage))
            {
                throw new InvalidOperationException(selectionMessage);
            }

            var expectedGeneratedPath = Path.Combine(generatedDir, Path.GetFileName(selectedPath));
            if (!string.Equals(
                    Path.GetFullPath(selectedPath),
                    Path.GetFullPath(expectedGeneratedPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Utility did not select Generated SDK: {selectedPath}");
            }

            var tempDir = Path.Combine(
                Path.GetTempPath(),
                "numberBattle-p8sdk-generated-validation-" + Guid.NewGuid().ToString("N"));
            try
            {
                var bridgePath = Path.Combine(scriptsDir, "p8sdk-bridge.js");
                P8SdkStreamingAssetsUtility.CopySelectedFiles(bridgePath, selectedPath, tempDir);

                var copiedBridge = Path.Combine(tempDir, "p8sdk-bridge.js");
                var copiedSdk = Path.Combine(tempDir, Path.GetFileName(selectedPath));
                var copiedFiles = Directory.GetFiles(tempDir, "p8sdk*.js", SearchOption.TopDirectoryOnly);
                if (copiedFiles.Length != 2
                    || !FilesEqual(bridgePath, copiedBridge)
                    || !FilesEqual(selectedPath, copiedSdk))
                {
                    throw new InvalidOperationException(
                        $"Validated P8SDK copy mismatch. fileCount={copiedFiles.Length} dest={tempDir}");
                }

                ValidateRejectionCases(
                    Path.Combine(scriptsDir, Path.GetFileName(selectedPath)),
                    selectedPath,
                    tempDir);
                ValidateFailureCleanupFinalizer(tempDir);

                Debug.Log(
                    $"[P8SdkGeneratedValidation] PASS. selected={selectedPath}; "
                    + $"copiedBasename={Path.GetFileName(copiedSdk)}; copiedBytes={new FileInfo(copiedSdk).Length}; "
                    + $"rejectedCases=3; failureCleanup=PASS; {selectionMessage}");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        private static void ValidateFailureCleanupFinalizer(string tempRoot)
        {
            var cleanupDir = Path.Combine(tempRoot, "failure-cleanup", "__cp_js_files");
            Directory.CreateDirectory(cleanupDir);

            var config = ScriptableObject.CreateInstance<BuildToolConfig>();
            try
            {
                var context = new BuildContext(
                    config,
                    new CommandLineArgs(new Dictionary<string, string>()),
                    BuildTarget.WebGL,
                    "Douyin",
                    tempRoot,
                    tempRoot,
                    tempRoot,
                    string.Empty,
                    string.Empty);

                PlayerBuildStep.RegisterP8StreamingAssetsCleanup(context, cleanupDir);
                File.WriteAllText(Path.Combine(cleanupDir, "p8sdk-tt-half-written.js"), "partial");
                File.WriteAllText(Path.Combine(cleanupDir, "p8sdk-tt-half-written.js.meta"), "partial-meta");

                foreach (var finalizer in context.Finalizers)
                    finalizer(context);

                if (Directory.GetFiles(cleanupDir, "p8sdk*.js*", SearchOption.TopDirectoryOnly).Length != 0
                    || !context.Meta.TryGetValue("p8.streamingAssets.cleanup", out var result)
                    || !string.Equals(result, "ok", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "P8SDK cleanup finalizer did not remove half-written StreamingAssets files.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static void ValidateRejectionCases(
            string sourcePath,
            string generatedPath,
            string tempRoot)
        {
            var sourceTamperedScripts = Path.Combine(tempRoot, "source-tampered", "Scripts");
            var sourceTamperedGenerated = Path.Combine(tempRoot, "source-tampered", "Generated");
            CopyFixture(sourcePath, generatedPath, sourceTamperedScripts, sourceTamperedGenerated);
            File.AppendAllText(Path.Combine(sourceTamperedScripts, Path.GetFileName(sourcePath)), "\n");
            AssertRejected(sourceTamperedScripts, sourceTamperedGenerated, "source SHA256 mismatch");

            var generatedTamperedScripts = Path.Combine(tempRoot, "generated-tampered", "Scripts");
            var generatedTamperedGenerated = Path.Combine(tempRoot, "generated-tampered", "Generated");
            CopyFixture(sourcePath, generatedPath, generatedTamperedScripts, generatedTamperedGenerated);
            File.AppendAllText(Path.Combine(generatedTamperedGenerated, Path.GetFileName(generatedPath)), "\n");
            AssertRejected(generatedTamperedScripts, generatedTamperedGenerated, "generated derivative SHA256 mismatch");

            const string unapprovedFileName = "p8sdk-tt-2.0.34.js";
            var unapprovedScripts = Path.Combine(tempRoot, "unapproved-version", "Scripts");
            var unapprovedGenerated = Path.Combine(tempRoot, "unapproved-version", "Generated");
            Directory.CreateDirectory(unapprovedScripts);
            Directory.CreateDirectory(unapprovedGenerated);
            File.Copy(sourcePath, Path.Combine(unapprovedScripts, unapprovedFileName));
            File.Copy(generatedPath, Path.Combine(unapprovedGenerated, unapprovedFileName));
            AssertRejected(unapprovedScripts, unapprovedGenerated, "not approved");
        }

        private static void CopyFixture(
            string sourcePath,
            string generatedPath,
            string scriptsDir,
            string generatedDir)
        {
            Directory.CreateDirectory(scriptsDir);
            Directory.CreateDirectory(generatedDir);
            File.Copy(sourcePath, Path.Combine(scriptsDir, Path.GetFileName(sourcePath)));
            File.Copy(generatedPath, Path.Combine(generatedDir, Path.GetFileName(generatedPath)));
        }

        private static void AssertRejected(string scriptsDir, string generatedDir, string expectedMessage)
        {
            if (P8SdkStreamingAssetsUtility.TryResolveValidatedTtSdkPath(
                    scriptsDir,
                    generatedDir,
                    out var selectedPath,
                    out var message))
            {
                throw new InvalidOperationException(
                    $"Invalid P8SDK fixture was accepted: {selectedPath}");
            }

            if (string.IsNullOrEmpty(message)
                || message.IndexOf(expectedMessage, StringComparison.OrdinalIgnoreCase) < 0)
            {
                throw new InvalidOperationException(
                    $"Invalid P8SDK fixture failed without expected diagnostic '{expectedMessage}': {message}");
            }
        }

        private static bool FilesEqual(string left, string right)
        {
            var leftInfo = new FileInfo(left);
            var rightInfo = new FileInfo(right);
            if (!leftInfo.Exists || !rightInfo.Exists || leftInfo.Length != rightInfo.Length)
                return false;

            var leftBytes = File.ReadAllBytes(left);
            var rightBytes = File.ReadAllBytes(right);
            for (var i = 0; i < leftBytes.Length; i++)
            {
                if (leftBytes[i] != rightBytes[i])
                    return false;
            }
            return true;
        }
    }
}
