using System;

namespace P8SDKTT
{
    public struct OnActiveFuncOption
    {
        public Action success;
        public Action<GeneralCallbackData> fail;
    }
}