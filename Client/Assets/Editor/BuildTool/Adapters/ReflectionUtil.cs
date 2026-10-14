using System;
using System.Reflection;

namespace BuildTool.Adapters
{
    internal static class ReflectionUtil
    {
        internal static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    var t = asm.GetType(fullName, throwOnError: false);
                    if (t != null) return t;
                }
                catch
                {
                    // ignore
                }
            }

            return null;
        }

        internal static Type FindTypeByStaticMethod(string methodName, Func<MethodInfo, bool> predicate = null)
        {
            if (string.IsNullOrEmpty(methodName)) return null;

            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types = null;
                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    types = e.Types;
                }
                catch
                {
                    continue;
                }

                if (types == null) continue;

                for (var i = 0; i < types.Length; i++)
                {
                    var t = types[i];
                    if (t == null) continue;

                    MethodInfo[] methods = null;
                    try
                    {
                        methods = t.GetMethods(flags);
                    }
                    catch
                    {
                        continue;
                    }

                    for (var j = 0; j < methods.Length; j++)
                    {
                        var m = methods[j];
                        if (m == null) continue;
                        if (!string.Equals(m.Name, methodName, StringComparison.Ordinal)) continue;
                        if (predicate != null && !predicate(m)) continue;
                        return t;
                    }
                }
            }

            return null;
        }

        internal static MethodInfo FindStaticMethod(Type type, string methodName, int parameterCount)
        {
            if (type == null) return null;
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            foreach (var m in type.GetMethods(flags))
            {
                if (!string.Equals(m.Name, methodName, StringComparison.Ordinal)) continue;
                if (m.GetParameters().Length != parameterCount) continue;
                return m;
            }
            return null;
        }
    }
}

