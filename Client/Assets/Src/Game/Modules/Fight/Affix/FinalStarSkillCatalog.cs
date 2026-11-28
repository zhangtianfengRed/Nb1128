using UnityEngine;

public enum FinalStarSkillShape { Circle, Line, Cone, Arrow, Fan, Shield, Heal, Guard, Charge, Artillery, Bulwark, SakuraMark, IronHook, SkySword }
public sealed class FinalStarSkillSpec
{
    public readonly int Type, Hits, Cap;
    public readonly string Name, Description;
    public readonly float Cooldown, Gap, Damage, Splash, Range, Width, Duration;
    readonly float configuredWindup;
    public float Windup=>Shape==FinalStarSkillShape.Heal?configuredWindup:ReleaseAt(0);
    public readonly FinalStarSkillShape Shape;
    public FinalStarSkillSpec(int type,string name,FinalStarSkillShape shape,float cd,float wind,float gap,int hits,float damage,float splash,float range,float width,int cap,float duration,string description)
    { Type=type;Name=name;Shape=shape;Cooldown=cd;configuredWindup=wind;Gap=gap;Hits=hits;Damage=damage;Splash=splash;Range=range;Width=width;Cap=cap;Duration=duration;Description=description; }
    public float ReleaseAt(int ordinal) => configuredWindup + ordinal * Gap;
}
/// <summary>Final normal soldiers only. Ratios use the already-consolidated attack/HP once.</summary>
public static class FinalStarSkillCatalog
{
    public static readonly FinalStarSkillSpec[] All = {
        new FinalStarSkillSpec(1001,"天坠巨剑",FinalStarSkillShape.SkySword,7,1.2f,0,1,1.15f,0,1.1f,2.5f,4,0,"每7秒锁定2.5内敌人位置，预警1.2秒后巨剑坠落，半径1.1内最多4敌各115%攻击；落点不追踪，不伤基地。"),
        new FinalStarSkillSpec(1002,"疾影八连刺",FinalStarSkillShape.Line,8,.18f,.08f,8,.18f,.072f,1.8f,.65f,3,0,"每8秒向前八连刺，每刺18%攻击；后排目标承受40%，长1.8、宽0.65，最多3敌。"),
        new FinalStarSkillSpec(1003,"穿云三矢",FinalStarSkillShape.Arrow,8,0.5f,0.32f,3,.45f,.65f,4.5f,.3f,3,0,"每8秒发射3支穿透箭，每箭45%攻击；穿透伤害100%/65%/40%，射程4.5。"),
        new FinalStarSkillSpec(1004,"玄甲能量盾",FinalStarSkillShape.Shield,10,0,0,1,0,0,0,0,1,5,"每10秒获得最大生命25%的护盾，持续5秒；白色护盾条独立消耗，不叠加。"),
        new FinalStarSkillSpec(1005,"回春结界",FinalStarSkillShape.Heal,10,0,1,3,.2f,0,2,0,3,3,"每10秒展开半径2的结界，持续3秒；每秒治疗3名最伤友军各20%攻击，不治疗基地。"),
        new FinalStarSkillSpec(1006,"霜星领域",FinalStarSkillShape.Circle,9,0.75f,0,1,.65f,.15f,1.5f,0,5,3,"每9秒霜爆65%攻击，半径1.5；留下3秒霜域，每秒15%攻击，减速30%。"),
        new FinalStarSkillSpec(1007,"踏阵冲锋",FinalStarSkillShape.Charge,9,0.45f,0,1,.85f,0,1.8f,.8f,3,0.72f,"每9秒向前冲锋，最多3敌各85%攻击并击退0.35；冲锋减伤20%，不穿越前排。"),
        new FinalStarSkillSpec(1008,"陨石重炮",FinalStarSkillShape.Artillery,12,.65f,0,1,.95f,.1f,4,1.6f,5,3,"每12秒预警后抛石，飞行0.8秒；半径1.6内95%攻击，燃烧3秒每秒10%攻击。"),
        new FinalStarSkillSpec(1009,"巨灵护体",FinalStarSkillShape.Bulwark,10,.7f,0,1,0,0,1.4f,0,1,4,"每10秒被至少2敌围攻时回复最大生命10%；体型增大20%，自身减伤20%持续4秒，不造成技能伤害。"),
        new FinalStarSkillSpec(1010,"四樱缚印",FinalStarSkillShape.SakuraMark,12,.65f,0,1,0,0,1.8f,0,int.MaxValue,8,"每12秒给半径1.8内所有敌方单位施加四瓣樱印8秒；施印者对每目标接下来4次普攻各增伤20%，每次消耗一瓣；印记使目标对施印者伤害降低12%，不叠加，不影响基地。"),
        new FinalStarSkillSpec(1017,"同袍战阵",FinalStarSkillShape.Guard,10,0,0,1,0,0,1.6f,0,3,4,"每10秒展开4秒战阵，自身与最近2友军在半径1.6内减伤15%，同类不叠加。"),
        new FinalStarSkillSpec(1018,"铁索牵阵",FinalStarSkillShape.IronHook,12,.7f,0,1,.4f,0,2.5f,0,1,1.5f,"每12秒向前方半径2.5内最近敌人抛钩；前摇0.7秒，飞行0.3秒，命中40%攻击，牵引最多1.2到身前并减速25%持续1.5秒；不拉基地。"),
        new FinalStarSkillSpec(1019,"横戟断阵",FinalStarSkillShape.Cone,8,0.65f,0,1,.95f,0,1.6f,140,4,0,"每8秒横扫前方140度、半径1.6，95%攻击，最多4敌，硬直0.3秒；同敌2秒保护。"),
        new FinalStarSkillSpec(1020,"断岳重斩",FinalStarSkillShape.Line,10,1.1f,0,1,1.15f,.5f,2,.75f,3,0,"每10秒重斩前方长2、宽0.75，主115%攻击、其余50%，破甲20%持续3秒。"),
        new FinalStarSkillSpec(1021,"贯魂重箭",FinalStarSkillShape.Arrow,11,.95f,0,1,.9f,0,5,.35f,int.MaxValue,0,"每11秒蓄力0.95秒射出贯穿重箭，射程5；路径上所有敌方单位各90%攻击，每目标一次，减速20%持续1.5秒，不伤基地。"),
        new FinalStarSkillSpec(1022,"疾风散射",FinalStarSkillShape.Fan,8,0.45f,0,1,.28f,0,3.8f,70,5,0,"每8秒向前70度扇面射5箭，每箭28%攻击；同敌最多中2箭，射程3.8。"),
        new FinalStarSkillSpec(1023,"暴雨连弩",FinalStarSkillShape.Arrow,10,0.45f,0.3f,6,.22f,0,3.8f,.25f,1,0,"每10秒六连射，每发22%攻击，可换目标；末箭中毒3秒每秒6%攻击，不叠层。"),
        new FinalStarSkillSpec(1024,"血战回锋",FinalStarSkillShape.Cone,8,0.4f,0.45f,2,.55f,0,1,100,2,0,"每8秒前方100度两斩各55%攻击；按实际生命伤害吸血15%，整次技能最多最大生命4%。"),
        new FinalStarSkillSpec(1025,"猎阵奔袭",FinalStarSkillShape.Charge,11,0.5f,0,1,1.1f,0,2.5f,.8f,1,0.8f,"每11秒优先突袭附近孤敌110%攻击，无孤敌时85%；命中流血3秒，每0.25秒1.5%攻击，共12次，不叠层，不穿前排。"),
        new FinalStarSkillSpec(1026,"破阵号令",FinalStarSkillShape.Line,12,0.85f,0,1,1,.5f,2.2f,1,4,0,"每12秒向密集敌群破阵，长2.2、宽1；主100%攻击、其他50%，虚弱15%持续3秒。")
    };
    public static float ProjectileSpeed(int type){switch(type){case 1003:return 5;case 1021:return 4;case 1022:return 5.5f;case 1023:return 6;default:return 9;}}
    public static FinalStarSkillSpec Get(int type){for(int i=0;i<All.Length;i++)if(All[i].Type==type)return All[i];return null;}
    public static bool Supports(SoliderData data)=>data!=null&&data.IsFinalStar&&Get(data.Ref.soliderType)!=null;
    public static bool InShape(Vector3 offset,Vector3 forward,FinalStarSkillShape shape,float range,float width)
    {
        offset.z=0;forward.z=0;if(offset.sqrMagnitude>range*range&&shape!=FinalStarSkillShape.Line)return false;
        if(shape==FinalStarSkillShape.Line){float along=Vector3.Dot(offset,forward);return along>=0&&along<=range&&(offset-forward*along).sqrMagnitude<=width*width*.25f;}
        if(shape==FinalStarSkillShape.Cone)return offset.sqrMagnitude<.0001f||Vector3.Dot(offset.normalized,forward)>=Mathf.Cos(width*.5f*Mathf.Deg2Rad);
        return true;
    }
}
