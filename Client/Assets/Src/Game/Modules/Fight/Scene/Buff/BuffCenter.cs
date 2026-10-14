using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-11-15 19:58
/// </summary>
public class BuffCenter : BaseFightCenter
{
    private List<BaseBuff> buffList;

    public override void Init()
    {
        base.Init();
        this.buffList = new List<BaseBuff>();

    }
    public override void Show()
    {
        base.Show();

        BuffMgr.Instance.AddBuff += this.OnAddBuff;
        BuffMgr.Instance.RemoveBuff += this.OnRemoveBuff;

    }
    public override void Hide()
    {
        base.Hide();

        BuffMgr.Instance.AddBuff -= this.OnAddBuff;
        BuffMgr.Instance.RemoveBuff -= this.OnRemoveBuff;

        this.OnHideAll();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddBuff(BaseBuffData data)
    {
        // 负面免疫：直接拦截 Debuff
        if (data != null && data.target != null && data.target.livingData != null)
        {
            if (data.target.livingData.debuffImmune > 0 && BuffUtil.IsDebuff(data))
            {
                return;
            }
        }

        switch (data.type)
        {
            case EBuffType.Burn:
                this.AddBuff<BurnBuff>(data);
                break;
            case EBuffType.MoveAndAttSpeed:
                this.AddBuff<MoveBuff>(data);
                this.AddBuff<AttSpeedBuff>(data);
                break;
            case EBuffType.AttSpeed:
                this.AddBuff<AttSpeedBuff>(data);
                break;
            case EBuffType.Move:
                this.AddBuff<MoveBuff>(data);
                break;
            case EBuffType.Def:
                this.AddBuff<DefBuff>(data);
                break;
            case EBuffType.Taunt:
                this.AddBuff<TauntBuff>(data);
                break;
            case EBuffType.HP:
                this.AddBuff<HpBuff>(data);
                break;
            case EBuffType.Critical:
                this.AddBuff<CriticalBuff>(data);
                break;
            case EBuffType.Invincible:
                this.AddBuff<InvincibleBuff>(data);
                break;
            case EBuffType.Poison:
                this.AddBuff<PoisonBuff>(data);
                break;
            case EBuffType.Stun:
                this.AddBuff<StunBuff>(data);
                break;
            case EBuffType.Freeze:
                this.AddBuff<FreezeBuff>(data);
                break;
        }
    }

    private T AddBuff<T>(BaseBuffData buffData) where T : BaseBuff
    {
        BaseLiving target = buffData.target;
        T buff = target.gameObject.GetComponent<T>();
        if (buff != null)
        {
            buff.OnReset();
            buff.Data.buffTime = buffData.buffTime;
        }
        else
        {
            buff = target.gameObject.AddComponent<T>();
            // BaseBuffData buffData = new MoveBuffData();
            // buffData.buffVal = buffVal;
            // buffData.target = target;
            // buffData.buffTime = buffTime;
            buff.Init(buffData);

            this.buffList.Add(buff);
            if (BattleLogger.IsEnabled && buffData.target != null)
            {
                string tgt = buffData.target.livingData != null
                    ? buffData.target.livingData.DisplayName
                    : buffData.target.gameObject.name;
                string bn = BuffUtil.GetBuffDisplayNameForLog(buffData);
                string src = string.Empty;
                if (buffData.sourceLiving != null)
                {
                    src = buffData.sourceLiving.livingData != null
                        ? buffData.sourceLiving.livingData.DisplayName
                        : buffData.sourceLiving.gameObject.name;
                }
                BattleLogger.LogBuffApply(tgt, bn, src);
            }
        }

        return buff;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveBuff(BaseBuff baseBuff)
    {
        this.buffList.Remove(baseBuff);
        baseBuff.OnEnd();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnHideAll()
    {
        int len = this.buffList.Count;
        for (int i = 0; i < len; i++)
        {
            this.buffList[i].OnEnd();
        }
        this.buffList.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnStartFight()
    {

    }
    public override void OnEndFight()
    {
        this.OnHideAll();
    }
}