using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// 宝石：配置走 ItemRef，数量走 PropMgr，镶嵌关系走 GemVO。
/// socketMap 槽位存宝石实例 uid（非 typeId），allInstances 存 uid→typeId 全实例表。
/// </summary>
public class GemMgr : BaseMgr<GemMgr>, IMgr
{
    public GemVO vo;
    public GemData data;

    private readonly Dictionary<int, ItemRef> gemRefById = new Dictionary<int, ItemRef>(64);
    private readonly Dictionary<int, List<ItemRef>> gemRefsByLevel = new Dictionary<int, List<ItemRef>>(16);
    private readonly Dictionary<int, List<ItemRef>> gemRefsByType = new Dictionary<int, List<ItemRef>>(16);
    private readonly Dictionary<int, int> maxGemSlotByType = new Dictionary<int, int>(32);

    public override void Init()
    {
        base.Init();
        this.vo = GameData.Instance.gemVO;
        this.data = new GemData();
        this.data.Init();
        this.BuildGemIndices();
        this.BuildMaxGemSlotByType();
    }

    public override void InitData()
    {
        base.InitData();
        this.LoadInstancesAndSockets();
    }

    // ───────────────────── 配置索引 ─────────────────────

    private void BuildGemIndices()
    {
        this.gemRefById.Clear();
        this.gemRefsByLevel.Clear();
        this.gemRefsByType.Clear();
        Dictionary<int, ItemRef> all = RefMgr.Instance.GetItemRefs();
        if (all == null)
        {
            return;
        }

        foreach (KeyValuePair<int, ItemRef> kv in all)
        {
            ItemRef r = kv.Value;
            if (r == null)
            {
                continue;
            }

            // 主判据：gemType>0。兼容配置漏填 gemType 但已写 gemLevel+affixId 的宝石行。
            bool isGemRow = r.gemType > 0 || (r.gemLevel > 0 && r.affixId > 0);
            if (!isGemRow)
            {
                continue;
            }

            this.gemRefById[kv.Key] = r;
            if (!this.gemRefsByLevel.TryGetValue(r.gemLevel, out List<ItemRef> byLv) || byLv == null)
            {
                byLv = new List<ItemRef>(8);
                this.gemRefsByLevel[r.gemLevel] = byLv;
            }

            byLv.Add(r);

            if (!this.gemRefsByType.TryGetValue(r.gemType, out List<ItemRef> byTy) || byTy == null)
            {
                byTy = new List<ItemRef>(8);
                this.gemRefsByType[r.gemType] = byTy;
            }

            byTy.Add(r);
        }
    }

    private void BuildMaxGemSlotByType()
    {
        this.maxGemSlotByType.Clear();
        Dictionary<int, SoliderRef> unitRefs = RefMgr.Instance.GetSoliderRefs();
        if (unitRefs == null)
        {
            return;
        }

        foreach (KeyValuePair<int, SoliderRef> kv in unitRefs)
        {
            SoliderRef r = kv.Value;
            // 与表注释及 GetGemSlotUnlockLevel（quality=1 阶梯）一致：槽位上限只读基础品质、等级 1。
            if (r == null || r.level != 1 || r.quality != 1)
            {
                continue;
            }

            this.maxGemSlotByType[r.soliderType] = Mathf.Max(0, r.maxGemSlot);
        }
    }

    // ───────────────────── 基础查询 ─────────────────────

    public bool IsGem(int itemId)
    {
        return itemId > 0 && this.gemRefById.ContainsKey(itemId);
    }

    public ItemRef GetGemRef(int typeId)
    {
        this.gemRefById.TryGetValue(typeId, out ItemRef r);
        return r;
    }

    /// <summary>通过宝石实例 uid 取 typeId（不存在时返回 0）。</summary>
    public int GetGemTypeId(int uid)
    {
        if (uid <= 0 || this.data == null || this.data.allInstances == null)
        {
            return 0;
        }

        this.data.allInstances.TryGetValue(uid, out int typeId);
        return typeId;
    }

    /// <summary>通过宝石实例 uid 取 ItemRef（等价于 GetGemRef(GetGemTypeId(uid))）。</summary>
    public ItemRef GetGemRefByUid(int uid)
    {
        return this.GetGemRef(this.GetGemTypeId(uid));
    }

    public int GetGemType(int typeId)
    {
        ItemRef r = this.GetGemRef(typeId);
        return r != null ? r.gemType : 0;
    }

    public int GetGemLevel(int typeId)
    {
        ItemRef r = this.GetGemRef(typeId);
        return r != null ? r.gemLevel : 0;
    }

    public int GetGemAffixId(int typeId)
    {
        ItemRef r = this.GetGemRef(typeId);
        return r != null ? r.affixId : 0;
    }

    // ───────────────────── 实例管理 ─────────────────────

