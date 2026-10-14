using DG.Tweening;
using UnityEngine;

/// <summary>
/// 资源
/// 长工
/// 2023-10-12 11:19
/// </summary>
public class PropResource : BaseProp
{
    private SpriteRenderer icon;

    public override void Init()
    {
        base.Init();
        this.icon = this.transform.Find("icon").GetComponent<SpriteRenderer>();

    }
    protected override void ShowFun()
    {
        base.ShowFun();

        this.OnChangeIcon();
    }
    public override void Hide()
    {
        base.Hide();

    }
    // protected override void OnIdle()
    // {
    //     Vector3 pos = this.Data.pos + new Vector3(NumberUtils.GetRange(-1f, 1f), NumberUtils.GetRange(-1f, 1f), 0);
    //     this.transform.DOMove(pos, 0.5f);
    // }
    public override void SetTarget(BaseRole target)
    {
        base.SetTarget(target);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeIcon()
    {
        // string url = "GUI/ThreeConsumptions/icon_" + (int)this.type;
        string url = (this.data as PropResourceData).Ref.icon;
        SpriteLoader.SetSpriteAsync(this.icon, url);
    }
    /// <summary>
    /// 飞入
    /// </summary>
    protected override void OnFly()
    {
        // Debug.Log("OnFly");
        // string url = (this.data as PropResourceData).Ref.icon;
        // url = "GUI/Icon/Com/DropIcon";
        // IconImage.ShowView(url, this.transform.position, CompoundMgr.Instance.data.dispatchPos, (() =>
        // {
        //     CompoundMgr.Instance.OnAddCard((this.data as PropResourceData).Ref);
        //     SoundMgr.Instance.Play(SoundId.CardInBag);

        // }), 6);
        // this.transform.DOKill();

        // CompoundMgr.Instance.OnAddCard((this.data as PropResourceData).Ref);
        // CompoundMgr.Instance.OnAddCellIcon((this.data as PropResourceData).Ref, this.transform.position);
        // SoundMgr.Instance.Play(SoundId.lvUpdata);
        PropMgr.Instance.OnRemoveProp(this);

    }
    public override void OnDie()
    {
        // SoundMgr.Instance.Play(SoundId.PickUp);
        // this.Hide();
        this.OnFly();
    }
}