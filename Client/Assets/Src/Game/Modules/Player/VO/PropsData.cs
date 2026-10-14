using System.Collections.Generic;
/// <summary>
/// 
/// 长工
/// 2023-06-02 22:03
/// </summary>
public class PropsData : BaseData
{
    //
    // public Dictionary<int, int> fishTypeDic;
    // public List<PropItemData> digItemDatas;
    // public List<EquipItemData> bagItemDatas;

    // public Dictionary<int, int> zawuDic;
    // public List<ZawuRef> zawuList;

    //
    // public ZawuRef currDropZawuRef;
    // public int dropZawuTime = 25;
    // public int dropZawuLv = 8;
    // public int digRed = 0;
    public Dictionary<int, int> itemDic;
    //
    // public int moneyId = 9002004;
    // public int expId = 9002003;

    // public int rebirth;//复活石
    // public int medicine;//药
    // public int clean;//蘑菇
    public int cardNum;
    public int cardMax = 100;
    public override void Init()
    {
        base.Init();
        this.itemDic = new Dictionary<int, int>();
        // this.fishTypeDic = new Dictionary<int, int>();
        // this.digItemDatas = new List<PropItemData>();
        // this.zawuDic = new Dictionary<int, int>();
        // this.zawuList = new List<ZawuRef>();
        // this.bagItemDatas = new List<EquipItemData>();
    }
    public override void OnReset()
    {
        base.OnReset();
        // this.fishTypeDic.Clear();
        // this.zawuDic.Clear();
        // this.zawuList.Clear();
        // this.digItemDatas.Clear();
        // this.digRed = 0;
        // this.medicine = 3;
        // this.rebirth = 1;
        // this.clean = 0;
        this.cardNum = 0;
    }
    public void OnResetCard()
    {
        this.cardNum = 0;
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsCardMax()
    {
        if (this.cardNum >= this.cardMax)
        {
            return true;
        }
        return false;
    }
}