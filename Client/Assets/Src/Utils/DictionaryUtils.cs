using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 
/// 长工
/// 2024-09-01 10:52
/// </summary>
public class DictionaryUtils
{
    /// <summary>
    /// 从字典中随机取不重复的几个值
    /// </summary>
    /// <typeparam name="TKey"></typeparam>
    /// <typeparam name="TValue"></typeparam>
    /// <param name="allDic"></param>
    /// <param name="randomCount"></param>
    /// <returns></returns>
    public static Dictionary<TKey, TValue> RandomValues<TKey, TValue>(Dictionary<TKey, TValue> allDic, int randomCount)
    {
        System.Random rand = new System.Random();
        Dictionary<TKey, TValue> newDic = new Dictionary<TKey, TValue>();
        int size = allDic.Count;
        randomCount = randomCount > size ? size : randomCount;
        List<TKey> values = Enumerable.ToList(allDic.Keys);
        while (newDic.Count < randomCount)
        {
            TKey tk = values[rand.Next(size)];
            if (!newDic.Keys.Contains(tk))
            {
                newDic[tk] = allDic[tk];
            }
        }
        return newDic;
    }
    public static TValue RandomValue<TKey, TValue>(Dictionary<TKey, TValue> allDic)
    {
        // System.Random rand = new System.Random();
        // int size = allDic.Count;
        // List<TKey> values = Enumerable.ToList(allDic.Keys);
        TKey tk = RandomKey(allDic);
        return allDic[tk];
    }
    public static TKey RandomKey<TKey, TValue>(Dictionary<TKey, TValue> allDic)
    {
        System.Random rand = new System.Random();
        int size = allDic.Count;
        List<TKey> values = Enumerable.ToList(allDic.Keys);
        TKey tk = values[rand.Next(size)];
        return tk;
    }
    public static List<TValue> RandomValues2<TKey, TValue>(Dictionary<TKey, TValue> allDic, int randomCount)
    {
        System.Random rand = new System.Random();
        Dictionary<TKey, TValue> newDic = new Dictionary<TKey, TValue>();
        int size = allDic.Count;
        randomCount = randomCount > size ? size : randomCount;
        List<TKey> values = Enumerable.ToList(allDic.Keys);
        while (newDic.Count < randomCount)
        {
            TKey tk = values[rand.Next(size)];
            if (!newDic.Keys.Contains(tk))
            {
                newDic[tk] = allDic[tk];
            }
        }
        return Enumerable.ToList(newDic.Values);
    }
    
}