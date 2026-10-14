using System.Collections.Generic;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-12-08 16:09
/// </summary>
public class PropListView : BaseMaskClickView
{
    private PropListItem[] items;
    public Dictionary<int, BasePropListItemData> itemDatas;//

    public override void Init()
    {
        this.panelId = PanelId.PropList;

        base.Init();
        this.items = this.transform.Find("infoBox/box").GetComponentsInChildren<PropListItem>();
        this.transform.Find("OKBtn").GetComponent<Button>().onClick.AddListener(this.OnClose);
    }
    public override void Show<T>(T t)
    {
        this.itemDatas = t as Dictionary<int, BasePropListItemData>;
        base.Show(t);
        this.ShowItems();
    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void ShowItems()
    {
        // FightBalanceItem item;
        // int length = this.date.itemDatas.Count;
        int index = 0;
        foreach (var itemData in this.itemDatas.Values)
        {
            this.items[index].Show(itemData);
            index++;
        }
        // for (int i = 0; i < length; i++)
        // {
        //     item = this.items[i];
        //     item.Show(this.date.itemDatas[i]);
        // }
        int length = this.items.Length;
        for (int i = index; i < length; i++)
        {
            this.items[i].Hide();
        }
    }

}