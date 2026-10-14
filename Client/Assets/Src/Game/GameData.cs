using System;
using UnityEngine;

public class GameData : Singleton<GameData>
{
    private BaseVO[] voList;
    public PlayerVO playerVO;
    public GMVO gmVO;
    public PropVO propVO;
    public MainVO mainVO;
    public LevelVO levelVO;
    public SetUpVO setUpVO;
    public SoliderVO soliderVO;
    public GemVO gemVO;
    public ShopVO shopVO;
    public DouyinSidebarVO douyinSidebarVO;

    public void Init()
    {
        this.voList = new BaseVO[30];
        this.voList[0] = playerVO = new PlayerVO();
        this.voList[1] = gmVO = new GMVO();
        this.voList[3] = propVO = new PropVO();
        this.voList[4] = levelVO = new LevelVO();
        this.voList[6] = setUpVO = new SetUpVO();
        this.voList[7] = mainVO = new MainVO();
        this.voList[8] = soliderVO = new SoliderVO();
        this.voList[9] = shopVO = new ShopVO();
        this.voList[11] = gemVO = new GemVO();
        this.voList[10] = douyinSidebarVO = new DouyinSidebarVO();

        // this.voList[6] = frontWeaponVO = new FrontWeaponVO();

        this.OnReset();

        // this.OnSaveAllData();
        gmVO.getData();
        if (this.gmVO.IsClearData == 1)
        {
            gmVO.OnReset();
            this.OnSaveAllData();
        }
        else
        {
            this.getAllData();
            this.OnChangeResetBySecondDay();
        }
    }
    public void getAllData()
    {
        // PlayerPrefs.DeleteAll();

        int len = this.voList.Length;
        BaseVO baseVO;
        for (int i = 0; i < len; i++)
        {
            baseVO = this.voList[i];
            if (baseVO == null)
            {
                continue;
            }
            baseVO.getData();
        }
    }
    public void OnReset()
    {
        int len = this.voList.Length;
        BaseVO baseVO;
        for (int i = 0; i < len; i++)
        {
            baseVO = this.voList[i];
            if (baseVO == null)
            {
                continue;
            }
            baseVO.OnReset();
        }
    }
    /// <summary>
    /// 重置第二天数据
    /// </summary>
    private void OnChangeResetBySecondDay()
    {
        if (this.playerVO.OfflineTime == "")
        {
            return;
        }
        long offlineTime = long.Parse(this.playerVO.OfflineTime);
        DateTime offlineDate = new DateTime(offlineTime);
        DateTime timeDate = DateTime.Now;
        if (!DateUtils.IsSecondDay(offlineDate, timeDate))//第二天
        {
            return;
        }
        this.OnResetBySecondDay();
    }
    public void OnResetBySecondDay()
    {
        int len = this.voList.Length;
        BaseVO baseVO;
        for (int i = 0; i < len; i++)
        {
            baseVO = this.voList[i];
            if (baseVO == null)
            {
                continue;
            }
            baseVO.OnResetBySecondDay();
        }
    }

    public void OnSaveData(BaseVO val)
    {
        val.saveData();
    }

    public void OnSaveAllData()
    {
        int len = this.voList.Length;
        BaseVO baseVO;
        for (int i = 0; i < len; i++)
        {
            baseVO = this.voList[i];
            if (baseVO == null)
            {
                continue;
            }
            baseVO.saveData();
        }
    }

}