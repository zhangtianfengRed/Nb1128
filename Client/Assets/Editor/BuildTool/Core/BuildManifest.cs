using System;
using System.Collections.Generic;

namespace BuildTool.Core
{
    [Serializable]
    internal sealed class BuildManifest
    {
        public string unityVersion;
        public string targetPlatform;
        public string buildVersion;
        public string cdnProvider;
        public string cdnRemoteBaseUrl;
        public string outputRoot;
        public string addressablesOutput;
        public string playerOutput;
        public string steps;
        public string startTimeUtc;
        public string endTimeUtc;
        public string result;
        public List<BuildStepRecord> stepRecords = new List<BuildStepRecord>();
        public List<BuildMetaRecord> meta = new List<BuildMetaRecord>();
    }

    [Serializable]
    internal sealed class BuildStepRecord
    {
        public string step;
        public string status;
        public string errorCode;
        public string durationMs;
        public string message;
    }

    [Serializable]
    internal sealed class BuildMetaRecord
    {
        public string key;
        public string value;
    }
}

