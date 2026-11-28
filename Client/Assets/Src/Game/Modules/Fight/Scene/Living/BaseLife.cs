using UnityEngine;
/// <summary>
/// 建筑--基类
/// 长工
/// 2022-10-26 17:11
/// </summary>
public class BaseLife : BaseRole, ILife
{
    //
    [SerializeField]
    protected LifeData lifeData;
    [SerializeField]
    protected EFightRoleState state;

    //
    protected LivingBar lifeBar;
    protected ERoleCamp camp;
    //
    protected string floatingUrl;


    public override void Init()
    {
        base.Init();
        this.lifeData = new LifeData();
    }
    public override void Show()
    {
        base.Show();
        this.lifeData.currHP = this.lifeData.maxHP;
        // 重要：不要直接改字段，否则 BaseLiving 不会触发 OnWait->idle 动画，
        // 对象池复用时可能残留 die/hit 等动画状态，进而覆盖朝向/缩放等表现。
        this.SetState(EFightRoleState.Wait);

        if (camp == ERoleCamp.A)
        {
            this.floatingUrl = "Prefab/Fight/Float/FloatText1";
        }
        else
        {
            this.floatingUrl = "Prefab/Fight/Float/FloatText2";
        }

        // this.initBar();
    }

    public override void Hide()
    {
        this.RemoveBar();
        base.Hide();

    }
    public virtual void OnReset()
    {
        this.lifeData.currHP = this.lifeData.maxHP;
    }

