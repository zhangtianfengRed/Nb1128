using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2022-08-10 11:27
/// </summary>
public class PromptMgr : Singleton<PromptMgr>
{
    //
    public static string rollUrl1 = UIMgr.URL_UI + "Com/Prompt/Roll/RollPrompt";
    // public static string rollUrl2 = UIMgr.URL_UI + "Erase/SpeakPromptUI";
    public GameObject speakPrompt;
    public void ShowRollPromptByImgUrl(string str, string url = "", float floatTime = 0.5f)
    {
        Transform transform = this.GetRollPrompt2(str, url);

        this.DOTweenObj(transform, floatTime);

    }
    public Transform ShowRollPrompt3(string str, Vector3 pos, string url = "", float floatTime = 0.5f)
    {
        Transform transform;
        transform = this.GetRollPrompt(str, url, GameUI.Instance.sceneUI);
        transform.position = pos;
        this.DOTweenObj3(transform, floatTime);
        return transform;
    }
    public void ShowRollPrompt2(string str, string url = "", float floatTime = 0.5f)
    {
        // string url = "Prefab/UI/Com/Prompt/Roll/RollPrompt";.
        Transform transform;
        if (this.speakPrompt != null)
        {
            TimeManager.Instance.RemoveLoop(RmoveObj);
            transform = this.speakPrompt.transform;
            Transform box = transform.Find("box");
            box.DOKill();
            Text txt = transform.GetComponentInChildren<Text>();
            txt.text = str;

        }
        else
        {
            transform = this.GetRollPrompt(str, url, GameUI.Instance.sceneUI);
        }
        this.speakPrompt = transform.gameObject;
        this.DOTweenObj2(transform, floatTime);
    }

    public void ShowRollPrompt(string str, string url = "", float floatTime = 0.5f, float offsetX = 300, float offsetY = 10)
    {
        if (str == "") return;
        // string url = "Prefab/UI/Com/Prompt/Roll/RollPrompt";
        Transform transform = this.GetRollPrompt(str, url, GameUI.Instance.tip);

        GameObject txtObj = transform.Find("txt").gameObject;
        ContentSizeFitter fitter = txtObj.GetComponent<ContentSizeFitter>();
        fitter.SetLayoutHorizontal();

        GameObject bg = transform.Find("bg").gameObject;
        RectTransform rect = bg.GetComponent<RectTransform>();
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(txtRect.sizeDelta.x + offsetX, txtRect.sizeDelta.y + offsetY);
        this.DOTweenObj(transform, floatTime);
    }
    private Transform GetRollPrompt2(string imageUrl, string url = "")
    {
        // string url = "Prefab/UI/Com/Prompt/Roll/RollPrompt";
        GameObject obj = UIMgr.Instance.AddImage(imageUrl, GameUI.Instance.tip);
        Transform transform = obj.transform;//设置字体挂点
        // this.SetRect(obj);
        // if (url == "")
        // {
        //     url = PromptMgr.rollUrl1;
        // }
        // GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建

        // Transform transform = obj.transform;//设置字体挂点
        // transform.SetParent(GameUI.Instance.tip.transform);

        // GameObject txtObj = transform.Find("bg").gameObject;
        // Image img = txtObj.GetComponent<Image>();
        // img.sprite = ResMgr.Instance.GetAssetCache<Sprite>(imageUrl);
        return transform;
    }
    private Transform GetRollPrompt(string str, string url, GameObject parent)
    {
        // string url = "Prefab/UI/Com/Prompt/Roll/RollPrompt";
        if (url == "")
        {
            url = PromptMgr.rollUrl1;
        }
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建

        Transform transform = obj.transform;//设置字体挂点
        transform.SetParent(parent.transform);
        this.SetRect(obj);

        // GameObject txtObj = transform.Find("txt").gameObject;
        TextMeshProUGUI txt = transform.GetComponentInChildren<TextMeshProUGUI>();
        txt.text = str;
        return transform;
    }

