using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 背包：宝石 / 碎片页签；预制体 Prefab/Bag/BagUI。
/// </summary>
public class BagView : BaseMaskView
{
    [SerializeField] private Toggle tabGemToggle;
    [SerializeField] private Toggle tabFragmentToggle;
    [SerializeField] private Transform gridRoot;
    [SerializeField] private GameObject gridItemPrefab;
    [SerializeField] private Button washBtn;
    [SerializeField] private Button synthBtn;
    [SerializeField] private Button closeBtn;

    private enum BagTabKind
    {
        Gem,
        Fragment,
    }

    private BagTabKind tab = BagTabKind.Gem;
    private bool isSwitchingTab = false;
    private readonly List<ItemNodeView> cells = new List<ItemNodeView>(64);

    // 缓存 Tab 按钮的正常/选中 Sprite，用于绕过 EventSystem 直接更新 SpriteSwap 视觉
    private Sprite tabGemNormalSprite;
    private Sprite tabGemSelectedSprite;
    private Sprite tabFragNormalSprite;
    private Sprite tabFragSelectedSprite;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.Bag;
        if (this.closeBtn != null)
        {
            this.closeBtn.onClick.AddListener(this.OnClose);
        }
        else
        {
            this.InitClose("Panel/CloseBtn");
        }

        // 缓存 Sprite：base sprite 为 Normal，spriteState.selectedSprite 为 Selected
        this.CacheTabSprites(this.tabGemToggle, out this.tabGemNormalSprite, out this.tabGemSelectedSprite);
        this.CacheTabSprites(this.tabFragmentToggle, out this.tabFragNormalSprite, out this.tabFragSelectedSprite);

        if (this.tabGemToggle != null)
        {
            this.tabGemToggle.onValueChanged.AddListener(on =>
            {
                if (on)
                {
                    this.SwitchTab(BagTabKind.Gem);
                }
            });
        }

        if (this.tabFragmentToggle != null)
        {
            this.tabFragmentToggle.onValueChanged.AddListener(on =>
            {
                if (on)
                {
                    this.SwitchTab(BagTabKind.Fragment);
                }
            });
        }

        if (this.washBtn != null)
        {
            this.washBtn.onClick.AddListener(() =>
            {
                PanelOpen.GemWashAsync();
            });
        }

        if (this.synthBtn != null)
        {
            this.synthBtn.onClick.AddListener(() =>
            {
                PanelOpen.GemSynthAsync();
            });
        }
    }

    public override void Show()
    {
        base.Show();
        this.SwitchTab(this.tab);
    }

    /// <summary>
    /// 子界面（如一键合成）关闭后刷新格子。
    /// </summary>
    public void RefreshContent()
    {
        this.SwitchTab(this.tab);
    }

    private void SwitchTab(BagTabKind k)
    {
        if (this.isSwitchingTab)
        {
            return;
        }

        this.isSwitchingTab = true;
        this.tab = k;
        bool gem = k == BagTabKind.Gem;

        if (this.tabGemToggle != null)
        {
            this.tabGemToggle.isOn = gem;
        }

        if (this.tabFragmentToggle != null)
        {
            this.tabFragmentToggle.isOn = !gem;
        }

        this.isSwitchingTab = false;

        // SpriteSwap 的 Selected 状态只在 EventSystem 选中时自动生效，
        // 程序化切换需直接设置 Image.sprite 以保证视觉一致
        this.ApplyTabSprite(this.tabGemToggle, gem, this.tabGemNormalSprite, this.tabGemSelectedSprite);
        this.ApplyTabSprite(this.tabFragmentToggle, !gem, this.tabFragNormalSprite, this.tabFragSelectedSprite);

        if (this.washBtn != null)
        {
            this.washBtn.gameObject.SetActive(gem);
        }

        if (this.synthBtn != null)
        {
            this.synthBtn.gameObject.SetActive(gem);
        }

        this.RefreshGrid();
    }

    private void CacheTabSprites(Toggle toggle, out Sprite normalSprite, out Sprite selectedSprite)
    {
        normalSprite = null;
        selectedSprite = null;
        if (toggle == null)
        {
            return;
        }

        Image img = toggle.targetGraphic as Image;
        if (img != null)
        {
            normalSprite = img.sprite;
        }

        selectedSprite = toggle.spriteState.selectedSprite;
    }

    private void ApplyTabSprite(Toggle toggle, bool selected, Sprite normalSprite, Sprite selectedSprite)
    {
        if (toggle == null)
        {
            return;
        }

        Image img = toggle.targetGraphic as Image;
        if (img == null)
        {
            return;
        }

        img.sprite = selected ? (selectedSprite != null ? selectedSprite : normalSprite) : normalSprite;
    }

    private void RefreshGrid()
    {
        if (this.gridRoot == null || this.gridItemPrefab == null || PropMgr.Instance == null || PropMgr.Instance.data == null || PropMgr.Instance.data.itemDic == null)
        {
            return;
        }

        List<int> ids = new List<int>();
        if (this.tab == BagTabKind.Gem && GemMgr.Instance != null)
        {
            ids.AddRange(GemMgr.Instance.BuildSortedLooseGemInstanceIds());
        }
        else
        {
            foreach (KeyValuePair<int, int> kv in PropMgr.Instance.data.itemDic)
            {
                if (kv.Value <= 0)
                {
                    continue;
                }

                ItemRef ir = PropMgr.Instance.GetItemRef(kv.Key);
                if (ir == null || ir.isFragment == 0)
                {
                    continue;
                }

                ids.Add(kv.Key);
            }

            // 碎片按品质分组显示，避免后续新增的紫色碎片因 ID 较大而被
            // 排到红色碎片之后；同品质内仍按道具 ID 保持稳定顺序。
            ids.Sort((a, b) =>
            {
                ItemRef aRef = PropMgr.Instance.GetItemRef(a);
                ItemRef bRef = PropMgr.Instance.GetItemRef(b);
                int rarityCompare = (aRef != null ? aRef.rarity : 0).CompareTo(bRef != null ? bRef.rarity : 0);
                return rarityCompare != 0 ? rarityCompare : a.CompareTo(b);
            });
        }

        while (this.cells.Count < ids.Count)
        {
            GameObject go = Object.Instantiate(this.gridItemPrefab, this.gridRoot);
            ItemNodeView c = go.GetComponent<ItemNodeView>();
            if (c == null)
            {
                c = go.AddComponent<ItemNodeView>();
            }

            c.OpenItemInfoOnClick = true;
            this.cells.Add(c);
        }

        for (int i = 0; i < this.cells.Count; i++)
        {
            bool on = i < ids.Count;
            this.cells[i].gameObject.SetActive(on);
            if (on)
            {
                int id = ids[i];
                // 宝石页：ids 存储的是 uid，需转换为 typeId 才能查图标配置
                int displayId = this.tab == BagTabKind.Gem && GemMgr.Instance != null
                    ? GemMgr.Instance.GetGemTypeId(id)
                    : id;
                int num = this.tab == BagTabKind.Gem ? 0 : PropMgr.Instance.GetItemNum(id);
                if (this.tab == BagTabKind.Gem)
                {
                    this.cells[i].SetItem(displayId, num, -1, id);
                }
                else
                {
                    this.cells[i].SetItem(displayId, num);
                }
            }
        }
    }
}
