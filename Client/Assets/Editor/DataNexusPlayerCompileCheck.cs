using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

public static class DataNexusPlayerCompileCheck
{
    // Checks the actual non-Editor WebGL branches without a Player/CDN build.
    public static void Run()
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath,
            "../../production/temp/datanexus-wechat-player-assemblies"));
        Directory.CreateDirectory(output);
        var result = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings
        {
            target = BuildTarget.WebGL,
            group = BuildTargetGroup.WebGL,
            extraScriptingDefines = new[] { "WECHAT_MINIGAME" }
        }, output);
        if (result.assemblies == null || !result.assemblies.Any() ||
            !File.Exists(Path.Combine(output, "Assembly-CSharp.dll")))
            throw new InvalidOperationException("WeChat player script compilation failed.");
        Debug.Log("[DataNexusValidation] WebGL player scripts PASS");
    }
}
