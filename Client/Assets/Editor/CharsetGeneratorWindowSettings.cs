using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine.Serialization;

namespace Framework
{
    [Serializable]
    public class CharsetFontSet
    {
        [LabelText("名称")]
        public string name = "Default";

        [LabelText("TMP_FontAsset（推荐）")]
        [Tooltip("直接引用 TMP_FontAsset，比填写路径更稳定（避免换行/移动资源导致失效）")]
        public TMP_FontAsset tmpFontAsset;

        [LabelText("临时源字体（Editor用，不进包）")]
        [Tooltip("用于“官方重建图集”时提供 Source Font。\n该引用只存在于 Assets/Editor 下的配置资产中，不会让 TMP_FontAsset 在运行时重新依赖 ttf/otf。")]
        public Font tempSourceFont;

        [Sirenix.OdinInspector.FilePath(Extensions = "txt", RequireExistingPath = false)]
        [LabelText("字符集保存路径")]
        [Tooltip("生成的字符集文件保存路径")]
        public string savePath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Charset.txt";

        [Sirenix.OdinInspector.FilePath(Extensions = "asset", RequireExistingPath = false)]
        [LabelText("TextMeshPro字体资源")]
        [Tooltip("TextMeshPro字体资源文件路径（TMP_FontAsset）。建议改用上面的 TMP_FontAsset 引用字段")]
        public string tmpAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/AlibabaPuHuiTi-3-105-Heavy SDF.asset";

        [LabelText("生成字符集文件")]
        public bool generateCharsetFile = true;

        [LabelText("生成后更新字体资源")]
        public bool updateFontAsset = true;
    }

    // 持久化数据存储
    [Serializable]
    public class CharsetGeneratorWindowSettings : ScriptableObject
    {
        [Title("扫描目录设置", "选择需要扫描的文件夹路径", TitleAlignments.Centered)]
        [LabelText("Prefab目录")]
        [Tooltip("需要扫描的 Prefab 目录（文件夹资产）")]
        [PropertyOrder(0)]
        public DefaultAsset prefabFolderAsset;

        [LabelText("JSON配置目录")]
        [Tooltip("需要扫描的 JSON 配置目录（文件夹资产）")]
        [PropertyOrder(1)]
        public DefaultAsset jsonFolderAsset;
        
        [LabelText("ScriptableObject目录")]
        [Tooltip("需要扫描的 ScriptableObject 目录（文件夹资产）")]
        [PropertyOrder(2)]
        public DefaultAsset soFolderAsset;

        [LabelText("C#代码目录")]
        [Tooltip("需要扫描的 C# 代码目录（用于收集代码内硬编码字符串）。建议选择 Assets/Src")]
        [PropertyOrder(3)]
        public DefaultAsset codeFolderAsset;
        
        // ===== Legacy：旧配置里保存的是“文字路径”。现在改为 DefaultAsset 引用，但仍需做一次性迁移。 =====
        // 这些字段不会在面板展示；迁移成功后会被清空，避免继续保留“文字路径”。
        [FormerlySerializedAs("prefabFolder")]
        [SerializeField, HideInInspector]
        private string legacyPrefabFolder = "Assets";

        [FormerlySerializedAs("jsonFolder")]
        [SerializeField, HideInInspector]
        private string legacyJsonFolder = "Assets/Res/Config";

        [FormerlySerializedAs("soFolder")]
        [SerializeField, HideInInspector]
        private string legacySoFolder = "Assets";

        [Title("输出设置", "配置字符集输出路径和字体资源", TitleAlignments.Centered)]
        [Sirenix.OdinInspector.FilePath(Extensions = "txt", RequireExistingPath = false)]
        [LabelText("字符集保存路径")]
        [Tooltip("生成的字符集文件保存路径")]
        [PropertyOrder(10)]
        public string savePath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Charset.txt";
        
        [Sirenix.OdinInspector.FilePath(Extensions = "otf,ttf", RequireExistingPath = false)]
        [LabelText("字体文件路径")]
        [Tooltip("字体文件路径（可选）")]
        [PropertyOrder(11)]
        public string fontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/AlibabaPuHuiTi-3-105-Heavy.otf";
        
        [Sirenix.OdinInspector.FilePath(Extensions = "asset", RequireExistingPath = false)]
        [LabelText("TextMeshPro字体资源")]
        [Tooltip("TextMeshPro字体资源文件路径")]
        [PropertyOrder(12)]
        public string tmpAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/AlibabaPuHuiTi-3-105-Heavy SDF.asset";

        [Title("批量字体集（可多个）", "优先使用这里；为空则回退到上面的单字体配置", TitleAlignments.Centered)]
        [ListDrawerSettings(Expanded = true, DraggableItems = true, ShowIndexLabels = true)]
        [PropertyOrder(13)]
        public List<CharsetFontSet> fontSets = new List<CharsetFontSet>();

