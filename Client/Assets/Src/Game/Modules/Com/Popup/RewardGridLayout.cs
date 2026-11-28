using UnityEngine;
using UnityEngine.UI;

public sealed class RewardGridLayout : GridLayoutGroup
{
    public override void SetLayoutVertical()
    {
        base.SetLayoutVertical();

        int columns = Mathf.Max(1, this.constraintCount);
        int count = this.rectChildren.Count;
        int lastRowCount = count % columns;
        if (count <= columns || lastRowCount == 0)
        {
            return;
        }

        float inset = (columns - lastRowCount) * (this.cellSize.x + this.spacing.x) * 0.5f;
        for (int index = count - lastRowCount; index < count; index++)
        {
            RectTransform child = this.rectChildren[index];
            Vector2 position = child.anchoredPosition;
            position.x += inset;
            child.anchoredPosition = position;
        }
    }
}
