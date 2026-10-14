using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-12 19:18
/// </summary>
public class IconImage : BaseUI
{
    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    public void InitTxt(string url)
    {
        // string url = PlayerMgr.Instance.GetResUrlByType(resType);
        Image icon = this.transform.Find("icon").GetComponent<Image>();
        SpriteLoader.SetSpriteAsync(icon, url);

        // Debug.Log("icon.sprite.rect.width" + icon.sprite.rect.width);
        // Debug.Log("icon.sprite.bounds.size.x=" + icon.sprite.bounds.size.x);
        // Vector2 newsizeDelta = new Vector2(0, 0);
        Vector2 currsizeDelta = icon.rectTransform.sizeDelta;
        Vector2 iconTX = new Vector2(icon.sprite.rect.width, icon.sprite.rect.height);
        float bl = 0;
        if (iconTX.x > iconTX.y)
        {
            bl = currsizeDelta.x / iconTX.x;
        }
        else
        {
            bl = currsizeDelta.y / iconTX.y;
        }
        icon.rectTransform.sizeDelta = iconTX * bl;
        // icon.transform.localScale = new Vector3(icon.sprite.bounds.size.x / 100, icon.sprite.bounds.size.y / 100, 1);
        // Text txt = this.transform.Find("txt").GetComponent<Text>();
        // if (num > 0)
        // {

        //     txt.text = "+" + NumberUtils.FormatNumber(num);
        // }
        // else
        // {
        //     txt.text = NumberUtils.FormatNumber(num);
        // }


    }

    public static Transform ShowView(string iconUrl, Vector3 fromPos, Vector3 toPos, TweenCallback onComplete, float speed = 4f)
    {
        fromPos = Vector3Utils.ScenesToUIPoint(fromPos);
        // fromPos.z = toPos.z;
        string url = "Prefab/UI/Com/Prompt/Roll/IconImage";
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建
        Transform word = obj.transform;//设置字体挂点
        word.SetParent(GameUI.Instance.tip.transform, false);
        obj.AddComponent<IconImage>().InitTxt(iconUrl);
        word.SetSiblingIndex(0);

        // pos = FloatImageMgr.Instance.WorldPointToUILocalPoint(pos, obj.transform);
        // pos.y += 30;

        word.position = fromPos;

        float dic = Vector2.Distance(fromPos, toPos);
        float _times = dic / speed;
        word.DOMove(toPos, _times).SetEase(Ease.Linear).onComplete = (() =>
        {
            Destroy(word.gameObject);
            if (onComplete != null)
                onComplete();
        });

        // float posY = pos.y + 10;
        // posY = 1000;
        // DOTween(word, data);
        // if (data.isSound)
        //     SoundMgr.Instance.Play(SoundMgr.Instance.GetResourseId(data.resType));
        return word;
    }
    // private static void DOTween(Transform word, IconImageData data)
    // {
    //     Vector3 pos = word.localPosition;
    //     float posY = pos.y + 10;
    //     float posX = pos.x + NumberUtils.GetRange(-data.moveX, data.moveX);
    //     // posY = 1000;
    //     Tweener tw;
    //     // Tweener tw1 = word.DOMoveY(posY, _floatTime);
    //     // tw1.SetEase(Ease.Linear);
    //     // tw.SetDelay(_floatTime);
    //     float _floatTime1 = 0.2f;
    //     float _floatTime2 = 0.5f;
    //     float _floatTime3 = 0.8f;

    //     word.DOScale(Vector3.one * data.scale * 1.2F, _floatTime1);
    //     word.DOLocalMoveY(posY, _floatTime1);

    //     CanvasGroup CG = word.GetComponent<CanvasGroup>();
    //     CG.DOFade(0.5f, _floatTime3).SetDelay(_floatTime1 + _floatTime2);

    //     tw = word.DOScale(Vector3.one * data.scale, _floatTime3).SetEase(Ease.OutQuad).SetDelay(_floatTime1 + _floatTime2);
    //     word.DOLocalMoveY(posY + data.moveY, _floatTime3).SetDelay(_floatTime1 + _floatTime2);
    //     word.DOLocalMoveX(posX, _floatTime3).SetDelay(_floatTime1 + _floatTime2);
    //     // word.DOCOLOR
    //     // tw.SetDelay(2f);
    //     tw.OnComplete(() =>
    //       {
    //           if (data.isMove)
    //               AddItem(word.transform.Find("icon").position, data.parent);
    //           CG.DOKill();
    //           word.DOKill();
    //           GameObject.Destroy(word.gameObject);

    //           //   IconImageData.Set(data);
    //           //优化-使用管理池回收
    //       });
    // }
    /// <summary>
    /// 
    /// </summary>
    // private static void AddItem(Vector3 starPos, GameObject parent)
    // {
    //     string url = "GUI/Sea/icon_05";
    //     GameObject obj = UIMgr.Instance.AddImage(url, parent);
    //     obj.transform.position = starPos;
    //     obj.transform.localScale = Vector3.one * 2;

    //     DoMove(obj, starPos);
    // }
    /// <summary>
    /// 
    /// </summary>
    private static void DoBezierMove(GameObject obj, Vector3 starPos)
    {
        // BezierMove move = obj.AddComponent<BezierMove>();
        // Vector3 endPos = SeaMgr.Instance.data.viewData.moneyIconPos;
        // move.endPos = endPos;
        // if (starPos.x > endPos.x)
        // {
        //     move.controlPos = new Vector3(starPos.x + 1, move.endPos.y, starPos.z);
        // }
        // else
        // {
        //     move.controlPos = new Vector3(starPos.x - 1, move.endPos.y, starPos.z);
        // }
        // move.DoAnim();
    }
    /// <summary>
    /// 
    /// </summary>
    private static void DoMove(GameObject obj, Vector3 starPos)
    {
        // Vector3 endPos = SeaMgr.Instance.data.viewData.moneyIconPos;
        // obj.transform.DOMove(endPos, 3).SetSpeedBased().OnComplete(() =>
        // {
        GameObject.Destroy(obj);
        // });

    }

}