using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2022-08-10 14:33
/// </summary>
public class NumberUtils
{
    public static float GetRange(float min, float max)
    {
        float val = Random.Range(min, max);
        return val;
    }
    /// <summary>
    /// 对象转成int
    /// </summary>

    public static int GetRange(int max)
    {
        int val = Random.Range(0, max);
        return val;
    }
    public static int GetRange(int min, int max)
    {
        int val = Random.Range(min, max);
        return val;
    }
    public static T GetRange<T>(List<T> list)
    {
        int val = Random.Range(0, list.Count);
        return list[val];
    }
    /// <summary>
    /// exclude 为剔除数字
    /// </summary>
    public static int GetRange(int min, int max, int exclude)
    {
        int val;
        if (min == exclude && max - 1 == min)
        {
            return min;
        }
        while (true)
        {
            val = Random.Range(min, max);
            if (val != exclude)
            {
                break;
            }
        }
        return val;
    }
    public static int[] GetRangeArr(int len, int num)
    {

        int[] indexs = new int[num];
        int index = 0;
        int val;
        if (len <= num)
        {
            for (int i = 0; i < num; i++)
            {
                indexs[i] = i;
            }
            return indexs;
        }
        for (int i = 0; i < num; i++)
        {
            indexs[i] = -1;
        }

        while (true)
        {
            val = Random.Range(0, len);
            if (System.Array.IndexOf(indexs, val) == -1)
            {
                indexs[index] = val;
                index++;
                if (index == num)
                {
                    break;
                }
            }
        }
        return indexs;
    }

    /// <summary>
    /// 对象转成int
    /// </summary>
    public static int ObjToInt(object o)
    {
        return System.Convert.ToInt32(o);
    }
    /// <summary>
    /// 格式化数字
    /// </summary>
    public static string FormatNumber(int total, int fractionDigits = 1)
    {

        if (total == 0) return "0";
        int num = 10000; //
        if (total < num)
            return total.ToString();
        num = 1000;
        // MathF;
        // string[] numNames = new string[]("K", "M", "G", "T", "P", "E", "B");
        string[] numNames = { "K", "M", "G", "T", "P", "E", "B" };
        // string[] numNames = { "万", "亿" };
        int len = numNames.Length;
        float powNum;
        for (int index = 0; index < len; index++)
        {
            string element = numNames[index];
            if (total < Mathf.Pow(num, index + 2))
            {
                powNum = Mathf.Pow(num, index + 1);
                return total % powNum == 0 ? (total / powNum) + element : (total / powNum).ToString("F" + fractionDigits) + element;
            }
        }
        powNum = Mathf.Pow(num, len);
        return (total % powNum == 0 ? (total / powNum) : (total / powNum).ToString("F" + fractionDigits)) + numNames[numNames.Length - 1];
    }
    /// <summary>
    /// 格式化数字
    /// </summary>
    public static string FormatNumber(float total, int fractionDigits = 1)
    {

        if (total == 0) return "0";
        int num = 10000; //
        if (total < num)
            // return total.ToString();
            return NumberUtils.AutomaticFormatNumber(total, 1, fractionDigits);
        // MathF;
        // string[] numNames = new string[]("K", "M", "G", "T", "P", "E", "B");
        num = 1000;
        string[] numNames = { "K", "M", "G", "T", "P", "E", "B" };
        // string[] numNames = { "万", "亿" };
        int len = numNames.Length;
        float powNum;
        // int fractionDigits = 1;
        for (int index = 0; index < len; index++)
        {
            string element = numNames[index];
            if (total < Mathf.Pow(num, index + 2))
            {
                powNum = Mathf.Pow(num, index + 1);
                return NumberUtils.AutomaticFormatNumber(total, powNum, fractionDigits) + element;
            }
        }
        powNum = Mathf.Pow(num, len);
        return NumberUtils.AutomaticFormatNumber(total, powNum, fractionDigits) + numNames[numNames.Length - 1];
    }
    /// <summary>
    /// 自动格式化数字
    /// </summary>
    private static string AutomaticFormatNumber(float total, float powNum, int fractionDigits)
    {
        // int fractionDigits = 1;
        if (total % powNum == 0)
        {
            return Mathf.FloorToInt(total / powNum) + "";
        }
        else
        {
            powNum = (total / powNum);
            if (powNum > 1000)
            {
                fractionDigits = 0;
            }
            else if (powNum > 100)
            {
                fractionDigits = 1;
            }
            else if (powNum > 10)
            {
                fractionDigits = 2;
            }
            else
            {
                fractionDigits = 3;
            }
            return powNum.ToString("F" + fractionDigits);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public static int GetWeightIndex(int[] weights)
    {
        int index = 0;
        int all = 0;
        int length = weights.Length;
        for (int i = 0; i < length; i++)
        {
            all += weights[i];
        }
        int num = Random.Range(0, all);
        for (int i = 0; i < length; i++)
        {
            if (num < weights[i])
            {
                index = i;
                break;
            }
            num -= weights[i];
        }
        return index;
    }
    /// <summary>
    /// 
    /// </summary>
    public static int GetWeightIndex<T>(List<T> weights) where T : BaseWeightRef
    {
        int index = 0;
        int all = 0;
        int length = weights.Count;
        for (int i = 0; i < length; i++)
        {
            all += weights[i].weight;
        }
        int num = Random.Range(0, all);
        for (int i = 0; i < length; i++)
        {
            if (num < weights[i].weight)
            {
                index = i;
                break;
            }
            num -= weights[i].weight;
        }
        return index;
    }

    public static int[] GetWeightIndex<T>(List<T> weights, int len) where T : BaseWeightRef
    {
        int[] indexs = new int[len];
        int val = 0;
        // val = GetWeightIndex<T>(weights);
        int num = 0;
        if (weights.Count <= len)
        {
            for (int i = 0; i < len; i++)
            {
                indexs[i] = i;
            }
            Debug.LogError("weights.Count <= len");
            return indexs;
        }
        while (true)
        {
            val = GetWeightIndex<T>(weights);
            // val = Random.Range(0, len);
            if (System.Array.IndexOf(indexs, val) == -1)
            {
                indexs[num] = val;
                num++;
                if (len == num)
                {
                    break;
                }
            }
        }
        return indexs;
    }

    //获取成功概率
    public static bool GetSuccessProbability(int probability = 500, int max = 1000)
    {
        int val = Random.Range(0, max);
        // Debug.Log(val);
        if (val < probability)
        {
            return true;
        }
        return false;
    }

    // public static void Shuffle<T>(this T[] array)
    public static void Shuffle(int[] array)
    {
        System.Random random = new System.Random();
        for (int i = 0; i < array.Length; i++)
        {
            int randomIndex = random.Next(i, array.Length);
            int temp = array[i];
            array[i] = array[randomIndex];
            array[randomIndex] = temp;
        }
        // return array;
    }

}