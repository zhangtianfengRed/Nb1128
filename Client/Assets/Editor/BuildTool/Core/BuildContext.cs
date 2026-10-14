using System;
using System.Collections.Generic;
using System.IO;
using BuildTool.Config;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Core
{
    internal sealed class BuildContext
    {
        internal BuildToolConfig Config { get; }
        internal CommandLineArgs Args { get; }

        internal string ProjectPath { get; }
        internal string OutputRootAbs { get; }
        internal string AddressablesOutputAbs { get; }
        internal string PlayerOutputAbs { get; }

        internal string TargetPlatform { get; }
        internal BuildTarget BuildTarget { get; }
        internal string BuildVersion { get; }
        internal bool IsDebug { get; }
        internal string CdnProvider { get; }
        internal string CdnBaseUrl { get; }
        internal string CdnPrefix { get; }
        internal string CdnRemoteBaseUrl { get; }
        internal string CdnAddressablesBaseUrl { get; }
        internal bool UploadToPlatform { get; }
        internal string StepsCsv { get; }

        internal DateTime StartTimeUtc { get; } = DateTime.UtcNow;

        internal Dictionary<string, string> Meta { get; } = new Dictionary<string, string>();

        /// <summary>
        /// Finalizers that must run when the pipeline finishes (success or failure).
        /// Used for temporary build artifacts cleanup.
        /// </summary>
        internal List<Action<BuildContext>> Finalizers { get; } = new List<Action<BuildContext>>();

        internal BuildContext(
            BuildToolConfig config,
            CommandLineArgs args,
            BuildTarget buildTarget,
            string targetPlatform,
            string outputRootAbs,
            string addressablesOutputAbs,
            string playerOutputAbs,
            string cdnRemoteBaseUrl,
            string cdnAddressablesBaseUrl)
        {
            Config = config;
            Args = args;

            ProjectPath = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            OutputRootAbs = outputRootAbs;
            AddressablesOutputAbs = addressablesOutputAbs;
            PlayerOutputAbs = playerOutputAbs;

            TargetPlatform = targetPlatform;
            BuildTarget = buildTarget;
            BuildVersion = config.buildVersion;
            IsDebug = config.isDebug;
            CdnProvider = config.cdnProvider;
            CdnBaseUrl = config.cdnBaseUrl;
            CdnPrefix = config.cdnPrefix;
            CdnRemoteBaseUrl = cdnRemoteBaseUrl;
            CdnAddressablesBaseUrl = cdnAddressablesBaseUrl;
            UploadToPlatform = config.uploadToPlatform;
            StepsCsv = config.steps;
        }
    }
}

