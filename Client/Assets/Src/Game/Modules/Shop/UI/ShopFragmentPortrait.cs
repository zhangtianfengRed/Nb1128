using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared fragment portrait lookup and optional image substitution for item nodes.</summary>
public sealed class ShopFragmentPortrait : MonoBehaviour
{
    [Serializable]
    private struct PortraitEntry
    {
        public int itemId;
        public Sprite sprite;
    }

    [SerializeField] private Image originalIcon;
    [SerializeField] private Image portraitIcon;
    [SerializeField] private PortraitEntry[] portraits;

    public Sprite GetPortrait(int itemId)
    {
        if (this.portraits != null)
        {
            for (int i = 0; i < this.portraits.Length; i++)
            {
                if (this.portraits[i].itemId == itemId)
                {
                    return this.portraits[i].sprite;
                }
            }
        }

        return null;
    }

    public bool Apply(int itemId)
    {
        Sprite portrait = this.GetPortrait(itemId);
        bool usePortrait = portrait != null && this.originalIcon != null && this.portraitIcon != null;
        if (this.originalIcon != null)
        {
            this.originalIcon.gameObject.SetActive(!usePortrait);
        }
        if (this.portraitIcon != null)
        {
            this.portraitIcon.sprite = usePortrait ? portrait : null;
            this.portraitIcon.gameObject.SetActive(usePortrait);
        }
        return usePortrait;
    }
}
