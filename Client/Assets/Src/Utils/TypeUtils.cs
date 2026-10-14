using System;
using UnityEngine;
/// <summary>
/// 类型
/// 长工
/// 2022-08-09 16:28
/// </summary>
public class TypeUtils
{
    /// <summary>
    /// 
    /// </summary>

    public static bool isBaseType(System.Reflection.PropertyInfo info)
    {
        if (info.PropertyType.FullName == "System.Int32" 
        || info.PropertyType.FullName == "System.Single" 
        || info.PropertyType.FullName == "System.String" 
        || info.PropertyType.FullName == "System.Boolean" 
        )
        {
            return true;
        }
        return false;
    }
    public static bool isInt(System.Reflection.PropertyInfo info)
    {
        if (info.PropertyType.FullName == "System.Int32")
        {
            return true;
        }
        return false;
    }
    public static bool isFloat(System.Reflection.PropertyInfo info)
    {
        if (info.PropertyType.FullName == "System.Single")
        {
            return true;
        }
        return false;
    }
    public static bool isString(System.Reflection.PropertyInfo info)
    {
        if (info.PropertyType.FullName == "System.String")
        {
            return true;
        }
        return false;
    }
    public static bool isBool(System.Reflection.PropertyInfo info)
    {
        if (info.PropertyType.FullName == "System.Boolean")
        {
            return true;
        }
        return false;
    }
}