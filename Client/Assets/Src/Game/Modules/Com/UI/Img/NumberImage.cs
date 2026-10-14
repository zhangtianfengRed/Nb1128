using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2022-11-14 15:20
/// </summary>
public class NumberImage : BaseUI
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
    public void InitTxt(EPlayerResourseType resType, int num)
    {
        string url = PropMgr.Instance.GetMoneyRef(resType).icon;
        Transform iconTf = this.transform.Find("icon");
        if (iconTf != null)
        {
            // 预制体里 icon 默认是隐藏/禁用的，这里确保能正常显示
            if (!iconTf.gameObject.activeSelf) iconTf.gameObject.SetActive(true);
            Image icon = iconTf.GetComponent<Image>();
            if (icon != null)
            {
                if (!icon.enabled) icon.enabled = true;
                SpriteLoader.SetSpriteAsync(icon, url);
            }
        }

        Text txt = this.transform.Find("txt").GetComponent<Text>();
        if (num > 0)
        {

            txt.text = "+" + NumberUtils.FormatNumber(num);
        }
        else
        {
            txt.text = NumberUtils.FormatNumber(num);
        }


    }

    // public static Transform Swpan3DTo2D(int num, Vector3 pos, NumberImageData data, EPlayerResourseType resType = EPlayerResourseType.Money)
    // {
    //     string url = "Prefab/UI/Com/Prompt/Roll/NumberImage";
    //     GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建
    //     Transform word = obj.transform;//设置字体挂点
    //     word.SetParent(GameUI.Instance.sceneTip.transform);
    //     obj.AddComponent<NumberImage>().InitTxt(resType, num);


    //     pos = FloatImageMgr.Instance.WorldPointToUILocalPoint(pos, obj.transform);
    //     word.position = pos;
    //     DOTween(word, data);
    //     return word;
    // }
    public static Transform ShowView(int num, Vector3 pos, NumberImageData data)
    {

        // Resources/Prefab/Com/Prompt/Roll/NumberImage.prefab
        string url = UIMgr.URL_UI + "Com/Prompt/Roll/NumberImage";
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建
        Transform word = obj.transform;//设置字体挂点
        word.SetParent(data.parent.transform, false);
        obj.AddComponent<NumberImage>().InitTxt(data.resType, num);
        word.SetSiblingIndex(0);


        // pos = FloatImageMgr.Instance.WorldPointToUILocalPoint(pos, obj.transform);
        // pos.y += 30;
        word.position = pos;
        // float posY = pos.y + 10;
        // posY = 1000;
        DOTween(word, data);
        if (data.isSound)
            SoundMgr.Instance.Play(SoundMgr.Instance.GetResourseId(data.resType));
        return word;
    }
    private static void DOTween(Transform word, NumberImageData data)
    {
        Vector3 pos = word.localPosition;
        float posY = pos.y + 10;
        float posX = pos.x + NumberUtils.GetRange(-data.moveX, data.moveX);
        // posY = 1000;
        Tweener tw;
        // Tweener tw1 = word.DOMoveY(posY, _floatTime);
        // tw1.SetEase(Ease.Linear);
        // tw.SetDelay(_floatTime);
        float _floatTime1 = 0.2f;
        float _floatTime2 = 0.5f;
        float _floatTime3 = 0.8f;

        // 暂停(timeScale=0)时也需要播放：统一使用 unscaled update
        word.DOScale(Vector3.one * data.scale * 1.2F, _floatTime1).SetUpdate(true);
        word.DOLocalMoveY(posY, _floatTime1).SetUpdate(true);

        CanvasGroup CG = word.GetComponent<CanvasGroup>();
        CG.DOFade(0.5f, _floatTime3).SetDelay(_floatTime1 + _floatTime2).SetUpdate(true);

        tw = word.DOScale(Vector3.one * data.scale, _floatTime3).SetEase(Ease.OutQuad).SetDelay(_floatTime1 + _floatTime2).SetUpdate(true);
        word.DOLocalMoveY(posY + data.moveY, _floatTime3).SetDelay(_floatTime1 + _floatTime2).SetUpdate(true);
        word.DOLocalMoveX(posX, _floatTime3).SetDelay(_floatTime1 + _floatTime2).SetUpdate(true);
        // word.DOCOLOR
        // tw.SetDelay(2f);
        tw.OnComplete(() =>
          {
              if (data.isMove)
                  AddItem(word.transform.Find("icon").position, data.parent);
              CG.DOKill();
              word.DOKill();
              GameObject.Destroy(word.gameObject);

              NumberImageData.Set(data);
              //优化-使用管理池回收
          });
    }
    /// <summary>
    /// 
    /// </summary>
    private static void AddItem(Vector3 starPos, GameObject parent)
    {
        string url = "GUI/Sea/icon_05";
        GameObject obj = UIMgr.Instance.AddImage(url, parent);
        obj.transform.position = starPos;
        obj.transform.localScale = Vector3.one * 2;

        DoMove(obj, starPos);
    }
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
public class NumberImageData
{

    //
    public int moveX = 80;
    public int moveY = 150;
    public float scale = 1f;
    public bool isMove;
    public EPlayerResourseType resType = EPlayerResourseType.Gold;
    public GameObject parent;
    public bool isSound = false;

    public NumberImageData()
    {

    }
    /// <summary>
    /// 
    /// </summary>
    public NumberImageData Updata(int moveX = 80, int moveY = 150, float scale = 1, bool isMove = false)
    {
        this.moveX = moveX;
        this.moveY = moveY;
        this.scale = scale;
        this.isMove = isMove;
        this.resType = EPlayerResourseType.Gold;
        this.parent = GameUI.Instance.sceneTip;
        this.isSound = false;
        return this;
    }
    private static List<NumberImageData> list = new List<NumberImageData>();
    public static NumberImageData Get()
    {
        if (list.Count != 0)
        {
            NumberImageData data = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            return data;
        }
        return new NumberImageData();
    }
    public static void Set(NumberImageData data)
    {
        list.Add(data);
    }
}