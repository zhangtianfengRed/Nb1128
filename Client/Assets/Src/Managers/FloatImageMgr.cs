using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

public class FloatImageMgr : UnitySingleton<FloatImageMgr>
{
    // private FloatTextManager() { }

    /// <summary>
    /// 飘字时间
    /// </summary>
    // float _floatTime = 1;

    /// <summary>
    /// 上漂幅度
    /// </summary>
    const int _up = 80;

    public Transform Energy2D(string str, Vector3 pos)
    {
        string url = "Prefab/UI/Space/NumberImage";
        Transform word = this.Swpan2DTo2D(str, pos, url);//设置字体挂点
        Transform icon = word.Find("icon");
        Text txt = word.Find("txt").GetComponent<Text>();
        // txt.flexibleWidth
        // txt.font.RequestCharactersInTexture(str);

        // icon.localPosition = Vector3.left * txt.fontSize * str.Length / 2;
        icon.localPosition = new Vector3(10 - txt.fontSize * str.Length / 2, 0, 0);

        return word;
    }
    public Transform Swpan2DTo2D(string str, Vector3 pos, string url)
    {
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建
        Transform word = obj.transform;//设置字体挂点
        word.SetParent(GameUI.Instance.sceneUI.transform);
        word.GetComponentInChildren<Text>().text = str;
        word.position = pos;

        float posY = pos.y + 10;
        // posY = 1000;
        Tweener tw;
        // Tweener tw1 = word.DOMoveY(posY, _floatTime);
        // tw1.SetEase(Ease.Linear);
        // tw.SetDelay(_floatTime);
        float _floatTime1 = 0.2f;
        float _floatTime2 = 0.5f;
        float _floatTime3 = 0.8f;

        word.DOScale(Vector3.one * 1.2F, _floatTime1);
        word.DOMoveY(posY, _floatTime1);

        CanvasGroup CG = word.GetComponent<CanvasGroup>();
        CG.DOFade(0, _floatTime3).SetDelay(_floatTime1 + _floatTime2);

        tw = word.DOScale(Vector3.one * 1F, _floatTime3).SetEase(Ease.OutQuad).SetDelay(_floatTime1 + _floatTime2);
        word.DOMoveY(posY + 10, _floatTime3).SetDelay(_floatTime1 + _floatTime2);
        // word.DOCOLOR
        // tw.SetDelay(2f);
        tw.OnComplete(() =>
          {
            //   CanvasGroup CG = word.GetComponent<CanvasGroup>();
              CG.DOKill();
              word.DOKill();
              GameObject.Destroy(obj);
              //优化-使用管理池回收
          });
        return word;
    }
    /// <summary>
    /// 飘字
    /// </summary>
    /// <param name="str">文字</param>
    /// <param name="parent">挂点</param>
    public void Swpan3DTo2D(string str, Transform target, string url, float _floatTime = 0.5f)
    {
        // GameObject obj = GameObject.Instantiate(Resources.Load<GameObject>("Space/Word_hurt"));//优化-使用管理池创建
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建
        // obj.transform.SetParent(GameUI.Instance.sceneUI.transform);
        Transform word = obj.transform;//设置字体挂点

        // word.SetParent(UIMgr.Instance.canvas.transform);
        word.SetParent(GameUI.Instance.sceneUI.transform);
        word.GetComponentInChildren<Text>().text = str;
        Vector3 parentPOS = target.transform.position;

        // FcuntionUtils.World2ToUI(parentPOS, obj, Camera.main, Camera.main);
        // Vector3 pos = FcuntionUtils.GetScreenPos(Camera.main, parentPOS);
        Vector3 pos = this.WorldPointToUILocalPoint(parentPOS, obj.transform);
        //  Vector3 pos = new Vector3(Random.Range(-1.5f, 1.5f) + parentPOS.x, 0 + parentPOS.y, Random.Range(0, 1) + parentPOS.z);
        word.position = pos;
        // word.localPosition = pos;
        // Debug.Log(parentPOS);
        // Debug.Log(pos);
        // Vector3 point = new Vector3(Screen.width / 2, 0, Screen.height / 2);
        // word.LookAt(Camera.main.ScreenToWorldPoint(point));//字体和屏幕平行

        float posY = pos.y + _up;
        // posY = 1000;
        word.DOMoveY(posY, _floatTime).OnComplete(() =>
        {
            GameObject.Destroy(obj);
            //优化-使用管理池回收
        });
    }
    public Vector3 WorldPointToUILocalPoint(Vector3 point, Transform target = null)
    {
        //将世界坐标转为屏幕坐标
        Vector3 screenPoint = Camera.main.WorldToScreenPoint(point);
        // Vector3 screenPoint = Camera.main.WorldToViewportPoint(point);

        //将屏幕坐标转换到RectTransform的局部坐标中
        // Vector2 uiPosition;
        // RectTransformUtility.ScreenPointToLocalPointInRectangle(target.parent.GetComponent<RectTransform>(), screenPoint, Camera.main, out uiPosition);

        // RectTransformUtility.ScreenPointToLocalPointInRectangle(GameObject.Find("Canvas").GetComponent<RectTransform>(), Camera.main.WorldToScreenPoint(target.transform.position), Camera.main, out uiPosition);
        // GameObject go = Instantiate(Resources.Load<GameObject>("TextScreen"), GameObject.Find("CanvasScreen").transform);
        // go.transform.localPosition = screenPoint;

        return screenPoint;
    }
    public void MoneyIcon2Ds(Transform formTarget, Transform toTarget, string url, int times, float _floatTime = 1.0f)
    {


        for (int i = 0; i < times; i++)
        {
            float offectX = Random.Range(-10, 10);
            float offectY = Random.Range(-10, 10);
            this.MoneyIcon2D(formTarget, toTarget, url, offectX, offectY, _floatTime);
        }
    }
    private void MoneyIcon2D(Transform formTarget, Transform toTarget, string url, float offectX, float offectY, float _floatTime = 1.0f)
    {
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));

        Transform word = obj.transform;//设置字体挂点
        // word.SetParent(UIMgr.Instance.canvas.transform);
        word.SetParent(GameUI.Instance.sceneUI.transform);
        Vector3 parentPOS = formTarget.transform.position;

        Vector3 pos = this.WorldPointToUILocalPoint(parentPOS, obj.transform);
        pos.x += offectX;
        pos.y += offectY;
        word.position = pos;
        Vector3 toPos = this.WorldPointToUILocalPoint(toTarget.transform.position, obj.transform);
        Tweener tw = word.DOMove(toPos, _floatTime);
        tw.SetDelay(1f);
        // tw.Complete
        tw.OnComplete(() =>
                {
                    GameObject.Destroy(obj);
                });
        // posY = 1000;
        // float timeCount = 0.0f;
        // DOTween.To(() => timeCount, a => timeCount = a, 0.5f, 1.0f).OnComplete(() =>
        // {word.DOMoveX(toPos.x, _floatTime);

        // word.DOMoveY(toPos.y, _floatTime).OnComplete(() =>
        // {
        //     GameObject.Destroy(obj);
        //     //优化-使用管理池回收
        // });
        // }
        // );
    }


}