        [Title("自定义文本", "添加额外的字符到字符集中", TitleAlignments.Centered)]
        [MultiLineProperty(10)]
        [LabelText("自定义字符")]
        [Tooltip("在此输入需要额外添加到字符集的文本")]
        [PropertyOrder(20)]
        public string customText =
            " !#$%'+-./0123456789:<=>ABCDEFGHIJLMNOPQRSTUVWXY_abcdefghiklmnoprstuvwxyz¥…□！，：《一七三下个中丰为之买了二五人他以们件任伍作你保值停像充先免入六关其具决况出击初删到制前力加务动助励包升卡厚去发取可号名后吧告周命和品噬四回困圈在地增声复多大天失头夺奖始子字存学它完定宝家对寻将小尝就尽已币帮并广开式待得总戏成战所手打找择指据排播收改放政效数斗料新无日时星暂更最有本条来架标根框榜模次款殊段每比洞活派添游潜炸点烹爆版物特玩现生电留的目矿确礼私称第等策签箱级统继续置者背胜能般艇花莉莫获行补装触计设试请败账购费资赛赞赢超输近返进退选道重量金锦镐闪闯间队阶除隐难集震音领饪首碎片不足金币刷新次数请先升级基地没有相同品质武器免广告券购买已达上限货币广告功能待实现可领取奖励观看失败不可用等级准备战斗玩家加速观看取消确定获取版本版本号提示";

        [Title("首包字符集（仅Scene文字）", "为指定 Scenes 单独收集 Scene 上的文字（只抓 Text/TMP_Text 文本字段，不追踪引用资产）", TitleAlignments.Centered)]
        [ListDrawerSettings(Expanded = true, DraggableItems = true, ShowIndexLabels = true)]
        [LabelText("要扫描的Scenes")]
        [PropertyOrder(30)]
        public List<SceneAsset> initialPackageScenes = new List<SceneAsset>();

        [Sirenix.OdinInspector.FilePath(Extensions = "txt", RequireExistingPath = false)]
        [LabelText("首包字符集保存路径")]
        [Tooltip("输出一个“首包 charset”文件（建议放在 Fonts & Materials 旁边，或任意可管理目录下）")]
        [PropertyOrder(31)]
        public string initialPackageCharsetSavePath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Charset_InitialPackage.txt";

#if UNITY_EDITOR
        private void OnEnable()
        {
            // ScriptableObject 被加载时做一次迁移；不强制 SaveAssets，交给调用方或用户保存触发。
            TryMigrateLegacyFolderPaths(saveAfterMigrate: false);
        }

        /// <summary>
        /// 将旧配置中的“文字路径”迁移为 DefaultAsset（文件夹资产）引用。
        /// 迁移成功后会清空 legacy 字符串，避免继续保留文字路径。
        /// </summary>
        internal bool TryMigrateLegacyFolderPaths(bool saveAfterMigrate)
        {
            bool changed = false;

            changed |= TryMigrateOne(ref prefabFolderAsset, ref legacyPrefabFolder, "Assets");
            changed |= TryMigrateOne(ref jsonFolderAsset, ref legacyJsonFolder, "Assets/Res/Config");
            changed |= TryMigrateOne(ref soFolderAsset, ref legacySoFolder, "Assets");

            if (changed)
            {
                EditorUtility.SetDirty(this);
                if (saveAfterMigrate)
                {
                    AssetDatabase.SaveAssets();
                }
            }

            return changed;
        }

        private static bool TryMigrateOne(ref DefaultAsset folderAsset, ref string legacyPath, string defaultUnityPath)
        {
            if (folderAsset != null)
                return false;

            string unityPath = NormalizeAssetPath(legacyPath);
            if (string.IsNullOrEmpty(unityPath))
            {
                unityPath = NormalizeAssetPath(defaultUnityPath);
            }

            // 兼容：若保存的是系统绝对路径，尝试转为 Assets 相对路径
            if (!string.IsNullOrEmpty(unityPath) && Path.IsPathRooted(unityPath))
            {
                unityPath = TryConvertSystemPathToUnityAssetPath(unityPath);
            }

            if (string.IsNullOrEmpty(unityPath))
                return false;

            DefaultAsset loaded = AssetDatabase.LoadAssetAtPath<DefaultAsset>(unityPath);
            if (loaded == null)
                return false;

            folderAsset = loaded;

            // 迁移成功后清空 legacy 字段，避免继续“保留文字路径”
            legacyPath = string.Empty;
            return true;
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

        private static string TryConvertSystemPathToUnityAssetPath(string systemPath)
        {
            systemPath = NormalizeAssetPath(systemPath);
            if (string.IsNullOrEmpty(systemPath)) return string.Empty;

            // dataPath: .../<Project>/Assets
            string dataPath = NormalizeAssetPath(Application.dataPath);
            if (!string.IsNullOrEmpty(dataPath) && systemPath.StartsWith(dataPath, StringComparison.OrdinalIgnoreCase))
            {
                string relative = systemPath.Substring(dataPath.Length).TrimStart('/');
                return string.IsNullOrEmpty(relative) ? "Assets" : ("Assets/" + relative);
            }

            return string.Empty;
        }
#endif
    }
}