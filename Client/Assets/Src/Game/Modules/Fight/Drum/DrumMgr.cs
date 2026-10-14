using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敲鼓玩法管理器：
/// - 每轮开始补充次数（可跨轮累计但有上限）
/// - 敲鼓：按抽取池随机获得BUFF，本轮全局生效
/// - 轮结束：清理本轮BUFF
/// </summary>
public class DrumMgr : BaseMgr<DrumMgr>, IMgr
{
    // tb_global_ref
    private const int GLOBAL_DRUM_ENABLE = 1000035;          // 0=关闭，1=开启
    private const int GLOBAL_DRUM_ADD_PER_ROUND = 1000030;   // 每轮增加次数（整数）
    private const int GLOBAL_DRUM_MAX_CARRY = 1000031;       // 次数上限（整数）
    private const int GLOBAL_DRUM_COMBO_WINDOW_MS = 1000032; // 连击判定窗口（毫秒）
    private const int GLOBAL_DRUM_TIER2 = 1000033;           // 连击段位2门槛
    private const int GLOBAL_DRUM_TIER3 = 1000034;           // 连击段位3门槛

    public MapData data;

    private Dictionary<int, DrumBuffPoolRef> poolRefs;
    private int poolTotalWeight;
    private readonly List<DrumBuffPoolRef> poolList = new List<DrumBuffPoolRef>(64);

    public event System.Action ChangeTimes;          // 次数变化（UI刷新）
    public event System.Action<DrumBuffInstance> GainBuff; // 获得buff（UI/飘字/特效）
    public event System.Action<int, int> ComboChange; // combo, tier

    public override void Init()
    {
        base.Init();
        this.ReloadPool();
    }

    public bool IsEnabled()
    {
        // 未初始化 PlayerMgr 时，默认关闭（避免开局时序问题）
        if (PlayerMgr.Instance == null) return false;
        return PlayerMgr.Instance.GetGlobalVal(GLOBAL_DRUM_ENABLE) != 0;
    }

    public void ReloadPool()
    {
        this.poolRefs = RefMgr.Instance.GetDrumBuffPoolRefs();
        this.poolList.Clear();
        this.poolTotalWeight = 0;
        if (this.poolRefs != null)
        {
            foreach (var r in this.poolRefs.Values)
            {
                if (r == null) continue;
                if (r.weight <= 0) continue;
                this.poolList.Add(r);
                this.poolTotalWeight += r.weight;
            }
        }
    }

    private DrumData GetDrumData()
    {
        if (this.data == null) return null;
        if (this.data.drumData == null)
        {
            this.data.drumData = new DrumData();
        }
        return this.data.drumData;
    }

    public int GetCarryTimes()
    {
        DrumData dd = this.GetDrumData();
        return dd != null ? dd.carryTimes : 0;
    }

    public IReadOnlyList<DrumBuffInstance> GetActiveRoundBuffs()
    {
        DrumData dd = this.GetDrumData();
        return dd != null ? dd.activeRoundBuffs : null;
    }

    public float GetComboWindowSeconds()
    {
        if (!this.IsEnabled()) return 0.35f;
        int ms = PlayerMgr.Instance.GetGlobalVal(GLOBAL_DRUM_COMBO_WINDOW_MS);
        if (ms <= 0) ms = 350;
        return ms / 1000f;
    }

    public int GetComboTier(int combo)
    {
        if (!this.IsEnabled()) return 0;
        int t2 = PlayerMgr.Instance.GetGlobalVal(GLOBAL_DRUM_TIER2);
        int t3 = PlayerMgr.Instance.GetGlobalVal(GLOBAL_DRUM_TIER3);
        if (t2 <= 0) t2 = 5;
        if (t3 <= 0) t3 = 10;
        if (combo >= t3) return 3;
        if (combo >= t2) return 2;
        return 1;
    }

    public void OnStartFight()
    {
        if (!this.IsEnabled()) return;
        DrumData dd = this.GetDrumData();
        if (dd == null) return;
        dd.OnReset();
        this.ChangeTimes?.Invoke();
    }

