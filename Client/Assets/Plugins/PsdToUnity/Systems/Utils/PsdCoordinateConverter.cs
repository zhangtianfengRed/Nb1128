using UnityEngine;

/// <summary>
/// PSD(左上原点/Y向下) -> Unity UI(中心原点/Y向上) 坐标转换工具。
/// </summary>
public static class PsdCoordinateConverter
{
    public enum AnchorMode
    {
        /// <summary>始终使用中心锚点 (0.5,0.5)。</summary>
        CenterOnly = 0,
        /// <summary>允许贴边锚点（单边）。</summary>
        Edge = 1,
        /// <summary>允许贴边锚点（单边）+ 拉伸锚点（双边）。</summary>
        EdgeAndStretch = 2,
    }

    /// <summary>
    /// 输出锚点与尺寸结果。
    /// </summary>
    [System.Serializable]
    public struct AnchorConversionResult
    {
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public bool usedEdgeAnchors;
    }

    /// <summary>
    /// 将 PSD 坐标(Rect: x,y,w,h；原点左上，y向下) 映射到 Unity RectTransform：
    /// - 父节点 anchor 居中 (0.5, 0.5)
    /// - 返回 anchoredPosition / sizeDelta
    /// - 可选：若元素贴边（距离边缘 &lt; 20px），自动将 anchorMin/Max 贴到对应边
    /// </summary>
    public static AnchorConversionResult ConvertPsdRectToAnchor(Rect psdRect, Vector2 parentSize, Vector2 canvasSize)
    {
        return ConvertPsdRectToAnchor(psdRect, parentSize, canvasSize, AnchorMode.Edge, edgeThreshold: 20f);
    }

