using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GemSelectItem : MonoBehaviour
{
    [SerializeField] private ItemNodeView iconView;
    [SerializeField] private TMP_Text nameTxt;
    [SerializeField] private TMP_Text levelTxt;
    [SerializeField] private TMP_Text equipStatusTxt;
    [SerializeField] private TMP_Text descTxt;
    [SerializeField] private Button actionBtn;
    [SerializeField] private TMP_Text actionBtnTxt;
    /// <summary>数量角标（一格一颗不堆叠，SetData 内强制清空）。</summary>
    [SerializeField] private TMP_Text countTxt;

    /// <summary>宝石实例 uid（非 typeId）。</summary>
    private int gemUid;
    private Action<int> onSelect;

    private void Awake()
    {
        if (this.actionBtn != null)
        {
            this.actionBtn.onClick.AddListener(() => this.onSelect?.Invoke(this.gemUid));
        }
    }

    /// <param name="uid">宝石实例 uid（由调用方从 BuildSortedLooseGemInstanceIds 取得）。</param>
    public void SetData(int uid, ItemRef gemRef, bool isReplace, string equipStatus, Action<int> onSelect)
    {
        this.gemUid = uid;
        this.onSelect = onSelect;

        // 强制清空数量角标：一格一颗，不显示总堆叠数
        if (this.countTxt != null)
        {
            this.countTxt.text = string.Empty;
        }

        if (gemRef == null)
        {
            if (this.equipStatusTxt != null)
            {
                this.equipStatusTxt.gameObject.SetActive(false);
            }

            return;
        }

        if (this.equipStatusTxt != null)
        {
            bool show = !string.IsNullOrEmpty(equipStatus);
            this.equipStatusTxt.gameObject.SetActive(show);
            this.equipStatusTxt.text = show ? equipStatus : string.Empty;
        }

        if (this.nameTxt != null)
        {
            this.nameTxt.text = gemRef.name;
        }

        if (this.levelTxt != null)
        {
            this.levelTxt.text = $"LV.{gemRef.gemLevel}";
        }

        string desc = string.Empty;
        if (gemRef.affixId > 0 && RefMgr.Instance != null)
        {
            Dictionary<int, AffixRef> map = RefMgr.Instance.GetAffixRefs();
            if (map != null && map.TryGetValue(gemRef.affixId, out AffixRef ar) && ar != null)
            {
                desc = !string.IsNullOrEmpty(ar.desc) ? ar.desc : ar.name;
            }
        }

        if (this.descTxt != null)
        {
            this.descTxt.text = desc;
        }

        this.iconView?.SetItem(gemRef.id, 0);

        if (this.actionBtnTxt != null)
        {
            this.actionBtnTxt.text = isReplace ? "替换" : "镶嵌";
        }
    }
}
