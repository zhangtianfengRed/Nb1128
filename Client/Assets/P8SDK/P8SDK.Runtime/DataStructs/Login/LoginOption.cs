using System;

namespace P8SDKTT
{
    public struct LoginOption
    {
        public Action<LoginResult> success;
        public Action<GeneralCallbackData> fail;
    }
}