    /// <summary>
    /// 将 PSD 坐标映射到 Unity RectTransform，并可选择是否启用贴边锚点/拉伸锚点。
    /// </summary>
    public static AnchorConversionResult ConvertPsdRectToAnchor(
        Rect psdRect,
        Vector2 parentSize,
        Vector2 canvasSize,
        AnchorMode anchorMode,
        float edgeThreshold)
    {
        // 防御：避免除零
        float canvasW = Mathf.Max(1f, canvasSize.x);
        float canvasH = Mathf.Max(1f, canvasSize.y);
        float parentW = parentSize.x;
        float parentH = parentSize.y;

        float scaleX = parentW / canvasW;
        float scaleY = parentH / canvasH;

        // 1) PSD -> 以画布中心为原点（x右正，y上正）
        float centerX_Psd = psdRect.x + psdRect.width * 0.5f;
        float centerY_Psd = psdRect.y + psdRect.height * 0.5f;

        float centerX_Canvas = centerX_Psd - canvasW * 0.5f;
        float centerY_Canvas = canvasH * 0.5f - centerY_Psd; // 翻转 Y

        // 2) 映射到父节点局部空间（默认父节点中心为 0,0）
        var size = new Vector2(psdRect.width * scaleX, psdRect.height * scaleY);
        var center = new Vector2(centerX_Canvas * scaleX, centerY_Canvas * scaleY);

        // 默认：父节点中心锚点
        var anchorMin = new Vector2(0.5f, 0.5f);
        var anchorMax = new Vector2(0.5f, 0.5f);
        var anchoredPosition = center;

        // 3) 贴边/拉伸锚点（可选）：当元素与父容器边缘距离很小，改用边锚点/拉伸锚点，便于自适应
        // 距离父容器边缘（父容器中心为原点，单位为父节点 local）
        float leftDist = (center.x - size.x * 0.5f) - (-parentW * 0.5f);
        float rightDist = (parentW * 0.5f) - (center.x + size.x * 0.5f);
        float bottomDist = (center.y - size.y * 0.5f) - (-parentH * 0.5f);
        float topDist = (parentH * 0.5f) - (center.y + size.y * 0.5f);

        bool allowEdge = anchorMode == AnchorMode.Edge || anchorMode == AnchorMode.EdgeAndStretch;
        bool allowStretch = anchorMode == AnchorMode.EdgeAndStretch;

        bool leftNear = leftDist < edgeThreshold;
        bool rightNear = rightDist < edgeThreshold;
        bool bottomNear = bottomDist < edgeThreshold;
        bool topNear = topDist < edgeThreshold;

        bool usedEdgeAnchors = false;
        bool usedStretchAnchors = false;

        // 优先：拉伸（双边贴近）
        if (allowStretch && leftNear && rightNear)
        {
            anchorMin.x = 0f;
            anchorMax.x = 1f;

            // stretch 模式下用 offsetMin/offsetMax 表达左右边距：
            // offsetMin.x = leftDist, offsetMax.x = -rightDist
            float offsetMinX = leftDist;
            float offsetMaxX = -rightDist;
            anchoredPosition.x = (offsetMinX + offsetMaxX) * 0.5f;
            size.x = (offsetMaxX - offsetMinX);
            usedStretchAnchors = true;
        }
        if (allowStretch && bottomNear && topNear)
        {
            anchorMin.y = 0f;
            anchorMax.y = 1f;

            float offsetMinY = bottomDist;
            float offsetMaxY = -topDist;
            anchoredPosition.y = (offsetMinY + offsetMaxY) * 0.5f;
            size.y = (offsetMaxY - offsetMinY);
            usedStretchAnchors = true;
        }

        // 其次：单边贴边（仅在非 stretch 的轴上生效）
        if (allowEdge)
        {
            if (!usedStretchAnchors || Mathf.Approximately(anchorMin.x, anchorMax.x))
            {
                float ax = 0.5f;
                if (leftNear && leftDist <= rightDist)
                    ax = 0f;
                else if (rightNear)
                    ax = 1f;

                if (!Mathf.Approximately(ax, 0.5f))
                {
                    anchorMin.x = ax;
                    anchorMax.x = ax;
                    usedEdgeAnchors = true;
                }
            }

            if (!usedStretchAnchors || Mathf.Approximately(anchorMin.y, anchorMax.y))
            {
                float ay = 0.5f;
                if (bottomNear && bottomDist <= topDist)
                    ay = 0f;
                else if (topNear)
                    ay = 1f;

                if (!Mathf.Approximately(ay, 0.5f))
                {
                    anchorMin.y = ay;
                    anchorMax.y = ay;
                    usedEdgeAnchors = true;
                }
            }

            // 对于 edge（非 stretch）轴，需要把 anchoredPosition 从“中心锚点参照”转换为“边锚点参照”
            // anchoredPosition = elementCenter - anchorReferencePoint
            if (usedEdgeAnchors && !usedStretchAnchors)
            {
                var anchorRef = new Vector2((anchorMin.x - 0.5f) * parentW, (anchorMin.y - 0.5f) * parentH);
                anchoredPosition = center - anchorRef;
            }
            else if (usedEdgeAnchors && usedStretchAnchors)
            {
                // 若只有某一轴是 edge，另一轴可能是 stretch；分别处理
                float x = anchoredPosition.x;
                float y = anchoredPosition.y;

                if (Mathf.Approximately(anchorMin.x, anchorMax.x) && !Mathf.Approximately(anchorMin.x, 0.5f))
                {
                    float anchorRefX = (anchorMin.x - 0.5f) * parentW;
                    x = center.x - anchorRefX;
                }
                if (Mathf.Approximately(anchorMin.y, anchorMax.y) && !Mathf.Approximately(anchorMin.y, 0.5f))
                {
                    float anchorRefY = (anchorMin.y - 0.5f) * parentH;
                    y = center.y - anchorRefY;
                }

                anchoredPosition = new Vector2(x, y);
            }
        }

        return new AnchorConversionResult
        {
            anchorMin = anchorMin,
            anchorMax = anchorMax,
            anchoredPosition = anchoredPosition,
            sizeDelta = size,
            usedEdgeAnchors = usedEdgeAnchors || usedStretchAnchors
        };
    }
}

