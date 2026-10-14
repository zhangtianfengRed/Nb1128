using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// RoundSkill 执行器：根据 SkillRef.type 解释并落地效果。
/// 当前实现：RoundSummonSolider（召唤指定兵种ID + 数量）。
/// </summary>
public static class RoundSkillExecutor
{
    /// <summary>
    /// 是否为“广告增益格”（卡牌 triggerType=Ad）。
    /// 注意：FightBgItemData.HasCard() 依赖 isOpenCard，而 isOpenCard 由 SetCardRef 维护。
    /// </summary>
    private static bool IsAdBuffCell(FightBgItemData cell)
    {
        if (cell == null) return false;
        if (!cell.HasCard()) return false;
        if (cell.cardRef == null) return false;
        return (ECardTriggerType)cell.cardRef.triggerType == ECardTriggerType.Ad;
    }

    /// <summary>
    /// 为“招募/召唤兵种”挑选落点：优先内部格，其次避开广告增益格。
    /// 选择策略（仅挑完全空格）：
    /// - 先挑非广告的内部格（非最外圈）
    /// - 再挑非广告格（含边角格兜底）
    /// - 若没有非广告空格，再退化允许广告格（避免招募失败）
    /// 内部格优先的原因：首队按数组顺序原本会命中 (0,0) 角格，而格内站位方案（如 3 人横排）
    /// 的点位几乎顶满整格宽，摆在边角时外侧士兵会落到格区边缘外/被基地等边缘物件遮挡，
    /// 表现为“队伍不成排”。
    /// </summary>
    private static FightBgItemData PickEmptyCellPreferNonAd(MapData mapData, ERoleCamp camp, SoliderRef soliderRef)
    {
        if (mapData == null || mapData.fightBgData == null || soliderRef == null) return null;

        List<FightBgItemData> itemDatas = camp == ERoleCamp.A ? mapData.fightBgData.itemDatasA : mapData.fightBgData.itemDatasB;
        if (itemDatas == null || itemDatas.Count == 0) return null;

        int cap = Mathf.Max(1, soliderRef.maxNum);
        CalcGridBounds(itemDatas, out int minX, out int maxX, out int minY, out int maxY);

        // pass0：非广告格 + 内部格
        for (int i = 0; i < itemDatas.Count; i++)
        {
            var cell = itemDatas[i];
            if (cell == null) continue;
            if (cell.camp != camp) continue;
            if (cell.roleDatas != null && cell.roleDatas.Count != 0) continue;
            if (IsAdBuffCell(cell)) continue;
            if (!IsInteriorCell(cell, minX, maxX, minY, maxY)) continue;

            if (cell.pointss == null || cell.pointss.Count < cap) continue;
            var layout = cell.pointss[cap - 1];
            if (layout == null || layout.Count < cap) continue;

            return cell;
        }

        // pass1：非广告格（含边角格兜底）
        for (int i = 0; i < itemDatas.Count; i++)
        {
            var cell = itemDatas[i];
            if (cell == null) continue;
            if (cell.camp != camp) continue;
            if (cell.roleDatas != null && cell.roleDatas.Count != 0) continue;
            if (IsAdBuffCell(cell)) continue;

            if (cell.pointss == null || cell.pointss.Count < cap) continue;
            var layout = cell.pointss[cap - 1];
            if (layout == null || layout.Count < cap) continue;

            return cell;
        }

        // pass2：允许广告格（兜底）
        for (int i = 0; i < itemDatas.Count; i++)
        {
            var cell = itemDatas[i];
            if (cell == null) continue;
            if (cell.camp != camp) continue;
            if (cell.roleDatas != null && cell.roleDatas.Count != 0) continue;

            if (cell.pointss == null || cell.pointss.Count < cap) continue;
            var layout = cell.pointss[cap - 1];
            if (layout == null || layout.Count < cap) continue;

            return cell;
        }

        return null;
    }

