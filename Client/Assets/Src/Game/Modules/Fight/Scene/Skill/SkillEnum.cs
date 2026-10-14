using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2023-10-13 22:57
/// </summary>
public class SkillEnum
{
    /// <summary>
    /// 获取暴击概率  A+(1-A)*B
    /// </summary>
    public static int GetCritical(int critical, List<int> criticals)
    {
        if (criticals.Count == 0)
        {
            return critical;
        }
        criticals.Add(critical);
        criticals.Sort
        (
            (a, b) =>
            {
                return b - a;
            }
        );
        int length = criticals.Count - 1;
        int val = criticals[0], a = 0, b = 0;
        for (int i = 0; i < length; i++)
        {
            a = val;
            b = criticals[i + 1];
            val = a + (1000 - a) * b / 1000;
        }
        criticals.Remove(critical);
        return val;
    }

}

public enum ESkillType
{

    MonomerBlood = 101,//单体加血
    Icearrow,//寒冰箭
    Copy,//	复制
    Change,//  更换
    Deal,//    强制交易
    Divide,//  分裂
    // Upgrade,// 升级
    Attack,// 攻击增加
    Hp,// 血量增加
    Rebound,//反伤
    Avoid,//免伤
    Acquire,//吸血
    RecoverHp,//回血
    ReviveVal,//复活
    AttSpeed,//攻速
    Dodge,//闪避

    SoliderNumAdd = 2001,//兵数量增加
    SoliderNumMultiple ,//兵数量倍率
    NewRandomSolider,//出现随机兵种

    SoliderUpgrade,// 升级
    NewFixedSolider,// 出现指定兵种
    SoliderMultiple,// 属性加成
    CampAura,// 阵营光环


    // ChainLightning,//闪电链

    // ===== 三国英雄技能（单位自带 skill 使用）=====
    ZhaoYun_LongDan = 30001,//赵云：第3下必暴击
    GuanYu_WuSheng = 30002,//关羽：免疫负面 + 首击范围
    CaoCao_LuanShi = 30003,//曹操：吸血 + 叠攻
    ZhouYu_ChiBi = 30004,//周瑜：火区域点燃（百分比生命）
    LvBu_MoShen = 30005,//吕布：跳斩最高护甲 + 真实伤害
    JiaXu_DuJi = 30006,//贾诩：普攻附毒（降护甲+减疗）
    LvBu_TrueAttack = 30007,//吕布：普攻真实伤害
    RoundSummonSolider = 30008,//回合技能：召唤指定兵种（用于招募/扩展）
}
public enum ESkillTargetType
{
    Default,
    PID = 1,//牌的ID
    PHSID,//牌花色ID
    PXID,//牌型ID
    PSZID,//牌的数字ID
    TSLX,//特殊类型 单双花
    SP = 7,//当前手牌
    Guard,//守卫加成
    HONG,//红色牌
    HEI,//黑色牌
    All = 99,//所以牌
}
public enum ESkillTeamType//组类型
{
    Default,
    BS = 1,//变身组
}
public enum EBulletType
{
    Monomer = 1,//单体
    Group,//群攻
    Multishot,//多重箭弹道
    Puncture,//弹射

    ParabolaPao = 1001,//抛物线-炮
    Missile,//导弹-炮
    Linear,//直线-炮
    Thunderbolt,//落雷弹道
}
/// <summary>
/// 卡牌触发条件类型
/// </summary>
public enum ECardTriggerType
{
    None = 0,//无条件触发
    Ad = 1,//广告触发
}