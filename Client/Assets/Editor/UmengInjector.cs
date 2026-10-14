using System.IO;
using UnityEditor;
using UnityEngine;
using BuildTool.Editor;

public class UmengInjector : EditorWindow
{
    [MenuItem("ByteGame/Inject Umeng SDK to Build (Zip or Folder)")]
    public static void OpenInjector()
    {
        string path = EditorUtility.OpenFilePanel("Select Build Output (zip or game.js)", "", "zip,js");
        if (string.IsNullOrEmpty(path)) return;

        TryInject(path, showDialogs: true, out _);
    }

    /// <summary>
    /// BuildTool/CI friendly entry point: inject without opening file dialogs.
    /// Accepts a .zip path or a game.js path.
    /// </summary>
    public static bool TryInject(string zipOrGameJsPath, bool showDialogs, out string error)
    {
        // Auto-detect platform from path
        string platform = null;
        if (!string.IsNullOrEmpty(zipOrGameJsPath))
        {
            var normalizedPath = zipOrGameJsPath.Replace('\\', '/').ToLower();
            if (normalizedPath.Contains("douyin") || normalizedPath.Contains("tt-minigame"))
                platform = "Douyin";
            else if (normalizedPath.Contains("wechat") || normalizedPath.Contains("wx") || normalizedPath.Contains("minigame"))
                platform = "WeChat";
        }

        var ok = UmengInjectorApi.TryInject(zipOrGameJsPath, platform, showDialogs, out error);
        if (!ok)
        {
            if (showDialogs && !Application.isBatchMode)
                EditorUtility.DisplayDialog("Error", error, "OK");
            if (!string.IsNullOrEmpty(error))
                Debug.LogError("[UmengInjector] " + error);
            return false;
        }

        if (showDialogs && !Application.isBatchMode)
            EditorUtility.DisplayDialog("Success", "Umeng SDK injected successfully!", "OK");
        return true;
    }
}
