
using System;

public class StringUtils
{
    public static string[] SpriteToString(string parament, char str = ';')
    {
        char[] ch = new char[1];
        ch[0] = str;
        string[] sArray = parament.Split(ch);
        return sArray;
    }
    public static float[] SpriteToFloat(string parament, char str = ';')
    {
        string[] sArray = StringUtils.SpriteToString(parament, str);
        int len = sArray.Length;
        float[] fArray = new float[len];
        for (int i = 0; i < len; i++)
        {
            fArray[i] = Convert.ToSingle(sArray[i]);
        }
        return fArray;
    }
    public static int[] SpriteToInt(string parament, char str = ';')
    {
        string[] sArray = StringUtils.SpriteToString(parament, str);
        int len = sArray.Length;
        int[] fArray = new int[len];
        for (int i = 0; i < len; i++)
        {
            if (sArray[i] == "")
            {
                fArray[i] = 0;
            }
            else
            {
                fArray[i] = int.Parse(sArray[i]);
            }

        }
        return fArray;
    }
    /// <summary>
    /// 
    /// </summary>
    public static string SubString(string originalStr, string str)
    {
        int index = originalStr.IndexOf(str);
        if (index != -1)
        {
            originalStr = originalStr.Remove(index, str.Length);
        }
        return originalStr;
    }

    /// <summary>
    /// 字符替换
    /// </summary>
    public static string StrReplace(string str, string[] strs)
    {
        for (int i = 0; i < strs.Length; i++)
        {
            str = str.Replace("#" + i, strs[i]);
        }
        return str;
    }
    public static string StrReplace(string str, string replaceStr)
    {
        str = str.Replace("#0", replaceStr);
        return str;
    }
    public static string RemoveStr(string ids, string str)
    {
        int index = ids.LastIndexOf(str);
        ids = ids.Remove(index, str.Length);
        return ids;
    }

}