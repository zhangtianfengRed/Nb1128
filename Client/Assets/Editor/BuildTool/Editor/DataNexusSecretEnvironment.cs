using System;
using BuildTool.Config;

namespace BuildTool.Editor
{
    /// <summary>
    /// Resolves and validates the DataNexus credential for an editor build.
    /// Secret values are read only from the environment and are never persisted.
    /// </summary>
    public static class DataNexusSecretEnvironment
    {
        private const string DefaultSecretEnvVarName = "DATANEXUS_SECRET_KEY";

        public static bool TryResolve(
            BuildToolConfig config,
            out string secretKey,
            out string envVarName,
            out string error)
        {
            secretKey = string.Empty;
            envVarName = (config?.tencentAdsSecretEnvVarName ?? string.Empty).Trim();
            error = string.Empty;

            // Backward compatibility for configs serialized before per-product variables existed.
            if (string.IsNullOrEmpty(envVarName))
            {
                envVarName = DefaultSecretEnvVarName;
            }

            if (!IsValidEnvironmentVariableName(envVarName))
            {
                error = $"DataNexus secret environment variable name is invalid: {envVarName}";
                return false;
            }

            secretKey = (Environment.GetEnvironmentVariable(envVarName) ?? string.Empty).Trim();
            if (!IsValidSecretKey(secretKey))
            {
                secretKey = string.Empty;
                error = $"{envVarName} is missing or invalid.";
                return false;
            }

            return true;
        }

        internal static bool IsValidSecretKey(string value)
        {
            var key = (value ?? string.Empty).Trim();
            if (key.Length != 32) return false;

            for (var i = 0; i < key.Length; i++)
            {
                var c = key[i];
                var isHex = (c >= '0' && c <= '9') ||
                            (c >= 'a' && c <= 'f') ||
                            (c >= 'A' && c <= 'F');
                if (!isHex) return false;
            }

            return true;
        }

        private static bool IsValidEnvironmentVariableName(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            var first = value[0];
            if (!(first == '_' || (first >= 'A' && first <= 'Z') || (first >= 'a' && first <= 'z')))
                return false;

            for (var i = 1; i < value.Length; i++)
            {
                var c = value[i];
                if (!(c == '_' || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                      (c >= '0' && c <= '9')))
                    return false;
            }

            return true;
        }
    }
}
