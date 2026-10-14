using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
/// <summary>
/// 新手
/// 长工
/// 2022-09-05 20:30
/// </summary>
public class GuideMgr : BaseMgr<GuideMgr>, IMgr
{
    /// <summary>
    /// 引导最大保留 ID：100050（含）。
    /// 大于该值的引导在代码层直接视为“已结束”（相当于移除 100050 之后的新手引导）。
    /// </summary>
    private const int MaxGuideId = 100050;

    public PlayerVO vo;
    public GuideData data;
    private BaseGuide baseGuide;
    private BaseGuideItem guideUI;
    private Dictionary<int, GuideRef> refs;
    public event System.Action<EGuideId> ChangeGuide;

    /// <summary>
    /// 跳过当前引导步骤（用于超时/异常兜底）。
    /// 说明：跳过等价于“完成当前步骤”，会按配置写入 nextId，并按 isStartNext 决定是否立刻开始下一步。
    /// </summary>
    public bool SkipCurrentGuideStep(string reason = null)
    {
        if (this.data == null || !this.data.isGuide)
        {
            return false;
        }
        if (!this.data.isStart || this.guideUI == null)
        {
            return false;
        }
        if (this.vo == null || this.data.itemData == null)
        {
            return false;
        }
        if (this.vo.GuideId != this.data.itemData.id)
        {
            // 状态不同步时不强行推进，避免误跳
            return false;
        }

        Debug.LogWarning($"[Guide] Skip step. id={this.data.itemData.id}, nextId={this.data.itemData.nextId}, reason={reason}");
        this.OnFinish(this.data.itemData);
        return true;
    }

    public override void Init()
    {
        base.Init();
        this.vo = GameData.Instance.playerVO;
        this.data = new GuideData();

        this.refs = RefMgr.Instance.GetGuideRefs();

    }
    public override void InitData()
    {
        base.InitData();


        // if (GMMgr.Instance.data.isSkipGuide)
        //     this.vo.GuideId = (int)EGuideId.EndId;
        // this.vo.GuideId = (int)EGuideId.StartId;

        GameLog.Log("新手Id=" + this.vo.GuideId);

        this.data.isGuide = !this.OrEnd(this.vo.GuideId);

        if (!this.data.isGuide)
        {
            return;
        }
        // this.vo.GuideId = (int)EGuideId.ID_20001;
        if (this.vo.GuideId < (int)EGuideId.ID_20001)
        {
            this.vo.GuideId = (int)EGuideId.StartId;
        }
        // this.data.isGuide = false;
        GuideRef guideRef = this.GetGuideRef(this.vo.GuideId);
        if (guideRef == null)
        {
            // 配置缺失：避免空引用，直接结束引导
            this.vo.GuideId = (int)EGuideId.EndId;
            this.data.isGuide = false;
            return;
        }

        this.vo.GuideId = guideRef.backId;
        // this.vo.GuideId = 800010;
        if (this.vo.GuideId == 0)
        {
            this.vo.GuideId = (int)EGuideId.EndId;
            this.data.isGuide = false;
            return;
        }

        this.data.itemData.SetGuideRef(this.GetGuideRef(this.vo.GuideId));
    }