    /// <summary>分配新 uid（自增，不持久化，调用方负责后续 SaveGemSockets）。</summary>
    private int AllocateUid()
    {
        if (this.data.nextUid < 1)
        {
            this.data.nextUid = 1;
        }

        return this.data.nextUid++;
    }

    /// <summary>创建宝石实例（uid→typeId 写入 allInstances，不触发保存）。</summary>
    private int CreateGemInstanceNoSave(int typeId)
    {
        int uid = this.AllocateUid();
        this.data.allInstances[uid] = typeId;
        return uid;
    }

    /// <summary>创建宝石实例并立即保存。</summary>
    public int CreateGemInstance(int typeId)
    {
        int uid = this.CreateGemInstanceNoSave(typeId);
        this.SaveGemSockets();
        return uid;
    }

    /// <summary>从散装（非槽内）实例中移除 count 颗 typeId 的实例（不触发保存）。</summary>
    private void RemoveLooseUidsNoSave(int typeId, int count)
    {
        if (count <= 0 || this.data.allInstances == null)
        {
            return;
        }

        HashSet<int> socketedUids = this.BuildSocketedUidSet();
        int removed = 0;
        List<int> toRemove = new List<int>(count);
        foreach (KeyValuePair<int, int> kv in this.data.allInstances)
        {
            if (removed >= count)
            {
                break;
            }

            if (kv.Value == typeId && !socketedUids.Contains(kv.Key))
            {
                toRemove.Add(kv.Key);
                removed++;
            }
        }

        for (int i = 0; i < toRemove.Count; i++)
        {
            this.data.allInstances.Remove(toRemove[i]);
        }
    }

