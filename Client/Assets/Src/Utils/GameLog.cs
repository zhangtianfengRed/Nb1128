using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class GameLog
{
    private static StringBuilder _sb = new StringBuilder();
    private const string _CSColor = "<color=cyan>[" + "CS-";
    private const string _colorEnd = " ]</color>  ";

    // Start is called before the first frame update
    // public static void Log(params System.Object[] message)
    // {
    //     string str = "";
    //     if (message == null || message.Length == 0)
    //     {
    //         str = "null";
    //     }
    //     else
    //     {
    //         for (int i = 0; i < message.Length; i++)
    //         {
    //             str += message[i];
    //         }
    //     }
    //     Debug.Log(str);
    // }
    public static void Log(params object[] args)
    {
        // if (!isOpenLog)
        // {
        //     return;
        // }

        _sb.Clear();
        _sb = _logObjectArr(args);
        _sb = _logBefore(_CSColor, _sb.ToString());
        GameLog.Log(_sb.ToString());
    }
    // public static void Log(float message)
    // {
    //     string str = message.ToString();
    //     GameLog.Log(str);
    // }
    // public static void Log(string message, string message2, string message3)
    // {
    //     string str = message + message2 + message3;
    //     GameLog.Log(str);
    // }
    // public static void Log(string message, string message2)
    // {
    //     string str = message + message2;
    //     GameLog.Log(str);
    // }

    private static void Log(object message)
    {
        // string str = message;
        // if (message == null || message.Length == 0)
        // {
        //     str = "null";
        // }
        // else
        // {
        //     for (int i = 0; i < message.Length; i++)
        //     {
        //         str += message[i] + "\n";
        //     }
        // }
        // #if UNITY_EDITOR//我是从Windows的电脑上运行的
        if (GameConfig.gameDebug)
            Debug.Log(DateUtils.TimeFormat(System.DateTime.Now) + "  : " + message);

        // Logger.logHandler = GameLog.LogBack;
        // Debug.logunity的logger
        // #endif
    }

    // public static void Log<T>(T[] message)
    // {
    //     string str = "";
    //     if (message == null || message.Length == 0)
    //     {
    //         str = "null";
    //     }
    //     else
    //     {
    //         for (int i = 0; i < message.Length; i++)
    //         {
    //             str += message[i] + "\n";
    //         }
    //     }
    //     GameLog.Log(str);
    // }
    static StringBuilder _logObjectArr(params object[] logInfo)
    {
        _sb.Clear();
        for (int i = 0; i < logInfo.Length; i++)
        {
            _sb.Append(logInfo[i] + "  ");
        }
        _sb.Remove(_sb.Length - 2, 2);
        return _sb;
    }
    static StringBuilder _logBefore(string color, string logInfo, UnityEngine.Object obj = null)
    {
        if (logInfo == null)
            return null;
        //获取当前堆栈信息
        // StackFrame frame = new StackFrame(2, true);
        // string fileName;
        // string methodName;
        // try
        // {
        // 	fileName = Path.GetFileName(frame.GetFileName());
        // 	methodName = frame.GetMethod().Name;
        // }
        // catch
        // {
        // 	//_log(LogType.Error, "找不到文件名");
        //     fileName = "";
        // 	methodName = "";
        // 	//return null;
        // }
        _sb.Clear();
        _sb.Append(color);
        // _sb.Append(fileName);
        _sb.Append(":  ");
        // _sb.Append(methodName);
        _sb.Append(logInfo);
        _sb.Append(_colorEnd);
        // if (needTime)
        // {
        //     DateTime now = DateTime.Now;
        //     _sb.Append(" - ");
        //     _sb.Append(now.Year); _sb.Append("-"); _sb.Append(now.Month); _sb.Append("-"); _sb.Append(now.Day);
        //     _sb.Append(" ");
        //     _sb.Append(now.Hour); _sb.Append(":"); _sb.Append(now.Minute); _sb.Append(":"); _sb.Append(now.Second);
        //     _sb.Append(".");
        //     _sb.Append(now.Millisecond);
        // }
        return _sb;
    }

    /// <summary>
    /// 
    /// </summary>
    private void LogBack()
    {

    }
}
