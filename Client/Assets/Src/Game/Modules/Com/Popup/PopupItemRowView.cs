using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 通用弹窗物品行：[icon] x[num] [name]
/// </summary>
public class PopupItemRowView : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text nameText;

    public void SetItem(int itemId, int num)
    {
        ItemRef itemRef = null;
        if (itemId > 0)
        {
            itemRef = PropMgr.Instance.GetItemRef(itemId);
        }

        if (this.iconImage != null)
        {
            string iconKey = itemRef != null && !string.IsNullOrEmpty(itemRef.icon) ? itemRef.icon : string.Empty;
            SpriteLoader.SetSpriteAsync(this.iconImage, iconKey, toggleEnabled: true);
        }

        if (this.countText != null)
        {
            this.countText.text = $"x{num}";
        }

        if (this.nameText != null)
        {
            this.nameText.text = itemRef != null ? itemRef.name : "";
        }
    }
}

