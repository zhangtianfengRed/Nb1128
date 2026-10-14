using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2022-09-05 21:30
/// </summary>
public class BaseGuide : MonoBehaviour
{
    protected GuideItemData itemData;

    // public override void Init()
    // {
    //     base.Init();
    // }
    public virtual void OnStart(GuideItemData itemData)
    {
        this.itemData = itemData;
        // SeaMgr.Instance.OnChangeStopCamerasNum(true);
    }
    public virtual void OnFinish()
    {
        // SeaMgr.Instance.OnChangeStopCamerasNum(false);
        // GuideMgr.Instance.OnFinish(this.Ref);
        GuideMgr.Instance.ShowNextGuideView();
    }
    
    public virtual void Hide()
    {
        // this.gameObject.SetActive(false);
        GameObject.Destroy(this);
    }
}