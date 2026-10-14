#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 将 Prefab 下 Animator 的 AnimationClip 采样渲染为序列帧（PNG），可指定 FPS。
/// 适用：2D 角色（Unity Animation 驱动骨骼/节点），通过离屏相机渲染得到序列帧。
/// </summary>
public class AnimationToSpriteSequenceWindow : EditorWindow
{
    private const string MenuPath = "Tools/动画工具/骨骼动画转序列帧(PNG)";

    [Serializable]
    private class ClipEntry
    {
        public AnimationClip clip;
        public bool enabled = true;
    }

    private GameObject prefab;
    private int animatorIndex;
    private readonly List<Animator> cachedAnimators = new List<Animator>();
    private readonly List<ClipEntry> cachedClips = new List<ClipEntry>();

    private int targetFps = 30;
    private int width = 512;
    private int height = 512;
    private float padding = 0.15f;
    private Color background = new Color(0, 0, 0, 0);
    private bool transparent = true;
    private bool includeInactive = true;
    private bool includeLastFrame = true;
    private bool forceAnimatorUpdate = true;

    private DefaultAsset outputFolder;
    private string outputSubFolder = "SpriteSequence";

    // 可选：生成 Sprite 帧动画
    private bool generateSpriteAnimationClip = false;
    private float pixelsPerUnit = 100f;
    private bool setTextureImporterToSprite = true;

    private Vector2 scroll;

    [MenuItem(MenuPath, priority = 2100)]
    public static void Open()
    {
        var win = GetWindow<AnimationToSpriteSequenceWindow>("骨骼动画转序列帧");
        win.minSize = new Vector2(720, 520);
        win.Show();
    }

