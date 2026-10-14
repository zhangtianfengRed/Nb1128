using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-10-25 09:48
/// </summary>
public class BurnBuff : BaseBuff
{
    //
    // private float num;
    public BurnBuffData ItemData { get => data as BurnBuffData; }
    //
    private GameObject effectObj;
    private float hurtTime;

    protected override void OnStart()
    {
        // this.baseBuffData.buffName
        base.OnStart();

        this.effectObj = this.data.target.AddEffect(this.data.buffLink);
        this.OnHurt();
        // Debug.Log(this.baseBuffData.target.gameObject.name);
        // if (this.Data.target is BaseMonster)
        // {
        //     (this.Data.target as BaseMonster).OnChangeBlackColor((this.Data as MoveBuffData).colorStr);
        // }
    }
    protected override void Update()
    {
        base.Update();
        this.hurtTime += Time.deltaTime;
        if (this.hurtTime >= this.ItemData.oneInterval)
        {
            this.hurtTime = 0;
            this.OnHurt();
        }
        if (this.IsOver())
        {
            this.OnRemove();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnHurt()
    {
        float dmg = this.data.buffVal;
        if (this.ItemData != null && this.ItemData.isPercentMaxHp)
        {
            dmg = this.data.target.LifeData.maxHP * this.data.buffVal;
        }
        var hd = HurtData.Create(dmg, this.data.sourceLiving, EFloatType.RanShao);
        hd.buffHpLogBuffName = BuffUtil.GetBuffDisplayNameForLog(this.data);
        this.data.target.ChangeHp(hd);
    }
    public override void Hide()
    {
        if (this.IsOver())
        {
            // return;
        }
        // this.Data.target.livingData.OnChangeMoveSpeedPer(this.Data.buffVal);
        // if (this.Data.target is BaseMonster)
        //     (this.Data.target as BaseMonster).OnResetBlackColor();

        GameObject.Destroy(this.effectObj);
        base.Hide();
    }

}