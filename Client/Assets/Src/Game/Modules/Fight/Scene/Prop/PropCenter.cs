using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-07 18:50
/// </summary>
public class PropCenter : BaseFightCenter
{
    //
    private GameObject props;
    private List<BaseProp> propList;

    public override void Init()
    {
        base.Init();
        this.propList = this.mapData.porps;

        this.props = new GameObject();
        this.props.transform.SetParent(this.transform);
        this.props.name = "Props";
    }
    public override void Show()
    {
        base.Show();
        PropMgr.Instance.AddProp += this.OnAddProp;
        PropMgr.Instance.RemoveProp += this.OnRemoveProp;
        // EquipMgr.Instance.ChangePutting += this.OnChangePutting;
    }
    public override void Hide()
    {
        base.Hide();
        PropMgr.Instance.AddProp -= this.OnAddProp;
        PropMgr.Instance.RemoveProp -= this.OnRemoveProp;


        // EquipMgr.Instance.ChangePutting -= this.OnChangePutting;
        this.OnRemoveAll();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddProp(BasePropData data)
    {
        if (data.type == EPropType.Exp)
        {
            // this.AddExpProp(data);
            this.AddProp<PropExp>("Prefab/TD/ColorIcon", data);
        }
        else if (data.type == EPropType.Equip)
        {
            // this.AddEquipProp(data);
            // this.AddProp<PropEquip>("Prefab/TD/Loot", data);

        }
        else if (data.type == EPropType.Resource)
        {
            this.AddProp<PropResource>("Prefab/UI/Com/Prompt/Roll/IconImage3D", data);
        }
    }
    private void AddProp<T>(string url, BasePropData data) where T : BaseProp
    {
        // string url = "Prefab/TD/ColorIcon";
        GameObject obj = UIMgr.Instance.ShowItem(url, this.props);
        BaseProp prop = obj.AddComponent<T>();
        prop.Init();
        prop.Show(data);
        this.propList.Add(prop);
    }
    /// <summary>
    /// 
    /// </summary>
    // private void AddExpProp(BasePropData data)
    // {
    //     string url = "Prefab/TD/ColorIcon";
    //     GameObject obj = UIMgr.Instance.ShowItem(url, this.props);
    //     BaseProp prop = obj.AddComponent<PropExp>();
    //     prop.Init();
    //     prop.Show(data);
    //     this.propList.Add(prop);
    // }
    // private void AddEquipProp(BasePropData data)
    // {
    //     string url = "Prefab/TD/Loot";
    //     GameObject obj = UIMgr.Instance.ShowItem(url, this.props);
    //     BaseProp prop = obj.AddComponent<PropEquip>();
    //     prop.Init();
    //     prop.Show(data);
    //     this.propList.Add(prop);
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveProp(BaseProp prop)
    {
        this.propList.Remove(prop);
        // prop.OnFly();
        prop.Hide();
    }
    private void OnPickupProp(BaseProp prop)
    {
        this.propList.Remove(prop);
        prop.OnDie();
        // prop.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveAll()
    {
        int len = this.propList.Count;
        for (int i = 0; i < len; i++)
        {
            this.propList[i].Hide();
        }
        this.propList.Clear();
    }
    public override void OnLevelStepEnd()
    {
        base.OnLevelStepEnd();

    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();
        PropMgr.Instance.OnStartAttack();
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        this.OnRemoveAll();

    }
    public override void OnEndFight()
    {
        // this.OnRemoveAll();

    }
}