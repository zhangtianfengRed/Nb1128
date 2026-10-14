using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-27 10:40
/// </summary>
public class MainMgr : BaseMgr<MainMgr>, IMgr
{
    //
    public MainData data;
    public MainVO vo;

    private Dictionary<int, NameRef> nameRefDic;
    private Dictionary<int, string> headRefDic;

    public event System.Action<Button> ChangeTab;//切换页签

    public override void Init()
    {
        base.Init();
        this.data = new MainData();
        this.vo = GameData.Instance.mainVO;

        this.headRefDic = new Dictionary<int, string>();
        this.nameRefDic = RefMgr.Instance.GetNameRefs();
        foreach (var item in this.nameRefDic.Values)
        {
            if (item.icon != "")
            {
                this.headRefDic.Add(item.id, item.icon);
            }
        }
    }

    public override void InitData()
    {
        base.InitData();

        // int length = 2;
        // MainFeedItemData itemData;
        // for (int i = 0; i < length; i++)
        // {
        //     itemData = new MainFeedItemData();
        //     itemData.SetRef(PropMgr.Instance.GetRandomItemRef(EPropType.Feed));
        //     this.data.feedItemDatas.Add(itemData.index, itemData);
        // }
    }
    public NameRef GetNameRef(int id)
    {
        return this.nameRefDic[id];
    }
    public string GetRandomName()
    {
        string name = DictionaryUtils.RandomValue(this.nameRefDic).name;
        return name;
    }
    public string GetRandomHeadIcon()
    {
        string val = DictionaryUtils.RandomValue(this.headRefDic);
        return val;
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeTab(Button button)
    {
        this.ChangeTab?.Invoke(button);
    }
}