    private void DOTweenObj2(Transform transform, float _floatTime)
    {
        Vector3 pos = new Vector3(GameConfig.Instance.halfUIWidth, GameConfig.Instance.halfUIHeight, 0);
        pos = Vector3Utils.UIToScenesPoint(pos);
        transform.position = pos;
        Transform box = transform.Find("box");
        box.localScale = Vector3.one * 0.5f;
        Tweener tweener = box.DOScale(Vector3.one, 0.5f);
        // transform.DOMove(new Vector3(pos.x, pos.y + 100, pos.z), 0.5f);
        // tweener.SetDelay(_floatTime);
        TimeManager.Instance.Once(_floatTime, this.RmoveObj);
        // tweener.onRewind
        // float timeCount = 0.0f;
        // DOTween.To(() => timeCount, a => timeCount = a, 0.5f, 1.0f).OnComplete(() =>
        // {
        // word.DOMoveX(toPos.x, _floatTime);
        // transform.DOMoveY(pos.y + 200, _floatTime).OnComplete(() =>
        // {
        // GameObject.Destroy(transform.gameObject);
        //优化-使用管理池回收
        // });
        // }
        // );
    }
    /// <summary>
    /// 
    /// </summary>
    public void RmoveObjSpeak()
    {
        if (this.speakPrompt == null)
        {
            return;
        }
        TimeManager.Instance.RemoveLoop(RmoveObj);
        this.RmoveObj();
    }
    /// <summary>
    /// 
    /// </summary>
    private void RmoveObj()
    {
        this.speakPrompt.transform.DOKill();
        Transform box = this.speakPrompt.transform.Find("box");
        box.DOKill();
        GameObject.Destroy(this.speakPrompt);
        this.speakPrompt = null;
    }
    /// <summary>
    /// 
    /// </summary>
    private void DOTweenObj3(Transform transform, float _floatTime = 1f)
    {
        // Vector3 pos = new Vector3(GameConfig.Instance.halfUIWidth, GameConfig.Instance.halfUIHeight, 0);
        // transform.position = pos;
        Transform box = transform.Find("box");
        box.localScale = Vector3.one * 0.5f;
        Tweener tweener = box.DOScale(Vector3.one, 0.5f);
        // box.DOMove(new Vector3(pos.x, pos.y + 100, pos.z), 0.5f);

        // transform.localScale = Vector3.one * 0.5f;
        // transform.DOScale(Vector3.one, 0.5f);
        // transform.DOMove(new Vector3(pos.x, pos.y + 100, pos.z), 0.5f);

        // float timeCount = 0.0f;
        // DOTween.To(() => timeCount, a => timeCount = a, 0.3f, 0.7f).OnComplete(() =>
        {
            // word.DOMoveX(toPos.x, _floatTime);

            box.DOMoveY(box.position.y + 100, _floatTime).OnComplete(() =>
            {
                // Debug.Log(transform);
                GameObject.Destroy(transform.gameObject);
                //优化-使用管理池回收
            }).SetDelay(_floatTime);
        }
        // );
    }
    /// <summary>
    /// 
    /// </summary>
    private void DOTweenObj(Transform transform, float _floatTime = 1f)
    {
        Vector3 pos = new Vector3(GameConfig.Instance.halfUIWidth, GameConfig.Instance.halfUIHeight, 0);

        transform.position = Vector3Utils.UIToUIScenesPoint(pos);
        pos = transform.localPosition;

        transform.localScale = Vector3.one * 0.5f;
        transform.DOScale(Vector3.one, 0.5f);
        transform.DOLocalMove(new Vector3(pos.x, pos.y + 100, pos.z), 0.5f);

        // float timeCount = 0.0f;
        // DOTween.To(() => timeCount, a => timeCount = a, 0.5f, 1.0f).OnComplete(() =>
        {
            // word.DOMoveX(toPos.x, _floatTime);
            transform.DOLocalMoveY(pos.y + 200, 1).OnComplete(() =>
            {
                // Debug.Log(transform);
                GameObject.Destroy(transform.gameObject);
                //优化-使用管理池回收
            }).SetDelay(_floatTime);
        }
        // );
    }
    /// <summary>
    /// 
    /// </summary>
    private void SetRect(GameObject obj)
    {
        RectTransform rect = obj.GetComponent<RectTransform>();
        if (rect)
        {
            // rect.localScale = new Vector3(1, 1, 1);
            // rect.sizeDelta = new Vector2(GameConfig.Instance.gameUIWidth, GameConfig.Instance.gameUIHeight);
            rect.localScale = Vector3.one;
            rect.localPosition = Vector3.zero; // 注意PosZ也要设置，否则有可能会不显示
            rect.sizeDelta = obj.transform.parent.GetComponent<RectTransform>().sizeDelta;
            // rect.sizeDelta = UIMgr.Instance.canvas.transform.GetComponent<RectTransform>().sizeDelta;

        }
    }
    // public Vector3 WorldPointToUILocalPoint(Vector3 point, Transform target)
    // {
    //     //将世界坐标转为屏幕坐标
    //     Vector3 screenPoint = Camera.main.WorldToScreenPoint(point);

    //     return screenPoint;
    // }

}