    /// <summary>
    /// 计算阵营格网的 XY 包围盒（用于判定内部格）。
    /// </summary>
    private static void CalcGridBounds(List<FightBgItemData> itemDatas, out int minX, out int maxX, out int minY, out int maxY)
    {
        minX = int.MaxValue;
        maxX = int.MinValue;
        minY = int.MaxValue;
        maxY = int.MinValue;
        if (itemDatas == null) return;

        for (int i = 0; i < itemDatas.Count; i++)
        {
            var cell = itemDatas[i];
            if (cell == null) continue;
            if (minX > cell.XY.x) minX = cell.XY.x;
            if (maxX < cell.XY.x) maxX = cell.XY.x;
            if (minY > cell.XY.y) minY = cell.XY.y;
            if (maxY < cell.XY.y) maxY = cell.XY.y;
        }
    }

    /// <summary>
    /// 是否内部格（非最外圈）。任一方向不足 3 格时不存在内部格，返回 false 走原有兜底。
    /// </summary>
    private static bool IsInteriorCell(FightBgItemData cell, int minX, int maxX, int minY, int maxY)
    {
        if (cell == null) return false;
        return cell.XY.x > minX && cell.XY.x < maxX && cell.XY.y > minY && cell.XY.y < maxY;
    }

    public static bool TryApply(MapData mapData, SkillRef skillRef, ERoleCamp camp, Vector3 fromPos, bool useAnim)
    {
        if (mapData == null || mapData.enemyData == null || skillRef == null) return false;

        if (skillRef.type == (int)ESkillType.RoundSummonSolider)
        {
            return ApplySummonSolider(mapData, skillRef, camp, fromPos, useAnim);
        }

        Debug.LogWarning($"[RoundSkillExecutor] Unsupported skill type={skillRef.type}, id={skillRef.id}");
        return false;
    }

    /// <summary>
    /// 召唤指定兵种：
    /// - para1: unitRefId（tb_unit_ref 的具体行 id，已包含等级/品质等）
    /// - para2: count（允许大于 6；落子规则见实现）
    /// </summary>
    private static bool ApplySummonSolider(MapData mapData, SkillRef skillRef, ERoleCamp camp, Vector3 fromPos, bool useAnim)
    {
        int unitRefId = skillRef.para1;
        // 允许召唤多个单位（例如 8 个）；为避免配置异常导致卡顿，做一个上限保护
        int count = Mathf.Max(0, skillRef.para2);
        if (count <= 0) return false;
        if (count > 60) count = 60;

        SoliderRef r = null;
        try { r = SoliderMgr.Instance.GetSoliderRef(unitRefId); } catch { }
        if (r == null)
        {
            Debug.LogWarning($"[RoundSkillExecutor] SummonSolider ref not found. unitRefId={unitRefId}");
            return false;
        }

        // 与“增益卡/默认出兵”一致的落子规则：
        // - 选一个空格子（FightBgMgr.GetCellItemData）并 SetRef
        // - 在该格子内按 maxNum 顺序填满（GetPoint 依赖 pointIndex++ 的顺序）
        // - 满了就换下一个空格子
        int summoned = 0;
        int capPerCell = Mathf.Max(1, r.maxNum);

        FightBgItemData bg = null;
        int guardPick = 0;
        System.Func<FightBgItemData> pickNewCell = () =>
        {
            // 避免异常配置/格子布局缺失导致死循环
            for (int attempt = 0; attempt < 50; attempt++)
            {
                // 关键修复：优先避开“广告增益格”，避免开局招募把兵落在 Ad buff tile 上，
                // 后续玩家挪动触发广告时出现遮罩卡死/微信服务异常导致体验极差。
                FightBgItemData cell = PickEmptyCellPreferNonAd(mapData, camp, r);
                if (cell == null) return null;

                cell.SetRef(r);

                // 空格子兜底：确保点位布局存在，避免 GetPoint 越界
                try
                {
                    if (cell.roleDatas != null && cell.roleDatas.Count == 0) cell.pointIndex = 0;
                    if (cell.pointss == null || cell.pointss.Count < capPerCell) continue;
                    var layout = cell.pointss[capPerCell - 1];
                    if (layout == null || layout.Count < capPerCell) continue;
                }
                catch { continue; }

                return cell;
            }
            return null;
        };

        for (int i = 0; i < count; i++)
        {
            if (bg == null || bg.IsFull())
            {
                if (guardPick++ > 100) break;
                bg = pickNewCell();
                if (bg == null) break;
            }

            SoliderData data = new SoliderData();
            data.SetRef(r);
            data.camp = camp;
            data.SetBgItemData(bg);
            if (useAnim)
            {
                data.isRoundSkillSummon = true;
                data.roundSkillFromPos = fromPos;
            }

            bg.AddRoleData(data);

            // 我方：立即生成单位；敌方：仅写数据
            if (camp == ERoleCamp.A && SoliderMgr.Instance != null)
            {
                SoliderMgr.Instance.OnAddSoliderData(data);
            }
            else
            {
                EnemyMgr.Instance.OnAddData(data);
            }
            summoned++;
        }

        return summoned > 0;
    }

