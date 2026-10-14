using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-03-17 22:39
/// </summary>
public class HeroCenterData : BaseData
{
    //修正牌库
    public Dictionary<int, HeroRef> amendCardLibrary;

    public override void Init()
    {
        base.Init();

        this.amendCardLibrary = new Dictionary<int, HeroRef>();
    }
    public override void OnReset()
    {
        base.OnReset();

        this.amendCardLibrary.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    public void AddAmendCardLibrary(HeroRef a, HeroRef b)
    {
        Debug.Log("换牌 AddAmendCardLibrary a=>b a.type=" + a.type + "  a.num=" + a.num + "b.type=" + b.type + "  b.num=" + b.num);

        this.amendCardLibrary[a.id] = b;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeRef(List<HeroData> heroDatas)
    {
        foreach (var item in heroDatas)
        {
            if (this.amendCardLibrary.ContainsKey(item.id))
            {
                item.SetCurrRef(this.amendCardLibrary[item.id]);
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeRef(HeroData item)
    {
        if (this.amendCardLibrary.ContainsKey(item.id))
        {
            item.SetCurrRef(this.amendCardLibrary[item.id]);
        }
    }
}