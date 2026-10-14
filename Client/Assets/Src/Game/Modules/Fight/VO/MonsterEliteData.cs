using UnityEngine;

/// <summary>
/// 精英怪物
/// 长工
/// 2023-10-31 20:13
/// </summary>
public class MonsterEliteData : MonsterData
{
    public override void SetRef(SoliderRef Ref)
    {
        base.SetRef(Ref);
        int bl = 3;
        this.hp = Mathf.CeilToInt(this.hp * bl);
        this.att = Mathf.CeilToInt(this.att * bl);
        this.HitDamage = Mathf.CeilToInt(this.HitDamage * bl);
        this.bodySize = 1.5f;
        // this.initColor = new Color(0xFF,0x02,0x02);
        this.initColor = new Color(1f, 0.01f, 0.01f);

        this.livingType = ELivingType.Elite;

        Debug.Log("精英怪" + this.initColor);
    }
    public override void SetMultiple(float val)
    {
        // this.hp = Mathf.FloorToInt(val * this.hp);
        // this.att = Mathf.FloorToInt(val * this.att);
        base.SetMultiple(val);

    }
}