    private static List<FightBgItemData> CollectCandidateCells(MapData mapData, ERoleCamp camp, SoliderRef soliderRef, bool onlyEmpty)
    {
        List<FightBgItemData> list = new List<FightBgItemData>(32);
        if (mapData == null || mapData.fightBgData == null || soliderRef == null) return list;

        List<FightBgItemData> itemDatas = camp == ERoleCamp.A ? mapData.fightBgData.itemDatasA : mapData.fightBgData.itemDatasB;
        if (itemDatas == null) return list;

        int cap = Mathf.Max(1, soliderRef.maxNum);
        foreach (var cell in itemDatas)
        {
            if (cell == null) continue;
            if (cell.camp != camp) continue;

            // onlyEmpty：必须完全空格子（roleDatas.Count==0）
            if (onlyEmpty && cell.roleDatas != null && cell.roleDatas.Count != 0) continue;

            int curr = cell.roleDatas != null ? cell.roleDatas.Count : 0;
            if (curr >= cap) continue;

            // pointss 是格子可容纳点位集合：确保该格子支持 cap 个单位的位置
            if (cell.pointss == null || cell.pointss.Count < cap) continue;
            var layout = cell.pointss[cap - 1];
            if (layout == null || layout.Count < cap) continue;

            list.Add(cell);
        }
        return list;
    }

    private static FightBgItemData PickAndRemoveRandom(List<FightBgItemData> list)
    {
        if (list == null || list.Count == 0) return null;
        int idx = Random.Range(0, list.Count);
        FightBgItemData pick = list[idx];
        list.RemoveAt(idx);
        return pick;
    }

    private static List<FightBgItemData> CollectSameUnitRefCells(MapData mapData, ERoleCamp camp, int unitRefId)
    {
        List<FightBgItemData> list = new List<FightBgItemData>(16);
        if (mapData == null || mapData.fightBgData == null) return list;

        List<FightBgItemData> itemDatas = camp == ERoleCamp.A ? mapData.fightBgData.itemDatasA : mapData.fightBgData.itemDatasB;
        if (itemDatas == null) return list;

        foreach (var cell in itemDatas)
        {
            if (cell == null) continue;
            if (cell.camp != camp) continue;
            if (cell.roleDatas == null || cell.roleDatas.Count == 0) continue; // 非空才算“同兵种格子”
            if (cell.soliderRef == null) continue;
            if (cell.soliderRef.id != unitRefId) continue; // 以 unitRefId 作为“同兵种”判定，避免混不同等级/品质
            if (cell.IsFull()) continue;

            int cap = Mathf.Max(1, cell.maxNum);
            // 确保点位布局存在
            if (cell.pointss == null || cell.pointss.Count < cap) continue;
            var layout = cell.pointss[cap - 1];
            if (layout == null || layout.Count < cap) continue;

            list.Add(cell);
        }
        return list;
    }
}

