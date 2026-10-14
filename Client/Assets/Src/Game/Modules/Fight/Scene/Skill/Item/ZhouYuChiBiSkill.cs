using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 周瑜：烽火赤壁
/// 配置（tb_skill_ref.json）：
/// - para1: 燃烧BuffId（建议配置为“百分比最大生命燃烧”）
/// - para2: 火区域半径（/1000）
/// - para3: 区域持续时间(ms)
/// - para4: 区域刷新间隔(ms)（对区域内目标补上/刷新燃烧）
/// - para7: 区域特效资源（可空）
/// </summary>
public class ZhouYuChiBiSkill : BaseSkill
{
    private int burnBuffId;
    private float areaRadius = 1.2f;
    private float duration = 3f;
    private float refreshInterval = 0.5f;

    private float livingTime;
    private float tick;
    private GameObject effectObj;
    private Vector3 center;

    protected override void OnStart()
    {
        base.OnStart();
        if (data == null || data.fromTarget == null || data.Ref == null)
        {
            this.OnRemove();
            return;
        }
        burnBuffId = data.Ref.para1;
        if (data.Ref.para2 > 0) areaRadius = data.Ref.para2 / 1000f;
        if (data.Ref.para3 > 0) duration = data.Ref.para3 / 1000f;
        if (data.Ref.para4 > 0) refreshInterval = data.Ref.para4 / 1000f;

        center = data.target != null ? data.target.transform.position : data.targetPos;

        if (!string.IsNullOrEmpty(data.Ref.para7))
        {
            effectObj = UIMgr.Instance.ShowItem(data.Ref.para7, FightMgr.Instance.data.enemyData.sceneContainer);
            if (effectObj != null) effectObj.transform.position = center;
        }

        ApplyOnce();
    }

    public override void OnUpdate(float deltaTime)
    {
        livingTime += deltaTime;
        if (livingTime >= duration)
        {
            this.OnRemove();
            return;
        }
        tick += deltaTime;
        if (tick >= refreshInterval)
        {
            tick = 0;
            ApplyOnce();
        }
    }

    private void ApplyOnce()
    {
        if (burnBuffId == 0 || EnemyFindTarget.Instance == null) return;
        var from = data.fromTarget;
        // 对敌方阵营生效
        ERoleCamp enemyCamp = from.Camp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(enemyCamp, center, areaRadius * from.livingData.skillRangePer);
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving t = targets[i];
            if (t == null || t.State == EFightRoleState.Die) continue;
            BaseBuffData buffData = BuffMgr.Instance.GetBuffData(burnBuffId, t);
            buffData.sourceLiving = from;
            BuffMgr.Instance.OnAddBuff(buffData);
        }
    }

    public override void OnEnd()
    {
        if (effectObj != null) GameObject.Destroy(effectObj);
        base.OnEnd();
    }
}