    /// <summary>
    /// 轮开始（准备阶段开始）：
    /// - 补充次数（跨轮累计但上限）
    /// </summary>
    public void OnStartRound()
    {
        if (!this.IsEnabled()) return;
        DrumData dd = this.GetDrumData();
        if (dd == null) return;

        dd.roundIndex++;

        int add = PlayerMgr.Instance.GetGlobalVal(GLOBAL_DRUM_ADD_PER_ROUND);
        if (add < 0) add = 0;
        int cap = PlayerMgr.Instance.GetGlobalVal(GLOBAL_DRUM_MAX_CARRY);
        if (cap < 0) cap = 0;

        dd.carryTimes += add;
        if (cap > 0 && dd.carryTimes > cap) dd.carryTimes = cap;

        // 新一轮：连击自然清空
        dd.combo = 0;
        dd.lastHitUnscaledTime = -999f;

        this.ChangeTimes?.Invoke();
        this.ComboChange?.Invoke(dd.combo, 0);
    }

    /// <summary>
    /// 轮结束（攻击结束）：
    /// - 清理本轮BUFF（回滚属性）
    /// </summary>
    public void OnEndRound()
    {
        if (!this.IsEnabled()) return;
        DrumData dd = this.GetDrumData();
        if (dd == null) return;

        if (dd.activeRoundBuffs.Count > 0)
        {
            // 回滚：按相反值应用到我方存活单位
            var livings = this.data != null ? this.data.livingsA : null;
            if (livings != null)
            {
                for (int i = 0; i < livings.Count; i++)
                {
                    var l = livings[i];
                    if (l == null) continue;
                    if (l.State == EFightRoleState.Die) continue;
                    this.ApplyBuffListToLiving(l, dd.activeRoundBuffs, isRevert: true);
                }
            }
        }

        dd.activeRoundBuffs.Clear();
        dd.combo = 0;
        dd.lastHitUnscaledTime = -999f;
        this.ComboChange?.Invoke(0, 0);
    }

    public void OnEndFight()
    {
        if (!this.IsEnabled()) return;
        this.OnEndRound();
        DrumData dd = this.GetDrumData();
        if (dd == null) return;
        dd.carryTimes = 0;
        this.ChangeTimes?.Invoke();
    }

    /// <summary>
    /// 新单位加入战场：若本轮已有全局BUFF，需要立刻补一次
    /// </summary>
    public void OnAddLiving(BaseLiving living)
    {
        if (!this.IsEnabled()) return;
        DrumData dd = this.GetDrumData();
        if (dd == null) return;
        if (dd.activeRoundBuffs.Count == 0) return;
        if (living == null) return;
        if (living.Camp != ERoleCamp.A) return;
        if (living.State == EFightRoleState.Die) return;

        this.ApplyBuffListToLiving(living, dd.activeRoundBuffs, isRevert: false);
    }

    public bool CanHit()
    {
        if (!this.IsEnabled()) return false;
        DrumData dd = this.GetDrumData();
        if (dd == null) return false;
        if (this.data == null || !this.data.isStart) return false;
        if (this.data.isPause) return false;
        return dd.carryTimes > 0;
    }

    public DrumBuffInstance TryHit()
    {
        if (!this.IsEnabled()) return null;
        DrumData dd = this.GetDrumData();
        if (dd == null) return null;
        if (!this.CanHit()) return null;

        // 扣次数
        dd.carryTimes--;
        this.ChangeTimes?.Invoke();

        // 连击判定（使用 unscaled，避免暂停/倍速影响“手感”）
        float now = Time.unscaledTime;
        float win = this.GetComboWindowSeconds();
        if (now - dd.lastHitUnscaledTime <= win)
        {
            dd.combo++;
        }
        else
        {
            dd.combo = 1;
        }
        dd.lastHitUnscaledTime = now;
        int tier = this.GetComboTier(dd.combo);
        this.ComboChange?.Invoke(dd.combo, tier);

        // 抽取随机buff
        DrumBuffPoolRef pick = this.PickOne();
        if (pick == null)
        {
            // 兜底：抽取池异常时退回次数
            dd.carryTimes++;
            this.ChangeTimes?.Invoke();
            return null;
        }

        DrumBuffInstance inst = this.MakeInstance(pick);
        dd.activeRoundBuffs.Add(inst);

        // 应用到我方全体存活单位
        var livings = this.data != null ? this.data.livingsA : null;
        if (livings != null)
        {
            for (int i = 0; i < livings.Count; i++)
            {
                var l = livings[i];
                if (l == null) continue;
                if (l.State == EFightRoleState.Die) continue;
                this.ApplyBuffToLiving(l, inst, isRevert: false);
            }
        }

        this.GainBuff?.Invoke(inst);
        return inst;
    }

