using DG.Tweening;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-06-25 15:19
/// </summary>
public class GuideSight : BaseGuide
{
    // private Camera mainCamera;//主摄像头
    private GameObject build;

    /// <summary>
    /// 
    /// </summary>
    public override void OnStart(GuideItemData Ref)
    {
        base.OnStart(Ref);
        // this.mainCamera = GameUI.Instance.mainCamera;

        // PlaceRef placeRef = PlayerMgr.Instance.data.defaultPlaceRef;
        // float downY = PlaceMgr.Instance.GetCameraDownY() + placeRef.camera;
        // this.mainCamera.transform.position = new Vector3(0, downY, 0);
        // PanelOpen.Story3D(this.Ref.para, this.OnTaskBack);

        // GiantFightMgr.Instance.OnResetRubbish();
        // this.mainCamera.transform.DOMove(new Vector3(0, placeRef.camera, 0), 4).onComplete = this.OnTaskBack;
        // ModuleOpenMgr.Instance.OnOpenModules(Ref);
        SoundMgr.Instance.Play(SoundId.Sight);

        GameObject building = GameObject.Find("Sightseeing");
        GameObject obj = building.transform.Find("sightseeing").gameObject;
        GameObject platform = obj.transform.Find("platform").gameObject;

        // Vector3 vector3 = platform.transform.position;
        // vector3.x -= -1f;
        // platform.transform.position = vector3;
        // vector3.x += -1f;
        // platform.transform.DOMove(vector3, this.Ref.delayTime).onComplete = this.OnTaskBack;
        // platform.SetActive(true);

        GameObject income = obj.transform.Find("income").gameObject;
        income.SetActive(false);
        // GameObject priceguide = obj.transform.Find("priceguide").gameObject;
        // TimeManager.Instance.FrameOnce(1, () =>
        // {
        //     priceguide.SetActive(false);
        // });
        // SeaMgr.Instance.OnChangeViewUI(true);

        this.build = obj;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnTaskBack()
    {
        GameObject income = this.build.transform.Find("income").gameObject;
        income.SetActive(true);
        // GameObject priceguide = this.build.transform.Find("priceguide").gameObject;
        // priceguide.SetActive(true);


        // SeaMgr.Instance.OnChangeViewUI(false);
        // SeaMgr.Instance.OnChangeStopCamerasNum(false);
        // this.OnFinish();

        // GiantFightMgr.Instance.OnUpdateNextFishId();
        // GiantFightMgr.Instance.OnNextGiant();
    }


}