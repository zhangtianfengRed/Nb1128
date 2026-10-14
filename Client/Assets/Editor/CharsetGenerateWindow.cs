using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework.Constraints;
using UnityEditor;
using UnityEngine;
using System.Text;
using TMPro;
using Unity.Plastic.Newtonsoft.Json;
using Unity.Plastic.Newtonsoft.Json.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEngine.TextCore;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Framework
{
    public class CharsetGeneratorWindow : OdinEditorWindow
    {
        [MenuItem("Tools/字符集生成工具")]
        public static void ShowWindow()
        {
            var window = GetWindow<CharsetGeneratorWindow>("字符集生成");
            window.minSize = new Vector2(600, 600);
        }

        [OnInspectorInit]
        private void LoadSettings()
        {
            if (Application.isPlaying)
            {
                return;
            }

            settings = AssetDatabase.LoadAssetAtPath<CharsetGeneratorWindowSettings>(
                "Assets/Editor/CharsetGeneratorSettings.asset");
            if (settings == null)
            {
                settings = CreateInstance<CharsetGeneratorWindowSettings>();
                AssetDatabase.CreateAsset(settings, "Assets/Editor/CharsetGeneratorSettings.asset");
                AssetDatabase.SaveAssets();
            }

            // 迁移：旧配置（文字路径）-> 新配置（DefaultAsset）
            settings.TryMigrateLegacyFolderPaths(saveAfterMigrate: true);

            // 兜底：如果未配置代码目录，默认指向 Assets/Src（本项目代码根目录）
            if (settings.codeFolderAsset == null)
            {
                settings.codeFolderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Src");
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        [OnInspectorDispose]
        private void SaveSettings()
        {
            if (settings != null)
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        [InfoBox("字符集生成工具只能在编辑模式下使用", InfoMessageType.Warning)]
        [PropertyOrder(-1)]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
        [HideLabel]
        [ShowInInspector]
        private CharsetGeneratorWindowSettings settings;
        
        [BoxGroup("操作")]
        [Button("扫描并生成字符集", ButtonSizes.Large)]
        [PropertyOrder(100)]
        [GUIColor(0.4f, 0.8f, 1f)]
        private void GenerateCharsetButton()
        {
            GenerateCharset();
            SaveSettings();
        }

        [BoxGroup("操作")]
        [Button("生成首包字符集（仅Scene文字）", ButtonSizes.Large)]
        [PropertyOrder(100)]
        [GUIColor(0.6f, 1f, 0.6f)]
        private void GenerateInitialPackageCharsetFromScenesButton()
        {
            GenerateInitialPackageCharsetFromScenes();
            SaveSettings();
        }

        [BoxGroup("操作")]
        [Button("扫描代码硬编码文本 -> 追加到自定义字符", ButtonSizes.Medium)]
        [PropertyOrder(100)]
        private void CollectCodeHardcodedTextToCustomTextButton()
        {
            AppendHardcodedCodeTextToCustomText();
            SaveSettings();
        }
            
        [BoxGroup("操作")]
        [Button("打开TMP字体生成器（全量）", ButtonSizes.Medium)]
        [PropertyOrder(101)]
        private void OpenTmpFontAssetCreatorButton()
        {
            // 走 TMP 官方 Editor 的全量生成流程
            if (!EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Font Asset Creator"))
            {
                // TMP 不同版本菜单路径可能不同，兜底再试一次
                EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Font Asset Creator (Legacy)");
            }
        }

        [BoxGroup("操作")]
        [Button("定位输出（字符集 + 字体）", ButtonSizes.Medium)]
        [PropertyOrder(102)]
        private void RevealOutputsAndFontsButton()
        {
            RevealCharsetOutputs();
            PingTmpFontAssets();
        }

        [BoxGroup("操作")]
        [Button("按现有字符集文件重建图集（官方）", ButtonSizes.Medium)]
        [PropertyOrder(103)]
        private void UpdateFontAssetsFromExistingCharsetFilesButton()
        {
            UpdateFontAssetsFromExistingCharsetFiles();
        }
            
        [BoxGroup("操作")]
        [Button("保存设置", ButtonSizes.Medium)]
        [PropertyOrder(105)]
        private void SaveSettingsButton()
        {
            SaveSettings();
            EditorUtility.DisplayDialog("提示", "设置已保存", "确定");
        }

        /// <summary>
        /// 将Unity Assets路径转换为系统路径
        /// </summary>
        private string GetSystemPath(string unityPath)
        {
            if (string.IsNullOrEmpty(unityPath))
                return string.Empty;

            // 如果已经是绝对路径，直接返回
            if (Path.IsPathRooted(unityPath))
                return unityPath;

            // 统一路径分隔符
            unityPath = unityPath.Replace('\\', '/');

            // 如果是Assets路径，转换为系统路径
            if (unityPath.StartsWith("Assets/"))
            {
                string relativePath = unityPath.Substring(7); // 移除 "Assets/"
                return Path.Combine(Application.dataPath, relativePath);
            }
            
            if (unityPath == "Assets")
            {
                return Application.dataPath;
            }

            // 如果路径以 / 开头，可能是项目根目录的相对路径
            if (unityPath.StartsWith("/"))
            {
                string projectPath = Path.GetDirectoryName(Application.dataPath);
                return Path.Combine(projectPath, unityPath.TrimStart('/'));
            }

            // 否则假设是相对于Assets的路径
            return Path.Combine(Application.dataPath, unityPath);
        }

        private void GenerateCharset()
        {
            try
            {
                // 必须按 Unicode codepoint 收集，而不是 char。
                // 否则遇到非 BMP 字符（emoji 等）会被拆成两个 surrogate，进而导致 TMP 烘图/映射异常（表现为图集错位）。
                HashSet<int> charSet = new HashSet<int>();

                // 1. 收集Prefab中的文本
                string prefabSystemPath = GetSystemPath(ResolveFolderPath(settings.prefabFolderAsset, "Prefab目录"));
                if (Directory.Exists(prefabSystemPath))
                {
                    string[] prefabPaths =
                        Directory.GetFiles(prefabSystemPath, "*.prefab", SearchOption.AllDirectories);
                    int prefabCount = prefabPaths.Length;

                    for (int i = 0; i < prefabCount; i++)
                    {
                        string systemPath = prefabPaths[i];
                        // 将系统路径转换为Unity Assets路径
                        string unityPath = "Assets" + systemPath.Replace(Application.dataPath, "").Replace('\\', '/');
                        EditorUtility.DisplayProgressBar("正在扫描Prefab",
                            $"[{i + 1}/{prefabCount}] {Path.GetFileName(systemPath)}", (float)i / prefabCount);

                        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(unityPath);
                        if (prefab != null)
                        {
                            // 1. 提取TMP_Text组件中的文本
                            foreach (TMP_Text textComp in prefab.GetComponentsInChildren<TMP_Text>(true))
                            {
                                if (textComp != null && !string.IsNullOrEmpty(textComp.text))
                                {
                                    AddTextToCharSet(textComp.text, charSet);
                                }
                            }

                            // 2. 提取Prefab上所有组件中序列化的字符串字段
                            Component[] allComponents = prefab.GetComponentsInChildren<Component>(true);
                            foreach (Component comp in allComponents)
                            {
                                if (comp == null) continue;
                                try
                                {
                                    ExtractStringsFromComponent(comp, charSet);
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogWarning($"提取组件 {comp.GetType().Name} 的字符串时出错: {ex.Message}");
                                }
                            }
                        }
                    }
                }

                // 2. 收集JSON文件中的字符串
                string jsonSystemPath = GetSystemPath(ResolveFolderPath(settings.jsonFolderAsset, "JSON配置目录"));
                if (Directory.Exists(jsonSystemPath))
                {
                    string[] jsonPaths = Directory.GetFiles(jsonSystemPath, "*.json", SearchOption.AllDirectories);
                    int jsonCount = jsonPaths.Length;

                    for (int i = 0; i < jsonCount; i++)
                    {
                        string systemPath = jsonPaths[i];
                        EditorUtility.DisplayProgressBar("正在扫描JSON", $"[{i + 1}/{jsonCount}] {Path.GetFileName(systemPath)}",
                            (float)i / jsonCount);
                        try
                        {
                            string json = File.ReadAllText(systemPath);
                            JToken token = JToken.Parse(json);
                            ExtractStringsFromJson(token, charSet);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"解析JSON文件失败: {systemPath}, 错误: {ex.Message}");
                        }
                    }
                }

                // 3. 收集ScriptableObject文件中的字符串
                string soSystemPath = GetSystemPath(ResolveFolderPath(settings.soFolderAsset, "ScriptableObject目录"));
                if (Directory.Exists(soSystemPath))
                {
                    string[] soPaths = Directory.GetFiles(soSystemPath, "*.asset", SearchOption.AllDirectories);
                    int soCount = soPaths.Length;

                    // 重置已访问对象集合
                    visitedObjects.Clear();

                    for (int i = 0; i < soCount; i++)
                    {
                        string systemPath = soPaths[i];
                        // 将系统路径转换为Unity Assets路径
                        string unityPath = "Assets" + systemPath.Replace(Application.dataPath, "").Replace('\\', '/');
                        EditorUtility.DisplayProgressBar("正在扫描ScriptableObject", 
                            $"[{i + 1}/{soCount}] {Path.GetFileName(systemPath)}", (float)i / soCount);

                        try
                        {
                            ScriptableObject so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(unityPath);
                            if (so != null)
                            {
                                // 为每个SO重置visitedObjects，避免跨SO的误判
                                HashSet<object> previousVisited = new HashSet<object>(visitedObjects);
                                visitedObjects.Clear();
                                
                                ExtractStringsFromScriptableObject(so, charSet);
                                
                                // 恢复之前的集合
                                visitedObjects = previousVisited;
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"扫描ScriptableObject失败: {unityPath}, 错误: {ex.Message}");
                        }
                    }
                    
                    visitedObjects.Clear();
                }

                // 4. 添加自定义文本
                if (!string.IsNullOrEmpty(settings.customText))
                {
                    EditorUtility.DisplayProgressBar("正在处理自定义文本", "解析用户输入文本", 0.9f);
                    AddTextToCharSet(settings.customText, charSet);
                }

                // 5. 生成字符集文件
                EditorUtility.DisplayProgressBar("生成字符集", "正在写入字符集文件", 0.95f);
                string charsetString = BuildStableCharsetString(charSet);
                WriteCharsetFiles(charsetString);

                AssetDatabase.Refresh();
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("完成", $"字符集已生成：{charSet.Count} 个字符。\n（说明：工具不再自动更新 TMP_FontAsset 图集；如需更新请点击“按现有字符集文件更新字体资源（重建图集）”或走 TMP 官方生成器。）", "确定");
            }
            catch (System.Exception e)
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("错误", $"处理失败: {e.Message}", "确定");
                Debug.LogError(e);
            }
        }

        /// <summary>
        /// 仅扫描指定 Scenes 文件里的“文字字段”（Text.m_Text / TMP_Text.m_text），生成首包 charset。
        /// 只解析场景文件文本，不加载场景，不追踪引用资产（严格符合“只收集Scene上的”）。
        /// </summary>
        private void GenerateInitialPackageCharsetFromScenes()
        {
            if (settings == null)
            {
                EditorUtility.DisplayDialog("错误", "settings 为空，无法执行。", "确定");
                return;
            }

            if (settings.initialPackageScenes == null || settings.initialPackageScenes.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "请在设置里添加要扫描的 Scenes（initialPackageScenes）。", "确定");
                return;
            }

            string outUnityPath = NormalizeAssetPath(settings.initialPackageCharsetSavePath);
            if (string.IsNullOrEmpty(outUnityPath) || !outUnityPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("错误", $"首包字符集保存路径无效（必须是 Assets/... 下的 .txt）：{settings.initialPackageCharsetSavePath}", "确定");
                return;
            }

            try
            {
                HashSet<int> charSet = new HashSet<int>();

                var scenePaths = new List<string>();
                foreach (var s in settings.initialPackageScenes)
                {
                    if (s == null) continue;
                    string p = AssetDatabase.GetAssetPath(s);
                    p = NormalizeAssetPath(p);
                    if (string.IsNullOrEmpty(p) || !p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                        continue;
                    scenePaths.Add(p);
                }

                if (scenePaths.Count == 0)
                {
                    EditorUtility.DisplayDialog("提示", "initialPackageScenes 中未找到有效的 SceneAsset（.unity）。", "确定");
                    return;
                }

                for (int i = 0; i < scenePaths.Count; i++)
                {
                    string sceneUnityPath = scenePaths[i];
                    EditorUtility.DisplayProgressBar("首包字符集（Scene文字）", $"[{i + 1}/{scenePaths.Count}] 扫描 {Path.GetFileName(sceneUnityPath)}", (float)i / scenePaths.Count);
                    CollectSceneTextFromSceneFile(sceneUnityPath, charSet);
                }

                EditorUtility.DisplayProgressBar("首包字符集（Scene文字）", "写入首包字符集文件", 0.98f);
                string charsetString = BuildStableCharsetString(charSet);
                WriteOneCharsetFile(outUnityPath, charsetString);

                AssetDatabase.Refresh();
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("完成", $"首包字符集已生成：{charSet.Count} 个字符\n输出：{outUnityPath}", "确定");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("错误", $"生成首包字符集失败: {e.Message}", "确定");
                Debug.LogError(e);
            }
        }

        private void WriteOneCharsetFile(string unitySavePath, string charsetString)
        {
            unitySavePath = NormalizeAssetPath(unitySavePath);
            if (string.IsNullOrEmpty(unitySavePath)) return;
            string saveSystemPath = GetSystemPath(unitySavePath);
            string saveDirectory = Path.GetDirectoryName(saveSystemPath);
            if (!string.IsNullOrEmpty(saveDirectory) && !Directory.Exists(saveDirectory))
            {
                Directory.CreateDirectory(saveDirectory);
            }
            File.WriteAllText(saveSystemPath, charsetString ?? string.Empty);
        }

        private void CollectSceneTextFromSceneFile(string sceneUnityPath, HashSet<int> charSet)
        {
            if (string.IsNullOrEmpty(sceneUnityPath) || charSet == null) return;

            // sceneUnityPath: Assets/.../*.unity
            string systemPath = GetSystemPath(sceneUnityPath);
            if (!File.Exists(systemPath))
            {
                Debug.LogWarning($"[CharsetGenerator] Scene 文件不存在：{sceneUnityPath}");
                return;
            }

            string[] lines;
            try { lines = File.ReadAllLines(systemPath); }
            catch (Exception e)
            {
                Debug.LogWarning($"[CharsetGenerator] 读取 Scene 失败：{sceneUnityPath} err={e.Message}");
                return;
            }

            // 仅抓：UGUI Text 的 m_Text，以及 TMP_Text 的 m_text
            // 兼容 block scalar（| / >），以及普通单行字符串（含引号）
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line == null) continue;

                // 快速过滤：包含 m_Text 或 m_text
                int idx = line.IndexOf("m_Text:", StringComparison.Ordinal);
                bool isUGUIText = idx >= 0 && line.TrimStart().StartsWith("m_Text:", StringComparison.Ordinal);
                bool isTMPText = false;
                if (!isUGUIText)
                {
                    idx = line.IndexOf("m_text:", StringComparison.Ordinal);
                    isTMPText = idx >= 0 && line.TrimStart().StartsWith("m_text:", StringComparison.Ordinal);
                }

                if (!isUGUIText && !isTMPText) continue;

                int indent = CountLeadingSpaces(line);
                string valuePart = line.Substring(line.IndexOf(':') + 1).TrimStart();

                // block scalar: m_Text: | / m_Text: >-
                if (!string.IsNullOrEmpty(valuePart) && (valuePart.StartsWith("|", StringComparison.Ordinal) || valuePart.StartsWith(">", StringComparison.Ordinal)))
                {
                    var sb = new StringBuilder();
                    int j = i + 1;
                    for (; j < lines.Length; j++)
                    {
                        string l2 = lines[j] ?? string.Empty;
                        int indent2 = CountLeadingSpaces(l2);
                        if (indent2 <= indent) break;
                        // 去掉多出的缩进（至少 indent+2）
                        string content = l2.Substring(Math.Min(l2.Length, indent + 2));
                        sb.AppendLine(content);
                    }
                    i = j - 1;
                    AddTextToCharSet(SceneYamlUnescape(sb.ToString()), charSet);
                    continue;
                }

                AddTextToCharSet(SceneYamlUnescape(UnquoteIfNeeded(valuePart)), charSet);
            }
        }

        private static int CountLeadingSpaces(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int i = 0;
            while (i < s.Length && s[i] == ' ') i++;
            return i;
        }

        private static string UnquoteIfNeeded(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Trim();
            if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
            {
                // Unity YAML 里的字符串通常用 \" 转义引号
                s = s.Substring(1, s.Length - 2);
                s = s.Replace("\\\"", "\"");
                s = s.Replace("\\\\", "\\");
            }
            return s;
        }

        private string SceneYamlUnescape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            // 处理常见转义
            s = s.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t");
            // 复用已有的 unicode 解码（\uXXXX）
            s = DecodeUnicodeEscapes(s);
            // 去掉 TMP 富文本标签，避免把 tag 内的内容也算入
            s = Regex.Replace(s, "<[^>]+>", string.Empty);
            return s;
        }

        /// <summary>
        /// 扫描 C# 代码中的字符串字面量（硬编码文案），将其中出现的字符去重后追加到 settings.customText。
        /// 注意：customText 的用途是“字符白名单”，因此这里追加的是“字符集合”，不是原始句子列表。
        /// </summary>
        private void AppendHardcodedCodeTextToCustomText()
        {
            if (settings == null)
            {
                EditorUtility.DisplayDialog("错误", "settings 为空，无法执行。", "确定");
                return;
            }

            // 确保已配置代码目录
            if (settings.codeFolderAsset == null)
            {
                settings.codeFolderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Src");
                if (settings.codeFolderAsset == null)
                {
                    EditorUtility.DisplayDialog("错误", "未配置“C#代码目录”，且未找到默认路径 Assets/Src。请在设置里选择代码目录。", "确定");
                    return;
                }
            }

            string codeFolderUnityPath;
            try
            {
                codeFolderUnityPath = ResolveFolderPath(settings.codeFolderAsset, "C#代码目录");
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("错误", $"读取代码目录失败：{e.Message}", "确定");
                return;
            }

            string codeFolderSystemPath = GetSystemPath(codeFolderUnityPath);
            if (!Directory.Exists(codeFolderSystemPath))
            {
                EditorUtility.DisplayDialog("错误", $"代码目录不存在：{codeFolderSystemPath}", "确定");
                return;
            }

            string[] csFiles = Directory.GetFiles(codeFolderSystemPath, "*.cs", SearchOption.AllDirectories);
            int fileCount = csFiles.Length;
            if (fileCount == 0)
            {
                EditorUtility.DisplayDialog("提示", "代码目录下未找到 .cs 文件。", "确定");
                return;
            }

            HashSet<int> existing = new HashSet<int>();
            HashSet<int> newlyFound = new HashSet<int>();

            foreach (int cp in EnumerateCodePoints(settings.customText ?? string.Empty))
            {
                existing.Add(cp);
            }

            int matchedStringCount = 0;
            for (int i = 0; i < fileCount; i++)
            {
                string path = csFiles[i];
                EditorUtility.DisplayProgressBar("扫描代码硬编码文本", $"[{i + 1}/{fileCount}] {Path.GetFileName(path)}", (float)i / fileCount);

                string src;
                try
                {
                    src = File.ReadAllText(path);
                }
                catch
                {
                    continue;
                }

                foreach (string lit in ExtractCSharpStringLiterals(src))
                {
                    if (string.IsNullOrEmpty(lit)) continue;

                    // 仅收集“看起来是文案”的字符串，减少把路径/Key/调试信息等纳入字符集
                    if (!ContainsCjkOrFullWidthPunctuation(lit))
                    {
                        continue;
                    }

                    matchedStringCount++;

                    // 去掉 TMP 富文本标签（<sprite ...> / <color ...> 等），避免把 tag 内容里的字母也塞进字库
                    string cleaned = Regex.Replace(lit, "<[^>]+>", string.Empty);
                    // 解码 \uXXXX（有些代码会写转义）
                    cleaned = DecodeUnicodeEscapes(cleaned);

                    foreach (int cp in EnumerateCodePoints(cleaned))
                    {
                        if (IsControlCodePoint(cp)) continue;
                        if (existing.Contains(cp)) continue;
                        newlyFound.Add(cp);
                    }
                }
            }

            EditorUtility.ClearProgressBar();

            if (newlyFound.Count == 0)
            {
                EditorUtility.DisplayDialog("完成", $"已扫描 {fileCount} 个 .cs 文件，命中文案 {matchedStringCount} 条，但没有发现需要追加到自定义字符的新字符。", "确定");
                return;
            }

            // 为了输出稳定：按 unicode 排序后追加
            List<int> missing = new List<int>(newlyFound);
            missing.Sort();

            StringBuilder sb = new StringBuilder(settings.customText ?? string.Empty);
            foreach (int cp in missing)
            {
                sb.Append(CodePointToString(cp));
            }

            settings.customText = sb.ToString();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("完成", $"已扫描 {fileCount} 个 .cs 文件，命中文案 {matchedStringCount} 条，追加新字符 {missing.Count} 个到“自定义字符”。", "确定");
        }

        /// <summary>
        /// 判断字符串是否包含中文或全角标点（用于过滤掉路径/Key/纯英文常量）。
        /// </summary>
        private static bool ContainsCjkOrFullWidthPunctuation(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
            {
                // CJK Unified Ideographs
                if (c >= 0x4E00 && c <= 0x9FFF) return true;
                // CJK Symbols and Punctuation / Fullwidth Forms
                if (c >= 0x3000 && c <= 0x303F) return true;
                if (c >= 0xFF00 && c <= 0xFFEF) return true;
            }
            return false;
        }

        /// <summary>
        /// 从 C# 源码中提取字符串字面量，尽量跳过注释，支持：
        /// - 普通字符串 "..."
        /// - 逐字字符串 @"..."
        /// - 插值字符串 $"..." / $@"..." / @$"..."
        /// </summary>
        private static IEnumerable<string> ExtractCSharpStringLiterals(string src)
        {
            if (string.IsNullOrEmpty(src)) yield break;

            int i = 0;
            int n = src.Length;
            while (i < n)
            {
                char c = src[i];

                // 行注释 //
                if (c == '/' && i + 1 < n && src[i + 1] == '/')
                {
                    i += 2;
                    while (i < n && src[i] != '\n') i++;
                    continue;
                }
                // 块注释 /* */
                if (c == '/' && i + 1 < n && src[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < n && !(src[i] == '*' && src[i + 1] == '/')) i++;
                    i = Math.Min(n, i + 2);
                    continue;
                }
                // 字符字面量 'a'（跳过）
                if (c == '\'')
                {
                    i++;
                    while (i < n)
                    {
                        if (src[i] == '\\')
                        {
                            i += 2;
                            continue;
                        }
                        if (src[i] == '\'')
                        {
                            i++;
                            break;
                        }
                        i++;
                    }
                    continue;
                }

                // 处理前缀：$ / @ / $@ / @$
                bool isVerbatim = false;

                if (c == '$')
                {
                    if (i + 1 < n && src[i + 1] == '@')
                    {
                        isVerbatim = true;
                        i += 2;
                    }
                    else
                    {
                        i += 1;
                    }
                }
                else if (c == '@')
                {
                    if (i + 1 < n && src[i + 1] == '$')
                    {
                        isVerbatim = true;
                        i += 2;
                    }
                    else
                    {
                        isVerbatim = true;
                        i += 1;
                    }
                }

                // 字符串开始 "
                if (i < n && src[i] == '"')
                {
                    i++; // skip opening "
                    if (isVerbatim)
                    {
                        StringBuilder vb = new StringBuilder();
                        while (i < n)
                        {
                            if (src[i] == '"')
                            {
                                // verbatim: "" 表示一个 "
                                if (i + 1 < n && src[i + 1] == '"')
                                {
                                    vb.Append('"');
                                    i += 2;
                                    continue;
                                }
                                i++; // closing "
                                break;
                            }
                            vb.Append(src[i]);
                            i++;
                        }
                        yield return vb.ToString();
                        continue;
                    }
                    else
                    {
                        StringBuilder nb = new StringBuilder();
                        while (i < n)
                        {
                            if (src[i] == '\\')
                            {
                                // 处理转义
                                if (i + 1 >= n) { i++; break; }
                                char e = src[i + 1];
                                i += 2;
                                switch (e)
                                {
                                    case 'n': nb.Append('\n'); break;
                                    case 'r': nb.Append('\r'); break;
                                    case 't': nb.Append('\t'); break;
                                    case '\\': nb.Append('\\'); break;
                                    case '"': nb.Append('"'); break;
                                    case '0': nb.Append('\0'); break;
                                    case 'a': nb.Append('\a'); break;
                                    case 'b': nb.Append('\b'); break;
                                    case 'f': nb.Append('\f'); break;
                                    case 'v': nb.Append('\v'); break;
                                    case 'u':
                                        if (i + 3 < n)
                                        {
                                            string hex = src.Substring(i, 4);
                                            if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int u))
                                            {
                                                nb.Append((char)u);
                                                i += 4;
                                            }
                                        }
                                        break;
                                    case 'x':
                                        {
                                            int start = i;
                                            int len = 0;
                                            while (i < n && len < 4)
                                            {
                                                char hc = src[i];
                                                bool isHex = (hc >= '0' && hc <= '9') ||
                                                             (hc >= 'a' && hc <= 'f') ||
                                                             (hc >= 'A' && hc <= 'F');
                                                if (!isHex) break;
                                                i++; len++;
                                            }
                                            if (len > 0)
                                            {
                                                string hex = src.Substring(start, len);
                                                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int x))
                                                {
                                                    nb.Append((char)x);
                                                }
                                            }
                                        }
                                        break;
                                    default:
                                        nb.Append(e);
                                        break;
                                }
                                continue;
                            }
                            if (src[i] == '"')
                            {
                                i++; // closing "
                                break;
                            }
                            nb.Append(src[i]);
                            i++;
                        }
                        yield return nb.ToString();
                        continue;
                    }
                }

                // 没匹配到字符串，继续推进
                i++;
            }
        }

        private void RevealCharsetOutputs()
        {
            List<CharsetFontSet> sets = GetFontSetsOrFallback();
            List<UnityEngine.Object> pingAssets = new List<UnityEngine.Object>();
            string firstSystemDir = null;

            foreach (var set in sets)
            {
                if (set == null) continue;
                string charsetUnityPath = ResolveCharsetSavePath(set);
                if (string.IsNullOrEmpty(charsetUnityPath)) continue;

                // 尽量 Ping 到 TextAsset（更直观）
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(charsetUnityPath);
                if (ta != null) pingAssets.Add(ta);

                // 同时准备打开目录（Windows 会走资源管理器）
                if (firstSystemDir == null)
                {
                    string charsetSystemPath = GetSystemPath(charsetUnityPath);
                    if (!string.IsNullOrEmpty(charsetSystemPath))
                    {
                        firstSystemDir = Path.GetDirectoryName(charsetSystemPath);
                    }
                }
            }

            if (pingAssets.Count > 0)
            {
                Selection.objects = pingAssets.ToArray();
                EditorGUIUtility.PingObject(pingAssets[0]);
            }

            if (!string.IsNullOrEmpty(firstSystemDir) && Directory.Exists(firstSystemDir))
            {
                EditorUtility.RevealInFinder(firstSystemDir);
            }
        }

        private void PingTmpFontAssets()
        {
            List<CharsetFontSet> sets = GetFontSetsOrFallback();
            List<UnityEngine.Object> objs = new List<UnityEngine.Object>();
            foreach (var set in sets)
            {
                if (set == null) continue;

                if (set.tmpFontAsset != null)
                {
                    objs.Add(set.tmpFontAsset);
                    continue;
                }

                string tmpPath = ResolveTmpFontAssetPath(set);
                if (string.IsNullOrEmpty(tmpPath)) continue;
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(tmpPath);
                if (fa != null) objs.Add(fa);
            }

            if (objs.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "未找到可选中的 TMP_FontAsset（请在字体集中直接引用 TMP_FontAsset 或填写有效路径）", "确定");
                return;
            }

            Selection.objects = objs.ToArray();
            EditorGUIUtility.PingObject(objs[0]);
        }

        private static string NormalizeAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            return path
                .Replace('\\', '/')
                .Replace("\r", string.Empty)
                .Replace("\n", string.Empty)
                .Replace("\t", string.Empty)
                .Trim();
        }

        private static string ResolveFolderPath(DefaultAsset folderAsset, string fallbackPath)
        {
            // 目录配置已升级为 DefaultAsset（不再保留文字路径）
            if (folderAsset == null)
            {
                throw new Exception($"未配置扫描目录：{fallbackPath}。请在“字符集生成工具”的设置里选择对应文件夹资产。");
            }

            string p = AssetDatabase.GetAssetPath(folderAsset);
            p = NormalizeAssetPath(p);
            if (string.IsNullOrEmpty(p))
            {
                throw new Exception($"扫描目录无效：{fallbackPath}。请重新选择文件夹资产。");
            }

            return p;
        }

        private static string ResolveTmpFontAssetPath(CharsetFontSet set)
        {
            if (set == null) return string.Empty;
            if (set.tmpFontAsset != null)
            {
                string p = AssetDatabase.GetAssetPath(set.tmpFontAsset);
                if (!string.IsNullOrEmpty(p)) return NormalizeAssetPath(p);
            }
            return NormalizeAssetPath(set.tmpAssetPath);
        }

        private static string ResolveCharsetSavePath(CharsetFontSet set)
        {
            if (set == null) return string.Empty;
            return NormalizeAssetPath(set.savePath);
        }

        private static string BuildStableCharsetString(HashSet<int> charSet)
        {
            if (charSet == null || charSet.Count == 0) return string.Empty;
            // 为了更稳定的输出（减少无意义 diff），按 unicode 排序
            List<int> cps = new List<int>(charSet);
            cps.Sort();
            StringBuilder sb = new StringBuilder(cps.Count);
            foreach (int cp in cps)
            {
                sb.Append(CodePointToString(cp));
            }
            return sb.ToString();
        }

        private List<CharsetFontSet> GetFontSetsOrFallback()
        {
            List<CharsetFontSet> result = new List<CharsetFontSet>();
            if (settings == null) return result;

            if (settings.fontSets != null && settings.fontSets.Count > 0)
            {
                result.AddRange(settings.fontSets);
                return result;
            }

            // 回退到旧字段（兼容历史配置）
            result.Add(new CharsetFontSet
            {
                name = "Legacy",
                savePath = settings.savePath,
                tmpAssetPath = settings.tmpAssetPath,
                generateCharsetFile = true,
                updateFontAsset = true
            });
            return result;
        }

        private void WriteCharsetFiles(string charsetString)
        {
            List<CharsetFontSet> fontSets = GetFontSetsOrFallback();
            if (fontSets.Count == 0)
            {
                Debug.LogWarning("未找到字符集输出配置（fontSets 为空且 settings 为空）。");
                return;
            }

            foreach (var set in fontSets)
            {
                if (set == null || !set.generateCharsetFile) continue;
                string unitySavePath = ResolveCharsetSavePath(set);
                if (string.IsNullOrEmpty(unitySavePath)) continue;

                string saveSystemPath = GetSystemPath(unitySavePath);
                string saveDirectory = Path.GetDirectoryName(saveSystemPath);
                if (!string.IsNullOrEmpty(saveDirectory) && !Directory.Exists(saveDirectory))
                {
                    Directory.CreateDirectory(saveDirectory);
                }

                File.WriteAllText(saveSystemPath, charsetString ?? string.Empty);
            }
        }

        private void UpdateFontAssetsFromExistingCharsetFiles()
        {
            List<CharsetFontSet> fontSets = GetFontSetsOrFallback();
            foreach (var set in fontSets)
            {
                if (set == null) continue;
                string tmpPath = ResolveTmpFontAssetPath(set);
                string charsetPath = ResolveCharsetSavePath(set);
                if (string.IsNullOrEmpty(tmpPath) || string.IsNullOrEmpty(charsetPath)) continue;

                TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(tmpPath);
                if (fontAsset == null)
                {
                    Debug.LogError($"字体资源未找到: {tmpPath}");
                    continue;
                }

                string charsetSystemPath = GetSystemPath(charsetPath);
                if (!File.Exists(charsetSystemPath))
                {
                    Debug.LogWarning($"字符集文件不存在: {charsetPath}");
                    continue;
                }

                string charsetString = File.ReadAllText(charsetSystemPath);
                // 仅走 TMP 官方 CreatorWindow（反射）生成；不再保留任何旧方案回退逻辑。
                if (!TryRebuildFontAssetViaTmpCreatorWindow(set, fontAsset, charsetString ?? string.Empty))
                    Debug.LogError($"[CharsetGenerator] TMP CreatorWindow 重建失败：{fontAsset.name}（请检查 sourceFontFile / 字符集 / TMP 版本兼容）");
            }

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("更新完成", "字体资源已更新（按字体集配置）", "确定");
        }

        private bool TryRebuildFontAssetViaTmpCreatorWindow(CharsetFontSet set, TMP_FontAsset fontAsset, string charsetString)
        {
            if (fontAsset == null) return false;
            charsetString ??= string.Empty;

            // Resolve source font: prefer TMP_FontAsset.sourceFontFile, fallback to settings.fontPath.
            Font sourceFont = ResolveSourceFontForFontAsset(set, fontAsset);
            if (sourceFont == null)
            {
                // 没有源字体时，CreatorWindow 生成几乎必失败。
                Debug.LogError($"[CharsetGenerator] TMP CreatorWindow 重建失败：{fontAsset.name}，原因：sourceFontFile 为空且无法从 settings.fontPath 加载 Font（当前 fontPath={settings?.fontPath}）");
                return false;
            }

            int atlasW = 2048, atlasH = 2048;
            try
            {
                var atlas = fontAsset.atlasTexture;
                if (atlas != null && atlas.width > 0 && atlas.height > 0)
                {
                    atlasW = atlas.width;
                    atlasH = atlas.height;
                }
            }
            catch { /* ignore */ }

            var options = TmpCreatorAutomation.CreatorOptions.Default(atlasW, atlasH);
            bool ok = TmpCreatorAutomation.TryGenerateIntoExistingFontAsset(fontAsset, sourceFont, charsetString, options, out string err);
            if (!ok)
                Debug.LogError($"[CharsetGenerator] TMP CreatorWindow 重建失败：{fontAsset.name}，原因：{(string.IsNullOrEmpty(err) ? "unknown" : err)}");
            return ok;
        }

        /// <summary>
        /// 参考 TMPAutomation 的“打开 CreatorWindow -> 反射写字段 -> 调 Generate”模式；
        /// 为了避免 asmdef/编译单元可见性问题，这里内嵌在同一文件内。
        /// </summary>
        private static class TmpCreatorAutomation
        {
            internal struct CreatorOptions
            {
                public int pointSize;
                public int padding;
                public int atlasWidth;
                public int atlasHeight;
                public int renderMode;

                public static CreatorOptions Default(int atlasWidth = 2048, int atlasHeight = 2048)
                {
                    return new CreatorOptions
                    {
                        pointSize = 72,
                        padding = 5,
                        atlasWidth = atlasWidth,
                        atlasHeight = atlasHeight,
                        renderMode = 6
                    };
                }
            }

            internal static bool TryGenerateIntoExistingFontAsset(
                TMP_FontAsset targetFontAsset,
                Font sourceFont,
                string characterSequence,
                CreatorOptions options,
                out string error)
            {
                error = string.Empty;

                if (targetFontAsset == null)
                {
                    error = "targetFontAsset=null";
                    return false;
                }

                if (sourceFont == null)
                {
                    error = "sourceFont=null";
                    return false;
                }

                characterSequence ??= string.Empty;

                EditorWindow window = null;
                bool existed = false;
                try
                {
                    Assembly tmpEditorAssembly = null;
                    try { tmpEditorAssembly = Assembly.Load("Unity.TextMeshPro.Editor"); } catch { /* ignore */ }
                    if (tmpEditorAssembly == null)
                    {
                        // 某些 Unity 版本 Assembly.Load 可能失败，改用已加载程序集查找
                        try
                        {
                            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                            {
                                if (a == null) continue;
                                var n = a.GetName()?.Name;
                                if (string.Equals(n, "Unity.TextMeshPro.Editor", StringComparison.Ordinal))
                                {
                                    tmpEditorAssembly = a;
                                    break;
                                }
                            }
                        }
                        catch { /* ignore */ }
                    }
                    if (tmpEditorAssembly == null)
                    {
                        error = "无法加载程序集 Unity.TextMeshPro.Editor";
                        return false;
                    }

                    Type windowType =
                        // 注意：不同 TMP 版本类型名差异很大，必须兼容多个候选。
                        tmpEditorAssembly.GetType("TMPro.EditorUtilities.TMP_FontAssetCreatorWindow") ??
                        tmpEditorAssembly.GetType("TMPro.EditorUtilities.TMPro_FontAssetCreatorWindow") ??
                        tmpEditorAssembly.GetType("TMPro.EditorUtilities.FontAssetCreatorWindow");

                    if (windowType == null)
                    {
                        error = "无法找到 TMP Font Asset Creator Window 类型（TMP_FontAssetCreatorWindow / TMPro_FontAssetCreatorWindow / FontAssetCreatorWindow）";
                        return false;
                    }

                    // 参考 TMP 官方使用方式：必须先获取/打开窗口实例（某些版本内部逻辑依赖 OnEnable/GUI 生命周期）
                    try
                    {
                        var existedWins = Resources.FindObjectsOfTypeAll(windowType);
                        existed = existedWins != null && existedWins.Length > 0;
                    }
                    catch { /* ignore */ }

                    window = EditorWindow.GetWindow(windowType);
                    if (window == null)
                    {
                        error = $"无法打开 {windowType.FullName} 窗口";
                        return false;
                    }
                    try { window.Show(); } catch { /* ignore */ }

                    // 设置关键字段
                    SetField(window, new[] { "m_SourceFontFile", "m_SourceFont" }, sourceFont);
                    SetField(window, new[] { "m_FontAsset", "m_TargetFontAsset", "m_SelectedFontAsset" }, targetFontAsset);
                    SetField(window, new[] { "m_CharacterSequence", "m_CharacterList", "m_CustomCharacters", "m_CharactersToInclude" }, characterSequence);

                    SetField(window, new[] { "m_PointSize", "m_FontSize" }, options.pointSize);
                    SetField(window, new[] { "m_Padding", "m_AtlasPadding" }, options.padding);
                    SetField(window, new[] { "m_AtlasWidth" }, options.atlasWidth);
                    SetField(window, new[] { "m_AtlasHeight" }, options.atlasHeight);
                    SetFieldEnumOrInt(window, new[] { "m_RenderMode", "m_GlyphRenderMode" }, options.renderMode);

                    if (!InvokeFirstMatch(window, windowType,
                            new[]
                            {
                                "GenerateFontAtlas",
                                "GenerateFontAsset",
                                "GenerateFontAssets",
                                "Generate",
                                "CreateFontAsset",
                                "UpdateFontAsset",
                                "RebuildFontAsset"
                            },
                            out string invokeError))
                    {
                        error = $"未找到可调用的生成方法：{invokeError}";
                        return false;
                    }

                    EditorUtility.SetDirty(targetFontAsset);
                    if (targetFontAsset.material != null) EditorUtility.SetDirty(targetFontAsset.material);
                    if (targetFontAsset.atlasTexture != null) EditorUtility.SetDirty(targetFontAsset.atlasTexture);
                    return true;
                }
                catch (Exception e)
                {
                    error = e.Message;
                    return false;
                }
                finally
                {
                    if (window != null)
                    {
                        // 仅关闭本次临时打开的窗口，避免影响用户已打开的 Creator。
                        try
                        {
                            if (!existed) window.Close();
                        }
                        catch { /* ignore */ }
                    }
                }
            }

            private static void SetField(object target, string[] candidates, object value)
            {
                if (target == null || candidates == null) return;
                var t = target.GetType();
                foreach (var name in candidates)
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f == null) continue;
                    if (value != null && !f.FieldType.IsInstanceOfType(value))
                        continue;
                    f.SetValue(target, value);
                    return;
                }
            }

            private static void SetFieldEnumOrInt(object target, string[] candidates, int intValue)
            {
                if (target == null || candidates == null) return;
                var t = target.GetType();
                foreach (var name in candidates)
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f == null) continue;
                    try
                    {
                        if (f.FieldType.IsEnum)
                            f.SetValue(target, Enum.ToObject(f.FieldType, intValue));
                        else if (f.FieldType == typeof(int))
                            f.SetValue(target, intValue);
                    }
                    catch { /* ignore */ }
                    return;
                }
            }

            private static bool InvokeFirstMatch(object instance, Type type, string[] methodNames, out string error)
            {
                error = string.Empty;
                if (instance == null || type == null || methodNames == null) return false;

                foreach (var name in methodNames)
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    try
                    {
                        var m = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                        if (m == null) continue;
                        m.Invoke(instance, null);
                        return true;
                    }
                    catch (Exception e)
                    {
                        error = e.Message;
                    }
                }

                if (string.IsNullOrEmpty(error))
                    error = "no-matching-method";
                return false;
            }
        }

        private static Font TryGetTempSourceFontFromSet(object set)
        {
            if (set == null) return null;
            try
            {
                var t = set.GetType();
                // field
                var f = t.GetField("tempSourceFont", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && typeof(Font).IsAssignableFrom(f.FieldType))
                    return f.GetValue(set) as Font;
                // property
                var p = t.GetProperty("tempSourceFont", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && typeof(Font).IsAssignableFrom(p.PropertyType))
                    return p.GetValue(set, null) as Font;
            }
            catch { /* ignore */ }
            return null;
        }

        private Font ResolveSourceFontForFontAsset(CharsetFontSet set, TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return null;

            // 0) 字体集里配置的“临时源字体”（仅 Editor 配置资产使用）
            try
            {
                var tmp = TryGetTempSourceFontFromSet(set);
                if (tmp != null) return tmp;
            }
            catch { /* ignore */ }

            // 1) TMP_FontAsset.sourceFontFile（不同 TMP 版本可能是属性/序列化字段）
            try
            {
                var p = typeof(TMP_FontAsset).GetProperty("sourceFontFile");
                if (p != null && p.PropertyType == typeof(Font))
                {
                    var v = p.GetValue(fontAsset) as Font;
                    if (v != null) return v;
                }
            }
            catch { /* ignore */ }

            try
            {
                var so = new SerializedObject(fontAsset);
                var sp = so.FindProperty("m_SourceFontFile");
                if (sp != null)
                {
                    var v = sp.objectReferenceValue as Font;
                    if (v != null) return v;
                }
            }
            catch { /* ignore */ }

            // 2) settings.fontPath
            try
            {
                if (settings != null && !string.IsNullOrEmpty(settings.fontPath))
                {
                    string p = NormalizeAssetPath(settings.fontPath);
                    if (!string.IsNullOrEmpty(p) && p.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                    {
                        var f = AssetDatabase.LoadAssetAtPath<Font>(p);
                        if (f != null) return f;
                    }
                }
            }
            catch { /* ignore */ }

            return null;
        }
        /// <summary>
        /// 解码Unicode转义序列（如\u602A）为实际字符
        /// </summary>
        private string DecodeUnicodeEscapes(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // 使用正则表达式匹配\uXXXX格式的Unicode转义序列
            return Regex.Replace(
                text,
                @"\\u([0-9A-Fa-f]{4})",
                match =>
                {
                    try
                    {
                        int unicodeValue = Convert.ToInt32(match.Groups[1].Value, 16);
                        return ((char)unicodeValue).ToString();
                    }
                    catch
                    {
                        return match.Value; // 如果转换失败，返回原值
                    }
                }
            );
        }

        private void AddTextToCharSet(string text, HashSet<int> charSet)
        {
            if (string.IsNullOrEmpty(text)) return;

            // 先解码Unicode转义序列
            string decodedText = DecodeUnicodeEscapes(text);

            foreach (int cp in EnumerateCodePoints(decodedText))
            {
                // 跳过控制字符
                if (!IsControlCodePoint(cp))
                {
                    charSet.Add(cp);
                }
            }
        }

        /// <summary>
        /// 按 Unicode codepoint 遍历字符串（正确处理 surrogate pair；忽略孤立 surrogate）。
        /// </summary>
        private static IEnumerable<int> EnumerateCodePoints(string s)
        {
            if (string.IsNullOrEmpty(s)) yield break;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                {
                    yield return char.ConvertToUtf32(c, s[i + 1]);
                    i++;
                    continue;
                }
                if (char.IsSurrogate(c))
                {
                    // 孤立 surrogate，跳过（避免把半个 emoji 写入字符集）
                    continue;
                }
                yield return c;
            }
        }

        private static bool IsControlCodePoint(int codePoint)
        {
            if (codePoint < 0) return true;
            if (codePoint <= 0xFFFF) return char.IsControl((char)codePoint);
            // 非 BMP 的控制字符极少见，这里按需扩展；目前统一视为非 control
            return false;
        }

        private static string CodePointToString(int codePoint)
        {
            if (codePoint <= 0) return string.Empty;
            if (codePoint <= 0xFFFF) return new string((char)codePoint, 1);
            try { return char.ConvertFromUtf32(codePoint); }
            catch { return string.Empty; }
        }

        private void ExtractStringsFromJson(JToken token, HashSet<int> charSet)
        {
            if (token == null) return;

            switch (token.Type)
            {
                case JTokenType.String:
                    AddTextToCharSet(token.Value<string>(), charSet);
                    break;

                case JTokenType.Object:
                    foreach (JProperty prop in token.Children<JProperty>())
                    {
                        ExtractStringsFromJson(prop.Value, charSet);
                    }

                    break;

                case JTokenType.Array:
                    foreach (JToken item in token.Children())
                    {
                        ExtractStringsFromJson(item, charSet);
                    }

                    break;
            }
        }

        // 用于跟踪已访问的对象，避免循环引用
        private HashSet<object> visitedObjects = new HashSet<object>();

        /// <summary>
        /// 从Component中提取所有序列化的字符串字段
        /// </summary>
        private void ExtractStringsFromComponent(Component component, HashSet<int> charSet)
        {
            if (component == null) return;

            try
            {
                // 使用SerializedObject来访问所有序列化字段
                SerializedObject serializedObject = new SerializedObject(component);
                serializedObject.Update();
                
                // 深度遍历所有序列化属性
                TraverseSerializedObject(serializedObject, charSet, new HashSet<string>());

                // 使用反射直接访问SerializeReference字段
                ExtractSerializeReferenceFieldsFromObject(component, charSet);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"提取Component {component.GetType().Name} 的字符串时出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 从ScriptableObject中提取所有字符串（包括SerializeReference字段）
        /// </summary>
        private void ExtractStringsFromScriptableObject(ScriptableObject so, HashSet<int> charSet)
        {
            if (so == null) return;

            // 检查是否已访问过，避免循环引用
            if (visitedObjects.Contains(so))
            {
                return;
            }
            visitedObjects.Add(so);

            try
            {
                SerializedObject serializedObject = new SerializedObject(so);
                serializedObject.Update();
                TraverseSerializedObject(serializedObject, charSet, new HashSet<string>());
                ExtractSerializeReferenceFields(so, charSet);
            }
            finally
            {
                visitedObjects.Remove(so);
            }
        }

        /// <summary>
        /// 深度遍历SerializedObject的所有属性
        /// </summary>
        private void TraverseSerializedObject(SerializedObject serializedObject, HashSet<int> charSet, HashSet<string> visitedPaths)
        {
            if (serializedObject == null) return;

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                
                string path = iterator.propertyPath;
                
                // 跳过脚本引用和已访问的路径
                if (path == "m_Script" || visitedPaths.Contains(path))
                    continue;
                
                visitedPaths.Add(path);
                
                // 提取字符串
                ExtractStringFromProperty(iterator, charSet, visitedPaths);
            }
        }

        /// <summary>
        /// 从SerializedProperty中提取字符串
        /// </summary>
        private void ExtractStringFromProperty(SerializedProperty property, HashSet<int> charSet, HashSet<string> visitedPaths)
        {
            if (property == null) return;

            try
            {
                switch (property.propertyType)
                {
                    case SerializedPropertyType.String:
                        string strValue = property.stringValue;
                        if (!string.IsNullOrEmpty(strValue))
                        {
                            // 解码Unicode转义序列并添加
                            AddTextToCharSet(strValue, charSet);
                        }
                        break;

                    case SerializedPropertyType.ManagedReference:
                        // 处理SerializeReference字段
                        try
                        {
                            object managedValue = property.managedReferenceValue;
                            if (managedValue != null && !visitedObjects.Contains(managedValue))
                            {
                                visitedObjects.Add(managedValue);
                                try
                                {
                                    // 递归提取SerializeReference对象中的所有字符串
                                    ExtractStringsFromManagedReference(managedValue, charSet);
                                }
                                finally
                                {
                                    visitedObjects.Remove(managedValue);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"提取ManagedReference失败 {property.propertyPath}: {ex.Message}");
                        }
                        break;

                    case SerializedPropertyType.ArraySize:
                        // 处理数组
                        if (property.isArray)
                        {
                            int arraySize = Mathf.Min(property.arraySize, 10000);
                            for (int i = 0; i < arraySize; i++)
                            {
                                SerializedProperty element = property.GetArrayElementAtIndex(i);
                                ExtractStringFromProperty(element, charSet, visitedPaths);
                            }
                        }
                        break;

                    case SerializedPropertyType.Generic:
                        // 处理泛型类型（List, Dictionary等）
                        if (property.isArray)
                        {
                            int arraySize = Mathf.Min(property.arraySize, 10000);
                            for (int i = 0; i < arraySize; i++)
                            {
                                SerializedProperty element = property.GetArrayElementAtIndex(i);
                                ExtractStringFromProperty(element, charSet, visitedPaths);
                            }
                        }
                        else
                        {
                            // 递归处理子属性
                            SerializedProperty child = property.Copy();
                            SerializedProperty end = property.GetEndProperty();
                            
                            bool enterChildren = true;
                            int depth = 0;
                            while (child.NextVisible(enterChildren) && 
                                   !SerializedProperty.EqualContents(child, end) && 
                                   depth < 100)
                            {
                                enterChildren = false;
                                depth++;
                                ExtractStringFromProperty(child, charSet, visitedPaths);
                            }
                        }
                        break;

                    case SerializedPropertyType.ObjectReference:
                        // 处理对象引用
                        if (property.objectReferenceValue != null)
                        {
                            var obj = property.objectReferenceValue;
                            if (obj is ScriptableObject soRef)
                            {
                                ExtractStringsFromScriptableObject(soRef, charSet);
                            }
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"提取属性 {property.propertyPath} 时出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 从SerializeReference对象中提取所有字符串
        /// </summary>
        private void ExtractStringsFromManagedReference(object managedRef, HashSet<int> charSet)
        {
            if (managedRef == null) return;

            Type type = managedRef.GetType();
            
            // 获取所有字段
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            
            foreach (FieldInfo field in fields)
            {
                try
                {
                    object value = field.GetValue(managedRef);
                    ExtractStringsFromObjectValue(value, charSet);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"提取字段 {field.Name} 的值时出错: {ex.Message}");
                }
            }

            // 获取所有属性
            PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            
            foreach (PropertyInfo property in properties)
            {
                if (property.GetIndexParameters().Length > 0 || !property.CanRead)
                    continue;
                
                try
                {
                    object value = property.GetValue(managedRef);
                    ExtractStringsFromObjectValue(value, charSet);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"提取属性 {property.Name} 的值时出错: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 使用反射直接提取SerializeReference字段（通用方法，支持ScriptableObject和Component）
        /// </summary>
        private void ExtractSerializeReferenceFieldsFromObject(UnityEngine.Object obj, HashSet<int> charSet)
        {
            if (obj == null) return;
            
            Type type = obj.GetType();
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            
            foreach (FieldInfo field in fields)
            {
                // 只处理SerializeReference字段
                if (field.GetCustomAttribute<SerializeReference>() == null)
                    continue;
                
                try
                {
                    object value = field.GetValue(obj);
                    ExtractStringsFromObjectValue(value, charSet);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"提取SerializeReference字段 {field.Name} 的值时出错: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 使用反射直接提取SerializeReference字段（ScriptableObject专用）
        /// </summary>
        private void ExtractSerializeReferenceFields(ScriptableObject so, HashSet<int> charSet)
        {
            ExtractSerializeReferenceFieldsFromObject(so, charSet);
        }


        /// <summary>
        /// 从对象值中提取字符串（统一入口）
        /// </summary>
        private void ExtractStringsFromObjectValue(object value, HashSet<int> charSet)
        {
            if (value == null) return;
            
            // 检查是否已访问过，避免循环引用
            if (visitedObjects.Contains(value))
            {
                return;
            }
            
            ExtractStringsFromValue(value, charSet, 0);
        }

        private void ExtractStringsFromValue(object value, HashSet<int> charSet, int depth = 0)
        {
            if (value == null) return;
            
            // 限制递归深度
            if (depth > 50)
            {
                return;
            }

            // 检查是否已访问过，避免循环引用
            if (visitedObjects.Contains(value))
            {
                return;
            }
            
            Type valueType = value.GetType();

            // 处理字符串类型
            if (valueType == typeof(string))
            {
                AddTextToCharSet((string)value, charSet);
                return;
            }

            // 处理字符串数组
            if (valueType.IsArray && valueType.GetElementType() == typeof(string))
            {
                string[] stringArray = (string[])value;
                foreach (string str in stringArray)
                {
                    AddTextToCharSet(str, charSet);
                }
                return;
            }

            // 处理List<string>
            if (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(List<>))
            {
                Type elementType = valueType.GetGenericArguments()[0];
                if (elementType == typeof(string))
                {
                    System.Collections.IList list = (System.Collections.IList)value;
                    int count = Mathf.Min(list.Count, 10000); // 限制列表大小
                    for (int i = 0; i < count; i++)
                    {
                        object item = list[i];
                        if (item is string str)
                        {
                            AddTextToCharSet(str, charSet);
                        }
                    }
                }
                else
                {
                    // 处理非字符串列表，递归提取
                    System.Collections.IList list = (System.Collections.IList)value;
                    int count = Mathf.Min(list.Count, 1000); // 限制列表大小
                    for (int i = 0; i < count; i++)
                    {
                        object item = list[i];
                        if (item != null)
                        {
                            ExtractStringsFromValue(item, charSet, depth + 1);
                        }
                    }
                }
                return;
            }

            // 处理字典 Dictionary<string, T> 或 Dictionary<T, string>
            if (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(Dictionary<,>))
            {
                Type[] genericArgs = valueType.GetGenericArguments();
                System.Collections.IDictionary dict = (System.Collections.IDictionary)value;
                
                int count = 0;
                foreach (System.Collections.DictionaryEntry entry in dict)
                {
                    if (count++ > 10000) break; // 限制字典大小
                    
                    if (entry.Key is string keyStr)
                    {
                        AddTextToCharSet(keyStr, charSet);
                    }
                    if (entry.Value is string valueStr)
                    {
                        AddTextToCharSet(valueStr, charSet);
                    }
                    else if (entry.Value != null)
                    {
                        // 递归处理字典值
                        ExtractStringsFromValue(entry.Value, charSet, depth + 1);
                    }
                }
                return;
            }

            // 处理自定义类（递归提取）
            if (valueType.IsClass && !valueType.IsPrimitive && valueType != typeof(object))
            {
                // 检查是否是Unity对象（避免无限递归）
                if (value is UnityEngine.Object) return;
                
                // 标记为已访问
                visitedObjects.Add(value);
                try
                {
                    // 递归提取嵌套对象的字符串字段
                    FieldInfo[] nestedFields = valueType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    int fieldCount = Mathf.Min(nestedFields.Length, 1000); // 限制字段数量
                    for (int i = 0; i < fieldCount; i++)
                    {
                        FieldInfo nestedField = nestedFields[i];
                        try
                        {
                            object nestedValue = nestedField.GetValue(value);
                            ExtractStringsFromValue(nestedValue, charSet, depth + 1);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"提取嵌套字段 {nestedField.Name} 的值时出错: {ex.Message}");
                        }
                    }
                }
                finally
                {
                    visitedObjects.Remove(value);
                }
            }
        }

        // 旧的单字体更新逻辑已合并为批量逻辑（并修复路径/换行/删字符导致的数据不一致风险）

    }
}