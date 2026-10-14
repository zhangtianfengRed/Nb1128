using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 将由 SpriteRenderer 组成的“角色/单位”渲染到 RenderTexture，并用 RawImage 在 UI 上展示。
///
/// 目的：
/// - 角色在 UI 中能够像普通 UI 一样参与混排（sibling 顺序/Canvas 顺序），并支持 Mask/RectMask2D。
/// - 避免 SpriteRenderer 与 UGUI 混排时的排序规则差异（UGUI 不是按 SortingLayer/Order 的细粒度混排）。
///
/// 使用：
/// 1) 把本脚本挂到一个带 RawImage 的 UI 节点上（没有会自动加）。
/// 2) 配置 prefabUrl（Addressables/ResMgr 路径）或直接指定 prefab（可选）。
/// 3) 运行时会创建一套“离屏相机 + 角色实例”，输出到 RawImage.texture。
/// </summary>
[ExecuteAlways]
public class UISpriteCharacterRT : MonoBehaviour
{
    [Header("Source")]
    [Tooltip("角色Prefab路径（ResMgr/Addressables路径），例如：Prefab/Fight/Unit/2/Blue_Sword01")]
    public string prefabUrl;

    [Tooltip("可选：直接指定 Prefab（优先于 prefabUrl）")]
    public GameObject prefab;

    [Header("RenderTexture")]
    [Tooltip("是否自动根据当前 RawImage(RectTransform) 的尺寸生成 RT（像素尺寸会乘以 Canvas.scaleFactor）")]
    public bool autoTextureSizeFromRect = true;

    [Tooltip("当 autoTextureSizeFromRect=true 时：RT 像素缩放倍率（>1 更清晰但更耗）")]
    [Range(0.5f, 3f)]
    public float textureScale = 1f;

    [Tooltip("当 autoTextureSizeFromRect=false 时使用固定尺寸")]
    public int textureWidth = 512;
    public int textureHeight = 512;

    [Tooltip("RT 最小边长（像素）")]
    public int minTextureSize = 64;

    [Tooltip("RT 最大边长（像素）")]
    public int maxTextureSize = 2048;
    public int depthBuffer = 16;
    [Range(1f, 2f)]
    public float boundsPadding = 1.15f;

    [Header("Fit")]
    [Tooltip("Contain=完整显示(可能留白)；Cover=铺满(可能裁切)。")]
    public bool coverRect = false;

    [Header("Camera")]
    [Tooltip("用于离屏渲染的 Layer 名称（会把实例化的角色递归设置到该层，并让相机只渲染该层）")]
    public string renderLayerName = "UI";

    [Tooltip("是否使用 Layer 裁剪（相机只渲染 renderLayerName，并把实例递归设到该层）。\n若你的角色 prefab 上有 OnLayersChanged 等回调导致副作用，可关闭，改用“离屏位置隔离 + 全层渲染”。")]
    public bool useLayerCulling = true;

    [Tooltip("调试：打印本RT实例下的 SpriteRenderer 列表（用于排查“静态版本叠在动画下面”是否来自 prefab 自带的第二套渲染器）")]
    public bool logSpriteRenderers = false;

    [Tooltip("透明背景")]
    public bool transparentBackground = true;

    [Tooltip("相机是否正交（SpriteRenderer 推荐正交）")]
    public bool orthographic = true;

    [Header("Debug")]
    public bool autoRefreshOnEnable = true;
    [Tooltip("是否在编辑器非运行态也启用预览（会创建临时相机/RT/实例，隐藏且不保存）")]
    public bool previewInEditor = false;

    private RawImage rawImage;
    private RenderTexture rt;
    private Camera cam;
    private GameObject camGo;
    private GameObject instanceRoot;
    private GameObject instance;
    private int loadToken;
    private Vector2 lastRectSize = Vector2.zero;
    private int ownerId;

    private const string NamePrefix = "UICharacterRT__";

    // 多个 RT/多个预览同时存在时，必须把每个实例放到不同的离屏位置，否则相机会互相拍到对方导致“串图/覆盖”。
    private Vector3 offscreenPos;
    private const float OffscreenBase = 100000f;
    private const float OffscreenSpacing = 8000f; // 间距要足够大，确保紧凑正交相机不会扫到邻居

    // 不能用 InstanceID % N 这种方式（会撞），用静态槽位分配保证同一会话内唯一。
    private static int s_nextSlot = 0;
    private static readonly System.Collections.Generic.Dictionary<int, int> s_slotByInstanceId =
        new System.Collections.Generic.Dictionary<int, int>();

#if UNITY_EDITOR
    private bool editorRefreshQueued;
#endif

