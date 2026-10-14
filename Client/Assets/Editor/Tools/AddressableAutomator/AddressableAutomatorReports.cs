using System;
using System.Collections.Generic;

namespace AddressableAutomator
{
    public enum AutomatorAction
    {
        None = 0,
        AddEntry = 1,
        UpdateEntry = 2,
        MoveGroup = 3,
        AddLabel = 4,
        Conflict = 5,
        Skip = 6
    }

    [Serializable]
    public class AutoImportPreviewItem
    {
        public string AssetPath;
        public string Rule;
        public string TargetGroup;
        public string TargetAddress;
        public string Labels;
        public AutomatorAction Action;
        public string Reason;
    }

    [Serializable]
    public class AutoLabelPreviewItem
    {
        public string AssetPath;
        public string Rule;
        public string TargetGroup;
        public string TargetAddress;
        public string Labels;
        public AutomatorAction Action;
        public string Reason;
    }
}

