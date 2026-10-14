using UnityEngine;

/// <summary>
/// 根据 SkillRef 安装英雄技能（被动挂组件、主动由 SkillCenter 释放）。
/// 配置约定见文档输出。
/// </summary>
public static class HeroSkillInstaller
{
    public static bool IsPassiveOnly(ESkillType type)
    {
        switch (type)
        {
            case ESkillType.ZhaoYun_LongDan:
            case ESkillType.GuanYu_WuSheng:
            case ESkillType.CaoCao_LuanShi:
            case ESkillType.LvBu_MoShen:
            case ESkillType.LvBu_TrueAttack:
            case ESkillType.JiaXu_DuJi:
                return true;
            default:
                return false;
        }
    }

    public static void TryInstall(BaseLiving living, SkillRef skillRef)
    {
        if (living == null || skillRef == null)
        {
            return;
        }
        ESkillType type = (ESkillType)skillRef.type;
        switch (type)
        {
            case ESkillType.ZhaoYun_LongDan:
                {
                    var p = living.GetComponent<ZhaoYunLongDanPassive>();
                    if (p == null) p = living.gameObject.AddComponent<ZhaoYunLongDanPassive>();
                    p.Init(skillRef);
                    break;
                }
            case ESkillType.GuanYu_WuSheng:
                {
                    var p = living.GetComponent<GuanYuWuShengPassive>();
                    if (p == null) p = living.gameObject.AddComponent<GuanYuWuShengPassive>();
                    p.Init(skillRef);
                    break;
                }
            case ESkillType.CaoCao_LuanShi:
                {
                    var p = living.GetComponent<CaoCaoLuanShiPassive>();
                    if (p == null) p = living.gameObject.AddComponent<CaoCaoLuanShiPassive>();
                    p.Init(skillRef);
                    break;
                }
            case ESkillType.LvBu_MoShen:
                {
                    // 吕布：跳斩最高护甲（跳劈过程）
                    var p = living.GetComponent<LuBuMoShenPassive>();
                    if (p == null) p = living.gameObject.AddComponent<LuBuMoShenPassive>();
                    p.Init(skillRef);
                    break;
                }
            case ESkillType.LvBu_TrueAttack:
                {
                    // 吕布：普攻真实伤害
                    if (living.livingData != null)
                    {
                        living.livingData.basicAttackTrueDamage = true;
                        living.livingData.basicAttackTrueIgnoreAvoid = (skillRef.para1 == 1);
                    }
                    break;
                }
            case ESkillType.JiaXu_DuJi:
                {
                    var p = living.GetComponent<JiaXuDuJiPassive>();
                    if (p == null) p = living.gameObject.AddComponent<JiaXuDuJiPassive>();
                    p.Init(skillRef);
                    break;
                }
        }
    }
}