    private void Awake()
    {
        ownerId = GetInstanceID();
        rawImage = GetComponent<RawImage>();
        if (rawImage == null)
        {
            rawImage = gameObject.AddComponent<RawImage>();
        }
        AllocateOffscreenPos();

        // 兜底：清理同 ownerId 的“隐藏残留节点”（例如脚本异常/热更/重载导致 OnDestroy 未触发）。
        CleanupOrphanObjects(ownerId);
    }

    private void OnEnable()
    {
        if (!Application.isPlaying && !previewInEditor)
        {
            return;
        }
        if (autoRefreshOnEnable)
        {
            _ = RefreshAsync();
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying) return;
        if (!previewInEditor) return;
        // 注意：OnValidate 阶段不能做“改 Layer / Instantiate / SendMessage”类操作（会触发 Unity 报警告）。
        // 所以这里用 delayCall 延后到本帧结束再刷新。
        QueueEditorRefresh();
    }
#endif

    private void OnRectTransformDimensionsChange()
    {
        if (!autoTextureSizeFromRect) return;
        if (rawImage == null) return;
        Vector2 size = rawImage.rectTransform.rect.size;
        if (size == lastRectSize) return;
        lastRectSize = size;

        if (Application.isPlaying)
        {
            _ = RefreshAsync();
        }
#if UNITY_EDITOR
        else if (previewInEditor)
        {
            QueueEditorRefresh();
        }
#endif
    }