    public void OnStart()
    {
        // GuideRef Ref = null;

        if (this.data.isGuide)
        {
            // Ref = this.data.guideRef;
            // if (!this.OnStartGuideById((EGuideId)Ref.id))

            // this.ShowGuideView(Ref);
        }
    }
    /// <summary>
    /// 是否结束
    /// </summary>
    private bool OrEnd(int id)
    {
        // 100050 之后的新手引导在代码层移除：直接视为结束
        if (id > MaxGuideId)
        {
            return true;
        }
        // 开发期可通过 Editor 菜单关闭引导（仅 Editor/Development Build 生效）
        return id == (int)EGuideId.EndId
            || GMMgr.Instance.data.isSkipGuide
            || !GuideDevSettings.IsGuideEnabled();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool OnStartGuideById(EGuideId id, GameObject obj)
    {
        if (!this.data.isGuide)
        {
            return false;
        }
        if ((int)id > MaxGuideId)
        {
            return false;
        }
        if ((int)id != this.vo.GuideId)
        {
            return false;
        }
        // GuideEnum.GetGuideItemData((int)id, this.data.itemData);
        this.data.itemData.SetGuideRef(this.GetGuideRef(this.vo.GuideId));
        this.data.itemData.truckObj = obj;
        // this.data.itemData.truckObj2 = obj2;
        this.TryTrackTencentTutorialStart(id);
        ShowGuideView(this.data.itemData);
        return true;
    }
    public bool OnStartGuideById(EGuideId id, UnityAction call = null)
    {
        if (!this.data.isGuide)
        {
            return false;
        }
        if ((int)id > MaxGuideId)
        {
            return false;
        }
        if ((int)id != this.vo.GuideId)
        {
            return false;
        }
        this.data.itemData.SetGuideRef(this.GetGuideRef(this.vo.GuideId));
        // GuideEnum.GetGuideItemData((int)id, this.data.itemData);
        this.data.itemData.call = call;
        this.TryTrackTencentTutorialStart(id);
        ShowGuideView(this.data.itemData);
        return true;
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsGuideById(EGuideId id)
    {
        if (!this.data.isGuide)
        {
            return false;
        }
        if ((int)id > MaxGuideId)
        {
            return false;
        }
        if ((int)id != this.vo.GuideId)
        {
            return false;
        }
        return true;
    }
    /// <summary>
    /// 获取新手数据
    /// </summary>
    public GuideRef GetGuideRef(int id)
    {
        if (!this.refs.ContainsKey(id))
        {
            return null;
        }
        return this.refs[id];
    }
    public void OnFinish(GuideItemData itemData)
    {
        // GuideRef Ref = this.GetGuideRef(id);

        // this.OnFinish(Ref);
        this.RemoveGuideUI();
        this.RemoveGuide(itemData.id);
        if (this.vo.GuideId != (int)itemData.id)
        {
            return;
        }
        Debug.Log("完成引导= " + itemData.id + "下个引导= " + itemData.nextId + "isStartNext= " + itemData.isStartNext);
        // GuideEnum.GetGuideItemData(itemData.nextId, this.data.nextItemData);
        // if(this.data.nextItemData.teamId == itemData.teamId){
        // this.ShowNextGuideView();
        // }
        bool isStartNext = itemData.isStartNext;
        this.SaveGuideId((int)itemData.nextId);
        itemData.call?.Invoke();

        // 上报：通过新手引导（当引导结束时）
        if (itemData.nextId == (int)EGuideId.EndId || !this.data.isGuide)
        {
            if (DataReportMgr.Instance != null)
            {
                DataReportMgr.Instance.TrackEvent("rookie");
            }
            TencentAdsMgr.Instance.TrackTutorialFinish();
        }

        if (isStartNext)
        {
            // GuideEnum.GetGuideItemData(itemData.nextId, this.data.itemData);
            if (this.data.isGuide)
                this.ShowGuideView(this.data.itemData);
        }
        else
        {

        }
        this.OnChangeGuide(this.data.itemData.id);

        // GuideRef NextRef = null;
        // if (Ref.nextId != 0)
        // {
        //     // NextRef = RefMgr.Instance.GetGuideRefs()[Ref.nextId];
        //     // NextRef = this.GetGuideRef(Ref.nextId);
        //     this.SaveGuideId(Ref.nextId);

        // }
        // else
        // {
        //     this.SaveGuideId((int)EGuideId.EndId);
        // }
        // // this.ShowSpecial(Ref);
        // // if (this.ShowSpecial(Ref))
        // {
        //     this.ShowGuideView(this.data.guideRef);
        // }

    }
    public bool OnFinish(EGuideId id)
    {
        if (this.vo.GuideId != (int)id)
        {
            return false;
        }
        // if (this.data.itemData.id != (int)id)
        //     GuideEnum.GetGuideItemData(this.vo.GuideId, this.data.itemData);

        this.OnFinish(this.data.itemData);
        return true;
    }

    // public void OnFinish(EGuideId id, GameObject obj)
    // {
    //     if (this.vo.GuideId != (int)id)
    //     {
    //         return;
    //     }
    //     if (this.data.itemData.id != (int)id)
    //         GuideEnum.GetGuideItemData(this.vo.GuideId, this.data.itemData);
    //     this.data.itemData.truckObj = obj;
    //     this.OnFinish(this.data.itemData);
    // }
    /// <summary>
    /// 完成
    /// </summary>
    // public void OnFinish(GuideRef Ref)
    // {
    //     this.RemoveGuideUI();
    //     if (this.vo.GuideId != Ref.id)
    //     {
    //         return;
    //     }
    //     Debug.Log("完成引导= " + this.data.guideRef.id);
    //     // GuideRef NextRef = null;
    //     if (Ref.nextId != 0)
    //     {
    //         // NextRef = RefMgr.Instance.GetGuideRefs()[Ref.nextId];
    //         // NextRef = this.GetGuideRef(Ref.nextId);
    //         this.SaveGuideId(Ref.nextId);

    //     }
    //     else
    //     {
    //         this.SaveGuideId((int)EGuideId.EndId);
    //     }
    //     // this.ShowSpecial(Ref);
    //     // if (this.ShowSpecial(Ref))
    //     {
    //         this.ShowGuideView(this.data.guideRef);
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMonsterNum()
    {
        this.data.itemData.monsterNum++;
        if (this.data.itemData.monsterNum == 5)
        {
            if (!this.data.isStart)
                this.OnChangeGuide(EGuideId.ID_10006);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeGuide(EGuideId id)
    {
        if ((int)id > MaxGuideId)
        {
            return;
        }
        this.ChangeGuide?.Invoke((EGuideId)id);
    }
    public void OnChangeGuide(int id)
    {
        if (id > MaxGuideId)
        {
            return;
        }
        this.ChangeGuide?.Invoke((EGuideId)id);
    }
    /// <summary>
    /// 
    /// </summary>
    public void ShowNextGuideView()
    {
        this.baseGuide = null;
        // this.ShowGuideView(this.data.guideRef);
    }
    private void SaveGuideId(int id)
    {
        this.vo.GuideId = id;
        // this.data.guideRef = this.GetGuideRef(id);
        this.data.isGuide = !this.OrEnd(this.vo.GuideId);
        if (!this.data.isGuide)
        {
            return;
        }
        this.data.itemData.SetGuideRef(this.GetGuideRef(id));
        // if (this.data.guideRef != null)
        //     SDKMgr.Instance.logService.OnEventGuide(id, this.data.guideRef.name);
    }
    /// <summary>
    /// 
    /// </summary>
    private void ShowGuideView(GuideItemData itemData)
    {

        this.OnAddStepByObj(itemData);
        this.ShowSpecial(itemData);
    }

    /// <summary>
    /// 
    /// </summary>
    private void RemoveGuideUI()
    {
        if (this.guideUI)
        {
            this.guideUI.Dispose();
            this.guideUI = null;
            this.data.isStart = false;
        }
    }
    public void RemoveGuide(int id)
    {
        if (this.vo.GuideId != (int)id)
        {
            return;
        }
        if (this.baseGuide)
        {
            this.baseGuide.Hide();
            this.baseGuide = null;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsFirstFight()
    {
        if (!this.data.isGuide)
        {
            return false;
        }
        if (this.vo.GuideId < (int)EGuideId.ID_20001)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// Feed direct-play starts with a normal, self-contained match.  Suppress
    /// the in-progress tutorial for this runtime only; do not change GuideId
    /// or persist any guide completion to the player's save data.
    /// </summary>
    public void SuspendGuideForFeedDirectPlay()
    {
        if (this.data == null || !this.data.isGuide)
        {
            return;
        }

        this.RemoveGuideUI();
        this.data.isGuide = false;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnAddStepByObj(GuideItemData itemData)
    {

        Debug.Log("开始引导= " + itemData.id);
        // return;
        // this.RemoveGuideUI();
        string url = UIMgr.URL_UI + "Guide/GuideSystemUI";
        GameObject obj = UIMgr.Instance.AddPrefab(url, GameUI.Instance.tip);
        GuideSystem finger = obj.AddComponent<GuideSystem>();
        this.guideUI = finger;
        finger.OnStart(itemData);
        this.data.isStart = true;
        // if (target != null)
        // {
        //     finger.SetTarget(target);

        // }
        // else
        // {
        //     finger.OnStory();
        // }
    }
    /// <summary>
    /// 是否满足条件
    /// </summary>
    // public bool isMeetCodition(int type, int coditionPara)
    // {
    // EGuideCoditionType
    // bool flag = false;
    // switch ((EGuideCoditionType)type)
    // {
    //     case EGuideCoditionType.Unconditional:
    //         flag = true;
    //         break;
    //     case EGuideCoditionType.DigRubbish:
    //         flag = GiantFightMgr.Instance.vo.AllDigNum >= coditionPara;
    //         break;
    //     case EGuideCoditionType.FishProp:
    //         // flag = true;
    //         flag = PropMgr.Instance.GetDigPropNum() >= coditionPara;
    //         break;
    //     case EGuideCoditionType.IncomeLv:
    //         // flag = FishMgr.Instance.data.placeFishLv >= coditionPara;
    //         flag = PlaceMgr.Instance.GetCurrPlaceIncome() >= coditionPara;
    //         break;
    //     case EGuideCoditionType.GiantCleanNum:
    //         flag = GiantFightMgr.Instance.vo.GiantCleanNum >= coditionPara;
    //         break;
    //     case EGuideCoditionType.Initiative:
    //         flag = true;
    //         break;
    // }

    //     return flag;
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void ShowGuideTreatment(GuideRef Ref)
    // {
    // if (Ref.camerasIsUp != SeaMgr.Instance.data.cameraData.camerasIsUp)
    // {
    //     SeaMgr.Instance.OnCamerasToChange(Ref.camerasIsUp);
    // }
    // EGuideId id = (EGuideId)this.vo.GuideId;

    // if (id == EGuideId.ID_70002)
    // {
    //     if (!SeaMgr.Instance.data.cameraData.camerasIsUp)
    //     {
    //         SeaMgr.Instance.OnCamerasToChange(true);
    //     }
    // }
    // else if (id == EGuideId.ID_70002)
    // {
    //     if (!SeaMgr.Instance.data.cameraData.camerasIsUp)
    //     {
    //         // SeaMgr.Instance.OnCamerasToChange(true);
    //     }
    // }
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnCloseOtherPanel(GuideRef Ref)
    // {
    //     if (Ref.closeOther)
    //         PanelCenter.Instance.OnCloseOtherPanel();
    // }
    /// <summary>
    /// 特殊的
    /// </summary>
    private bool ShowSpecial(GuideItemData Ref)
    {

        switch ((EGuideId)Ref.id)
        {
            case EGuideId.ID_10001:
            case EGuideId.ID_10002:
                // case EGuideId.ID_10007:
                baseGuide = this.guideUI.AddComponent<Guide10001>();
                break;
            case EGuideId.ID_10003:
            case EGuideId.ID_10004:
                // case EGuideId.ID_10007:
                baseGuide = this.guideUI.AddComponent<Guide10003>();
                break;
                // case EGuideId.ID_10003:
                //     baseGuide = this.guideUI.AddComponent<Guide10003>();
                //     break;
        }
        if (baseGuide != null)
        {
            baseGuide.OnStart(Ref);
            return false;
        }
        return true;
    }

    private void TryTrackTencentTutorialStart(EGuideId id)
    {
        if (id == EGuideId.ID_10001)
        {
            TencentAdsMgr.Instance.TrackTutorialStart();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    // private bool OpenModulesGuide(GuideRef Ref)
    // {
    //     if (Ref.open == "")
    //     {
    //         return false;
    //     }
    //     BaseGuide baseGuide = null;
    //     int[] types = StringUtils.SpriteToInt(Ref.open);
    //     if (Array.IndexOf(types, (int)EOpenType.TransportElevator) != -1
    //     // && !ModuleOpenMgr.Instance.data.IsOpen(EOpenType.TransportElevator)
    //     )
    //     {
    //         baseGuide = new GuideTransportElevator();
    //     }
    //     else if (Array.IndexOf(types, (int)EOpenType.Sight) != -1)
    //     {
    //         baseGuide = new GuideSight();
    //     }
    //     if (baseGuide != null)
    //     {
    //         baseGuide.OnStart(Ref);
    //         return false;
    //     }
    //     return true;
    // }
}
