#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

/// <summary>
/// 文本英文检查工具
/// 用于查找Prefab和Scene中Text和TMP组件使用了纯英文（不包含汉字）的情况
/// </summary>
public class TextEnglishChecker : OdinEditorWindow
{
    private List<TextInfo> foundTexts = new List<TextInfo>();
    private bool isScanning = false;
    private string searchStatus = "";
    
    [Title("文本英文检查工具", "查找Prefab和Scene中Text和TMP组件使用了纯英文（不包含汉字）的情况", TitleAlignments.Centered)]
    [InfoBox("此工具用于查找Prefab和Scene中Text和TextMeshPro组件使用了纯英文（不包含汉字）的情况", InfoMessageType.Info)]
    [PropertyOrder(-1)]
    [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
    [HideLabel]
    [ShowInInspector]
    private TextEnglishCheckerSettings settings;
    
    [MenuItem("Tools/文本工具/检查纯英文文本")]
    public static void ShowWindow()
    {
        var window = GetWindow<TextEnglishChecker>("纯英文文本检查器");
        window.minSize = new Vector2(800, 600);
    }
    
    [OnInspectorInit]
    private void LoadSettings()
    {
        if (Application.isPlaying)
        {
            return;
        }
        
        settings = TextEnglishCheckerSettings.LoadOrCreate();
    }
    
    [OnInspectorDispose]
    private void SaveSettings()
    {
        if (settings != null)
        {
            settings.Save();
        }
    }
    
    [Title("操作", "", TitleAlignments.Centered)]
    [PropertyOrder(10)]
    [Button("开始扫描", ButtonSizes.Large)]
    [EnableIf("@!isScanning")]
    [GUIColor(0.4f, 0.8f, 1f)]
    private void ScanButton()
    {
        ScanAllTexts();
    }
    
    [PropertyOrder(11)]
    [ShowIf("@!string.IsNullOrEmpty(searchStatus)")]
    [InfoBox("$searchStatus", InfoMessageType.Info)]
    private void StatusDisplay() { }
    
    [Title("扫描结果", "", TitleAlignments.Centered)]
    [PropertyOrder(20)]
    [ShowIf("@foundTexts.Count > 0")]
    [LabelText("找到 {foundTexts.Count} 个纯英文文本")]
    [ListDrawerSettings(ShowIndexLabels = true, NumberOfItemsPerPage = 10, ShowPaging = true, 
        DraggableItems = false, HideAddButton = true, HideRemoveButton = true)]
    [ReadOnly]
    [ShowInInspector]
    private List<TextInfoDisplay> TextInfoDisplays
    {
        get
        {
            return foundTexts.Select(t => new TextInfoDisplay
            {
                filePath = t.filePath,
                componentType = t.componentType,
                gameObjectPath = t.gameObjectPath,
                text = t.text
            }).ToList();
        }
    }
    
    [PropertyOrder(21)]
    [ShowIf("@foundTexts.Count > 0")]
    [HorizontalGroup("ResultActions")]
    [Button("导出到文件", ButtonSizes.Medium)]
    private void ExportButton()
    {
        ExportToFile();
    }
    
    [PropertyOrder(22)]
    [ShowIf("@foundTexts.Count > 0")]
    [HorizontalGroup("ResultActions")]
    [Button("清除结果", ButtonSizes.Medium)]
    private void ClearButton()
    {
        foundTexts.Clear();
        searchStatus = "";
    }
    
    [PropertyOrder(23)]
    [ShowIf("@foundTexts.Count == 0 && !isScanning && string.IsNullOrEmpty(searchStatus)")]
    [InfoBox("点击\"开始扫描\"按钮开始检查", InfoMessageType.Info)]
    private void EmptyResultHint() { }
    
    /// <summary>
    /// 检查路径是否在白名单中
    /// </summary>
    private bool IsPathInWhitelist(string assetPath, List<string> whitelistPaths)
    {
        if (whitelistPaths == null || whitelistPaths.Count == 0)
            return false;
        
        // 统一路径格式
        assetPath = assetPath.Replace('\\', '/');
        
        foreach (string whitelistPath in whitelistPaths)
        {
            if (string.IsNullOrEmpty(whitelistPath))
                continue;
            
            string normalizedWhitelistPath = whitelistPath.Replace('\\', '/');
            
            // 检查是否在指定路径下
            if (assetPath.StartsWith(normalizedWhitelistPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// 扫描所有Prefab和Scene中的文本
    /// </summary>
    private void ScanAllTexts()
    {
        foundTexts.Clear();
        isScanning = true;
        searchStatus = "正在扫描...";
        
        // 检查白名单是否为空
        if (settings.scanPaths == null || settings.scanPaths.Count == 0 || 
            settings.scanPaths.All(p => string.IsNullOrWhiteSpace(p)))
        {
            EditorUtility.DisplayDialog("提示", "请至少添加一个白名单路径", "确定");
            isScanning = false;
            searchStatus = "请配置白名单路径";
            return;
        }
        
        try
        {
            // 扫描Prefab
            string[] allPrefabGuids = AssetDatabase.FindAssets("t:Prefab");
            List<string> filteredPrefabPaths = new List<string>();
            
            // 过滤出白名单路径下的Prefab
            foreach (string guid in allPrefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (IsPathInWhitelist(path, settings.scanPaths))
                {
                    filteredPrefabPaths.Add(path);
                }
            }
            
            int totalCount = filteredPrefabPaths.Count;
            int processedCount = 0;
            
            foreach (string path in filteredPrefabPaths)
            {
                EditorUtility.DisplayProgressBar("扫描Prefab", 
                    $"正在扫描: {Path.GetFileName(path)} ({processedCount + 1}/{totalCount})", 
                    (float)processedCount / totalCount);
                
                ScanPrefab(path);
                processedCount++;
            }
            
            EditorUtility.ClearProgressBar();
            
            // 扫描Scene
            string[] allSceneGuids = AssetDatabase.FindAssets("t:Scene");
            List<string> filteredScenePaths = new List<string>();
            
            // 过滤出白名单路径下的Scene
            foreach (string guid in allSceneGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (IsPathInWhitelist(path, settings.scanPaths))
                {
                    filteredScenePaths.Add(path);
                }
            }
            
            totalCount = filteredScenePaths.Count;
            processedCount = 0;
            
            foreach (string path in filteredScenePaths)
            {
                EditorUtility.DisplayProgressBar("扫描Scene", 
                    $"正在扫描: {Path.GetFileName(path)} ({processedCount + 1}/{totalCount})", 
                    (float)processedCount / totalCount);
                
                ScanScene(path);
                processedCount++;
            }
            
            EditorUtility.ClearProgressBar();
            
            searchStatus = $"扫描完成！找到 {foundTexts.Count} 个纯英文文本";
        }
        catch (Exception e)
        {
            EditorUtility.ClearProgressBar();
            Debug.LogError($"扫描过程中出错: {e.Message}");
            EditorUtility.DisplayDialog("错误", $"扫描过程中出错: {e.Message}", "确定");
            searchStatus = "扫描失败";
        }
        finally
        {
            isScanning = false;
        }
    }
    
    /// <summary>
    /// 扫描Prefab文件
    /// </summary>
    private void ScanPrefab(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        
        // 检查Text组件
        Text[] textComponents = prefab.GetComponentsInChildren<Text>(true);
        foreach (Text textComp in textComponents)
        {
            if (textComp != null && !string.IsNullOrEmpty(textComp.text))
            {
                if (IsPureEnglish(textComp.text))
                {
                    string gameObjectPath = GetGameObjectPath(textComp.gameObject, prefab);
                    foundTexts.Add(new TextInfo
                    {
                        filePath = prefabPath,
                        componentType = "Text (UnityEngine.UI)",
                        gameObjectPath = gameObjectPath,
                        text = textComp.text
                    });
                }
            }
        }
        
        // 检查TextMeshPro组件
        TMP_Text[] tmpComponents = prefab.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text tmpComp in tmpComponents)
        {
            if (tmpComp != null && !string.IsNullOrEmpty(tmpComp.text))
            {
                if (IsPureEnglish(tmpComp.text))
                {
                    string gameObjectPath = GetGameObjectPath(tmpComp.gameObject, prefab);
                    foundTexts.Add(new TextInfo
                    {
                        filePath = prefabPath,
                        componentType = "TextMeshPro (TMP_Text)",
                        gameObjectPath = gameObjectPath,
                        text = tmpComp.text
                    });
                }
            }
        }
    }
    
    /// <summary>
    /// 扫描Scene文件
    /// </summary>
    private void ScanScene(string scenePath)
    {
        // 保存当前场景路径
        string currentScenePath = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
        bool needRestoreScene = !string.IsNullOrEmpty(currentScenePath) && currentScenePath != scenePath;
        
        try
        {
            // 使用EditorSceneManager来安全地加载场景
            UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            
            GameObject[] rootObjects = scene.GetRootGameObjects();
            foreach (GameObject rootObj in rootObjects)
            {
                ScanGameObject(rootObj, scenePath);
            }
            
            // 如果之前有场景打开，恢复它；否则关闭当前场景
            if (needRestoreScene)
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(currentScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }
            else
            {
                // 如果之前没有场景打开，创建一个空场景
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"扫描Scene失败: {scenePath}, 错误: {e.Message}");
            
            // 尝试恢复原场景
            if (needRestoreScene && !string.IsNullOrEmpty(currentScenePath))
            {
                try
                {
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(currentScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                }
                catch
                {
                    // 如果恢复失败，创建一个新场景
                    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects);
                }
            }
        }
    }
    
    /// <summary>
    /// 递归扫描GameObject及其子对象
    /// </summary>
    private void ScanGameObject(GameObject obj, string scenePath)
    {
        if (obj == null) return;
        
        // 检查Text组件
        Text textComp = obj.GetComponent<Text>();
        if (textComp != null && !string.IsNullOrEmpty(textComp.text))
        {
            if (IsPureEnglish(textComp.text))
            {
                string gameObjectPath = GetGameObjectPath(obj, null);
                foundTexts.Add(new TextInfo
                {
                    filePath = scenePath,
                    componentType = "Text (UnityEngine.UI)",
                    gameObjectPath = gameObjectPath,
                    text = textComp.text
                });
            }
        }
        
        // 检查TextMeshPro组件
        TMP_Text tmpComp = obj.GetComponent<TMP_Text>();
        if (tmpComp != null && !string.IsNullOrEmpty(tmpComp.text))
        {
            if (IsPureEnglish(tmpComp.text))
            {
                string gameObjectPath = GetGameObjectPath(obj, null);
                foundTexts.Add(new TextInfo
                {
                    filePath = scenePath,
                    componentType = "TextMeshPro (TMP_Text)",
                    gameObjectPath = gameObjectPath,
                    text = tmpComp.text
                });
            }
        }
        
        // 递归扫描子对象
        foreach (Transform child in obj.transform)
        {
            ScanGameObject(child.gameObject, scenePath);
        }
    }
    
    /// <summary>
    /// 判断文本是否只包含英文（不包含汉字）
    /// </summary>
    private bool IsPureEnglish(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        
        // 移除富文本标签
        string cleanText = RemoveRichTextTags(text);
        
        // 检查是否包含中文字符（Unicode范围：\u4e00-\u9fff）
        // 同时也检查其他常见的中文标点符号范围
        foreach (char c in cleanText)
        {
            // 中文字符范围
            if (c >= 0x4e00 && c <= 0x9fff)
            {
                return false; // 包含汉字
            }
            // 中文标点符号范围
            if (c >= 0x3000 && c <= 0x303f) // CJK符号和标点
            {
                return false;
            }
            if (c >= 0xff00 && c <= 0xffef) // 全角字符
            {
                return false;
            }
        }
        
        // 如果文本不为空且不包含汉字，则认为是纯英文
        return !string.IsNullOrWhiteSpace(cleanText);
    }
    
    /// <summary>
    /// 移除富文本标签
    /// </summary>
    private string RemoveRichTextTags(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        
        // 移除常见的富文本标签，如 <color=#ff0000>、</color>、<b>、</b> 等
        string result = Regex.Replace(text, @"<[^>]+>", "");
        return result;
    }
    
    /// <summary>
    /// 获取GameObject的路径
    /// </summary>
    private string GetGameObjectPath(GameObject obj, GameObject root)
    {
        if (obj == null) return "";
        
        string path = obj.name;
        Transform current = obj.transform.parent;
        
        while (current != null)
        {
            if (root != null && current.gameObject == root)
            {
                break;
            }
            path = current.name + "/" + path;
            current = current.parent;
        }
        
        return path;
    }
    
    /// <summary>
    /// 选择并高亮资源
    /// </summary>
    private void SelectAsset(string assetPath)
    {
        UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
        if (obj != null)
        {
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }
    }
    
    /// <summary>
    /// 导出结果到文件
    /// </summary>
    private void ExportToFile()
    {
        string savePath = EditorUtility.SaveFilePanel("导出结果", "", "纯英文文本检查结果", "txt");
        if (string.IsNullOrEmpty(savePath)) return;
        
        try
        {
            using (StreamWriter writer = new StreamWriter(savePath, false, System.Text.Encoding.UTF8))
            {
                writer.WriteLine("纯英文文本检查结果");
                writer.WriteLine($"生成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"总计: {foundTexts.Count} 个");
                writer.WriteLine(new string('=', 80));
                writer.WriteLine();
                
                for (int i = 0; i < foundTexts.Count; i++)
                {
                    var textInfo = foundTexts[i];
                    writer.WriteLine($"[{i + 1}]");
                    writer.WriteLine($"文件路径: {textInfo.filePath}");
                    writer.WriteLine($"组件类型: {textInfo.componentType}");
                    writer.WriteLine($"GameObject路径: {textInfo.gameObjectPath}");
                    writer.WriteLine($"文本内容: {textInfo.text}");
                    writer.WriteLine(new string('-', 80));
                    writer.WriteLine();
                }
            }
            
            EditorUtility.DisplayDialog("导出成功", $"结果已导出到:\n{savePath}", "确定");
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog("导出失败", $"导出过程中出错:\n{e.Message}", "确定");
        }
    }
    
    /// <summary>
    /// 文本信息类
    /// </summary>
    private class TextInfo
    {
        public string filePath;
        public string componentType;
        public string gameObjectPath;
        public string text;
    }
    
    /// <summary>
    /// 文本信息显示类（用于Odin Inspector）
    /// </summary>
    [Serializable]
    private class TextInfoDisplay
    {
        [LabelText("文件路径")]
        [ReadOnly]
        [HorizontalGroup("Row1", 0.7f)]
        public string filePath;
        
        [HorizontalGroup("Row1", 0.3f)]
        [Button("定位", ButtonSizes.Small)]
        private void SelectAsset()
        {
            UnityEngine.Object obj = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(filePath);
            if (obj != null)
            {
                UnityEditor.Selection.activeObject = obj;
                UnityEditor.EditorGUIUtility.PingObject(obj);
            }
        }
        
        [LabelText("组件类型")]
        [ReadOnly]
        [HorizontalGroup("Row2")]
        public string componentType;
        
        [LabelText("GameObject路径")]
        [ReadOnly]
        [HorizontalGroup("Row3")]
        public string gameObjectPath;
        
        [LabelText("文本内容")]
        [ReadOnly]
        [MultiLineProperty(2)]
        [HorizontalGroup("Row4")]
        public string text;
    }
}

#endif

