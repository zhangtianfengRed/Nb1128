using DG.Tweening;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-06-25 15:19
/// </summary>
public class GuideTransportElevator : BaseGuide
{
    // private Camera mainCamera;//主摄像头
    private GameObject transportPlatform;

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
        SoundMgr.Instance.Play(SoundId.TransportElevator);

        GameObject building = GameObject.Find("building");
        GameObject obj = building.transform.Find("transportPlatform").gameObject;
        // Vector3 vector3 = obj.transform.position;
        // vector3.x += 0.22f;
        // obj.transform.position = vector3;
        // vector3.x -= 0.22f;
        // obj.transform.DOMove(vector3, this.itemData.delayTime).onComplete = this.OnTaskBack;
        // obj.SetActive(true);

        GameObject stay = obj.transform.Find("transportStore/liftStore/stay").gameObject;
        stay.SetActive(false);
        // SeaMgr.Instance.OnChangeViewUI(true);

        this.transportPlatform = obj;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnTaskBack()
    {
        // PanelOpen.Story(this.Ref.para, this.OnTaskBack);
        // this.mainCamera.transform.position = new Vector3(0, 2, 0);
        // float downY = PlaceMgr.Instance.GetCameraDownY();
        // this.mainCamera.transform.DOMove(new Vector3(0, downY, 0), 4).onComplete = this.Hide;
        GameObject stay = this.transportPlatform.transform.Find("transportStore/liftStore/stay").gameObject;
        stay.SetActive(true);


        // SeaMgr.Instance.OnChangeViewUI(false);
        // SeaMgr.Instance.OnChangeStopCamerasNum(false);
        // ModuleOpenMgr.Instance.OnOpenModules(Ref);
        // this.OnFinish();

        // GiantFightMgr.Instance.OnUpdateNextFishId();
        // GiantFightMgr.Instance.OnNextGiant();
    }

}