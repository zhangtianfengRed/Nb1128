using System;
using System.Reflection;
using UnityEngine;
#if DOUYIN_MINIGAME
using TTSDK;
#endif
/// <summary>
/// 数据存储
/// 长工
/// 2022-08-09 17:39
/// </summary>
public class PlayerPrefsUtils
{
    public PlayerPrefsUtils()
    {

    }

    /// <summary>
    /// 存档底层适配：
    /// - 抖音小游戏（DOUYIN_MINIGAME）：优先走 TTSDK 的存储接口（WebGL 真机走 __Internal；Editor/非 WebGL 会自动回落到 Unity PlayerPrefs）
    /// - 其他平台：走 Unity PlayerPrefs
    /// </summary>
    private static class Storage
    {
        private static bool IsDouyinContainer()
        {
#if DOUYIN_MINIGAME
            try
            {
                return TT.InContainerEnv;
            }
            catch
            {
                return false;
            }
#else
            return false;
#endif
        }

        public static void SetString(string key, string val)
        {
#if DOUYIN_MINIGAME
            if (IsDouyinContainer())
                TTStorage.SetStringSync(key, val ?? "");
            else
                PlayerPrefs.SetString(key, val ?? "");
#else
            PlayerPrefs.SetString(key, val ?? "");
#endif
        }

        public static string GetString(string key, string defaultValue = "")
        {
#if DOUYIN_MINIGAME
            if (IsDouyinContainer())
                return TTStorage.GetStringSync(key, defaultValue ?? "");
            return PlayerPrefs.GetString(key, defaultValue ?? "");
#else
            return PlayerPrefs.GetString(key, defaultValue ?? "");
#endif
        }

        public static bool HasKey(string key)
        {
#if DOUYIN_MINIGAME
            if (IsDouyinContainer())
                return TTStorage.HasKeySync(key);
            return PlayerPrefs.HasKey(key);
#else
            return PlayerPrefs.HasKey(key);
#endif
        }

        public static void DeleteKey(string key)
        {
#if DOUYIN_MINIGAME
            if (IsDouyinContainer())
                TTStorage.DeleteKeySync(key);
            else
                PlayerPrefs.DeleteKey(key);
#else
            PlayerPrefs.DeleteKey(key);
#endif
        }

        public static void DeleteAll()
        {
#if DOUYIN_MINIGAME
            if (IsDouyinContainer())
                TTStorage.DeleteAllSync();
            else
                PlayerPrefs.DeleteAll();
#else
            PlayerPrefs.DeleteAll();
#endif
        }
    }

    public static string GetStrByType<T>(T t)
    {
        //  component指脚本对象,MyParameter指脚本中类的名称，当然Unity的编辑器要求我们把两个的名字统一,但是在使用的时候还是要理解
        // GameObject.Find("MyParameter") 中的 MyParameter 指的是脚本的名称
        // var MyParameter = component.GetComponent<MyParameter>();
        Type type = typeof(T);
        // type.GetProperty(propertyname)
        System.Reflection.PropertyInfo[] properties = type.GetProperties(); //获得所有属性
        System.Reflection.MemberInfo[] members = type.GetMembers();  //获得所有成员变量
        System.Reflection.FieldInfo[] fieldInfos = type.GetFields(); //获得场景的元素,这个是我们真正需要的，只返回在场景生成后我们自定义的变量
        string str = "";
        foreach (var fieldInfo in properties)
        {
            // Debug.Log(fieldInfo.Name);
            if (TypeUtils.isBaseType(fieldInfo))
            {
                str += fieldInfo.Name + "=" + fieldInfo.GetValue(t) + "|";
            }
            // Debug.Log(fieldInfo.PropertyType.FullName);
            // Debug.Log(fieldInfo.GetValue(t));
            // print(fieldInfo.Name);
            // print(fieldInfo.GetValue(MyParameter));  // 需要传入对象的名称   这边的MyParameter其实指的是
        }
        str = str.Substring(0, str.Length - 1);
        return str;
    }
    /// <summary>
    /// 
    /// </summary>
    public static void SetString(string key, string val)
    {
        Storage.SetString(key, val);
    }

    /// <summary>
    /// 获取字符串（会自动适配抖音小游戏容器存储 / Unity PlayerPrefs）
    /// </summary>
    public static string GetString(string key, string defaultValue = "")
    {
        return Storage.GetString(key, defaultValue);
    }
    public static void SetObj<T>(T t, string key)
    {
        string dataStr = PlayerPrefsUtils.GetStrByType(t);
        Storage.SetString(key, dataStr);
    }
    public static void GetObj<T>(T t, string key)
    {
        string dataStr = Storage.GetString(key, "");
        if (string.IsNullOrEmpty(dataStr))
        {
            return;
        }
        string[] keyVals = StringUtils.SpriteToString(dataStr, '|');
        string keyVal;
        Type type = typeof(T);

        for (int i = 0; i < keyVals.Length; i++)
        {
            keyVal = keyVals[i];
            if (!string.IsNullOrEmpty(keyVal))
            {
                string[] keyValArr = StringUtils.SpriteToString(keyVal, '=');
                // 兼容异常数据（避免没有 '=' 导致越界）
                if (keyValArr == null || keyValArr.Length < 2)
                {
                    continue;
                }
                PropertyInfo property = type.GetProperty(keyValArr[0]);
                if(property == null){
                    continue;
                }
                if (TypeUtils.isInt(property))
                {
                    property.SetValue(t, int.Parse(keyValArr[1]));
                }
                else if (TypeUtils.isFloat(property))
                {
                    property.SetValue(t, float.Parse(keyValArr[1]));
                }
                else if (TypeUtils.isBool(property))
                {
                    property.SetValue(t, bool.Parse(keyValArr[1]));
                }
                else
                {
                    property.SetValue(t, (keyValArr[1]));
                }

            }
        }
        // string dataStr = PlayerPrefsUtils.GetStrByType(t);

    }

    // 预留：后续如需在业务层清档/删档，统一走这里，避免直接依赖 PlayerPrefs
    public static bool HasKey(string key) => Storage.HasKey(key);
    public static void DeleteKey(string key) => Storage.DeleteKey(key);
    public static void DeleteAll() => Storage.DeleteAll();
}