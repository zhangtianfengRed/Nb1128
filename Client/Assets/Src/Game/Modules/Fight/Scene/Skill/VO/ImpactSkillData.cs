using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-26 10:24
/// </summary>
public class ImpactSkillData : BaseSkillData
{
    public Vector3 endPos;//终点
    public Vector3 originPos;//原点
    // public float lastImpactTime;//上次冲撞时间
    // public float impactCd;//冲撞cd
    public bool isImpactForward;//冲撞是否向前
    public float goSpeed;//向前速度(/1000)
    public float backSpeed;//向后速度(/1000)
    public float moveSpeed;//速度(/1000)

}