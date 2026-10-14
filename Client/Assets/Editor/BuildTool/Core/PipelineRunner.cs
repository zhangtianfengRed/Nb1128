using System;
using System.Collections.Generic;
using System.IO;
using BuildTool.Config;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Core
{
    internal sealed class PipelineRunner
    {
        private readonly List<IBuildStep> _steps;

        internal PipelineRunner(List<IBuildStep> steps)
        {
            _steps = steps;
        }

        internal BuildErrorCode Run(BuildContext context)
        {
            var manifest = new BuildManifest
            {
                unityVersion = Application.unityVersion,
                targetPlatform = context.TargetPlatform,
                buildVersion = context.BuildVersion,
                cdnProvider = context.CdnProvider,
                cdnRemoteBaseUrl = context.CdnRemoteBaseUrl,
                outputRoot = context.OutputRootAbs,
                addressablesOutput = context.AddressablesOutputAbs,
                playerOutput = context.PlayerOutputAbs,
                steps = context.StepsCsv,
                startTimeUtc = context.StartTimeUtc.ToString("O")
            };

            BuildErrorCode finalCode = BuildErrorCode.Succeeded;
            try
            {
                // Ensure output folders exist even when Init step is disabled (e.g. Deploy-only / custom steps).
                TryEnsureDir(context.OutputRootAbs);
                TryEnsureDir(context.AddressablesOutputAbs);
                TryEnsureDir(context.PlayerOutputAbs);

                foreach (var step in _steps)
                {
                    if (!step.IsEnabled(context))
                        continue;

                    BuildLog.StepStart(step.Name);
                    var start = DateTime.UtcNow;
                    StepResult result;
                    try
                    {
                        result = step.Execute(context);
                    }
                    catch (Exception ex)
                    {
                        var duration = DateTime.UtcNow - start;
                        result = StepResult.Fail(step.Name, BuildErrorCode.UnhandledException, duration, ex.Message);
                        BuildLog.Fatal($"Step {step.Name} threw exception.", ex);
                    }

                    BuildLog.StepEnd(step.Name);
                    manifest.stepRecords.Add(new BuildStepRecord
                    {
                        step = result.StepName,
                        status = result.Succeeded ? "Succeeded" : "Failed",
                        errorCode = result.ErrorCode.ToString(),
                        durationMs = ((long)result.Duration.TotalMilliseconds).ToString(),
                        message = result.Message
                    });

                    if (!result.Succeeded)
                    {
                        finalCode = result.ErrorCode;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                BuildLog.Fatal("Pipeline failed with unhandled exception.", ex);
                finalCode = BuildErrorCode.UnhandledException;
            }
            finally
            {
                // Run finalizers before capturing meta, so cleanup results can be written into the manifest.
                try
                {
                    if (context.Finalizers != null && context.Finalizers.Count > 0)
                    {
                        for (var i = context.Finalizers.Count - 1; i >= 0; i--)
                        {
                            try
                            {
                                context.Finalizers[i]?.Invoke(context);
                            }
                            catch (Exception ex)
                            {
                                BuildLog.Warn($"Finalizer threw exception: {ex.Message}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    BuildLog.Warn($"Finalizers execution failed: {ex.Message}");
                }

                manifest.endTimeUtc = DateTime.UtcNow.ToString("O");
                manifest.result = finalCode.ToString();

                // Capture latest meta at the end (steps may add/update it during the run).
                manifest.meta.Clear();
                foreach (var kv in context.Meta)
                    manifest.meta.Add(new BuildMetaRecord { key = kv.Key, value = kv.Value });

                WriteManifest(context, manifest);

                var manifestPath = Path.Combine(context.OutputRootAbs, "build-manifest.json");
                if (finalCode == BuildErrorCode.Succeeded)
                    BuildLog.ResultSucceeded($"Result={finalCode} Manifest={manifestPath}");
                else
                    BuildLog.ResultFailed($"Result={finalCode} Manifest={manifestPath}");
            }

            return finalCode;
        }

        private static void TryEnsureDir(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return;
                Directory.CreateDirectory(path);
            }
            catch
            {
                // ignore (step will fail later with a clearer error if path is invalid)
            }
        }

        private static void WriteManifest(BuildContext context, BuildManifest manifest)
        {
            try
            {
                Directory.CreateDirectory(context.OutputRootAbs);
                var path = Path.Combine(context.OutputRootAbs, "build-manifest.json");
                var json = JsonUtility.ToJson(manifest, true);
                File.WriteAllText(path, json);
                BuildLog.Info($"Manifest written: {path}");
            }
            catch (Exception ex)
            {
                BuildLog.Warn($"Failed to write manifest: {ex.Message}");
            }
        }
    }
}

