#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.U2D;

/// <summary>
/// 批量生成 TMP_SpriteAsset 的编辑器工具：
/// - 支持从目录递归收集 Sprite（按源贴图 Texture 分组，每张贴图生成一个 SpriteAsset）
/// - 支持从 SpriteAtlas 生成（仅支持单页 Atlas；多页会提示并跳过）
///
/// 默认输出到 Resources 下，方便运行时 Resources.Load 加载。
/// </summary>
public class TmpSpriteAssetBatchGenerator : EditorWindow
{
    private const string DefaultInputFolder = "Assets/Resources/GUI/Icon";
    private const string DefaultOutputFolder = "Assets/Resources/TMP/SpriteAssets";
    private const string DefaultMasterSpriteAssetName = "_Master";

    [SerializeField] private DefaultAsset inputFolder;
    [SerializeField] private SpriteAtlas inputAtlas;
    [SerializeField] private DefaultAsset outputFolder;

    [SerializeField] private bool overwriteExisting = true;
    [SerializeField] private bool generateFromAtlas = false;
    [SerializeField] private bool useResourcesPathAsSpriteName = true;

    private enum SpriteBaselineMode
    {
        UseSpritePivot = 0,
        AlignBottomToBaseline = 1,
    }

    private enum SpriteHorizontalMode
    {
        UseSpritePivot = 0,
        AlignLeftToCursor = 1,
    }

    [Header("Sprite 排版（不改原图 Pivot）")]
    [SerializeField] private SpriteBaselineMode baselineMode = SpriteBaselineMode.UseSpritePivot;

    private enum OffsetUnit
    {
        Pixels = 0,
        PercentOfSpriteSize = 1, // 以当前 sprite 的宽/高为基准的百分比（0.1 = 10%）
    }

    [SerializeField] private OffsetUnit offsetUnit = OffsetUnit.Pixels;
    [SerializeField] private float baselineOffset = 0f; // Pixels: px；Percent: 0.1=10%（按高度）
    [SerializeField] private SpriteHorizontalMode horizontalMode = SpriteHorizontalMode.UseSpritePivot;
    [SerializeField] private float horizontalOffset = 0f; // Pixels: px；Percent: 0.1=10%（按宽度）

    [Header("Fallback 主 SpriteAsset（可选）")]
    [SerializeField] private bool generateMasterSpriteAssetWithFallbacks = true;
    [SerializeField] private string masterSpriteAssetName = DefaultMasterSpriteAssetName;

    [MenuItem("Tools/TMP/批量生成 TMP SpriteAsset（目录/Atlas）")]
    public static void Open()
    {
        var window = GetWindow<TmpSpriteAssetBatchGenerator>();
        window.titleContent = new GUIContent("TMP SpriteAsset 批量生成");
        window.minSize = new Vector2(520, 260);
        window.Show();
    }