    private void OnGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("骨骼动画转序列帧（PNG）", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "流程：选择 Prefab → 自动读取 Animator 的 AnimationClip → 按指定 FPS 采样 → 离屏相机渲染输出 PNG。\n" +
                "建议：Prefab 根节点对齐角色中心点；如动作幅度大，可提高分辨率或增加 padding。",
                MessageType.Info);
        }

        DrawPrefabSection();
        EditorGUILayout.Space(6);
        DrawSettingsSection();
        EditorGUILayout.Space(6);
        DrawClipListSection();
        EditorGUILayout.Space(6);
        DrawExportSection();
    }

    private void DrawPrefabSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("1) 选择 Prefab", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            prefab = (GameObject)EditorGUILayout.ObjectField("Prefab", prefab, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck())
            {
                RefreshAnimatorsAndClips();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("从当前选择填充", GUILayout.Width(160)))
                {
                    var go = Selection.activeObject as GameObject;
                    prefab = go;
                    RefreshAnimatorsAndClips();
                }

                if (GUILayout.Button("刷新 Animator/Clip 列表", GUILayout.Width(180)))
                {
                    RefreshAnimatorsAndClips();
                }

                GUILayout.FlexibleSpace();
            }

            if (cachedAnimators.Count > 0)
            {
                string[] names = BuildAnimatorNameOptions(cachedAnimators);
                animatorIndex = Mathf.Clamp(animatorIndex, 0, Mathf.Max(0, names.Length - 1));
                int next = EditorGUILayout.Popup("Animator 节点", animatorIndex, names);
                if (next != animatorIndex)
                {
                    animatorIndex = next;
                    RefreshClipsOnly();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("未找到 Animator。请确保 Prefab 下存在 Animator 组件。", MessageType.Warning);
            }
        }
    }

    private void DrawSettingsSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("2) 导出参数", EditorStyles.boldLabel);

            targetFps = EditorGUILayout.IntField("目标 FPS", targetFps);
            if (targetFps < 1) targetFps = 1;

            width = EditorGUILayout.IntField("输出宽度(px)", width);
            height = EditorGUILayout.IntField("输出高度(px)", height);
            width = Mathf.Clamp(width, 16, 8192);
            height = Mathf.Clamp(height, 16, 8192);

            padding = EditorGUILayout.Slider("Bounds Padding", padding, 0f, 1f);
            includeInactive = EditorGUILayout.ToggleLeft("包含 Inactive 的 Renderer（用于隐藏骨骼节点）", includeInactive);
            includeLastFrame = EditorGUILayout.ToggleLeft("包含最后一帧（time = clip.length）", includeLastFrame);
            forceAnimatorUpdate = EditorGUILayout.ToggleLeft("每帧强制 Animator.Update(0)（某些骨骼系统需要）", forceAnimatorUpdate);

            transparent = EditorGUILayout.ToggleLeft("透明背景（PNG Alpha）", transparent);
            using (new EditorGUI.DisabledScope(!transparent))
            {
                background = EditorGUILayout.ColorField("背景色（透明时仅影响 RGB）", background);
            }

            EditorGUILayout.Space(4);
            generateSpriteAnimationClip = EditorGUILayout.ToggleLeft("（可选）生成 Sprite 帧动画 AnimationClip", generateSpriteAnimationClip);
            using (new EditorGUI.DisabledScope(!generateSpriteAnimationClip))
            {
                setTextureImporterToSprite = EditorGUILayout.ToggleLeft("自动设置 PNG 导入为 Sprite", setTextureImporterToSprite);
                pixelsPerUnit = EditorGUILayout.FloatField("Pixels Per Unit", pixelsPerUnit);
                if (pixelsPerUnit <= 0f) pixelsPerUnit = 100f;
            }
        }
    }

    private void DrawClipListSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("3) Clip 列表", EditorStyles.boldLabel);

            if (cachedClips.Count == 0)
            {
                EditorGUILayout.HelpBox("Clip 列表为空。请先选择带 AnimatorController 的 Prefab，或点击刷新。", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("全选", GUILayout.Width(80)))
                {
                    SetAllClipsEnabled(true);
                }
                if (GUILayout.Button("全不选", GUILayout.Width(80)))
                {
                    SetAllClipsEnabled(false);
                }
                GUILayout.FlexibleSpace();
                EditorGUILayout.LabelField($"共 {cachedClips.Count} 个 Clip", GUILayout.Width(120));
            }

            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(180));
            for (int i = 0; i < cachedClips.Count; i++)
            {
                var e = cachedClips[i];
                if (e == null) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    e.enabled = EditorGUILayout.Toggle(e.enabled, GUILayout.Width(18));
                    EditorGUILayout.ObjectField(e.clip, typeof(AnimationClip), false);
                    GUILayout.Label(e.clip != null ? $"{e.clip.length:0.###}s" : "-", GUILayout.Width(70));
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }

    private void DrawExportSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("4) 输出", EditorStyles.boldLabel);

            outputFolder = (DefaultAsset)EditorGUILayout.ObjectField("输出目录(Assets 内)", outputFolder, typeof(DefaultAsset), false);
            outputSubFolder = EditorGUILayout.TextField("子目录名", outputSubFolder ?? "");

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!CanExport()))
                {
                    if (GUILayout.Button("开始导出", GUILayout.Width(180), GUILayout.Height(28)))
                    {
                        Export();
                    }
                }
            }

            if (!CanExport())
            {
                EditorGUILayout.HelpBox("无法导出：请检查 Prefab、Animator、Clip 列表、输出目录是否已设置。", MessageType.Warning);
            }
        }
    }

    private bool CanExport()
    {
        if (prefab == null) return false;
        if (cachedAnimators.Count == 0) return false;
        if (cachedClips.Count == 0) return false;
        if (outputFolder == null) return false;
        bool any = false;
        for (int i = 0; i < cachedClips.Count; i++)
        {
            if (cachedClips[i] != null && cachedClips[i].enabled && cachedClips[i].clip != null)
            {
                any = true;
                break;
            }
        }
        return any;
    }

    private void RefreshAnimatorsAndClips()
    {
        cachedAnimators.Clear();
        cachedClips.Clear();
        animatorIndex = 0;

        GameObject prefabAsset = GetPrefabAsset(prefab);
        if (prefabAsset == null)
            return;

        // 直接从 Prefab Asset 读组件（不会实例化）
        prefabAsset.GetComponentsInChildren(includeInactive, cachedAnimators);
        animatorIndex = Mathf.Clamp(animatorIndex, 0, Mathf.Max(0, cachedAnimators.Count - 1));

        RefreshClipsOnly();
    }

    private void RefreshClipsOnly()
    {
        cachedClips.Clear();

        Animator anim = GetSelectedAnimatorOnPrefabAsset();
        if (anim == null)
            return;

        var unique = CollectUniqueClips(anim);
        for (int i = 0; i < unique.Count; i++)
        {
            cachedClips.Add(new ClipEntry { clip = unique[i], enabled = true });
        }
    }

    private Animator GetSelectedAnimatorOnPrefabAsset()
    {
        GameObject prefabAsset = GetPrefabAsset(prefab);
        if (prefabAsset == null) return null;

        prefabAsset.GetComponentsInChildren(includeInactive, cachedAnimators);
        if (cachedAnimators.Count == 0) return null;

        animatorIndex = Mathf.Clamp(animatorIndex, 0, cachedAnimators.Count - 1);
        return cachedAnimators[animatorIndex];
    }

    private static GameObject GetPrefabAsset(GameObject maybePrefabOrInstance)
    {
        if (maybePrefabOrInstance == null) return null;

        // 允许拖入 Prefab Asset 或 Scene 里的实例：统一转换为 Prefab Asset
        var asset = maybePrefabOrInstance;
        if (PrefabUtility.IsPartOfPrefabInstance(maybePrefabOrInstance))
        {
            asset = PrefabUtility.GetCorrespondingObjectFromSource(maybePrefabOrInstance);
        }

        // 非 prefab 也允许，但会尝试按 prefab 处理（仍可 Instantiate）
        return asset;
    }

    private static string[] BuildAnimatorNameOptions(List<Animator> animators)
    {
        var arr = new string[animators.Count];
        for (int i = 0; i < animators.Count; i++)
        {
            var a = animators[i];
            string path = a != null ? GetTransformPath(a.transform) : "(null)";
            arr[i] = path;
        }
        return arr;
    }

    private static string GetTransformPath(Transform t)
    {
        if (t == null) return "";
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    private static List<AnimationClip> CollectUniqueClips(Animator animatorOnPrefabAsset)
    {
        var list = new List<AnimationClip>();
        if (animatorOnPrefabAsset == null) return list;

        var controller = animatorOnPrefabAsset.runtimeAnimatorController;
        if (controller == null)
            return list;

        var clips = controller.animationClips ?? Array.Empty<AnimationClip>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < clips.Length; i++)
        {
            var c = clips[i];
            if (c == null) continue;
            string path = AssetDatabase.GetAssetPath(c);
            string key = string.IsNullOrEmpty(path) ? c.name : path;
            if (seen.Add(key))
                list.Add(c);
        }

        // 稳定排序：name, length
        list.Sort((a, b) =>
        {
            int n = string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
            if (n != 0) return n;
            return a.length.CompareTo(b.length);
        });

        return list;
    }

    private void SetAllClipsEnabled(bool enabled)
    {
        for (int i = 0; i < cachedClips.Count; i++)
        {
            if (cachedClips[i] != null)
                cachedClips[i].enabled = enabled;
        }
    }

    private void Export()
    {
        string outRoot = AssetDatabase.GetAssetPath(outputFolder);
        if (string.IsNullOrEmpty(outRoot) || !AssetDatabase.IsValidFolder(outRoot))
        {
            EditorUtility.DisplayDialog("错误", "输出目录必须是 Assets 内的文件夹。", "确定");
            return;
        }

        GameObject prefabAsset = GetPrefabAsset(prefab);
        if (prefabAsset == null)
        {
            EditorUtility.DisplayDialog("错误", "Prefab 为空或无效。", "确定");
            return;
        }

        string safeSub = SanitizeFolderName(outputSubFolder);
        if (string.IsNullOrEmpty(safeSub)) safeSub = "SpriteSequence";

        string prefabFolder = Path.Combine(outRoot, safeSub, prefabAsset.name).Replace('\\', '/');
        EnsureAssetFolder(prefabFolder);

        // 建 PreviewScene，避免污染当前场景
        Scene previewScene = EditorSceneManager.NewPreviewScene();
        GameObject instance = null;
        Camera cam = null;
        RenderTexture rt = null;
        Texture2D readTex = null;

        try
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, previewScene);
            if (instance == null)
                throw new Exception("Prefab 实例化失败。");

            // 找到对应的 Animator（按路径匹配）
            Animator animInstance = FindAnimatorInstance(instance, GetSelectedAnimatorOnPrefabAsset());
            if (animInstance == null)
                throw new Exception("在实例中未找到对应 Animator。");

            // 预备相机
            cam = CreateCaptureCamera(previewScene);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = transparent ? new Color(background.r, background.g, background.b, 0f) : background;
            cam.orthographic = true;

            rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            rt.Create();
            cam.targetTexture = rt;

            readTex = new Texture2D(width, height, TextureFormat.RGBA32, false, false);

            // 开始采样模式
            AnimationMode.StartAnimationMode();

            int totalClips = 0;
            for (int i = 0; i < cachedClips.Count; i++)
                if (cachedClips[i] != null && cachedClips[i].enabled && cachedClips[i].clip != null)
                    totalClips++;

            int clipDone = 0;
            for (int i = 0; i < cachedClips.Count; i++)
            {
                var entry = cachedClips[i];
                if (entry == null || !entry.enabled || entry.clip == null)
                    continue;

                clipDone++;
                var clip = entry.clip;
                string clipFolder = Path.Combine(prefabFolder, clip.name).Replace('\\', '/');
                EnsureAssetFolder(clipFolder);

                // 预扫描 bounds（避免裁切）
                var bounds = ComputeClipBounds(instance, animInstance, clip, targetFps, includeLastFrame, includeInactive, forceAnimatorUpdate);
                if (bounds.size.sqrMagnitude < 0.000001f)
                {
                    Debug.LogWarning($"[AnimationToSpriteSequence] Clip={clip.name} bounds 过小，可能没有可渲染 Renderer。");
                }

                SetupOrthoCameraToBounds(cam, bounds, padding);

                int frameCount = ComputeFrameCount(clip.length, targetFps, includeLastFrame);
                List<string> createdFrameAssetPaths = generateSpriteAnimationClip ? new List<string>(frameCount) : null;
                for (int f = 0; f < frameCount; f++)
                {
                    float t = FrameIndexToTime(f, targetFps, clip.length, includeLastFrame);

                    bool cancel = EditorUtility.DisplayCancelableProgressBar(
                        "骨骼动画转序列帧",
                        $"{prefabAsset.name}/{clip.name}\nClip {clipDone}/{totalClips}  Frame {f + 1}/{frameCount}",
                        (totalClips <= 0) ? 1f : ((clipDone - 1f) + (frameCount <= 0 ? 1f : (float)f / frameCount)) / totalClips);
                    if (cancel)
                    {
                        throw new OperationCanceledException("用户取消导出。");
                    }

                    AnimationMode.SampleAnimationClip(instance, clip, t);
                    if (forceAnimatorUpdate)
                    {
                        // 某些骨骼/约束系统需要显式 Update 才会刷新 Renderer
                        animInstance.Update(0f);
                    }

                    cam.Render();
                    string frameAssetPath = Path.Combine(clipFolder, $"frame_{f:D04}.png").Replace('\\', '/');
                    SaveRenderTextureToPng(rt, readTex, transparent, frameAssetPath);
                    if (createdFrameAssetPaths != null)
                        createdFrameAssetPaths.Add(frameAssetPath);
                }

                // 可选：设置导入为 Sprite，并生成帧动画
                if (generateSpriteAnimationClip)
                {
                    // 确保刚写出的 PNG 被同步导入，否则 FindAssets 可能找不到
                    if (createdFrameAssetPaths != null)
                    {
                        for (int k = 0; k < createdFrameAssetPaths.Count; k++)
                        {
                            AssetDatabase.ImportAsset(createdFrameAssetPaths[k], ImportAssetOptions.ForceSynchronousImport);
                        }
                    }
                    string animClipPath = Path.Combine(clipFolder, $"{clip.name}_sprite.anim").Replace('\\', '/');
                    GenerateSpriteAnimationClip(clipFolder, animClipPath, targetFps, setTextureImporterToSprite, pixelsPerUnit);
                }
            }
        }
        catch (OperationCanceledException)
        {
            Debug.LogWarning("[AnimationToSpriteSequence] 已取消。");
        }
        catch (Exception e)
        {
            Debug.LogError("[AnimationToSpriteSequence] 导出失败: " + e);
            EditorUtility.DisplayDialog("导出失败", e.Message, "确定");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (AnimationMode.InAnimationMode())
                AnimationMode.StopAnimationMode();

            if (cam != null) cam.targetTexture = null;
            if (rt != null) rt.Release();
            if (rt != null) DestroyImmediate(rt);
            if (readTex != null) DestroyImmediate(readTex);

            if (previewScene.IsValid())
                EditorSceneManager.ClosePreviewScene(previewScene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    private static Animator FindAnimatorInstance(GameObject rootInstance, Animator animatorOnPrefabAsset)
    {
        if (rootInstance == null) return null;
        var animators = rootInstance.GetComponentsInChildren<Animator>(true);
        if (animators == null || animators.Length == 0) return null;

        // 若找不到 asset 对应，至少返回第一个
        if (animatorOnPrefabAsset == null) return animators[0];

        string wantedPath = GetTransformPath(animatorOnPrefabAsset.transform);
        for (int i = 0; i < animators.Length; i++)
        {
            if (GetTransformPath(animators[i].transform) == wantedPath)
                return animators[i];
        }
        return animators[0];
    }

    private static Camera CreateCaptureCamera(Scene scene)
    {
        var camGo = EditorUtility.CreateGameObjectWithHideFlags(
            "AnimationToSpriteSequence_Camera",
            HideFlags.HideAndDontSave,
            typeof(Camera));
        SceneManager.MoveGameObjectToScene(camGo, scene);
        var cam = camGo.GetComponent<Camera>();
        cam.enabled = false;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 100f;
        return cam;
    }

    private static int ComputeFrameCount(float lengthSeconds, int fps, bool includeLast)
    {
        if (lengthSeconds <= 0f || fps <= 0) return 1;
        // 例如 1s@30fps：不含最后帧=30，含最后帧=31
        int baseCount = Mathf.Max(1, Mathf.CeilToInt(lengthSeconds * fps));
        return includeLast ? (baseCount + 1) : baseCount;
    }

    private static float FrameIndexToTime(int frameIndex, int fps, float clipLength, bool includeLast)
    {
        if (fps <= 0) return 0f;
        if (!includeLast)
        {
            float t = frameIndex / (float)fps;
            return Mathf.Clamp(t, 0f, Mathf.Max(0f, clipLength));
        }

        // includeLast=true：最后一帧强制对齐 clipLength
        int frameCount = ComputeFrameCount(clipLength, fps, true);
        if (frameIndex >= frameCount - 1) return Mathf.Max(0f, clipLength);
        float time = frameIndex / (float)fps;
        return Mathf.Clamp(time, 0f, Mathf.Max(0f, clipLength));
    }

    private static Bounds ComputeClipBounds(
        GameObject root,
        Animator animator,
        AnimationClip clip,
        int fps,
        bool includeLast,
        bool includeInactiveRenderers,
        bool forceAnimatorUpdate)
    {
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasAny = false;

        if (root == null || clip == null)
            return bounds;

        var renderers = root.GetComponentsInChildren<Renderer>(includeInactiveRenderers);
        int frameCount = ComputeFrameCount(clip.length, fps, includeLast);
        for (int f = 0; f < frameCount; f++)
        {
            float t = FrameIndexToTime(f, fps, clip.length, includeLast);
            AnimationMode.SampleAnimationClip(root, clip, t);
            if (forceAnimatorUpdate && animator != null)
                animator.Update(0f);

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                if (!r.enabled) continue;

                if (!hasAny)
                {
                    bounds = r.bounds;
                    hasAny = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
        }

        if (!hasAny)
        {
            // 兜底：用 transform 位置
            bounds = new Bounds(root.transform.position, Vector3.one * 0.01f);
        }

        return bounds;
    }

    private static void SetupOrthoCameraToBounds(Camera cam, Bounds bounds, float padding01)
    {
        if (cam == null) return;

        Vector3 center = bounds.center;
        float pad = Mathf.Clamp01(padding01);
        float extX = bounds.extents.x * (1f + pad);
        float extY = bounds.extents.y * (1f + pad);

        // 以屏幕宽高比决定 orthographicSize（size 以 Y 为基准）
        float aspect = cam.targetTexture != null ? (cam.targetTexture.width / (float)cam.targetTexture.height) : cam.aspect;
        float sizeY = Mathf.Max(0.01f, extY);
        float sizeXToY = Mathf.Max(0.01f, extX / Mathf.Max(0.0001f, aspect));
        cam.orthographicSize = Mathf.Max(sizeY, sizeXToY);

        // 相机往 -Z 放一点，确保处于渲染物体“前方”
        cam.transform.position = new Vector3(center.x, center.y, center.z - 10f);
        cam.transform.rotation = Quaternion.identity;
    }

    private static void SaveRenderTextureToPng(RenderTexture rt, Texture2D readTex, bool keepAlpha, string assetPath)
    {
        if (rt == null || readTex == null) return;

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
        readTex.Apply(false, false);
        RenderTexture.active = prev;

        if (!keepAlpha)
        {
            // 若不透明背景，确保 alpha=1（避免后续被当透明）
            Color32[] px = readTex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
                px[i].a = 255;
            readTex.SetPixels32(px);
            readTex.Apply(false, false);
        }

        byte[] png = readTex.EncodeToPNG();
        string diskPath = AssetPathToDiskPath(assetPath);
        Directory.CreateDirectory(Path.GetDirectoryName(diskPath) ?? "");
        File.WriteAllBytes(diskPath, png);
    }

    private static string AssetPathToDiskPath(string assetPath)
    {
        // assetPath: Assets/xxx.png
        if (assetPath.StartsWith("Assets", StringComparison.OrdinalIgnoreCase))
        {
            string rel = assetPath.Substring("Assets".Length).TrimStart('/', '\\');
            return Path.Combine(Application.dataPath, rel);
        }
        return assetPath;
    }

    private static void EnsureAssetFolder(string folderAssetPath)
    {
        folderAssetPath = folderAssetPath.Replace('\\', '/');
        if (AssetDatabase.IsValidFolder(folderAssetPath))
            return;

        string parent = Path.GetDirectoryName(folderAssetPath)?.Replace('\\', '/');
        string name = Path.GetFileName(folderAssetPath);
        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
            return;

        if (!AssetDatabase.IsValidFolder(parent))
            EnsureAssetFolder(parent);

        if (!AssetDatabase.IsValidFolder(folderAssetPath))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static string SanitizeFolderName(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c.ToString(), "");
        s = s.Trim();
        return s;
    }

    private static void GenerateSpriteAnimationClip(
        string framesFolderAssetPath,
        string outputAnimClipAssetPath,
        int fps,
        bool setImporterToSprite,
        float ppu)
    {
        framesFolderAssetPath = framesFolderAssetPath.Replace('\\', '/');
        outputAnimClipAssetPath = outputAnimClipAssetPath.Replace('\\', '/');

        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { framesFolderAssetPath });
        Array.Sort(texGuids, (a, b) =>
            string.Compare(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b), StringComparison.OrdinalIgnoreCase));

        if (texGuids.Length == 0)
        {
            Debug.LogWarning($"[AnimationToSpriteSequence] 未找到帧图片：{framesFolderAssetPath}");
            return;
        }

        if (setImporterToSprite)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < texGuids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;
                    bool dirty = false;

                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        dirty = true;
                    }
                    if (!importer.alphaIsTransparency)
                    {
                        importer.alphaIsTransparency = true;
                        dirty = true;
                    }
                    if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.001f)
                    {
                        importer.spritePixelsPerUnit = ppu;
                        dirty = true;
                    }
                    if (dirty)
                        importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        // 收集 Sprite
        var sprites = new List<Sprite>(texGuids.Length);
        for (int i = 0; i < texGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
                sprites.Add(sprite);
        }

        if (sprites.Count == 0)
        {
            Debug.LogWarning("[AnimationToSpriteSequence] PNG 未以 Sprite 导入，无法生成帧动画。");
            return;
        }

        var anim = new AnimationClip();
        anim.frameRate = Mathf.Max(1, fps);

        // 绑定到 SpriteRenderer 的 m_Sprite（默认假设播放对象上有 SpriteRenderer）
        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / (float)anim.frameRate,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(anim, binding, keyframes);
        // loopTime 通过 AnimationUtility 的 settings 修改（避免直接 new settings 的兼容性问题）
        var settings = AnimationUtility.GetAnimationClipSettings(anim);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(anim, settings);

        AssetDatabase.CreateAsset(anim, outputAnimClipAssetPath);
        AssetDatabase.ImportAsset(outputAnimClipAssetPath, ImportAssetOptions.ForceUpdate);

        Debug.Log($"[AnimationToSpriteSequence] 已生成 Sprite 帧动画：{outputAnimClipAssetPath}");
    }
}

#endif

