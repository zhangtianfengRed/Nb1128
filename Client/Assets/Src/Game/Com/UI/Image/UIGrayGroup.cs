using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 将当前节点及子节点下的 UGUI 图形统一置灰：Image / RawImage 使用灰度材质，TMP_Text 与 UI Text 通过颜色去饱和。
/// 勾选 Is Gray 后可在编辑模式下预览（非播放），修改可通过 Undo 撤销。
/// </summary>
[DisallowMultipleComponent]
[ExecuteAlways]
public class UIGrayGroup : MonoBehaviour
{
    [SerializeField]
    private bool isGray;

    private Material greyMaterial;

    private readonly List<GraphicColorCache> colorGraphicCaches = new List<GraphicColorCache>();
    private readonly List<GraphicMaterialCache> imageMaterialCaches = new List<GraphicMaterialCache>();

    private struct GraphicColorCache
    {
        public Graphic Graphic;
        public Color OriginalColor;
    }

    private struct GraphicMaterialCache
    {
        public Graphic Graphic;
        public Material OriginalMaterial;
    }

    /// <summary>
    /// 是否处于置灰状态。
    /// </summary>
    public bool IsGray
    {
        get => isGray;
        set
        {
            if (isGray == value)
                return;
            isGray = value;
            UpdateGreyVisuals();
        }
    }

    private void Awake()
    {
        EnsureGreyMaterial();
    }

    private void OnEnable()
    {
        EnsureGreyMaterial();
        if (isGray && greyMaterial != null)
            ApplyGrey();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // 合并同一帧内多次 OnValidate，并避免在序列化回调内直接改对象
        EditorApplication.delayCall -= OnValidateDelayed;
        EditorApplication.delayCall += OnValidateDelayed;
    }

    private void OnValidateDelayed()
    {
        if (this == null)
            return;
        EnsureGreyMaterial();
        UpdateGreyVisuals();
    }
#endif

    /// <summary>
    /// 运行时走 ResMgr 缓存；编辑模式（含未进入播放）用 Resources 加载以便 Scene 中预览。
    /// </summary>
    private void EnsureGreyMaterial()
    {
        if (greyMaterial != null)
            return;

        if (Application.isPlaying && ResMgr.Instance != null)
        {
            greyMaterial = ResMgr.Instance.GetAssetCache<Material>("Material/GreyMaterial");
            if (greyMaterial != null)
                return;
        }

        greyMaterial = Resources.Load<Material>("Material/GreyMaterial");
    }

    /// <summary>
    /// 子节点动态增删后调用：若当前为置灰状态，会先还原再重新扫描并置灰。
    /// </summary>
    public void Refresh()
    {
        if (!isGray)
            return;
        RestoreGrey();
        ApplyGrey();
    }

    private void UpdateGreyVisuals()
    {
        if (isGray)
            ApplyGrey();
        else
            RestoreGrey();
    }

    private void ApplyGrey()
    {
        if (greyMaterial == null)
            return;

        RestoreGrey();

        var graphics = GetComponentsInChildren<Graphic>(true);
        foreach (var g in graphics)
        {
            switch (g)
            {
                case TMP_Text tmp:
                    RecordUndoIfEditing(tmp);
                    colorGraphicCaches.Add(new GraphicColorCache
                    {
                        Graphic = tmp,
                        OriginalColor = tmp.color
                    });
                    tmp.color = ToGrayscale(tmp.color);
                    break;

                case Text legacyText:
                    RecordUndoIfEditing(legacyText);
                    colorGraphicCaches.Add(new GraphicColorCache
                    {
                        Graphic = legacyText,
                        OriginalColor = legacyText.color
                    });
                    legacyText.color = ToGrayscale(legacyText.color);
                    break;

                case Image:
                case RawImage:
                    RecordUndoIfEditing(g);
                    imageMaterialCaches.Add(new GraphicMaterialCache
                    {
                        Graphic = g,
                        OriginalMaterial = g.material
                    });
                    g.material = greyMaterial;
                    break;
            }
        }

        MarkDirtyIfEditing();
    }

    private void RestoreGrey()
    {
        foreach (var entry in colorGraphicCaches)
        {
            if (entry.Graphic != null)
            {
                RecordUndoIfEditing(entry.Graphic);
                entry.Graphic.color = entry.OriginalColor;
            }
        }

        colorGraphicCaches.Clear();

        foreach (var entry in imageMaterialCaches)
        {
            if (entry.Graphic != null)
            {
                RecordUndoIfEditing(entry.Graphic);
                entry.Graphic.material = entry.OriginalMaterial;
            }
        }

        imageMaterialCaches.Clear();

        MarkDirtyIfEditing();
    }

#if UNITY_EDITOR
    private static void RecordUndoIfEditing(UnityEngine.Object target)
    {
        if (Application.isPlaying || target == null)
            return;
        Undo.RecordObject(target, "UIGrayGroup");
    }

    private void MarkDirtyIfEditing()
    {
        if (Application.isPlaying)
            return;
        if (!gameObject.scene.IsValid())
            return;
        EditorUtility.SetDirty(this);
        var graphics = GetComponentsInChildren<Graphic>(true);
        foreach (var g in graphics)
        {
            if (g != null)
                EditorUtility.SetDirty(g);
        }
    }
#else
    private static void RecordUndoIfEditing(UnityEngine.Object target)
    {
    }

    private void MarkDirtyIfEditing()
    {
    }
#endif

    private static Color ToGrayscale(Color c)
    {
        var y = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        return new Color(y, y, y, c.a);
    }

    private void OnDestroy()
    {
        RestoreGrey();
    }
}
