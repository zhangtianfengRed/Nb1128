
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-27 10:38
/// </summary>
public class MainData : BaseData
{
    //
    public Vector3[] guestMoneyPoss;
    public Transform moneyTF;//货币
    public Transform scoreTF;//积分
    public Transform soliderTF;//兵种
    public bool isFightBack;//是否从战斗返回
    //
    public MainRoleData roleData;
    //
    // public Dictionary<int, MainFeedItemData> feedItemDatas;
    public override void Init()
    {
        base.Init();
        this.roleData = new MainRoleData();
        // this.feedItemDatas = new Dictionary<int, MainFeedItemData>();
    }
}