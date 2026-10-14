using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using P8SDKTT;
using UnityEditor;
using UnityEngine;

namespace P8SDK.Editor
{
    public class P8SDKEditorTools
    {
        private static string k_buildDir => Path.Combine(Application.streamingAssetsPath, "__cp_js_files");

        [MenuItem("P8SDK/初始化P8SDK")]
        public static void P8SDKInitialize()
        {
            if (!Directory.Exists(k_buildDir))
            {
                Directory.CreateDirectory(k_buildDir);
            }

            // 搜索P8SDK根目录
            var assetRootPath = Directory.CreateDirectory($"{Application.dataPath}");
            var p8sdkRootPath = Directory.GetDirectories(assetRootPath.FullName, "P8SDK", SearchOption.AllDirectories);
            if (p8sdkRootPath.Length != 1)
            {
                Debug.LogError("存在多个P8SDK目录，初始化失败。");
                return;
            }

            // 搜索js文件
            List<string> p8sdkFiles =
                Directory.GetFiles(p8sdkRootPath[0], "p8sdk*.js", SearchOption.AllDirectories).ToList();
            if (p8sdkFiles.Count < 2)
            {
                Debug.LogError("P8SDK内容缺失，请删除并重新导入。");
                return;
            }

            // 移除版本不符的sdk，避免重复导入
            Regex regex = new Regex(@"(p8sdk-tt-)(.*?)(\.js)");
            for (int i = p8sdkFiles.Count - 1; i >= 0; i--)
            {
                Match match = regex.Match(p8sdkFiles[i]);
                if (match.Success)
                {
                    if (match.Groups[2].Value != P8SDKManager.VERSION)
                    {
                        p8sdkFiles.RemoveAt(i);
                    }
                }
            }

            // 删除已存在的旧文件
            string[] ksScriptsFiles =
                Directory.GetFiles(k_buildDir, "p8sdk*.js", searchOption: SearchOption.AllDirectories);
            foreach (var scriptsFile in ksScriptsFiles)
            {
                File.Delete(scriptsFile);
                if (File.Exists($"{scriptsFile}.meta"))
                {
                    File.Delete($"{scriptsFile}.meta");
                }
            }

            try
            {
                List<string> p8sdkFileNames = new List<string>();
                foreach (var p8sdkFile in p8sdkFiles)
                {
                    p8sdkFileNames.Add(Path.GetFileNameWithoutExtension(p8sdkFile));
                    File.Copy(p8sdkFile, Path.Combine(k_buildDir, Path.GetFileName(p8sdkFile)), true);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"复制sdk到ks目录失败，请检查原因。 {e}");
                return;
            }

            AssetDatabase.Refresh();
            Debug.Log("P8SDK成功初始化。");
        }
    }
}