    /// <summary>构建当前所有已装备槽内 uid 集合（辅助查询）。</summary>
    private HashSet<int> BuildSocketedUidSet()
    {
        HashSet<int> set = new HashSet<int>();
        if (this.data.socketMap == null)
        {
            return set;
        }

        foreach (KeyValuePair<int, int[]> kv in this.data.socketMap)
        {
            int[] arr = kv.Value;
            if (arr == null)
            {
                continue;
            }

            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] > 0)
                {
                    set.Add(arr[i]);
                }
            }
        }

        return set;
    }

    /// <summary>
    /// 确保 allInstances 中散装实例数与 itemDic 一致（处理服务端发货、合成等绕过 GemMgr 的路径）。
    /// </summary>
    private void EnsureInstancesInSync()
    {
        if (PropMgr.Instance == null || PropMgr.Instance.data == null || PropMgr.Instance.data.itemDic == null)
        {
            return;
        }

        HashSet<int> socketedUids = this.BuildSocketedUidSet();

        // 统计当前散装 uid 数量（按 typeId）
        Dictionary<int, List<int>> looseByType = new Dictionary<int, List<int>>();
        foreach (KeyValuePair<int, int> kv in this.data.allInstances)
        {
            if (socketedUids.Contains(kv.Key))
            {
                continue;
            }

            if (!looseByType.TryGetValue(kv.Value, out List<int> list))
            {
                list = new List<int>(4);
                looseByType[kv.Value] = list;
            }

            list.Add(kv.Key);
        }

        bool changed = false;

        // 与 itemDic 对齐
        foreach (KeyValuePair<int, int> kv in PropMgr.Instance.data.itemDic)
        {
            int typeId = kv.Key;
            if (!this.IsGem(typeId))
            {
                continue;
            }

            int expected = Mathf.Max(0, kv.Value);
            looseByType.TryGetValue(typeId, out List<int> existing);
            int current = existing != null ? existing.Count : 0;

            if (current == expected)
            {
                continue;
            }

            if (current < expected)
            {
                for (int i = 0; i < expected - current; i++)
                {
                    this.CreateGemInstanceNoSave(typeId);
                }
            }
            else
            {
                // 多余的散装实例移除
                int excess = current - expected;
                for (int i = 0; i < excess; i++)
                {
                    this.data.allInstances.Remove(existing[existing.Count - 1 - i]);
                }
            }

            changed = true;
        }

        // 移除 itemDic 中已不存在（或数量为 0）的散装宝石实例
        foreach (KeyValuePair<int, List<int>> kv in looseByType)
        {
            if (PropMgr.Instance.data.itemDic.TryGetValue(kv.Key, out int num) && num > 0)
            {
                continue;
            }

            foreach (int uid in kv.Value)
            {
                this.data.allInstances.Remove(uid);
            }

            changed = true;
        }

        if (changed)
        {
            this.SaveGemSockets();
        }
    }

    // ───────────────────── 装备状态查询 ─────────────────────

    /// <summary>
    /// 指定 uid 是否已镶嵌（0 或 1）。uid 唯一，槽内找到即返回 1。
    /// </summary>
    public int CountSocketedInstances(int gemUid)
    {
        if (gemUid <= 0 || this.data == null || this.data.socketMap == null)
        {
            return 0;
        }

        foreach (KeyValuePair<int, int[]> kv in this.data.socketMap)
        {
            int[] arr = kv.Value;
            if (arr == null)
            {
                continue;
            }

            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == gemUid)
                {
                    return 1;
                }
            }
        }

        return 0;
    }

    /// <summary>
    /// 散装宝石列表排序（针对 uid）：等级高 → 宝石类型 id 小 → typeId 小 → uid 小。
    /// （散装列表中每颗均未装备，无需按「已装备数」排序）
    /// </summary>
    private int CompareUidsForLooseUiList(int uidA, int uidB)
    {
        int ta = this.GetGemTypeId(uidA);
        int tb = this.GetGemTypeId(uidB);

        int c = this.GetGemLevel(tb).CompareTo(this.GetGemLevel(ta));
        if (c != 0)
        {
            return c;
        }

        c = this.GetGemType(ta).CompareTo(this.GetGemType(tb));
        if (c != 0)
        {
            return c;
        }

        c = ta.CompareTo(tb);
        if (c != 0)
        {
            return c;
        }

        return uidA.CompareTo(uidB);
    }

    /// <summary>
    /// 保留供外部兼容（合成排序等按 typeId 比较）。
    /// </summary>
    public int CompareGemsForLooseUiList(int typeIdA, int typeIdB)
    {
        int c = this.GetGemLevel(typeIdB).CompareTo(this.GetGemLevel(typeIdA));
        if (c != 0)
        {
            return c;
        }

        c = this.GetGemType(typeIdA).CompareTo(this.GetGemType(typeIdB));
        if (c != 0)
        {
            return c;
        }

        return typeIdA.CompareTo(typeIdB);
    }

    /// <summary>
    /// 若该 uid 已镶嵌，返回「{兵种名}已装备」；否则返回空串。
    /// uid 全局唯一，至多出现在一个槽位。
    /// </summary>
    public string BuildGemSocketedStatusText(int gemUid)
    {
        if (gemUid <= 0 || this.data == null || this.data.socketMap == null)
        {
            return string.Empty;
        }

        foreach (KeyValuePair<int, int[]> kv in this.data.socketMap)
        {
            int[] arr = kv.Value;
            if (arr == null)
            {
                continue;
            }

            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != gemUid)
                {
                    continue;
                }

                string name = this.GetSoliderTypeDisplayName(kv.Key);
                return !string.IsNullOrEmpty(name) ? name + "已装备" : "已装备";
            }
        }

        return string.Empty;
    }

    private string GetSoliderTypeDisplayName(int soliderType)
    {
        if (RefMgr.Instance == null)
        {
            return string.Empty;
        }

        Dictionary<int, SoliderRef> all = RefMgr.Instance.GetSoliderRefs();
        if (all == null)
        {
            return string.Empty;
        }

        foreach (KeyValuePair<int, SoliderRef> kv in all)
        {
            SoliderRef r = kv.Value;
            if (r != null && r.soliderType == soliderType && r.quality == 1 && r.level == 1 && !string.IsNullOrEmpty(r.name))
            {
                return r.name;
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 散装宝石列表：先同步实例，再返回所有未装备的 uid（一 uid 一格）。
    /// </summary>
    public List<int> BuildSortedLooseGemInstanceIds()
    {
        this.EnsureInstancesInSync();

        HashSet<int> socketedUids = this.BuildSocketedUidSet();
        List<int> loose = new List<int>(32);

        foreach (KeyValuePair<int, int> kv in this.data.allInstances)
        {
            if (!socketedUids.Contains(kv.Key))
            {
                loose.Add(kv.Key);
            }
        }

        loose.Sort(this.CompareUidsForLooseUiList);
        return loose;
    }

    // ───────────────────── 槽位查询 ─────────────────────

    public List<ItemRef> GetGemsByLevel(int level)
    {
        if (!this.gemRefsByLevel.TryGetValue(level, out List<ItemRef> list) || list == null)
        {
            return new List<ItemRef>();
        }

        return new List<ItemRef>(list);
    }

    public static void NormalizeGemUnpackLevelRange(int levelEndpointA, int levelEndpointB, out int minLevel, out int maxLevel)
    {
        int a = levelEndpointA;
        int b = levelEndpointB;
        if (a > b)
        {
            int t = a;
            a = b;
            b = t;
        }

        minLevel = a;
        maxLevel = b;
    }

    public List<int> GetGemItemIdsInLevelRange(int minLevel, int maxLevel)
    {
        NormalizeGemUnpackLevelRange(minLevel, maxLevel, out int lo, out int hi);
        List<int> pool = new List<int>(16);
        for (int lv = lo; lv <= hi; lv++)
        {
            if (!this.gemRefsByLevel.TryGetValue(lv, out List<ItemRef> list) || list == null)
            {
                continue;
            }

            for (int i = 0; i < list.Count; i++)
            {
                ItemRef r = list[i];
                if (r != null && r.id > 0)
                {
                    pool.Add(r.id);
                }
            }
        }

        return pool;
    }

    public List<ItemRef> GetGemsByType(int gemType)
    {
        if (!this.gemRefsByType.TryGetValue(gemType, out List<ItemRef> list) || list == null)
        {
            return new List<ItemRef>();
        }

        return new List<ItemRef>(list);
    }

    public int GetMaxGemSlot(int soliderType)
    {
        if (this.maxGemSlotByType.TryGetValue(soliderType, out int max))
        {
            return Mathf.Max(0, max);
        }

        return 0;
    }

    public int GetUnlockedGemSlot(int soliderType)
    {
        if (SoliderMgr.Instance == null)
        {
            return 0;
        }

        SoliderRef r = SoliderMgr.Instance.GetCurrSoliderRefByType(soliderType);
        if (r == null)
        {
            return 0;
        }

        int cap = this.GetMaxGemSlot(soliderType);
        int fromRef = Mathf.Max(0, r.unlockGemSlot);
        if (fromRef == 0 && cap > 0)
        {
            return cap;
        }

        return Mathf.Clamp(fromRef, 0, cap);
    }

    public int GetUnlockedGemSlotCountForRef(int soliderType, SoliderRef r)
    {
        int cap = this.GetMaxGemSlot(soliderType);
        if (r == null)
        {
            return 0;
        }

        int fromRef = Mathf.Max(0, r.unlockGemSlot);
        if (fromRef == 0 && cap > 0)
        {
            return cap;
        }

        return Mathf.Clamp(fromRef, 0, cap);
    }

    public int GetGemSlotUnlockLevel(int soliderType, int slotIndex)
    {
        if (slotIndex < 0 || SoliderMgr.Instance == null)
        {
            return 0;
        }

        int cap = this.GetMaxGemSlot(soliderType);
        if (slotIndex >= cap)
        {
            return 0;
        }

        Dictionary<int, Dictionary<int, Dictionary<int, SoliderRef>>> root = SoliderMgr.Instance.soliderRefsByTypeQualityLv;
        if (root == null || !root.TryGetValue(soliderType, out Dictionary<int, Dictionary<int, SoliderRef>> qMap) || qMap == null)
        {
            return 0;
        }

        if (!qMap.TryGetValue(1, out Dictionary<int, SoliderRef> lvMap) || lvMap == null || lvMap.Count == 0)
        {
            return 0;
        }

        List<int> levels = new List<int>(lvMap.Keys);
        levels.Sort();
        for (int i = 0; i < levels.Count; i++)
        {
            int lv = levels[i];
            if (!lvMap.TryGetValue(lv, out SoliderRef r) || r == null)
            {
                continue;
            }

            int n = this.GetUnlockedGemSlotCountForRef(soliderType, r);
            if (n > slotIndex)
            {
                return lv;
            }
        }

        return 0;
    }

    /// <summary>
    /// 已镶嵌宝石 typeId 列表（向后兼容，供 AffixMgr 等使用）。
    /// </summary>
    public List<int> GetSocketedGems(int soliderType)
    {
        this.EnsureSlotsShape(soliderType);
        this.TrimOverflowSocketedGems(soliderType);

        List<int> list = new List<int>(8);
        if (!this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null)
        {
            return list;
        }

        int unlocked = this.GetUnlockedGemSlot(soliderType);
        for (int i = 0; i < arr.Length && i < unlocked; i++)
        {
            if (arr[i] > 0)
            {
                int typeId = this.GetGemTypeId(arr[i]);
                if (typeId > 0)
                {
                    list.Add(typeId);
                }
            }
        }

        return list;
    }

    // ───────────────────── 镶嵌操作 ─────────────────────

    /// <summary>判断 uid 是否可镶嵌到目标槽（槽空 + 背包中有对应 typeId）。</summary>
    public bool CanSocket(int soliderType, int slotIndex, int gemUid)
    {
        int typeId = this.GetGemTypeId(gemUid);
        if (typeId <= 0 || PropMgr.Instance == null || !PropMgr.Instance.HasItem(typeId, 1))
        {
            return false;
        }

        int unlocked = this.GetUnlockedGemSlot(soliderType);
        int max = this.GetMaxGemSlot(soliderType);
        if (slotIndex < 0 || slotIndex >= unlocked || slotIndex >= max)
        {
            return false;
        }

        this.EnsureSlotsShape(soliderType);
        if (!this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null || slotIndex >= arr.Length)
        {
            return false;
        }

        return arr[slotIndex] == 0;
    }

    /// <summary>将散装宝石 uid 镶嵌到指定槽位。</summary>
    public void Socket(int soliderType, int slotIndex, int gemUid)
    {
        if (!this.CanSocket(soliderType, slotIndex, gemUid))
        {
            return;
        }

        int typeId = this.GetGemTypeId(gemUid);
        PropMgr.Instance.OnChangeItemNum(typeId, -1);
        this.data.socketMap[soliderType][slotIndex] = gemUid;
        this.SaveGemSockets();
    }

    public void Unsocket(int soliderType, int slotIndex)
    {
        this.EnsureSlotsShape(soliderType);
        if (!this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null)
        {
            return;
        }

        if (slotIndex < 0 || slotIndex >= arr.Length)
        {
            return;
        }

        int uid = arr[slotIndex];
        if (uid <= 0 || PropMgr.Instance == null)
        {
            return;
        }

        int typeId = this.GetGemTypeId(uid);
        arr[slotIndex] = 0;
        if (typeId > 0)
        {
            PropMgr.Instance.OnChangeItemNum(typeId, 1);
        }

        this.SaveGemSockets();
    }

    /// <summary>读取槽位中宝石的 typeId（向后兼容 AffixMgr / MainSoliderInfoView）。</summary>
    public int GetSocketGemId(int soliderType, int slotIndex)
    {
        this.EnsureSlotsShape(soliderType);
        this.TrimOverflowSocketedGems(soliderType);
        if (!this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null)
        {
            return 0;
        }

        if (slotIndex < 0 || slotIndex >= arr.Length)
        {
            return 0;
        }

        int uid = arr[slotIndex];
        return uid > 0 ? this.GetGemTypeId(uid) : 0;
    }

    /// <summary>读取槽位中宝石的 uid（选择/替换逻辑使用）。</summary>
    public int GetSocketGemUid(int soliderType, int slotIndex)
    {
        this.EnsureSlotsShape(soliderType);
        if (!this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null)
        {
            return 0;
        }

        if (slotIndex < 0 || slotIndex >= arr.Length)
        {
            return 0;
        }

        return arr[slotIndex];
    }

    /// <summary>若 uid 已镶嵌于任意槽，返回 true 及坐标。</summary>
    public bool TryGetSocketSlot(int gemUid, out int soliderType, out int slotIndex)
    {
        return this.FindSocketSlot(gemUid, out soliderType, out slotIndex);
    }

    private bool FindSocketSlot(int gemUid, out int soliderType, out int slotIndex)
    {
        soliderType = 0;
        slotIndex = 0;
        if (this.data.socketMap == null)
        {
            return false;
        }

        foreach (KeyValuePair<int, int[]> kv in this.data.socketMap)
        {
            int[] arr = kv.Value;
            if (arr == null)
            {
                continue;
            }

            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == gemUid)
                {
                    soliderType = kv.Key;
                    slotIndex = i;
                    return true;
                }
            }
        }

        return false;
    }

    private void EnsureSlotsShape(int soliderType)
    {
        int max = Mathf.Max(0, this.GetMaxGemSlot(soliderType));
        if (max <= 0)
        {
            if (!this.data.socketMap.ContainsKey(soliderType))
            {
                this.data.socketMap[soliderType] = System.Array.Empty<int>();
            }

            return;
        }

        if (!this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null || arr.Length != max)
        {
            int[] next = new int[max];
            if (arr != null)
            {
                int copy = Mathf.Min(arr.Length, max);
                for (int i = 0; i < copy; i++)
                {
                    next[i] = arr[i];
                }
            }

            this.data.socketMap[soliderType] = next;
        }
    }

    private void TrimOverflowSocketedGems(int soliderType)
    {
        if (PropMgr.Instance == null || !this.data.socketMap.TryGetValue(soliderType, out int[] arr) || arr == null)
        {
            return;
        }

        int max = this.GetMaxGemSlot(soliderType);
        int unlocked = this.GetUnlockedGemSlot(soliderType);
        bool changed = false;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] <= 0)
            {
                continue;
            }

            if (i >= max || i >= unlocked)
            {
                int uid = arr[i];
                int typeId = this.GetGemTypeId(uid);
                arr[i] = 0;
                if (typeId > 0)
                {
                    PropMgr.Instance.OnChangeItemNum(typeId, 1);
                }

                changed = true;
            }
        }

        if (changed)
        {
            this.SaveGemSockets();
        }
    }

    // ───────────────────── 合成 ─────────────────────

    public bool CanSynthesize(int gemItemId)
    {
        if (!this.IsGem(gemItemId) || PropMgr.Instance == null || !PropMgr.Instance.HasItem(gemItemId, 3))
        {
            return false;
        }

        int lv = this.GetGemLevel(gemItemId);
        if (!this.gemRefsByLevel.TryGetValue(lv + 1, out List<ItemRef> next) || next == null || next.Count == 0)
        {
            return false;
        }

        return true;
    }

    /// <summary>三合一升级；返回产出宝石道具 ID（typeId），失败为 0。</summary>
    public int Synthesize(int gemItemId)
    {
        if (!this.CanSynthesize(gemItemId))
        {
            return 0;
        }

        int lv = this.GetGemLevel(gemItemId);
        List<ItemRef> next = this.gemRefsByLevel[lv + 1];
        ItemRef pick = next[Random.Range(0, next.Count)];
        if (pick == null)
        {
            return 0;
        }

        // 消耗 3 颗散装实例
        this.RemoveLooseUidsNoSave(gemItemId, 3);
        PropMgr.Instance.OnChangeItemNum(gemItemId, -3);

        // 产出 1 颗新实例
        this.CreateGemInstanceNoSave(pick.id);
        PropMgr.Instance.OnChangeItemNum(pick.id, 1);

        this.SaveGemSockets();
        TencentAdsMgr.Instance.TrackGemCompose();
        return pick.id;
    }

    // ───────────────────── 洗炼 ─────────────────────

    /// <summary>单次洗炼消耗的洗练石数量（配置 ≤0 时按 1）。</summary>
    public int GetWashStoneCost(int targetGemTypeId)
    {
        ItemRef r = this.GetGemRef(targetGemTypeId);
        int c = r != null ? r.washConsumeWashStone : 0;
        return c > 0 ? c : 1;
    }

    /// <summary>散装宝石 uid 是否存在于背包且未镶嵌。</summary>
    public bool IsLooseGemUid(int gemUid)
    {
        if (gemUid <= 0 || this.data == null || this.data.allInstances == null)
        {
            return false;
        }

        if (!this.data.allInstances.ContainsKey(gemUid))
        {
            return false;
        }

        return !this.BuildSocketedUidSet().Contains(gemUid);
    }

    /// <summary>仅校验洗炼规则（洗练石、词缀池）；不校验具体 uid。</summary>
    public bool CanWash(int targetGemTypeId, int washStoneId)
    {
        if (PropMgr.Instance == null || washStoneId <= 0)
        {
            return false;
        }

        if (!this.IsGem(targetGemTypeId))
        {
            return false;
        }

        int stoneCost = this.GetWashStoneCost(targetGemTypeId);
        if (!PropMgr.Instance.HasItem(washStoneId, stoneCost))
        {
            return false;
        }

        int level = this.GetGemLevel(targetGemTypeId);
        List<ItemRef> pool = this.BuildWashPool(level, targetGemTypeId);
        return pool != null && pool.Count > 0;
    }

    /// <summary>
    /// 洗炼：仅消耗洗练石与目标散装实例，得到同级随机另一类型宝石。
    /// 返回结果 typeId；resultGemUid 为新实例 uid（用于「保留」时精确回滚）。
    /// </summary>
    public int WashLooseGem(int gemUid, int washStoneId, out int resultGemUid)
    {
        resultGemUid = 0;
        if (PropMgr.Instance == null || !this.IsLooseGemUid(gemUid))
        {
            return 0;
        }

        int targetGemTypeId = this.GetGemTypeId(gemUid);
        if (!this.CanWash(targetGemTypeId, washStoneId))
        {
            return 0;
        }

        int level = this.GetGemLevel(targetGemTypeId);
        List<ItemRef> pool = this.BuildWashPool(level, targetGemTypeId);
        if (pool == null || pool.Count == 0)
        {
            return 0;
        }

        ItemRef pick = pool[Random.Range(0, pool.Count)];
        if (pick == null)
        {
            return 0;
        }

        int stoneCost = this.GetWashStoneCost(targetGemTypeId);
        PropMgr.Instance.OnChangeItemNum(washStoneId, -stoneCost);

        this.data.allInstances.Remove(gemUid);
        PropMgr.Instance.OnChangeItemNum(targetGemTypeId, -1);

        resultGemUid = this.CreateGemInstanceNoSave(pick.id);
        PropMgr.Instance.OnChangeItemNum(pick.id, 1);

        this.SaveGemSockets();
        return pick.id;
    }

    // ───────────────────── 分解 ─────────────────────

    public bool CanDecomposeLooseGem(int gemUid)
    {
        if (!this.IsLooseGemUid(gemUid))
        {
            return false;
        }

        int typeId = this.GetGemTypeId(gemUid);
        return this.IsGem(typeId);
    }

    /// <summary>分解散装宝石实例；获得洗练石数量由 ItemRef.decomposeWashStone 决定（≤0 则无返还但仍销毁宝石）。</summary>
    public int DecomposeLooseGem(int gemUid, int washStoneItemId)
    {
        if (PropMgr.Instance == null || washStoneItemId <= 0 || !this.CanDecomposeLooseGem(gemUid))
        {
            return 0;
        }

        int typeId = this.GetGemTypeId(gemUid);
        ItemRef r = this.GetGemRef(typeId);
        int gain = r != null ? r.decomposeWashStone : 0;
        if (gain < 0)
        {
            gain = 0;
        }

        this.data.allInstances.Remove(gemUid);
        PropMgr.Instance.OnChangeItemNum(typeId, -1);
        if (gain > 0)
        {
            PropMgr.Instance.OnChangeItemNum(washStoneItemId, gain);
        }

        this.SaveGemSockets();
        TencentAdsMgr.Instance.TrackGemDecompose();
        return gain;
    }

    /// <summary>同级可洗炼候选：排除当前道具 id 自身（可洗成同 gemType 下其它词缀/其它条目）。按 gemType 整类排除会导致同级仅一类宝石时池为空、按钮永久置灰。</summary>
    private List<ItemRef> BuildWashPool(int level, int excludeItemTypeId)
    {
        if (!this.gemRefsByLevel.TryGetValue(level, out List<ItemRef> list) || list == null)
        {
            return null;
        }

        List<ItemRef> pool = new List<ItemRef>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            ItemRef r = list[i];
            if (r == null)
            {
                continue;
            }

            if (excludeItemTypeId > 0 && r.id == excludeItemTypeId)
            {
                continue;
            }

            pool.Add(r);
        }

        return pool;
    }

    /// <summary>
    /// 洗炼结果「保留」：副材料与洗炼券已消耗不返还；仅将主目标从结果宝石恢复为洗炼前宝石。
    /// 参数均为 typeId（向后兼容 GemWashView）。
    /// </summary>
    public void RevertWashKeepPrimary(int originalTargetGemId, int resultGemId, bool targetWasInSocket, int sockType, int sockIndex)
    {
        if (PropMgr.Instance == null || originalTargetGemId <= 0 || resultGemId <= 0)
        {
            return;
        }

        if (targetWasInSocket)
        {
            // 槽内 uid 的 typeId 应为 resultGemId；找到该槽，销毁结果 uid，创建原始 uid 放入槽。
            this.EnsureSlotsShape(sockType);
            if (this.data.socketMap.TryGetValue(sockType, out int[] arr) && arr != null && sockIndex >= 0 && sockIndex < arr.Length)
            {
                int slotUid = arr[sockIndex];
                if (slotUid > 0 && this.GetGemTypeId(slotUid) == resultGemId)
                {
                    this.data.allInstances.Remove(slotUid);
                    int newUid = this.AllocateUid();
                    this.data.allInstances[newUid] = originalTargetGemId;
                    arr[sockIndex] = newUid;
                    this.SaveGemSockets();
                }
            }
        }
        else
        {
            // 从背包移除结果宝石，恢复原宝石
            if (PropMgr.Instance.HasItem(resultGemId, 1))
            {
                this.RemoveLooseUidsNoSave(resultGemId, 1);
                PropMgr.Instance.OnChangeItemNum(resultGemId, -1);
            }

            this.CreateGemInstanceNoSave(originalTargetGemId);
            PropMgr.Instance.OnChangeItemNum(originalTargetGemId, 1);
            this.SaveGemSockets();
        }
    }

    /// <summary>
    /// 散装洗炼「保留」：按结果实例 uid 精确移除，再恢复原始 typeId 实例（避免多颗同 type 时误删）。
    /// 洗练石不返还。
    /// </summary>
    public void RevertWashKeepPrimaryLoose(int originalTargetGemId, int resultGemUid)
    {
        if (PropMgr.Instance == null || originalTargetGemId <= 0 || resultGemUid <= 0 || this.data == null || this.data.allInstances == null)
        {
            return;
        }

        if (!this.data.allInstances.TryGetValue(resultGemUid, out int resultTypeId))
        {
            return;
        }

        this.data.allInstances.Remove(resultGemUid);
        PropMgr.Instance.OnChangeItemNum(resultTypeId, -1);

        this.CreateGemInstanceNoSave(originalTargetGemId);
        PropMgr.Instance.OnChangeItemNum(originalTargetGemId, 1);
        this.SaveGemSockets();
    }

    // ───────────────────── 一键合成 ─────────────────────

    public void SynthesizeAllPossibleInBag()
    {
        if (PropMgr.Instance == null || PropMgr.Instance.data == null || PropMgr.Instance.data.itemDic == null)
        {
            return;
        }

        bool changed = true;
        int guard = 0;
        while (changed && guard++ < 512)
        {
            changed = false;
            List<int> keys = new List<int>(PropMgr.Instance.data.itemDic.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                int id = keys[i];
                if (this.CanSynthesize(id))
                {
                    this.Synthesize(id);
                    changed = true;
                }
            }
        }
    }

    // ───────────────────── 持久化 ─────────────────────

    private void LoadInstancesAndSockets()
    {
        // 1. 解析实例表
        bool isOldSave = string.IsNullOrEmpty(this.vo != null ? this.vo.GemInstancesStr : null);
        this.ParseGemInstancesStr(this.vo != null ? this.vo.GemInstancesStr : "");

        // 2. 解析槽位
        this.ParseGemSocketStr(this.vo != null ? this.vo.GemSocketStr : "", isOldSave);

        // 3. 旧存档：槽内已有值为 typeId，迁移为 uid
        if (isOldSave)
        {
            this.MigrateSocketsToUid();
        }
    }

    private void ParseGemInstancesStr(string raw)
    {
        this.data.allInstances.Clear();
        int maxUid = 0;

        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                if (string.IsNullOrEmpty(p))
                {
                    continue;
                }

                int colon = p.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                if (!int.TryParse(p.Substring(0, colon), out int uid) || uid <= 0)
                {
                    continue;
                }

                if (!int.TryParse(p.Substring(colon + 1), out int typeId) || typeId <= 0)
                {
                    continue;
                }

                this.data.allInstances[uid] = typeId;
                if (uid > maxUid)
                {
                    maxUid = uid;
                }
            }
        }

        // nextUid 取 vo 存储值与实际最大 uid+1 的较大者，防止碰撞
        int storedNext = this.vo != null ? this.vo.NextGemUid : 1;
        this.data.nextUid = Mathf.Max(storedNext, maxUid + 1);
        if (this.data.nextUid < 1)
        {
            this.data.nextUid = 1;
        }
    }

    private void ParseGemSocketStr(string raw, bool valuesAreTypeIds = false)
    {
        this.data.socketMap.Clear();
        if (string.IsNullOrEmpty(raw))
        {
            return;
        }

        string[] units = raw.Split(';');
        for (int u = 0; u < units.Length; u++)
        {
            string seg = units[u];
            if (string.IsNullOrEmpty(seg))
            {
                continue;
            }

            int colon = seg.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            if (!int.TryParse(seg.Substring(0, colon), out int st))
            {
                continue;
            }

            string rest = seg.Substring(colon + 1);
            if (string.IsNullOrEmpty(rest))
            {
                continue;
            }

            string[] partsArr = rest.Split(',');
            int[] slots = new int[partsArr.Length];
            for (int i = 0; i < partsArr.Length; i++)
            {
                int.TryParse(partsArr[i], out slots[i]);
            }

            this.data.socketMap[st] = slots;
        }
    }

    /// <summary>
    /// 旧存档迁移：socketMap 槽内值为 typeId，为每个非零槽分配 uid 并更新 allInstances。
    /// 散装实例在 EnsureInstancesInSync 时懒加载。
    /// </summary>
    private void MigrateSocketsToUid()
    {
        bool changed = false;
        foreach (KeyValuePair<int, int[]> kv in this.data.socketMap)
        {
            int[] arr = kv.Value;
            if (arr == null)
            {
                continue;
            }

            for (int i = 0; i < arr.Length; i++)
            {
                int val = arr[i];
                if (val <= 0)
                {
                    continue;
                }

                // val 是 typeId（旧格式），分配 uid
                int uid = this.AllocateUid();
                this.data.allInstances[uid] = val;
                arr[i] = uid;
                changed = true;
            }
        }

        if (changed)
        {
            this.SaveGemSockets();
        }
    }

    private void SaveGemSockets()
    {
        if (this.vo == null)
        {
            return;
        }

        // 序列化 socketMap（槽内存 uid）
        StringBuilder socketSb = new StringBuilder(128);
        foreach (KeyValuePair<int, int[]> kv in this.data.socketMap)
        {
            int[] arr = kv.Value;
            if (arr == null || arr.Length == 0)
            {
                continue;
            }

            if (socketSb.Length > 0)
            {
                socketSb.Append(';');
            }

            socketSb.Append(kv.Key);
            socketSb.Append(':');
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0)
                {
                    socketSb.Append(',');
                }

                socketSb.Append(arr[i]);
            }
        }

        // 序列化 allInstances（uid:typeId,…）
        StringBuilder instSb = new StringBuilder(256);
        foreach (KeyValuePair<int, int> kv in this.data.allInstances)
        {
            if (instSb.Length > 0)
            {
                instSb.Append(',');
            }

            instSb.Append(kv.Key);
            instSb.Append(':');
            instSb.Append(kv.Value);
        }

        this.vo.SaveAll(socketSb.ToString(), instSb.ToString(), this.data.nextUid);
    }
}
