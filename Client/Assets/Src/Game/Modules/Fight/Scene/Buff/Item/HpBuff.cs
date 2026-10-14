using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-11-21 14:59
/// </summary>
public class HpBuff : BaseBuff
{
    //
    private int hurtNum;
    private float hurtIntervalTime;

    protected override void OnStart()
    {
        // this.baseBuffData.buffName
        base.OnStart();
        this.hurtNum = 0;
        this.hurtIntervalTime = (this.data as HpBuffData).buffTime;
        // this.OnHurt();
    }
    public override void Hide()
    {
        base.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnHurt()
    {
        // this.data.target.ChangeHp(-this.data.buffVal);
        this.hurtNum++;

        if (this.hurtNum >= (this.data as HpBuffData).buffNum)
        {
            this.Hide();
        }
    }
    protected override void Update()
    {
        this.livingTime += Time.deltaTime;
        if (this.livingTime >= this.hurtIntervalTime)
        {
            this.livingTime = 0;
            this.OnHurt();

            // this.Hide();
        }
    }

}