using System;

/// <summary>
/// 标记一个方法为 GM 命令：GM 面板会自动扫描并生成按钮。
/// 约定：
/// - 静态方法
/// - 参数支持：无参 / (string) / (int) / (bool)
/// - 返回值支持：void / string（string 会写入 GM log）
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class GMCommandAttribute : Attribute
{
    public string Name { get; }

    /// <summary>用于分组显示（可选）。</summary>
    public string Category { get; set; } = "GM";

    /// <summary>按钮提示/说明（可选）。</summary>
    public string Description { get; set; } = "";

    /// <summary>用法提示（可选），例如：SetMoney 1000</summary>
    public string Usage { get; set; } = "";

    public GMCommandAttribute(string name)
    {
        Name = name;
    }
}