    private DrumBuffPoolRef PickOne()
    {
        if (this.poolList.Count == 0 || this.poolTotalWeight <= 0)
        {
            this.ReloadPool();
        }
        if (this.poolList.Count == 0 || this.poolTotalWeight <= 0)
        {
            return null;
        }

        int r = Random.Range(0, this.poolTotalWeight);
        int sum = 0;
        for (int i = 0; i < this.poolList.Count; i++)
        {
            var it = this.poolList[i];
            sum += it.weight;
            if (r < sum)
            {
                return it;
            }
        }
        return this.poolList[this.poolList.Count - 1];
    }

    private DrumBuffInstance MakeInstance(DrumBuffPoolRef r)
    {
        DrumBuffInstance inst = new DrumBuffInstance();
        inst.refId = r.id;
        inst.type = (EDrumBuffType)r.buffType;
        inst.name = r.name ?? "";
        inst.des = r.des ?? "";

        switch (inst.type)
        {
            case EDrumBuffType.Critical:
                // para1 按“百分比点”存（例如 6 => +6%），这里直接按 int 传递
                inst.intVal = r.para1;
                break;
            default:
                // 其他按 /1000 存浮点（例如 150 => 0.15）
                inst.floatVal = r.para1 / 1000f;
                break;
        }
        return inst;
    }

    private void ApplyBuffListToLiving(BaseLiving living, List<DrumBuffInstance> list, bool isRevert)
    {
        if (list == null || list.Count == 0) return;
        for (int i = 0; i < list.Count; i++)
        {
            this.ApplyBuffToLiving(living, list[i], isRevert);
        }
    }

    private void ApplyBuffToLiving(BaseLiving living, DrumBuffInstance inst, bool isRevert)
    {
        if (living == null || inst == null) return;
        if (living.livingData == null) return;

        float sign = isRevert ? -1f : 1f;

        // 先记录HP比例，避免 maxHP 变化后“凭空掉血/溢出”
        float oldMax = living.LifeData != null ? living.LifeData.maxHP : 0f;
        float oldCur = living.LifeData != null ? living.LifeData.currHP : 0f;
        float ratio = (oldMax > 0.0001f) ? (oldCur / oldMax) : 1f;

        switch (inst.type)
        {
            case EDrumBuffType.AttPer:
                living.livingData.OnChangeAttPer(inst.floatVal * sign);
                break;
            case EDrumBuffType.HpPer:
                living.livingData.OnChangeHpPer(inst.floatVal * sign);
                break;
            case EDrumBuffType.AttSpeed:
                // OnChangeAttSpeedPer：累加 attSpeedBonus，间隔 = attSpeed/(1+bonus)；正值=加速。
                living.livingData.OnChangeAttSpeedPer(inst.floatVal * sign);
                living.OnChangeAttSpeed();
                break;
            case EDrumBuffType.MoveSpeed:
                living.livingData.OnChangeMoveSpeedPer(inst.floatVal * sign);
                break;
            case EDrumBuffType.Critical:
                living.livingData.OnChangeCritical(Mathf.RoundToInt(inst.intVal * sign));
                break;
            case EDrumBuffType.Acquire:
                living.livingData.OnChangeAcquirePer(inst.floatVal * sign);
                break;
        }

        // 触发各类单位的属性重算
        if (living.livingData is SoliderData sd)
        {
            sd.UpdataAttribute();
        }
        else if (living.livingData is HeroData hd)
        {
            hd.UpdataAttribute();
        }
        living.UpdataAttribute();

        // HP：保持百分比（仅在 maxHP 合法时）
        if (living.LifeData != null && living.LifeData.maxHP > 0.0001f)
        {
            living.LifeData.currHP = Mathf.Clamp(living.LifeData.maxHP * ratio, 1f, living.LifeData.maxHP);
        }
    }
}

