using System;
using UnityEditor;

namespace BuildTool.Editor
{
    internal static class DouyinTmgCredentials
    {
        internal const string EnvEmail = "DOUYIN_TMG_EMAIL";
        internal const string EnvPassword = "DOUYIN_TMG_PASSWORD";
        internal const string EnvProxy = "DOUYIN_TMG_PROXY";

        internal static bool HasProcessCredentials()
        {
            var e = Environment.GetEnvironmentVariable(EnvEmail) ?? string.Empty;
            var p = Environment.GetEnvironmentVariable(EnvPassword) ?? string.Empty;
            return !string.IsNullOrWhiteSpace(e) && !string.IsNullOrWhiteSpace(p);
        }

        internal static void ApplyToProcess(string email, string password)
        {
            Environment.SetEnvironmentVariable(EnvEmail, email ?? string.Empty, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(EnvPassword, password ?? string.Empty, EnvironmentVariableTarget.Process);
        }

        internal static void ApplyToWindowsUser(string email, string password)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                return;

            Environment.SetEnvironmentVariable(EnvEmail, email ?? string.Empty, EnvironmentVariableTarget.User);
            Environment.SetEnvironmentVariable(EnvPassword, password ?? string.Empty, EnvironmentVariableTarget.User);
        }
    }
}

