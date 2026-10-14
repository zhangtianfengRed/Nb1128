using System.Collections;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2023-06-13 11:20
/// </summary>
public class GuideSystem : BaseGuideItem
{
    //
    private Transform box;
    private bool isShowEnd;

    public override void OnStart(GuideItemData Ref)
    {
        base.OnStart(Ref);
        this.box = this.transform.Find("box");
        this.isShowEnd = true;
        this.OnChangeBg(false);
        // box.Find("arrow1").gameObject.SetActive(false);
        // box.Find("arrow").gameObject.SetActive(true);

        // if (itemData.truckObj != null)
        {
            this.SetTarget(itemData.truckObj);
        }

    }
    // public override void OnFinish()
    // {
    //     Transform hand = this.box.transform.Find("hand");
    //     hand.DOKill();

    //     base.OnFinish();

    // }
    public override void Dispose()
    {
        // Transform hand = this.box.transform.Find("hand");
        // hand.DOKill();

        base.Dispose();
    }

    public void SetTarget(GameObject target)
    {
        // base.SetTarget(target);

        // this.box.gameObject.SetActive(false);
        StartCoroutine(OnStartChange());

    }

    /// <summary>
    /// 
    /// </summary>
    IEnumerator OnStartChange()
    {
        //     bool is3d = target.GetComponent<RectTransform>() == null;
        //     Vector2 pos;
        //     if (this.Ref.delayTime != 0)
        //     {
        //         yield return new WaitForSeconds(this.Ref.delayTime);//等待时间执行下一次
        //     }
        //     if (is3d)
        //     {
        //         pos = Vector3Utils.ScenesToUIPoint(target.transform.position);
        //         pos = Vector3Utils.UIToPixelPoint(pos);
        //     }
        //     else
        //     {
        //         pos = Vector3Utils.UIToPixelPoint(target.transform.position);
        //     }

        //     pos /= GameConfig.Instance.uiSize;
        //     pos.x -= GameConfig.Instance.gameUIWidth / 2;
        //     pos.y -= GameConfig.Instance.gameUIHeight / 2;

        //     this.box.gameObject.SetActive(true);
        //     this.OnChangeBg(pos, is3d);
        //     this.OnChangeImg(pos);
        //     this.isShowEnd = true;
        this.txtBox.gameObject.SetActive(false);
        
        // 等待一帧，确保UI布局完成（Layout组件需要一帧来计算位置）
        yield return null;
        
        // 强制更新Canvas，确保所有UI元素的位置都已更新
        Canvas.ForceUpdateCanvases();
        
        // 再等待一小段时间，确保位置信息已同步
        yield return new WaitForSeconds(0.1f);
        
        Vector3 pos;
        if (itemData.truckObj != null)
        {
            // 再次强制更新，确保目标对象的位置是最新的
            Canvas.ForceUpdateCanvases();
            
            pos = itemData.truckObj.transform.position;
            this.arrowBox.transform.position = pos;
            this.arrowBox.gameObject.SetActive(true);
            this.CreateCircleMaskoffset(itemData.truckObj);
        }
        else
        {
            pos = this.txtBox.position;
        }

        if (itemData.des != "")
        {

            pos.y += itemData.desOffect.y;
            pos.x += itemData.desOffect.x;
            this.txtBox.position = pos;
            this.txtBox.gameObject.SetActive(true);
        }

    }


    /// <summary>
    /// 
    /// </summary>
    private void OnChangeImg(Vector2 pos)
    {
        // RectTransform rec = this.target.GetComponent<RectTransform>();
        // Vector2 pos = Vector3Utils.UIToPixelPoint(rec.position);
        pos.y += 100;
        // Transform hand = this.transform.Find("hand");
        this.box.localPosition = pos;
        Transform desBg = this.box.Find("desBg");

        // if (this.Ref.para != "")
        // {
        //     desBg.GetComponentInChildren<Text>().text = this.Ref.para;
        //     // pos.y += 250;
        //     // desBg.localPosition = pos;

        // }
        // else
        // {
        //     desBg.gameObject.SetActive(false);
        // }
        // this.DoHand();
        // this.OnChangeBg(true);
    }
    public override void OnPointerClick()
    {
        if (!this.isShowEnd)
        {
            return;
        }
        base.OnPointerClick();
        // if (this.Ref.paraType == (int)EGuideParaType.ClickSkip)
        // {
        //     GuideMgr.Instance.OnFinish(this.Ref);
        // }
        // if (eventData.pointerPress.name == this.transform.name)
        // {
        //     if (callBack != null)
        //     {
        //         callBack();
        //     }
        //     else if (callBackT != null)
        //     {
        //         callBackT(this.gameObject);
        //     }
        // }
        // Debug.Log("点击了：" + eventData.pointerPress.name);
        // EventMgr.Dispatcher(GameEventType.OnPointerClick, eventData.pointerEnter);
    }

    // public override void OnStory()
    // {
    //     this.isShowEnd = false;
    //     this.box.gameObject.SetActive(false);
    //     // StartCoroutine(StoryGuide());
    // }
    /// <summary>
    /// 
    /// </summary>
    // private IEnumerator StoryGuide()
    // {
    // if (this.Ref.delayTime != 0)
    // {
    //     yield return new WaitForSeconds(this.Ref.delayTime);//等待时间执行下一次
    // }
    // if (this.Ref.para != "")
    // {
    //     this.gameObject.SetActive(false);
    //     // PanelOpen.StoryGuide(int.Parse(this.Ref.para), this.OnFinish);
    // }
    // else
    // {
    //     this.isShowEnd = true;
    // }
    // }
    /// <summary>
    /// 
    /// </summary>
    private void DoHand()
    {
        Transform hand = this.box.transform.Find("hand");
        Vector3 pos = hand.position;
        pos.y -= 0.3f;
        hand.DOMove(pos, 1f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.Linear);
    }
}