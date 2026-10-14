using System.Collections.Generic;

/// <summary>
/// 宝石镶嵌运行时：socketMap soliderType → 槽位数组（uid，0 表示空），allInstances uid→typeId 全实例表。
/// </summary>
public class GemData : BaseData
{
    /// <summary>兵种槽位映射：soliderType → 槽位数组，每格存宝石实例 uid（0 表示空）。</summary>
    public Dictionary<int, int[]> socketMap;

    /// <summary>所有宝石实例（含散装+已装备）：uid → typeId。</summary>
    public Dictionary<int, int> allInstances;

    /// <summary>运行时 UID 计数器（与 GemVO.NextGemUid 同步，由 GemMgr 管理）。</summary>
    public int nextUid;

    public override void Init()
    {
        base.Init();
        this.socketMap = new Dictionary<int, int[]>();
        this.allInstances = new Dictionary<int, int>();
    }
}
