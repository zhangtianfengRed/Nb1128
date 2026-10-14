using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

/// <summary>
/// GM 命令注册表：通过反射扫描带 <see cref="GMCommandAttribute"/> 的静态方法。
/// 目标：以后新增 GM 功能只改代码，不改 Prefab。
/// </summary>
public static class GMCommandRegistry
{
    public sealed class Entry
    {
        public string Name;
        public string Category;
        public string Description;
        public string Usage;

        internal MethodInfo Method;
        internal Type ParamType; // null 表示无参

        public object Invoke(string arg)
        {
            object[] args;
            if (ParamType == null)
            {
                args = Array.Empty<object>();
            }
            else if (ParamType == typeof(string))
            {
                args = new object[] { arg ?? string.Empty };
            }
            else if (ParamType == typeof(int))
            {
                if (!int.TryParse((arg ?? string.Empty).Trim(), out var v))
                {
                    throw new ArgumentException($"参数需要 int，输入为: '{arg}'");
                }
                args = new object[] { v };
            }
            else if (ParamType == typeof(bool))
            {
                args = new object[] { ParseBool(arg) };
            }
            else
            {
                throw new NotSupportedException($"不支持的参数类型: {ParamType}");
            }

            return Method.Invoke(null, args);
        }
    }

    private static bool _inited;
    private static readonly Dictionary<string, Entry> _map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
    private static readonly List<Entry> _list = new List<Entry>();

    public static IReadOnlyList<Entry> Commands
    {
        get
        {
            EnsureInit();
            return _list;
        }
    }

    public static void EnsureInit()
    {
        if (_inited) return;
        _inited = true;
        Scan();
    }

    public static bool TryInvoke(string commandName, string arg, out string message)
    {
        EnsureInit();

        if (string.IsNullOrWhiteSpace(commandName))
        {
            message = "命令名为空";
            return false;
        }

        if (!_map.TryGetValue(commandName.Trim(), out var entry) || entry == null)
        {
            message = $"未知命令: {commandName}";
            return false;
        }

        try
        {
            var ret = entry.Invoke(arg);
            if (ret is string s && !string.IsNullOrEmpty(s))
            {
                message = s;
            }
            else
            {
                message = "OK";
            }
            return true;
        }
        catch (TargetInvocationException e)
        {
            message = e.InnerException != null ? e.InnerException.Message : e.Message;
            return false;
        }
        catch (Exception e)
        {
            message = e.Message;
            return false;
        }
    }

    public static string GetHelpText(string categoryFilter = null)
    {
        EnsureInit();

        IEnumerable<Entry> q = _list;
        if (!string.IsNullOrWhiteSpace(categoryFilter))
        {
            q = q.Where(x => string.Equals(x.Category, categoryFilter, StringComparison.OrdinalIgnoreCase));
        }

        var grouped = q
            .OrderBy(x => x.Category)
            .ThenBy(x => x.Name)
            .GroupBy(x => x.Category);

        var lines = new List<string>();
        foreach (var g in grouped)
        {
            lines.Add($"[{g.Key}]");
            foreach (var e in g)
            {
                var usage = string.IsNullOrWhiteSpace(e.Usage) ? e.Name : e.Usage;
                var desc = string.IsNullOrWhiteSpace(e.Description) ? "" : (" - " + e.Description);
                lines.Add($"  {usage}{desc}");
            }
        }

        return string.Join("\n", lines);
    }

    private static void Scan()
    {
        // 优先扫描主业务程序集；如果后续你们拆了 assembly，这里再扩展即可
        var asms = AppDomain.CurrentDomain.GetAssemblies();
        foreach (var asm in asms)
        {
            string asmName;
            try { asmName = asm.GetName().Name; }
            catch { continue; }

            if (asmName != "Assembly-CSharp" && asmName != "Assembly-CSharp-firstpass")
            {
                continue;
            }

            Type[] types;
            try
            {
                types = asm.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t != null).ToArray();
            }
            catch
            {
                continue;
            }

            foreach (var t in types)
            {
                ScanType(t);
            }
        }
    }

    private static void ScanType(Type t)
    {
        if (t == null) return;

        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo[] methods;
        try
        {
            methods = t.GetMethods(flags);
        }
        catch
        {
            return;
        }

        foreach (var m in methods)
        {
            GMCommandAttribute attr;
            try
            {
                attr = m.GetCustomAttribute<GMCommandAttribute>(false);
            }
            catch
            {
                continue;
            }

            if (attr == null) continue;

            if (!ValidateMethod(m, out var paramType, out var error))
            {
                // 这类错误不应该影响游戏运行，直接忽略即可
                // Debug.LogWarning($"[GM] 命令无效: {t.FullName}.{m.Name} - {error}");
                continue;
            }

            var entry = new Entry
            {
                Name = attr.Name,
                Category = string.IsNullOrWhiteSpace(attr.Category) ? "GM" : attr.Category,
                Description = attr.Description ?? "",
                Usage = attr.Usage ?? "",
                Method = m,
                ParamType = paramType
            };

            if (string.IsNullOrWhiteSpace(entry.Name)) continue;

            _map[entry.Name] = entry;
            _list.Add(entry);
        }
    }

    private static bool ValidateMethod(MethodInfo m, out Type paramType, out string error)
    {
        paramType = null;
        error = "";

        if (m == null)
        {
            error = "MethodInfo 为空";
            return false;
        }

        if (!m.IsStatic)
        {
            error = "必须是静态方法";
            return false;
        }

        var rt = m.ReturnType;
        if (rt != typeof(void) && rt != typeof(string))
        {
            error = "返回值只支持 void 或 string";
            return false;
        }

        var ps = m.GetParameters();
        if (ps.Length == 0)
        {
            return true;
        }

        if (ps.Length != 1)
        {
            error = "参数只支持 0 或 1 个";
            return false;
        }

        var pt = ps[0].ParameterType;
        if (pt == typeof(string) || pt == typeof(int) || pt == typeof(bool))
        {
            paramType = pt;
            return true;
        }

        error = $"不支持的参数类型: {pt}";
        return false;
    }

    private static bool ParseBool(string arg)
    {
        var s = (arg ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(s)) return true;

        if (bool.TryParse(s, out var b)) return b;

        if (s == "1" || s.Equals("on", StringComparison.OrdinalIgnoreCase) || s.Equals("yes", StringComparison.OrdinalIgnoreCase))
            return true;
        if (s == "0" || s.Equals("off", StringComparison.OrdinalIgnoreCase) || s.Equals("no", StringComparison.OrdinalIgnoreCase))
            return false;

        throw new ArgumentException($"参数需要 bool( true/false/1/0/on/off )，输入为: '{arg}'");
    }
}

