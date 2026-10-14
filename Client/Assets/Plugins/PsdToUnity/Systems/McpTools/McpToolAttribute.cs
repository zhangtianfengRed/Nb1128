using System;

/// <summary>
/// 标记一个方法为 MCP 可暴露工具方法。
/// 约定：使用 [McpTool]（即 McpToolAttribute）装饰。
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class McpToolAttribute : Attribute
{
    /// <summary>
    /// 可选：对外暴露名称（若为空则使用方法名）。
    /// </summary>
    public string Name { get; }

    public McpToolAttribute(string name = null)
    {
        Name = name;
    }
}

