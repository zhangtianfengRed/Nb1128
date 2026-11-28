using UnityEngine;
/// <summary>
/// 弹道数据
/// 长工
/// 2023-08-18 11:21
/// </summary>
public class BulletData
{
    // public GameObject target;//目标
    public BaseLiving target;//目标
    public Vector3 hurtPos;//攻击点

    // public GameObject makers;//制造者
    public BaseLiving fromTarget;//来自放
    public int attackSerial;
    public bool isSecondary;
    public bool isBasicAttack;

    // public BarbetteData data;//伤害数据
    public ERoleCamp targetCamp;
    public Vector3 startPos;
    public string url;
    public string vfx = "";
    public EBulletType type;
    public float moveSpeed;
    public Vector3 movePos;

    public int sound;
    public int rotateSpeed;
    public float power;//力度
    // public int extraTarget;//额外攻击X个目标
    public int hitSound;
    public int buffId;
    public float sputterRange;
    public float sputterAttPer;

    /// <summary>
    /// 
    /// </summary>
    public void SetTarget(BaseLiving target)
    {
        this.target = target;
        this.targetCamp = target.Camp;
        this.hurtPos = target.transform.position;
    }
}
