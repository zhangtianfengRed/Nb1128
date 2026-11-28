using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 一键合成预览与确认；预制体 Prefab/Gem/GemSynthUI。
/// </summary>
public class GemSynthView : BaseMaskView
{
    [SerializeField] private Transform synthGridRoot;
    [SerializeField] private GameObject synthGridItemPrefab;
    [SerializeField] private Button synthBtn;
    [SerializeField] private Button closeBtn;
    [SerializeField] private TMP_Text hintTxt;

    private Vector2 populatedHintPosition;

    // 与 BagView 相同，预制体为 ItemNodeView（非 BagGridItem）
    private readonly List<ItemNodeView> cells = new List<ItemNodeView>(32);

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.GemSynth;
        if (this.closeBtn != null)
        {
            this.closeBtn.onClick.AddListener(this.OnClose);
        }
        else
        {
            this.InitClose("Panel/CloseBtn");
        }

        if (this.synthBtn != null)
        {
            this.synthBtn.onClick.AddListener(this.OnClickSynthAll);
        }

        this.EnsureScrollBehindChrome();
        if (this.hintTxt != null)
        {
            this.populatedHintPosition = this.hintTxt.rectTransform.anchoredPosition;
        }
    }

    /// <summary>
    /// 预制体中若 ScrollRect（GridBox）排在 Hint / 合成按钮之后，Viewport 背景会整块盖住提示与按钮。
    /// 将滚动根节点移到 Panel 内靠前绘制（紧接 BgBottom），列表有内容时也不会遮挡上层 UI。
    /// </summary>
    private void EnsureScrollBehindChrome()
    {
        if (this.synthGridRoot == null)
        {
            return;
        }

        Transform viewport = this.synthGridRoot.parent;
        Transform gridBox = viewport != null ? viewport.parent : null;
        if (gridBox == null || gridBox.parent == null)
        {
            return;
        }

        Transform panel = gridBox.parent;
        int insertIndex = 0;
        if (panel.childCount > 0 && panel.GetChild(0).name == "BgBottom")
        {
            insertIndex = 1;
        }

        if (gridBox.GetSiblingIndex() != insertIndex)
        {
            gridBox.SetSiblingIndex(insertIndex);
        }
    }

    public override void Show()
    {
        base.Show();
        this.RefreshPreview();
    }

    private void RefreshPreview()
    {
        if (this.synthGridRoot == null || this.synthGridItemPrefab == null || PropMgr.Instance == null || GemMgr.Instance == null || PropMgr.Instance.data == null || PropMgr.Instance.data.itemDic == null)
        {
            return;
        }

        List<int> ids = new List<int>();
        foreach (KeyValuePair<int, int> kv in PropMgr.Instance.data.itemDic)
        {
            if (kv.Value >= 3 && GemMgr.Instance.CanSynthesize(kv.Key))
            {
                ids.Add(kv.Key);
            }
        }

        ids.Sort((a, b) =>
        {
            int c = GemMgr.Instance.GetGemLevel(b).CompareTo(GemMgr.Instance.GetGemLevel(a));
            return c != 0 ? c : a.CompareTo(b);
        });

        while (this.cells.Count < ids.Count)
        {
            GameObject go = Object.Instantiate(this.synthGridItemPrefab, this.synthGridRoot);
            ItemNodeView c = go.GetComponent<ItemNodeView>();
            if (c == null)
            {
                c = go.AddComponent<ItemNodeView>();
            }

            this.cells.Add(c);
        }

        for (int i = 0; i < this.cells.Count; i++)
        {
            bool on = i < ids.Count;
            this.cells[i].gameObject.SetActive(on);
            if (on)
            {
                int typeId = ids[i];
                int num = PropMgr.Instance.GetItemNum(typeId);
                this.cells[i].SetItem(typeId, num);
            }
        }

        if (this.synthGridRoot is RectTransform contentRt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
        }

        bool hasRecipes = ids.Count > 0;
        if (this.synthBtn != null)
        {
            this.synthBtn.interactable = hasRecipes;
        }

        if (this.hintTxt != null)
        {
            Vector2 hintPosition = this.populatedHintPosition;
            if (!hasRecipes && this.synthGridRoot.parent is RectTransform viewport)
            {
                RectTransform hint = this.hintTxt.rectTransform;
                Vector3 worldCenter = viewport.TransformPoint(viewport.rect.center);
                Vector3 localCenter = hint.parent.InverseTransformPoint(worldCenter);
                hintPosition.y += localCenter.y - hint.localPosition.y + hint.anchoredPosition.y - this.populatedHintPosition.y;
            }

            this.hintTxt.rectTransform.anchoredPosition = hintPosition;
            this.hintTxt.text = !hasRecipes ? "当前没有可合成的宝石" : "以下物品将合成新物品";
        }
    }

    private void OnClickSynthAll()
    {
        if (GemMgr.Instance != null)
        {
            GemMgr.Instance.SynthesizeAllPossibleInBag();
        }

        PanelMgr.Instance.HidePanel(PanelId.GemSynth);
        if (PanelMgr.Instance.GetPanelList().TryGetValue(PanelId.Bag, out BasePanel bagPanel) && bagPanel != null && bagPanel.View is BagView bv)
        {
            bv.RefreshContent();
        }
    }
}
