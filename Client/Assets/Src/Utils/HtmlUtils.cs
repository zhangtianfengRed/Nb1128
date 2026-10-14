/// <summary>
/// 
/// 长工
/// 2023-11-04 20:34
/// </summary>
public class HtmlUtils
{
    /// <summary>
    /// 获取文本改变颜色 "000000"
    /// </summary>
    public static string GetHtmlTextByColor(string color, string str)
    {
        return "<color=#" + color + ">" + str + "</color>";
    }
}