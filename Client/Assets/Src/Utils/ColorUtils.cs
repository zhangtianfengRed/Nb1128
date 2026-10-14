using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-10-24 20:42
/// </summary>
public class ColorUtils
{
    /// <summary>
    /// str #ffffff
    /// </summary>
    public static Color GetColorByStr(string str)
    {
        // Color color = new Color();
        Color color;
        bool success = ColorUtility.TryParseHtmlString(str, out color);
        if (success)
        {
            // 转换成功，color变量现在包含了转换后的颜色
        }
        else
        {
            // 转换失败，处理错误情况
        }
        return color;
    }
}