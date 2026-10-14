using System;
using UnityEngine;
/// <summary>
/// 时间
/// 长工
/// 2023-03-04 16:00
/// </summary>
public class DateUtils
{
    /// <summary>
    /// 获取时间戳-单位秒
    /// </summary>
    /// <returns></returns>
    // public static long GetTimeStampSecond()
    // {
    //     TimeSpan ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
    //     try
    //     {
    //         return Convert.ToInt64(ts.TotalSeconds);
    //     }
    //     catch (Exception ex)
    //     {
    //         Debug.Log($"GetTimeStampSecond Error = {ex}");
    //         return 0;
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    public static bool IsSecondDay(DateTime oldDate, DateTime currDate)
    {
        if (oldDate.DayOfYear < currDate.DayOfYear || oldDate.Year < currDate.Year)//第二天
        {
            return true;
        }
        return false;
    }
    public static int GetSecondByTicks(float second)
    {
        return (int)(second / 10000000);
    }
    public static long GetTicksBySecond(long second)
    {
        return second * 10000000 + 621355968000000000;
    }
    /// <summary>
    /// 
    /// </summary>
    public static long GetCurrTicks()
    {
        return DateTime.Now.Ticks;
    }
    public static long GetCurrTimeSecond()
    {
        return Convert.ToInt64((DateTime.Now.Ticks - 621355968000000000) / 10000000);
    }
    /// <summary>
    /// 扩展时间 now
    /// </summary>
    /// <param name="now"></param>
    /// <returns></returns>
    public static string TimeFormat(System.DateTime now)
    {
        return now.ToString("yyyy-MM-dd HH:mm:ss:ffff");
    }

    /// <summary>
    /// 扩展时间 now
    /// </summary>
    /// <param name="now"></param>
    /// <returns></returns>
    public static string TimeDay(System.DateTime now)
    {
        return now.ToString("yyyy-MM-dd");
    }
    // public static long GetCurrTimeMillisecond()
    // {
    //     return (DateTime.Now.Ticks - 621355968000000000) / 10000;
    // }
    /// <summary>
    /// 获取时间格式
    /// </summary>
    public static string GetTimeStrByNum(int time, int digit = 2)
    {
        string timeStr = "";
        string sStr;
        string mStr;
        string hStr;
        int s;//秒
        int m = 0;//分
        int h = 0;//时
        s = time % 60;
        if (time > 60)
        {
            m = time / 60;
        }
        if (m > 60)
        {
            h = m / 60;
            m = m % 60;
        }
        sStr = s > 9 ? s.ToString() : ("0" + s);
        mStr = m > 9 ? m.ToString() : ("0" + m);
        hStr = h > 9 ? h.ToString() : ("0" + h);
        if (digit > 2)
        {
            timeStr += hStr + ":";
        }
        timeStr += mStr + ":" + sStr;
        return timeStr;
    }
}