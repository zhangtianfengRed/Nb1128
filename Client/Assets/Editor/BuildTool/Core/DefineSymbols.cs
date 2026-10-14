using System;
using System.Collections.Generic;
using UnityEditor;

namespace BuildTool.Core
{
    internal static class DefineSymbols
    {
        internal static bool SetForBuildTargetGroup(BuildTargetGroup group, IEnumerable<string> add, IEnumerable<string> remove, out string before, out string after)
        {
            before = PlayerSettings.GetScriptingDefineSymbolsForGroup(group) ?? string.Empty;
            var set = new HashSet<string>(before.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

            if (remove != null)
            {
                foreach (var r in remove)
                {
                    if (!string.IsNullOrWhiteSpace(r))
                        set.Remove(r.Trim());
                }
            }

            if (add != null)
            {
                foreach (var a in add)
                {
                    if (!string.IsNullOrWhiteSpace(a))
                        set.Add(a.Trim());
                }
            }

            after = string.Join(";", set);
            if (string.Equals(before, after, StringComparison.Ordinal))
                return false;

            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, after);
            return true;
        }

        internal static bool SetForBuildTargetGroup(BuildTargetGroup group, IEnumerable<string> add, IEnumerable<string> remove)
        {
            return SetForBuildTargetGroup(group, add, remove, out _, out _);
        }
    }
}

