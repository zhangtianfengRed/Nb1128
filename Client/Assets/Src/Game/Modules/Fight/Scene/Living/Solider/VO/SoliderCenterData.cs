using System.Collections.Generic;
using Unity.VisualScripting;

/// <summary>
/// 
/// 长工
/// 2025-05-15 10:01
/// </summary>
public class SoliderCenterData : BaseData
{
    //
    // public Dictionary<int, int> soliderLvs;
    //
    // public int currHomeBaseLv;
    // public HomeBaseRef homeBaseRef;
    // public Dictionary<int, List<SoliderRef>> soliderUnlockLvs;
    //
    public MainHomeBaseData homeBaseData;
    public Dictionary<int, MainSoliderItemData> itemDatas;
    public List<int> candidateSoliderTypes;
    //
    public override void Init()
    {
        base.Init();
        // this.soliderLvs = new Dictionary<int, int>();
        // this.soliderUnlockLvs = new Dictionary<int, List<SoliderRef>>();
        this.homeBaseData = new MainHomeBaseData();
        this.itemDatas = new Dictionary<int, MainSoliderItemData>();
        this.candidateSoliderTypes = new List<int>();
    }
    

}
