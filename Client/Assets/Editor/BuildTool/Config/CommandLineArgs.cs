using System;
using System.Collections.Generic;

namespace BuildTool.Config
{
    internal sealed class CommandLineArgs
    {
        private readonly Dictionary<string, string> _kv;

        internal CommandLineArgs(Dictionary<string, string> kv) => _kv = kv;

        internal static CommandLineArgs ParseCurrentProcess()
        {
            return Parse(Environment.GetCommandLineArgs());
        }

        internal static CommandLineArgs Parse(string[] argv)
        {
            var kv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < argv.Length; i++)
            {
                var token = argv[i];
                if (string.IsNullOrEmpty(token) || !token.StartsWith("-", StringComparison.Ordinal))
                    continue;

                var key = token.TrimStart('-');
                var value = "true";
                if (i + 1 < argv.Length && !argv[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    value = argv[i + 1];
                    i++;
                }

                kv[key] = value;
            }

            return new CommandLineArgs(kv);
        }

        internal bool Has(string key) => _kv.ContainsKey(key);

        internal string GetString(string key, string fallback = "")
            => _kv.TryGetValue(key, out var v) ? v : fallback;

        internal bool GetBool(string key, bool fallback)
        {
            if (!_kv.TryGetValue(key, out var v))
                return fallback;

            if (string.Equals(v, "1", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(v, "0", StringComparison.OrdinalIgnoreCase)) return false;
            if (bool.TryParse(v, out var b)) return b;
            return fallback;
        }

        internal int GetInt(string key, int fallback)
        {
            if (!_kv.TryGetValue(key, out var v))
                return fallback;

            if (int.TryParse(v, out var i))
                return i;

            return fallback;
        }

        internal CommandLineArgs WithOverrides(Dictionary<string, string> overrides)
        {
            if (overrides == null || overrides.Count == 0)
                return this;

            var merged = new Dictionary<string, string>(_kv, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in overrides)
                merged[kv.Key] = kv.Value;
            return new CommandLineArgs(merged);
        }
    }
}

