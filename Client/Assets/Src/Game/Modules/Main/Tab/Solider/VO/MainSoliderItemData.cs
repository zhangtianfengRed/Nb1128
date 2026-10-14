/// <summary>
/// 
/// 长工
/// 2025-05-15 10:14
/// </summary>
public class MainSoliderItemData : BaseData
{
    //
    public SoliderRef currRef;
    public SoliderRef nextRef;
    //
    public int type;
    public int fragmentNum;//碎片数量
    public int level;//
    public int coinNum;//
    public int itemId;//碎片道具

    public override void Init()
    {
        base.Init();

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(SoliderRef currRef)
    {
        this.type = currRef.soliderType;
        this.currRef = currRef;
        this.nextRef = SoliderMgr.Instance.GetNextSoliderRefByType(this.type, currRef.level + 1);

        this.fragmentNum = currRef.fragmentNum;
        this.level = currRef.level;
        this.coinNum = currRef.coinNum;
        this.itemId = currRef.itemId;

    }
    public virtual bool IsMax()
    {
        if (this.level >= 1 && this.coinNum == 0)
        {
            return true;
        }
        return false;
    }

    public virtual bool IsCanUpgrade()
    {
        if (this.IsMax())
        {
            return false;
        }
        return PropMgr.Instance.HasItem(this.itemId, this.fragmentNum) && PlayerMgr.Instance.HasMoney(this.coinNum, false);
    }
    public virtual bool IsCanUpgradeByFragment()
    {
        if (this.IsMax())
        {
            return false;
        }
        return PropMgr.Instance.HasItem(this.itemId, this.fragmentNum);
    }
    /// <summary>
    /// 
    /// </summary>
    public int GetCurrFragmentNum()
    {
        return PropMgr.Instance.GetItemNum(this.itemId);
    }
    //
    /// <summary>
    /// 
    /// </summary>
    public bool IsUnlock()
    {
        // 英雄解锁：保持原逻辑（与“碎片解锁池”无关）
        return currRef.level != 0;
    }
}