    public EFightRoleState State { get => state; set => state = value; }
    public ERoleCamp Camp { get => camp; set => camp = value; }
    public LifeData LifeData { get => lifeData; set => lifeData = value; }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void initBar()
    {
        this.RemoveBar();
        string url = this.lifeData.barUrl;
        if (url == "")
        {
            return;
        }
        // if (camp == ERoleCamp.A)
        // {
        //     url = UIMgr.URL_UI + "Fight/LifeHpBar1";
        // }
        // else
        // {
        //     url = UIMgr.URL_UI + "Fight/LifeHpBar2";
        // }

        GameObject item = UIMgr.Instance.ShowItem(url, GameUI.Instance.sceneTip);
        item.GetComponent<RectTransform>().SetAsFirstSibling();
        this.lifeBar = item.AddComponent<LivingBar>();
        this.lifeBar.Init();
        this.lifeBar.Show(this.lifeData);
        if (this is BaseLiving living && FightMgr.Instance != null)
            this.SetFinalSkillShieldBar(FightMgr.Instance.finalStarSkills.GetShield(living));
        item.name = this.gameObject.name + "bar";
        EnemyMgr.Instance.OnChangeLifeBar(lifeBar, true);
        this.OnChangeBarPos();
    }
    public virtual void SetState(EFightRoleState state)
    {
        this.state = state;
    }
    /// <summary>
    /// 改变血量
    /// </summary>
    public virtual void ChangeHp(HurtData hurtData)
    {
        float val = hurtData.hurtVal;
        if (val > 0f && this is Solider soldier && soldier.IsShadowPhased)
        {
            hurtData.hurtVal = 0f;
            return;
        }
        float beforeHp = this.lifeData.currHP;
        float beforePct = this.lifeData.maxHP > 0 ? beforeHp / this.lifeData.maxHP : 0f;
        // if (!this.isShow)
        // {
        //     return;
        // }
        if (val == 0)
        {
            return;
        }
        if (this.state == EFightRoleState.Die)
        {
            return;
        }
        // 无敌：默认免疫伤害；TrueIgnoreAvoid 允许穿透。
        if (val > 0 &&
            this is BaseLiving invLiving &&
            invLiving.livingData is LivingData invData &&
            invData.IsInvincible() &&
            hurtData.hurtType != EHurtType.TrueIgnoreAvoid)
        {
            hurtData.hurtVal = 0;
            hurtData.floatType = EFloatType.ShanBl;
            this.ShowFloatingText(hurtData);
            return;
        }
        if (val > 0f && this is BaseLiving shieldedLiving && FightMgr.Instance != null)
        {
            val *= FightMgr.Instance.affixMgr?.GetLivingCampDamageMultiplier(shieldedLiving.Camp) ?? 1f;
            val = FightMgr.Instance.finalStarSkills.LimitDamage(shieldedLiving, hurtData, val);
            hurtData.hurtVal = val;
            if (val <= 0f)
            {
                this.OnChangeHpBar(hurtData);
                return;
            }
        }
        // this.target
        // 治疗修正（val < 0）
        if (val < 0 && this is BaseLiving living && living.livingData != null)
        {
            float mul = living.livingData.healTakenMul;
            mul *= FightMgr.Instance?.finalStarSkills.HealingMultiplier(living) ?? 1f;
            if (mul < 0) mul = 0;
            val *= mul;
            hurtData.hurtVal = val;
        }

        this.ShowFloatingText(hurtData);
        this.lifeData.currHP -= val;
        if (val < 0)
        {
            if (this.lifeData.currHP > this.lifeData.maxHP)
            {
                this.lifeData.currHP = this.lifeData.maxHP;
            }
        }

        // 记录 HP 变化：Buff DOT 单独记 Buff 行；其余（含吸血治疗）记属性变化 currHP
        if (!Mathf.Approximately(beforeHp, this.lifeData.currHP))
        {
            string unitDisplayName = (this is BaseLiving bl && bl.livingData != null)
                ? bl.livingData.DisplayName
                : this.gameObject.name;
            if (!string.IsNullOrEmpty(hurtData.buffHpLogBuffName))
            {
                string srcLog = string.Empty;
                if (hurtData.sourceLiving != null)
                {
                    srcLog = hurtData.sourceLiving.livingData != null
                        ? hurtData.sourceLiving.livingData.DisplayName
                        : hurtData.sourceLiving.gameObject.name;
                }
                BattleLogger.LogBuffHpTick(unitDisplayName, hurtData.buffHpLogBuffName, beforeHp, this.lifeData.currHP, srcLog);
            }
            else
            {
                string by = hurtData.attributeChangeBy ?? string.Empty;
                BattleLogger.LogAttributeChange(unitDisplayName, "currHP", beforeHp, this.lifeData.currHP, by);
            }
        }

        if (val > 0 && this is BaseLiving damagedLiving)
        {
            damagedLiving.SetLastDamageSource(hurtData.sourceLiving);
        }

        float afterPct = this.lifeData.maxHP > 0 ? this.lifeData.currHP / this.lifeData.maxHP : 0f;
        if (this is BaseLiving hpLiving && FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
        {
            FightMgr.Instance.affixMgr.OnHpChanged(hpLiving, beforePct, afterPct, hurtData);
        }

        if (val > 0 && this.lifeData.currHP <= 0)
        {
            if (this is BaseLiving deadLiving && FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
            {
                if (FightMgr.Instance.affixMgr.TryPreventDeath(deadLiving, hurtData))
                {
                    this.OnChangeHpBar(hurtData);
                    return;
                }
            }
            // this.sta
            this.RemoveBar();
            // 记录死亡日志
            string deadUnitName = (this is BaseLiving deadBl && deadBl.livingData != null)
                ? deadBl.livingData.DisplayName
                : this.gameObject.name;
            string killerName = (hurtData != null && hurtData.sourceLiving != null)
                ? (hurtData.sourceLiving.livingData != null ? hurtData.sourceLiving.livingData.DisplayName : hurtData.sourceLiving.gameObject.name)
                : string.Empty;
            BattleLogger.LogDeath(deadUnitName, killerName);
            this.SetState(EFightRoleState.Die);
            // this.state = EFightRoleState.Die;
            // FightMgr.Instance.OnChangeKillNum();
            // this.OnDie();
            return;
        }
        this.OnChangeHpBar(hurtData);

        // 吸血：在造成伤害后结算给 sourceLiving（避免在 BaseSolider 里写死）
        // - 仅对“伤害”生效（val > 0）
        // - 二次治疗不触发（hurtData.isSecondary）
        if (!hurtData.isSecondary && val > 0 && hurtData.sourceLiving != null && hurtData.sourceLiving is BaseLiving src && src.livingData != null)
        {
            float acquirePer = src.livingData.acquirePer;
            if (acquirePer > 0 && src.State != EFightRoleState.Die)
            {
                float heal = -acquirePer * val; // 负数代表加血
                if (heal != 0)
                {
                    HurtData lifeStealHeal = HurtData.Create(heal, src, EFloatType.JiaXue);
                    lifeStealHeal.isSecondary = true;
                    lifeStealHeal.attributeChangeBy = "吸血";
                    src.ChangeHp(lifeStealHeal);
                }
            }
        }


        // NumberImage.ShowView(-Mathf.FloorToInt(val), Vector3Utils.ScenesToUIPoint(vector3), NumberImageData.Get().Updata());
    }

    /// <summary>
    /// 改变血量
    /// </summary>
    // public virtual void ChangeHp(float val)
    // {
    //     if (!this.isShow)
    //     {
    //         return;
    //     }
    //     if (val == 0)
    //     {
    //         return;
    //     }
    //     if (this.state == EFightRoleState.Die)
    //     {
    //         return;
    //     }
    //     // this.target
    //     this.ShowFloatingText(val);
    //     this.lifeData.currHP -= val;
    //     if (val < 0)
    //     {
    //         if (this.lifeData.currHP > this.lifeData.maxHP)
    //         {
    //             this.lifeData.currHP = this.lifeData.maxHP;
    //         }
    //     }
    //     else
    //     {
    //         if (this.lifeData.currHP <= 0)
    //         {
    //             this.RemoveBar();
    //             this.SetState(EFightRoleState.Die);
    //             return;
    //         }
    //     }
    //     this.OnChangeHpBar();
    // }
    protected virtual void OnChangeHpBar(HurtData hurtData = null)
    {
        if (this.lifeBar == null)
        {
            this.initBar();
        }
        if (this.lifeBar != null)
            this.lifeBar.SetHp(this.lifeData.currHP, this.lifeData.maxHP);
    }

    internal void SetFinalSkillShieldBar(float amount)
    {
        if (this.lifeBar != null)
            this.lifeBar.SetShield(this.lifeData.maxHP > 0f ? amount / this.lifeData.maxHP : 0f);
    }
    protected virtual void ShowFloatingText(HurtData hurtData)
    {
        int val = Mathf.FloorToInt(hurtData.hurtVal);
        Vector3 vector3 = this.GetHpPos();
        // vector3.y += this.lifeData.hpHeight;
        if (val < 0)
        {
            val = -val;
        }
        string str = NumberUtils.FormatNumber(val);
        string url = "";

        // if (val > 0)
        // {

        //     if (hurtData.isCritical)
        //     {
        //         FloatingText3D.ShowView("Prefab/Scene/Fight/Float/BaoJi_FloatText", -Mathf.FloorToInt(val) + "!", vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        //     }
        //     else
        //     {
        //         FloatingText3D.ShowView(this.floatingUrl, -Mathf.FloorToInt(val) + "", vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        //     }
        // }
        // else
        // {
        //     FloatingText3D.ShowView("Prefab/Scene/Fight/Float/FloatText1_1", "+" + (-Mathf.FloorToInt(val)), vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        // }

        switch (hurtData.floatType)
        {
            case EFloatType.Default:
                str = "-" + str;
                url = this.floatingUrl;
                break;
            // case EFloatType.BeiJi:
            //     str = "-" + str;
            //     url = "Prefab/Fight/Float/FloatText3";
            //     break;
            // case EFloatType.RanShao:
            //     str = "-" + str;
            //     url = "Prefab/Fight/Float/Ranshao_FloatText";
            //     break;
            case EFloatType.BaoJi:
                str = "-" + str + "!";
                url = UIMgr.URL_UI + "Fight/Float/BaoJi_FloatText";
                break;
            case EFloatType.JiaXue:
                str = "+" + str;
                url = UIMgr.URL_UI + "Fight/Float/JiaXue_FloatText";
                break;
        }
        if (url == "")
        {
            // 兜底：未配置的飘字类型（例如 RanShao）统一按 Default 显示，避免战斗中断飘字。
            Debug.LogWarning("飘字没配==" + hurtData.floatType + "，已降级为 Default");
            str = "-" + str;
            url = this.floatingUrl;
        }
        // FloatingText3D.ShowView(url, str, vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        // 基地类重写 SpawnFloatingText 以替换专属飘字动画。
        this.SpawnFloatingText(url, str, Vector3Utils.ScenesToUIPoint(vector3));
        // FloatingText3D.ShowView(url, str, vector3, GameUI.Instance.sceneTip);
        // FunctionUtils.SetLayerContainsChildren(this.transform, FightEnum.SceneLayer);

    }

    /// <summary>
    /// 生成飘字；基地类重写以替换专属飘字动画。
    /// </summary>
    protected virtual void SpawnFloatingText(string url, string str, Vector3 uiPos)
    {
        FloatingText3D.ShowView(url, str, uiPos, GameUI.Instance.sceneTip);
    }
    protected virtual void OnMove(float deltaTime)
    {
        this.OnChangeBarPos();
    }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void RemoveBar()
    {
        if (this.lifeBar)
        {
            EnemyMgr.Instance.OnChangeLifeBar(this.lifeBar, false);

            this.lifeBar.Hide();
            this.lifeBar.Dispose();
            this.lifeBar = null;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnChangeBarPos()
    {
        if (this.lifeBar == null)
        {
            return;
        }
        // Vector3 pos = FloatImageMgr.Instance.WorldPointToUILocalPoint(this.transform.position);
        Vector3 pos = Vector3Utils.ScenesToUIPoint(this.GetHpPos());
        // Vector3 pos = this.GetHpPos();
        // pos.y += this.lifeData.hpHeight;
        // pos.z = 0;
        this.lifeBar.transform.position = pos;
        // this.lifeBar.transform.localPosition.y
        // this.lifeBar.transform.SetSiblingIndex(this.lifeData.siblingIndex - Mathf.FloorToInt(this.lifeBar.transform.localPosition.y));
        // Debug.Log(this.lifeBar.transform.localPosition.y + "==显示层级==" + this.lifeBar.transform.GetSiblingIndex());
    }
    /// <summary>
    /// 是否满血
    /// </summary>
    public virtual bool IsFullOfBlood()
    {
        if (this.lifeData.currHP == this.lifeData.maxHP)
        {
            return true;
        }
        return false;
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual Vector3 GetHpPos()
    {
        // Vector3 vector3 = this.transform.position;
        Vector3 vector3 = this.transform.Find("hpPoint").position;
        return vector3;
    }
    public virtual void OnDie()
    {
        // this.Hide();
    }
}
