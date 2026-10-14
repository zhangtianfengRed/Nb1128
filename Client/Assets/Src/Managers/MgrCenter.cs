using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2022-08-11 11:51
/// </summary>
public class MgrCenter : Singleton<MgrCenter>
{
    private List<IMgr> list;

    public MgrCenter()
    {
        this.list = new List<IMgr>();
        this.list.Add(PlatformMgr.Instance);
        this.list.Add(ResMgr.Instance);
        this.list.Add(PlayerMgr.Instance);
        this.list.Add(GMMgr.Instance);
        this.list.Add(PropMgr.Instance);
        this.list.Add(GemMgr.Instance);
        this.list.Add(FightMgr.Instance);
        // this.list.Add(ThreeConsumptionsMgr.Instance);
        this.list.Add(MainMgr.Instance);
        this.list.Add(SoundMgr.Instance);

        // this.list.Add(MainCopyMgr.Instance);
        // this.list.Add(HeroMgr.Instance);
        this.list.Add(HttpMgr.Instance);
        // this.list.Add(CompoundMgr.Instance);
        // this.list.Add(CarMgr.Instance);
        // this.list.Add(BagMgr.Instance);
        // this.list.Add(WeaponMgr.Instance);
        // this.list.Add(FrontWeaponMgr.Instance);
        this.list.Add(ThreeChoiceMgr.Instance);
        this.list.Add(LevelMgr.Instance);
        this.list.Add(SetUpMgr.Instance);
        this.list.Add(FightUIMgr.Instance);
        this.list.Add(TouchBallMgr.Instance);
        this.list.Add(SoliderMgr.Instance);
        this.list.Add(GuideMgr.Instance);
        this.list.Add(DouyinSDKMgr.Instance);
        this.list.Add(AdMgr.Instance);
        this.list.Add(TencentAdsMgr.Instance);
        this.list.Add(ShopMgr.Instance);
        this.list.Add(DataReportMgr.Instance);
        // this.list.Add(FightDragMgr.Instance);
        // this.list.Add(HeroMgr.Instance);

        // this.list.Add(FoodMenuMgr.Instance);
        // this.list.Add(BuildMenuMgr.Instance);
    }
    public void Init()
    {
        int len = this.list.Count;
        IMgr baseVO;
        for (int i = 0; i < len; i++)
        {
            baseVO = this.list[i] as IMgr;
            if (baseVO != null)
            {
                baseVO.Init();
            }
        }
        this.InitData();
    }
    private void InitData()
    {
        int len = this.list.Count;
        IMgr baseVO;
        for (int i = 0; i < len; i++)
        {
            baseVO = this.list[i] as IMgr;
            if (baseVO != null)
            {
                baseVO.InitData();
            }
        }
    }
}