    private void OnDisable()
    {
        Cleanup();
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    public async Task RefreshAsync()
    {
        loadToken++;
        int token = loadToken;

        CleanupRuntimeOnly();
        CleanupOrphanObjects(ownerId);
        AllocateOffscreenPos();
        EnsureRT();
        EnsureCamera();

        GameObject src = prefab;
        if (src == null && !string.IsNullOrEmpty(prefabUrl))
        {
#if UNITY_EDITOR
            // Editor 非运行态：避免依赖 ResMgr/Addressables，优先用 AssetDatabase 直接加载。
            if (!Application.isPlaying)
            {
                if (prefabUrl.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    src = AssetDatabase.LoadAssetAtPath<GameObject>(prefabUrl);
                }
                else
                {
                    Debug.LogWarning($"[UISpriteCharacterRT] Editor预览仅支持直接引用 prefab 或使用 Assets/... 路径。当前 prefabUrl={prefabUrl}");
                }
            }
            else
#endif
            {
                try
                {
                    // 运行态：走项目统一的 Addressables/Resources 兼容加载
                    src = await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(prefabUrl);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[UISpriteCharacterRT] 加载失败 url={prefabUrl}, err={e}");
                    return;
                }
            }
        }

        if (token != loadToken || this == null || !isActiveAndEnabled)
        {
            return;
        }

        if (src == null)
        {
            Debug.LogError($"[UISpriteCharacterRT] Prefab为空：prefabUrl={prefabUrl}");
            return;
        }

        instanceRoot = new GameObject("UICharacterRT_Root");
        instanceRoot.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
        instanceRoot.name = $"{NamePrefix}Root_{ownerId}";
        instanceRoot.transform.position = offscreenPos;
        instanceRoot.transform.rotation = Quaternion.identity;

        instance = GameObject.Instantiate(src, instanceRoot.transform, false);
        instance.name = src.name;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        if (logSpriteRenderers)
        {
            DumpSpriteRenderers(instanceRoot);
        }

        if (useLayerCulling)
        {
            // Editor 预览时，某些资源会在改 layer 时触发 OnLayersChanged/SendMessage（例如骨骼/节点脚本），
            // 可能带来副作用。默认在 Editor 预览里关闭 layer 裁剪，依赖离屏位置隔离即可。
#if UNITY_EDITOR
            bool allow = Application.isPlaying;
#else
            bool allow = true;
#endif
            if (allow)
            {
                int layer = LayerMask.NameToLayer(renderLayerName);
                if (layer < 0)
                {
                    // 未配置该层时兜底用 UI
                    layer = LayerMask.NameToLayer("UI");
                }
                SetLayerRecursively(instanceRoot, layer);
            }
        }

        FitCameraToInstance();

        // Editor 预览：主动渲染一帧，避免 RT 只显示初始化帧或残留上一帧内容。
        if (!Application.isPlaying && cam != null)
        {
            cam.Render();
        }
    }

    private void EnsureRT()
    {
        int w, h;
        GetDesiredRTSize(out w, out h);

        if (rt != null && (rt.width != w || rt.height != h))
        {
            SafeDestroy(rt);
            rt = null;
        }

        if (rt == null)
        {
            w = Mathf.Max(16, w);
            h = Mathf.Max(16, h);
            rt = new RenderTexture(w, h, depthBuffer, RenderTextureFormat.ARGB32)
            {
                name = "UICharacterRT",
                useMipMap = false,
                autoGenerateMips = false
            };
            rt.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
            rt.Create();
        }

        rawImage.texture = rt;
        if (cam != null)
        {
            cam.targetTexture = rt;
        }
    }

    private void GetDesiredRTSize(out int w, out int h)
    {
        if (!autoTextureSizeFromRect || rawImage == null)
        {
            w = textureWidth;
            h = textureHeight;
            return;
        }

        RectTransform rtTrans = rawImage.rectTransform;
        float cw = Mathf.Max(1f, rtTrans.rect.width);
        float ch = Mathf.Max(1f, rtTrans.rect.height);

        float scaleFactor = 1f;
        var c = rawImage.canvas != null ? rawImage.canvas : GetComponentInParent<Canvas>();
        if (c != null) scaleFactor = Mathf.Max(0.01f, c.scaleFactor);

        float s = Mathf.Max(0.1f, textureScale);
        w = Mathf.RoundToInt(cw * scaleFactor * s);
        h = Mathf.RoundToInt(ch * scaleFactor * s);

        w = Mathf.Clamp(w, minTextureSize, maxTextureSize);
        h = Mathf.Clamp(h, minTextureSize, maxTextureSize);
    }

    private void EnsureCamera()
    {
        if (cam != null)
        {
            return;
        }

        camGo = new GameObject("UICharacterRT_Camera");
        camGo.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
        camGo.name = $"{NamePrefix}Camera_{ownerId}";
        camGo.transform.position = offscreenPos + new Vector3(0, 0, -10f);
        camGo.transform.rotation = Quaternion.identity;

        cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.orthographic = orthographic;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.depth = -100; // 离屏相机，无需参与主相机排序
        cam.allowHDR = false;
        cam.allowMSAA = false;
        cam.targetTexture = rt;

        if (transparentBackground)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
        }
        else
        {
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        if (useLayerCulling)
        {
            int layer = LayerMask.NameToLayer(renderLayerName);
            if (layer < 0) layer = LayerMask.NameToLayer("UI");
            cam.cullingMask = 1 << layer;
        }
        else
        {
            // 依赖离屏位置隔离：渲染全部层，但相机只会看到离屏位置附近的对象
            cam.cullingMask = ~0;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Preview (Editor)")]
    private void PreviewEditor()
    {
        previewInEditor = true;
        _ = RefreshAsync();
    }

    [ContextMenu("Clear Preview")]
    private void ClearPreview()
    {
        Cleanup();
    }
#endif

    private void FitCameraToInstance()
    {
        if (cam == null || instanceRoot == null)
        {
            return;
        }

        // 关键：优先用 SpriteRenderer 计算 bounds。
        // 用 Renderer（包含 ParticleSystemRenderer/MeshRenderer 等）很容易被“隐藏的超大包围盒”撑爆相机 orthoSize，
        // 在多RT并存时会把其他离屏实例也扫进视锥，表现为“多出一个静态Sprite叠在动画下面”。
        Bounds b;
        bool hasBounds = false;
        var srs = instanceRoot.GetComponentsInChildren<SpriteRenderer>(true);
        if (srs != null && srs.Length > 0)
        {
            b = srs[0].bounds;
            for (int i = 1; i < srs.Length; i++)
            {
                b.Encapsulate(srs[i].bounds);
            }
            hasBounds = true;
        }
        else
        {
            var renderers = instanceRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                // 没有 Renderer 时给个默认 size
                if (cam.orthographic)
                {
                    cam.orthographicSize = 1f;
                }
                return;
            }
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            hasBounds = true;
        }

        if (!hasBounds)
        {
            return;
        }

        // 让相机看向 bounds center
        Vector3 center = b.center;
        center.z = offscreenPos.z;
        camGo.transform.position = new Vector3(center.x, center.y, offscreenPos.z - 10f);

        if (cam.orthographic)
        {
            float aspect = (rt != null && rt.height > 0) ? (rt.width / (float)rt.height) : 1f;
            float halfH = b.extents.y;
            float halfW = b.extents.x;
            float sizeContain = Mathf.Max(halfH, halfW / Mathf.Max(0.0001f, aspect)); // 完整显示
            float sizeCover = Mathf.Min(halfH, halfW / Mathf.Max(0.0001f, aspect));   // 铺满裁切
            float size = coverRect ? sizeCover : sizeContain;
            cam.orthographicSize = Mathf.Max(0.01f, size * boundsPadding);
        }
        else
        {
            // 透视情况下简单兜底：推远一点
            cam.fieldOfView = 30f;
        }
    }

#if UNITY_EDITOR
    private void QueueEditorRefresh()
    {
        if (editorRefreshQueued) return;
        editorRefreshQueued = true;
        EditorApplication.delayCall += () =>
        {
            editorRefreshQueued = false;
            if (this == null) return;
            if (Application.isPlaying) return;
            if (!previewInEditor) return;
            if (!isActiveAndEnabled) return;
            _ = RefreshAsync();
        };
    }
#endif

    private void AllocateOffscreenPos()
    {
        int key = GetInstanceID();
        int slot;
        if (!s_slotByInstanceId.TryGetValue(key, out slot))
        {
            slot = s_nextSlot++;
            s_slotByInstanceId[key] = slot;
        }

        // 映射到 2D 网格，避免坐标过大导致精度问题；同时保证间距足够大互不干扰。
        const int gridW = 64;
        int gx = slot % gridW;
        int gy = slot / gridW;
        offscreenPos = new Vector3(OffscreenBase + gx * OffscreenSpacing, OffscreenBase + gy * OffscreenSpacing, 0f);
    }

    private void Cleanup()
    {
        CleanupRuntimeOnly();
        if (rawImage != null && rawImage.texture == rt)
        {
            rawImage.texture = null;
        }
        SafeDestroy(rt);
        rt = null;
    }

    private void CleanupRuntimeOnly()
    {
        if (instanceRoot != null) SafeDestroy(instanceRoot);
        instanceRoot = null;
        instance = null;

        if (camGo != null) SafeDestroy(camGo);
        camGo = null;
        cam = null;
    }

    /// <summary>
    /// 清理“不可见(HideInHierarchy)但残留”的离屏节点。
    /// 用 Resources.FindObjectsOfTypeAll 能找到隐藏对象（GameObject.Find 找不到）。
    /// </summary>
    private static void CleanupOrphanObjects(int ownerId)
    {
        try
        {
            string rootName = $"{NamePrefix}Root_{ownerId}";
            string camName = $"{NamePrefix}Camera_{ownerId}";
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            if (all == null) return;
            for (int i = 0; i < all.Length; i++)
            {
                var go = all[i];
                if (go == null) continue;
                if (go.name != rootName && go.name != camName) continue;

                // 只清理我们创建的（DontSave）对象，避免误删同名场景对象
                if ((go.hideFlags & HideFlags.DontSave) == 0) continue;

                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(go);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        if (go == null) return;
        go.layer = layer;
        var t = go.transform;
        int c = t.childCount;
        for (int i = 0; i < c; i++)
        {
            var child = t.GetChild(i);
            if (child != null) SetLayerRecursively(child.gameObject, layer);
        }
    }

    private void DumpSpriteRenderers(GameObject root)
    {
        try
        {
            var srs = root != null ? root.GetComponentsInChildren<SpriteRenderer>(true) : null;
            int count = srs != null ? srs.Length : 0;
            Debug.Log($"[UISpriteCharacterRT] SpriteRenderer count={count}, prefabUrl={prefabUrl}, prefab={(prefab != null ? prefab.name : "null")}, offscreenPos={offscreenPos}");
            if (srs == null) return;
            for (int i = 0; i < srs.Length; i++)
            {
                var sr = srs[i];
                if (sr == null) continue;
                string spr = sr.sprite != null ? sr.sprite.name : "null";
                Debug.Log($"  - [{i}] {sr.name} enabled={sr.enabled} active={sr.gameObject.activeInHierarchy} sprite={spr} sortingLayer={sr.sortingLayerName} order={sr.sortingOrder}");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[UISpriteCharacterRT] DumpSpriteRenderers failed: {e.Message}");
        }
    }

    private static void SafeDestroy(UnityEngine.Object o)
    {
        if (o == null) return;
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(o);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(o);
        }
    }
}