    private void OnEnable()
    {
        if (inputFolder == null)
            inputFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(DefaultInputFolder);
        if (outputFolder == null)
            outputFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(DefaultOutputFolder);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("输入", EditorStyles.boldLabel);

        generateFromAtlas = EditorGUILayout.ToggleLeft("从 SpriteAtlas 生成（否则从目录递归扫描 Sprite）", generateFromAtlas);
        using (new EditorGUI.DisabledScope(!generateFromAtlas))
        {
            inputAtlas = (SpriteAtlas)EditorGUILayout.ObjectField("SpriteAtlas", inputAtlas, typeof(SpriteAtlas), false);
            EditorGUILayout.HelpBox("注意：TMP 原生 Create Sprite Asset 不支持直接从 SpriteAtlas 创建。\n此工具使用 Atlas 预览贴图来生成 SpriteAsset，仅支持单页 Atlas。", MessageType.Info);
        }

        using (new EditorGUI.DisabledScope(generateFromAtlas))
        {
            inputFolder = (DefaultAsset)EditorGUILayout.ObjectField("输入目录(Assets/...)", inputFolder, typeof(DefaultAsset), false);
            EditorGUILayout.HelpBox("会递归扫描该目录及子目录下的所有 Sprite（t:Sprite），并按源贴图(Texture)分组生成多个 TMP_SpriteAsset。", MessageType.None);
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("输出", EditorStyles.boldLabel);
        outputFolder = (DefaultAsset)EditorGUILayout.ObjectField("输出目录(建议放 Resources 下)", outputFolder, typeof(DefaultAsset), false);
        overwriteExisting = EditorGUILayout.ToggleLeft("存在同名 SpriteAsset 时覆盖/更新", overwriteExisting);
        useResourcesPathAsSpriteName = EditorGUILayout.ToggleLeft("Sprite 名称使用 Resources 相对路径（支持策划表写 GUI/Icon/...）", useResourcesPathAsSpriteName);

        EditorGUILayout.Space(10);

        if (GUILayout.Button("生成/更新"))
        {
            try
            {
                Generate();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "Resources.Load 加载规则：路径必须是 Resources 目录内的相对路径，且不带扩展名。\n" +
            "例如资产在 Assets/Resources/TMP/SpriteAssets/Icon.asset，则运行时用 Resources.Load<TMP_SpriteAsset>(\"TMP/SpriteAssets/Icon\")。",
            MessageType.Info);

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("排版（解决 sprite 看起来不居中）", EditorStyles.boldLabel);
        baselineMode = (SpriteBaselineMode)EditorGUILayout.EnumPopup("基线对齐模式", baselineMode);
        offsetUnit = (OffsetUnit)EditorGUILayout.EnumPopup("偏移单位", offsetUnit);
        baselineOffset = EditorGUILayout.FloatField(offsetUnit == OffsetUnit.Pixels ? "垂直偏移（px）" : "垂直偏移（比例，按高）", baselineOffset);
        horizontalMode = (SpriteHorizontalMode)EditorGUILayout.EnumPopup("水平对齐模式", horizontalMode);
        horizontalOffset = EditorGUILayout.FloatField(offsetUnit == OffsetUnit.Pixels ? "水平偏移（px）" : "水平偏移（比例，按宽）", horizontalOffset);
        EditorGUILayout.HelpBox(
            "说明：很多图标 Pivot 是 Center 时，会围绕文字基线“上下漂”。\n" +
            "- UseSpritePivot：按 Sprite 的 pivot 计算（当前行为）\n" +
            "- AlignBottomToBaseline：忽略 pivot 的 Y，把图标底部对齐到基线（通常更贴近文字视觉中心）\n" +
            "\n" +
            "说明：很多图标 Pivot 是 Center 时，水平也会“向左伸出去”（看起来偏左）。\n" +
            "- AlignLeftToCursor：忽略 pivot 的 X，把图标左边缘对齐到光标位置（通常更符合按钮内图标习惯）\n" +
            "\n" +
            "偏移：\n" +
            "- 单位为 Pixels：垂直偏移正数上移/负数下移；水平偏移正数右移/负数左移。\n" +
            "- 单位为 PercentOfSpriteSize：按每个 sprite 自身尺寸计算（推荐用于 icon 大小不一致的情况）。例如 0.1 表示按宽/高的 10%。\n" +
            "改完需重新生成/更新 TMP SpriteAsset。",
            MessageType.None);

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("混排（主 SpriteAsset + Fallback）", EditorStyles.boldLabel);
        generateMasterSpriteAssetWithFallbacks = EditorGUILayout.ToggleLeft("自动生成/更新主 SpriteAsset，并把输出目录下其它 SpriteAsset 作为 Fallback", generateMasterSpriteAssetWithFallbacks);
        using (new EditorGUI.DisabledScope(!generateMasterSpriteAssetWithFallbacks))
        {
            masterSpriteAssetName = EditorGUILayout.TextField("主 SpriteAsset 名称", string.IsNullOrWhiteSpace(masterSpriteAssetName) ? DefaultMasterSpriteAssetName : masterSpriteAssetName);
            EditorGUILayout.HelpBox(
                "用途：在 TMP 文本组件上只挂“主 SpriteAsset”，就能在文本里混排所有 fallback 中的图标。\n" +
                "注意：如果不同 SpriteAsset 里有同名 sprite，会按 Fallback 列表顺序命中第一个。",
                MessageType.None);
        }
    }

    private void Generate()
    {
        string outFolderPath = GetFolderPathOrThrow(outputFolder, DefaultOutputFolder, "输出目录");
        EnsureFolderExists(outFolderPath);

        if (generateFromAtlas)
        {
            if (inputAtlas == null)
                throw new Exception("未指定 SpriteAtlas。");

            GenerateFromSpriteAtlas(inputAtlas, outFolderPath);
        }
        else
        {
            string inFolderPath = GetFolderPathOrThrow(inputFolder, DefaultInputFolder, "输入目录");
            GenerateFromFolder(inFolderPath, outFolderPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (generateMasterSpriteAssetWithFallbacks)
        {
            string name = string.IsNullOrWhiteSpace(masterSpriteAssetName) ? DefaultMasterSpriteAssetName : masterSpriteAssetName.Trim();
            CreateOrUpdateMasterSpriteAsset(outFolderPath, name);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    private static void CreateOrUpdateMasterSpriteAsset(string outFolderPath, string masterName)
    {
        string masterPath = $"{outFolderPath}/{masterName}.asset".Replace("\\", "/");

        // 收集输出目录下所有 TMP_SpriteAsset（排除 master 自身），稳定排序
        string[] guids = AssetDatabase.FindAssets("t:TMP_SpriteAsset", new[] { outFolderPath });
        var fallbacks = new List<TMP_SpriteAsset>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(path)) continue;
            if (string.Equals(path, masterPath, StringComparison.OrdinalIgnoreCase)) continue;

            var sa = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(path);
            if (sa != null) fallbacks.Add(sa);
        }

        fallbacks = fallbacks
            .OrderBy(a => a != null ? a.name : string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();

        TMP_SpriteAsset master = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(masterPath);
        bool isNew = master == null;
        if (isNew)
        {
            master = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            master.name = masterName;
            AssetDatabase.CreateAsset(master, masterPath);
        }
        else if (!AssetDatabase.IsOpenForEdit(master))
        {
            Debug.LogWarning($"主 SpriteAsset 不可写，跳过：{masterPath}");
            return;
        }

        // 让 TMP 不走 UpgradeSpriteAsset()（避免 legacy spriteInfoList 为空导致 NRE）
        try { SetPrivateField(master, "m_Version", "1.1.0"); } catch { }

        master.hashCode = TMP_TextUtilities.GetSimpleHashCode(master.name);

        // 主资产自身不需要包含 sprite；但需要保证新表结构存在，避免潜在 null。
        var glyphTable = master.spriteGlyphTable;
        if (glyphTable == null)
        {
            glyphTable = new List<TMP_SpriteGlyph>();
            SetPrivateField(master, "m_SpriteGlyphTable", glyphTable);
        }
        var characterTable = master.spriteCharacterTable;
        if (characterTable == null)
        {
            characterTable = new List<TMP_SpriteCharacter>();
            SetPrivateField(master, "m_SpriteCharacterTable", characterTable);
        }
        glyphTable.Clear();
        characterTable.Clear();

        // 设置 fallback 列表（主资产只做入口）
        if (master.fallbackSpriteAssets == null)
            master.fallbackSpriteAssets = new List<TMP_SpriteAsset>();
        else
            master.fallbackSpriteAssets.Clear();

        master.fallbackSpriteAssets.AddRange(fallbacks);

        EditorUtility.SetDirty(master);
        AssetDatabase.ImportAsset(masterPath);

        string resPath = TryGetResourcesLoadPath(masterPath);
        if (!string.IsNullOrEmpty(resPath))
            Debug.Log($"已生成/更新主 TMP SpriteAsset（Fallback 入口）：Resources.Load<TMP_SpriteAsset>(\"{resPath}\")  （资产：{masterPath}，Fallback 数：{fallbacks.Count}）");
        else
            Debug.Log($"已生成/更新主 TMP SpriteAsset（Fallback 入口）：{masterPath}（Fallback 数：{fallbacks.Count}）");
    }

    private void GenerateFromFolder(string inputFolderPath, string outFolderPath)
    {
        string[] spriteGuids = AssetDatabase.FindAssets("t:Sprite", new[] { inputFolderPath });
        if (spriteGuids == null || spriteGuids.Length == 0)
        {
            Debug.LogWarning($"未在目录下找到任何 Sprite：{inputFolderPath}");
            return;
        }

        // 按“源贴图路径”分组（同一张 spritesheet / 单张散图都可）
        Dictionary<string, List<Sprite>> spritesByTexturePath = new Dictionary<string, List<Sprite>>();
        foreach (string guid in spriteGuids)
        {
            string spritePath = AssetDatabase.GUIDToAssetPath(guid);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null) continue;

            // 对于 Sprite 子资源，GetAssetPath(sprite) 返回的通常是贴图路径；对散图也是贴图路径。
            string texturePath = AssetDatabase.GetAssetPath(sprite);
            if (string.IsNullOrEmpty(texturePath)) continue;

            if (!spritesByTexturePath.TryGetValue(texturePath, out var list))
            {
                list = new List<Sprite>();
                spritesByTexturePath.Add(texturePath, list);
            }
            list.Add(sprite);
        }

        int createdOrUpdated = 0;
        foreach (var kv in spritesByTexturePath)
        {
            string texturePath = kv.Key;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                Debug.LogWarning($"跳过：无法加载 Texture2D：{texturePath}");
                continue;
            }

            // 用贴图上实际定义的所有 Sprite 来生成（确保顺序稳定）
            List<Sprite> sprites = LoadSpritesFromTextureAsset(texturePath)
                .OrderByDescending(s => s.rect.y)
                .ThenBy(s => s.rect.x)
                .ToList();

            if (sprites.Count == 0)
            {
                Debug.LogWarning($"跳过：贴图上没有定义 Sprite（需要在 Sprite Editor 切图或确保导入为 Sprite）：{texturePath}");
                continue;
            }

            string spriteAssetName = Path.GetFileNameWithoutExtension(texturePath);
            string spriteAssetPath = $"{outFolderPath}/{spriteAssetName}.asset".Replace("\\", "/");

            bool changed = CreateOrUpdateSpriteAsset(
                spriteAssetPath,
                spriteAssetName,
                texture,
                sprites,
                useTextureRect: false,
                useResourcesPathAsSpriteName: useResourcesPathAsSpriteName,
                baselineMode: baselineMode,
                offsetUnit: offsetUnit,
                baselineOffset: baselineOffset,
                horizontalMode: horizontalMode,
                horizontalOffset: horizontalOffset);
            if (changed) createdOrUpdated++;
        }

        Debug.Log($"TMP SpriteAsset 生成完成（目录模式）：共处理 {spritesByTexturePath.Count} 张贴图，创建/更新 {createdOrUpdated} 个资产。\n输出目录：{outFolderPath}");
    }

    private void GenerateFromSpriteAtlas(SpriteAtlas atlas, string outFolderPath)
    {
        // 取 Atlas 的预览贴图（用于得到 packed texture）
        Texture2D[] previewTextures = TryGetSpriteAtlasPreviewTextures(atlas);
        if (previewTextures == null || previewTextures.Length == 0)
        {
            Debug.LogError($"无法获取 SpriteAtlas 的预览贴图（可能未打包/未生成预览）。Atlas：{AssetDatabase.GetAssetPath(atlas)}");
            return;
        }

        if (previewTextures.Length > 1)
        {
            Debug.LogError($"SpriteAtlas 是多页 Atlas（{previewTextures.Length} 页），本工具当前只支持单页。Atlas：{AssetDatabase.GetAssetPath(atlas)}");
            return;
        }

        Texture2D atlasTexture = previewTextures[0];

        int spriteCount = atlas.spriteCount;
        Sprite[] sprites = new Sprite[spriteCount];
        atlas.GetSprites(sprites);

        var spriteList = sprites.Where(s => s != null)
            .OrderByDescending(s => s.textureRect.y)
            .ThenBy(s => s.textureRect.x)
            .ToList();

        if (spriteList.Count == 0)
        {
            Debug.LogWarning($"Atlas 不包含任何 Sprite：{AssetDatabase.GetAssetPath(atlas)}");
            return;
        }

        string atlasName = atlas.name;
        string spriteAssetPath = $"{outFolderPath}/{atlasName}.asset".Replace("\\", "/");

        bool changed = CreateOrUpdateSpriteAsset(
            spriteAssetPath,
            atlasName,
            atlasTexture,
            spriteList,
            useTextureRect: true,
            useResourcesPathAsSpriteName: useResourcesPathAsSpriteName,
            baselineMode: baselineMode,
            offsetUnit: offsetUnit,
            baselineOffset: baselineOffset,
            horizontalMode: horizontalMode,
            horizontalOffset: horizontalOffset);
        Debug.Log(changed
            ? $"TMP SpriteAsset 生成完成（Atlas 模式）：{spriteAssetPath}"
            : $"TMP SpriteAsset 未变化（Atlas 模式）：{spriteAssetPath}");
    }

    private static bool CreateOrUpdateSpriteAsset(
        string spriteAssetPath,
        string assetName,
        Texture texture,
        List<Sprite> sprites,
        bool useTextureRect,
        bool useResourcesPathAsSpriteName,
        SpriteBaselineMode baselineMode,
        OffsetUnit offsetUnit,
        float baselineOffset,
        SpriteHorizontalMode horizontalMode,
        float horizontalOffset)
    {
        if (sprites == null || sprites.Count == 0)
            return false;

        TMP_SpriteAsset spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(spriteAssetPath);
        bool isNew = spriteAsset == null;

        if (isNew)
        {
            spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            spriteAsset.name = assetName;
            AssetDatabase.CreateAsset(spriteAsset, spriteAssetPath);
        }
        else if (!AssetDatabase.IsOpenForEdit(spriteAsset))
        {
            Debug.LogWarning($"资产不可写，跳过：{spriteAssetPath}");
            return false;
        }

        // 覆盖/更新：直接重建表（稳定、简单）
        // 注意：TMP 3.0.7 中 TMP_SpriteAsset.version 的 setter 是 internal，项目脚本无法直接赋值；
        // 但 UpdateLookupTables() 会在 material != null 且 m_Version 为空时触发 UpgradeSpriteAsset()（并可能因 legacy spriteInfoList 为空而 NRE），
        // 因此我们会通过反射写入私有字段 m_Version，避免走升级逻辑。
        spriteAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(spriteAsset.name);
        spriteAsset.spriteSheet = texture;

        // 关键：TMP 3.0.7 在 UpdateLookupTables() 中会在 material != null 且 m_Version 为空时调用 UpgradeSpriteAsset()，
        // UpgradeSpriteAsset() 会访问 legacy 的 spriteInfoList（可能为 null）导致 NRE。
        // 我们直接生成的是新表结构（Glyph/Character），因此通过反射写入版本号，避免走升级逻辑。
        try
        {
            SetPrivateField(spriteAsset, "m_Version", "1.1.0");
        }
        catch
        {
            // 忽略：不同 TMP 版本字段名可能变化；若未成功设置，后续 UpdateLookupTables 可能仍会触发升级并报错。
        }

        // TMP 3.0.7 中 spriteGlyphTable / spriteCharacterTable 的 setter 是 internal，无法直接赋值。
        // 这里取出表并重建；如果表意外为 null，则通过反射设置其私有 backing field。
        var glyphTable = spriteAsset.spriteGlyphTable;
        if (glyphTable == null)
        {
            glyphTable = new List<TMP_SpriteGlyph>();
            SetPrivateField(spriteAsset, "m_SpriteGlyphTable", glyphTable);
        }

        var characterTable = spriteAsset.spriteCharacterTable;
        if (characterTable == null)
        {
            characterTable = new List<TMP_SpriteCharacter>();
            SetPrivateField(spriteAsset, "m_SpriteCharacterTable", characterTable);
        }

        glyphTable.Clear();
        characterTable.Clear();

        for (int i = 0; i < sprites.Count; i++)
        {
            Sprite sprite = sprites[i];

            Rect rect = useTextureRect ? sprite.textureRect : sprite.rect;
            var glyphRect = new GlyphRect(rect);

            // metrics: width, height, bearingX, bearingY, advance
            // 这里复用 TMP 官方实现的 pivot 计算方式（见 TMP_SpriteAssetMenu.cs）
            float bearingX = horizontalMode == SpriteHorizontalMode.AlignLeftToCursor
                ? 0f
                : -sprite.pivot.x;
            float bearingY = baselineMode == SpriteBaselineMode.AlignBottomToBaseline
                ? rect.height
                : (rect.height - sprite.pivot.y);

            // 偏移：Pixels 或按 sprite 自身尺寸百分比（推荐用于 icon 尺寸不一致）
            if (offsetUnit == OffsetUnit.Pixels)
            {
                // 正数整体上移 / 右移；负数下移 / 左移
                bearingY += baselineOffset;
                bearingX += horizontalOffset;
            }
            else
            {
                bearingY += baselineOffset * rect.height;
                bearingX += horizontalOffset * rect.width;
            }

            var metrics = new GlyphMetrics(
                rect.width,
                rect.height,
                bearingX,
                bearingY,
                rect.width
            );

            TMP_SpriteGlyph glyph = new TMP_SpriteGlyph
            {
                index = (uint)i,
                metrics = metrics,
                glyphRect = glyphRect,
                scale = 1.0f,
                sprite = sprite
            };

            glyphTable.Add(glyph);

            TMP_SpriteCharacter character = new TMP_SpriteCharacter(0xFFFE, spriteAsset, glyph)
            {
                name = useResourcesPathAsSpriteName ? GetResourcesStyleSpriteName(sprite) : sprite.name,
                scale = 1.0f
            };

            characterTable.Add(character);
        }

        EnsureDefaultMaterial(spriteAsset, texture);
        spriteAsset.UpdateLookupTables();

        EditorUtility.SetDirty(spriteAsset);
        AssetDatabase.ImportAsset(spriteAssetPath);

        // 输出可用的 Resources.Load 路径（如果在 Resources 下）
        string resPath = TryGetResourcesLoadPath(spriteAssetPath);
        if (!string.IsNullOrEmpty(resPath))
            Debug.Log($"可加载路径：Resources.Load<TMP_SpriteAsset>(\"{resPath}\")  （资产：{spriteAssetPath}）");

        return true;
    }

    private static string GetResourcesStyleSpriteName(Sprite sprite)
    {
        if (sprite == null) return string.Empty;

        // 目标：把 Sprite 的“Resources 相对路径（不含扩展名）”作为名字
        // 例：Assets/Resources/GUI/Icon/Profile/unlock_cannon.png -> "GUI/Icon/Profile/unlock_cannon"
        string assetPath = AssetDatabase.GetAssetPath(sprite);
        string resPath = TryGetResourcesLoadPath(assetPath);
        if (!string.IsNullOrEmpty(resPath))
        {
            // 如果 sprite 是同一张贴图里的子 sprite（Multiple 切图），assetPath 仍然是贴图路径，
            // 此时拼上 sprite.name，确保唯一且可用（策划也可按这个规则写）。
            // 例：GUI/Icon/SomeSheet + "/mySprite"
            var spritesAtPath = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToList();
            if (spritesAtPath.Count > 1)
                return $"{resPath}/{sprite.name}";

            return resPath;
        }

        return sprite.name;
    }

    private static void EnsureDefaultMaterial(TMP_SpriteAsset spriteAsset, Texture texture)
    {
        Shader shader = Shader.Find("TextMeshPro/Sprite");
        if (shader == null)
        {
            Debug.LogError("未找到 Shader：TextMeshPro/Sprite（请确认已导入 TMP Essentials）。");
            return;
        }

        if (spriteAsset.material == null)
        {
            Material material = new Material(shader);
            material.SetTexture(ShaderUtilities.ID_MainTex, texture);
            spriteAsset.material = material;
            material.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(material, spriteAsset);
        }
        else
        {
            spriteAsset.material.shader = shader;
            spriteAsset.material.SetTexture(ShaderUtilities.ID_MainTex, texture);
        }
    }

    private static List<Sprite> LoadSpritesFromTextureAsset(string texturePath)
    {
        // 贴图可能是 Single 或 Multiple：
        // - Multiple：LoadAllAssetsAtPath 会返回多个 Sprite 子资产
        // - Single：LoadAllAssetsAtPath 也可能返回 1 个 Sprite（取决于 Unity 版本/导入方式）
        var sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToList();
        if (sprites.Count == 0)
        {
            var single = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
            if (single != null) sprites.Add(single);
        }
        return sprites;
    }

    private static Texture2D[] TryGetSpriteAtlasPreviewTextures(SpriteAtlas atlas)
    {
        // 使用反射，避免不同 Unity 版本 API 差异导致编译失败
        try
        {
            var type = Type.GetType("UnityEditor.U2D.SpriteAtlasExtensions, UnityEditor");
            if (type == null) return null;

            var method = type.GetMethod("GetPreviewTextures", new[] { typeof(SpriteAtlas) });
            if (method == null) return null;

            return method.Invoke(null, new object[] { atlas }) as Texture2D[];
        }
        catch
        {
            return null;
        }
    }

    private static string GetFolderPathOrThrow(DefaultAsset folderAsset, string fallbackPath, string label)
    {
        if (folderAsset == null)
        {
            if (AssetDatabase.IsValidFolder(fallbackPath))
                return fallbackPath.Replace("\\", "/");
            throw new Exception($"{label}为空，且默认目录不存在：{fallbackPath}");
        }

        string path = AssetDatabase.GetAssetPath(folderAsset);
        if (!AssetDatabase.IsValidFolder(path))
            throw new Exception($"{label}不是有效文件夹：{path}");

        return path.Replace("\\", "/");
    }

    private static void EnsureFolderExists(string folderPath)
    {
        folderPath = folderPath.Replace("\\", "/");
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        // 逐级创建
        string[] parts = folderPath.Split('/');
        string current = parts[0]; // "Assets"
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static string TryGetResourcesLoadPath(string assetPath)
    {
        assetPath = assetPath.Replace("\\", "/");
        int idx = assetPath.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;

        string sub = assetPath.Substring(idx + "/Resources/".Length);
        return Path.ChangeExtension(sub, null)?.Replace("\\", "/");
    }

    private static void SetPrivateField(object obj, string fieldName, object value)
    {
        if (obj == null) throw new ArgumentNullException(nameof(obj));
        var type = obj.GetType();
        var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
            throw new MissingFieldException(type.FullName, fieldName);
        field.SetValue(obj, value);
    }
}
#endif

