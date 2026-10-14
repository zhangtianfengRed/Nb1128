using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PSD 解析后形成的图层树节点数据。
/// </summary>
[System.Serializable]
public class PsdLayerNode
{
    /// <summary>唯一标识符。</summary>
    public string layerId;

    /// <summary>图层名。</summary>
    public string name;

    /// <summary>
    /// 图层类型（枚举值字符串）： "Group", "Image", "Text"。
    /// </summary>
    public string type;

    /// <summary>
    /// PSD 中的像素坐标 (x, y, width, height)。
    /// </summary>
    public Rect rect;

    /// <summary>PSD 图层是否可见（隐藏层一般不应进入 Prefab）。</summary>
    public bool visible = true;

    /// <summary>PSD 图层不透明度（0~1）。</summary>
    public float opacity = 1f;

    /// <summary>PSD 图层是否锁定（通常为参考/标注，默认不进 Prefab）。</summary>
    public bool isLocked = false;

    /// <summary>
    /// 图层用途：ui / reference / annotation。
    /// 由规则初判，后续可由 AI/策略二次修正。
    /// </summary>
    public string purpose = "ui";

    /// <summary>
    /// 是否建议跳过进入 Prefab（例如：参考底图、标注说明、尺寸线等）。
    /// </summary>
    public bool skipInPrefab = false;

    /// <summary>
    /// 是否包含像素数据（非空 Group）。
    /// </summary>
    public bool isSliceable;

    /// <summary>
    /// 文本图层数据；非 Text 类型时可为 null。
    /// </summary>
    public PsdTextData textData;

    /// <summary>
    /// 子节点（仅 Group 通常有 children）。
    /// </summary>
    public List<PsdLayerNode> children = new List<PsdLayerNode>();

    [System.Serializable]
    public class PsdTextData
    {
        public string content;
        public int fontSize;
        public string fontName;
        public string colorHex;
    }
}

/// <summary>
/// PSD 解析结果汇总。
/// </summary>
[System.Serializable]
public class PsdParseResult
{
    public string psdPath;
    public Vector2 canvasSize;
    public string overviewImagePath;
    public PsdLayerNode rootNode;
}

