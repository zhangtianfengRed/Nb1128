
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// 引导蒙版
/// 长工
/// 2022-09-05 21:30
/// </summary>
public class BaseGuideItem : MonoBehaviour
{
    public GuideItemData itemData;
    protected Transform txtBox; //
    private RawImage bg; //遮罩图片
    protected Transform arrowBox; //箭头
    private RectTransform _rectTrans;
    private Material _materia;
    Canvas _canvas;
    private EventPenetrate ev;
    private GameObject guide;
    // protected GameObject target;

    bool ShowTween = false;
    float CurRadNum;
    // Action Tweencallback;

    // --- 自动跳过机制 ---
    // 1) 玩家无操作超过 10 秒：跳过当前引导步骤
    // 2) 引导异常（例如 Button 类型目标 UI 未找到/失活）持续超过 3 秒：跳过当前引导步骤
    private const float InactivitySkipSeconds = 10f;
    private const float ErrorSkipSeconds = 3f;
    private float _lastInputTime;
    private float _missingTargetTime;
    private bool _skipRequested;

    // bool callback = false;
    // public static BaseGuideMask Instance
    // {
    //     private set;
    //     get;
    // }

    void Awake()
    {
        // Instance = this;
        Button btn = this.GetComponentInChildren<Button>();
        btn.onClick.AddListener(this.OnPointerClick);

        this.txtBox = this.transform.Find("box");
        this.arrowBox = this.transform.Find("arrowBox");
        this.bg = this.transform.Find("GuideBg").GetComponent<RawImage>();
        _materia = this.bg.material;
        _rectTrans = this.bg.GetComponent<RectTransform>();
        ev = this.bg.GetComponent<EventPenetrate>();
        _canvas = GameUI.Instance.canvas;
    }

    public virtual void OnStart(GuideItemData itemData)
    {
        this.itemData = itemData;
        // SeaMgr.Instance.OnChangeStopCamerasNum(true);
        this.OnReset();

        guide = this.gameObject;
        // _rawImage.color = new Color(1, 1, 1, 1);
        ShowTween = false;
        this.InitTxt();
        this.bg.gameObject.SetActive(itemData.type != EGuideParaType.Weak);

        // 超时计时器重置（使用 unscaled，避免 Time.timeScale 影响引导）
        _lastInputTime = Time.unscaledTime;
        _missingTargetTime = 0f;
        _skipRequested = false;
        // TransportMgr.Instance.OnChangeDigPause(true);
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnReset()
    {
        this.arrowBox.gameObject.SetActive(false);
        this.bg.gameObject.SetActive(false);
        this.txtBox.gameObject.SetActive(false);

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt()
    {
        this.txtBox.gameObject.SetActive(this.itemData.des != "");
        this.txtBox.Find("txt").GetComponent<TextMeshProUGUI>().text = this.itemData.des;
    }
    public virtual void OnFinish()
    {
        GuideMgr.Instance.OnFinish(this.itemData);
    }
    // public virtual void OnStory()
    // {
    // this.gameObject.SetActive(false);
    // PanelOpen.StoryGuide(int.Parse(this.Ref.para), this.OnFinish);
    // }
    /// <summary>
    /// 
    /// </summary>
    // public virtual void SetTarget(GameObject target)
    // {
    //     this.target = target;
    // RectTransform rec = target.GetComponent<RectTransform>();
    // float offset = this.GetTargetRad(rec);
    // Vector2 pos, bool is3D

    // }
    /// <summary>
    /// 
    /// </summary>
    // protected void OnChangeBg(Vector2 pos, bool is3D)
    // {
    //     float offset = 100;
    //     this.gameObject.SetActive(true);
    //     ShowTween = true;
    //     if (is3D)
    //     {
    //         // SeaMgr.Instance.OnSceneClickPierceUI(target.name);
    //     }
    //     else
    //     {
    //         ev.SetTargetImage(target);
    //     }
    //     // _rectTrans.sizeDelta = Vector2.zero;
    //     // _materia.SetFloat("_MaskType", 0f);//给材质设置显示类型，0为圆形，1为矩形
    //     // CurRadNum = offset;
    //     // _materia.SetVector("_Origin", new Vector4(pos.x, pos.y, offset + 1000, 20));//设置中心点
    // }
    /// <summary>
    /// 
    /// </summary>
    public virtual void Dispose()
    {
        // SeaMgr.Instance.OnChangeStopCamerasNum(false);
        // TransportMgr.Instance.OnChangeDigPause(false);
        // GameObject.Destroy(this.gameObject);
        this.CloseGuideMask();
    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnChangeBg(bool flag)
    {
        // if (flag)
        // {
        //     _materia.SetColor("_Color", new Color(0, 0, 0, 0.78f));
        // }
        // else
        // {
        //     _materia.SetColor("_Color", Color.clear);
        // }
    }
    public virtual void OnPointerClick()
    {
        if (this.itemData.type == EGuideParaType.Button)
        {
            return;
        }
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
        Debug.Log("点击了：" + this.itemData.type);
        // EventMgr.Dispatcher(GameEventType.OnPointerClick, eventData.pointerEnter);
        this.OnFinish();
    }
    // public void CreateMaskClick(UnityAction Clickcallback, Action callback, bool black = false)
    // {
    //     ShowGuideMask(() =>
    //     {
    //         if (guide != null)
    //         {
    //             if (black)
    //             {
    //                 _rawImage.color = new Color(0, 0, 0, 1);
    //             }
    //             else
    //             {
    //                 _rawImage.color = new Color(1, 1, 1, 0);
    //             }

    //             guide.GetComponent<Button>().onClick.RemoveAllListeners();
    //             guide.GetComponent<Button>().onClick.AddListener(Clickcallback);
    //             callback();
    //         }
    //     });
    // }



    /// <summary>
    /// 创建圆形点击区域
    /// </summary>
    /// <param name="target">目标位置</param>
    /// <param name="offeset">大小偏移量</param>
    /// <param name="CallBack">点击的回调</param>
    public void CreateCircleMaskoffset(GameObject target, float offset = 0, Action callback = null)
    {
        if (target != null)
        {
            // 确保UI布局已完成，强制更新Canvas
            Canvas.ForceUpdateCanvases();
            
            RectTransform rec = target.GetComponent<RectTransform>();
            if (rec != null)
            {
                CreateCircleMask(GetTargetCenter(rec), GetTargetRad(rec) + offset, target);
            }
            // Tweencallback = null;
            // Tweencallback = callback;
        }
    }


    /// <summary>
    /// 创建圆形点击区域
    /// </summary>
    /// <param name="target">目标位置</param>
    /// <param name="offeset">大小偏移量</param>
    /// <param name="CallBack">点击的回调</param>
    // public void CreateCircleMaskPos(GameObject target, float offset, float x, float y, Action callback = null)
    // {
    //     if (target != null)
    //     {
    //         RectTransform rec = target.GetComponent<RectTransform>();
    //         CreateCircleMask(GetTargetCenter(rec, x, y), GetTargetRad(rec) + offset, target);
    //         // Tweencallback = null;
    //         // Tweencallback = callback;
    //     }
    // }


    /// <summary>
    /// 创建圆形点击区域
    /// </summary>
    /// <param name="pos">圆心的屏幕位置</param>
    /// <param name="rad">圆的半径</param>
    /// <param name="CallBack">点击的回调</param>
    public void CreateCircleMask(Vector3 pos, float rad, GameObject target)
    {
        ShowGuideMask(() =>
        {
            ShowTween = true;
            ev.SetTargetImage(target);
            _rectTrans.sizeDelta = Vector2.zero;
            _materia.SetFloat("_MaskType", 0f);//给材质设置显示类型，0为圆形，1为矩形
            CurRadNum = rad - 30;
            _materia.SetVector("_Origin", new Vector4(pos.x, pos.y, rad + 1000, 20));//设置中心点
            Debug.Log("CreateCircleMask=" + CurRadNum);
        });

    }

    /// <summary>
    /// 创建矩形点击区域
    /// </summary>
    /// <param name="obj">目标位置</param>
    /// <param name="CallBack">回调</param>
    // public void CreateRectangleMask(GameObject target, Action callback)
    // {
    //     if (target != null)
    //     {
    //         RectTransform rec = target.GetComponent<RectTransform>();
    //         Vector3[] _corners = new Vector3[4];
    //         rec.GetWorldCorners(_corners);
    //         Vector2 pos1 = WorldToCanvasPos(_corners[0]);//选取左下角
    //         Vector2 pos2 = WorldToCanvasPos(_corners[2]);//选取右上角
    //         CreateRectangleMaskRect(pos1, pos2, target);
    //         // Tweencallback = null;
    //         // Tweencallback = callback;
    //     }
    //     else
    //     {
    //         CreateRectangleMaskRect(new Vector2(0, 0), new Vector2(0, 0), target);
    //         // Tweencallback = null;
    //         // Tweencallback = callback;
    //     }
    // }

    /// <summary>
    /// 创建矩形点击区域
    /// </summary>
    /// <param name="pos">矩形的屏幕位置</param>
    /// <param name="pos1">左下角位置</param>
    /// <param name="pos2">右上角位置</param>
    /// <param name="CallBack">回调</param>
    // public void CreateRectangleMaskRect(Vector3 pos1, Vector3 pos2, GameObject target)
    // {
    //     ShowGuideMask(() =>
    //     {
    //         // callback = true;
    //         ev.SetTargetImage(target);
    //         _rectTrans.sizeDelta = Vector2.zero;
    //         _materia.SetFloat("_MaskType", 1.0f);
    //         _materia.SetVector("_Origin", new Vector4(pos1.x, pos1.y, pos2.x, pos2.y));
    //     });
    // }

    /// <summary>
    /// 获取对象RectTransform的半径
    /// </summary>
    /// <param name="rect"></param>
    /// <returns></returns>
    public float GetTargetRad(RectTransform rect)
    {
        Vector3[] _corners = new Vector3[4];
        rect.GetWorldCorners(_corners);
        //计算最终高亮显示区域的半径       
        float _radius = Vector2.Distance(WorldToCanvasPos(_corners[0]),
                     WorldToCanvasPos(_corners[2])) / 2f;
        return _radius;
    }

    /// <summary>
    /// 获取对象RectTransform的中心点
    /// </summary>
    /// <param name="rect"></param>
    /// <returns></returns>
    public Vector2 GetTargetCenter(RectTransform rect)
    {
        Vector3[] _corners = new Vector3[4];
        rect.GetWorldCorners(_corners);

        float x = _corners[0].x + ((_corners[3].x - _corners[0].x) / 2f);
        float y = _corners[0].y + ((_corners[1].y - _corners[0].y) / 2f);
        Vector3 centerWorld = new Vector3(x, y, 0);
        Vector2 center = WorldToCanvasPos(centerWorld);
        return center;
    }
    /// <summary>
    /// 获取对象RectTransform的中心点
    /// </summary>
    /// <param name="rect"></param>
    /// <returns></returns>
    // public Vector2 GetTargetCenter(RectTransform rect, float _x, float _y)
    // {
    //     Vector3[] _corners = new Vector3[4];
    //     rect.GetWorldCorners(_corners);//获得对象的四个角坐标

    //     float x = _corners[0].x + ((_corners[3].x - _corners[0].x) / 2f);
    //     float y = _corners[0].y + ((_corners[1].y - _corners[0].y) / 2f);
    //     Vector3 centerWorld = new Vector3(x + _x, y + _y, 0);
    //     Vector2 center = WorldToCanvasPos(centerWorld);
    //     return center;
    // }


    /// <summary>
    /// 世界坐标向画布坐标转换
    /// </summary>
    /// <param name="world">世界坐标</param>
    /// <returns>返回画布上的二维坐标</returns>
    private Vector2 WorldToCanvasPos(Vector3 world)
    {
        if (null == _canvas) _canvas = gameObject.GetComponent<Canvas>();
        Vector2 position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas.transform as RectTransform,
            world, _canvas.GetComponent<Camera>(), out position);
        return position;
    }
    public void ShowGuideMask(Action callback)
    {
        ShowTween = false;
        if (_rectTrans == null)
        {
            // GameObject obj = Resources.Load<GameObject>("GuideMode/GuideSystem");
            // guide = Instantiate((GameObject)obj, transform);
            // _rectTrans = guide.GetComponent<RectTransform>();
            // bg = guide.GetComponent<RawImage>();
            // bg.color = new Color(1, 1, 1, 1);
            // _materia = bg.material;

            // ev = guide.GetComponent<EventPenetrate>();
            callback();

        }
        else
        {
            callback();
        }
    }
    /// <summary>
    /// 将可点击区域设置为空
    /// </summary>
    public void SetTargetNil()
    {
        if (ev != null)
        {
            ev.SetTargetImage(null);
        }
    }

    /// <summary>
    /// 关闭引导遮罩
    /// </summary>
    public void CloseGuideMask()
    {
        if (guide != null)
        {
            bg = null;
            _rectTrans = null;
            if (_materia != null)
            {
                _materia.SetFloat("_MaskType", 1.0f);
                _materia.SetVector("_Origin", new Vector4(0, 0, 0, 0));
                _materia = null;
            }
            Destroy(guide);
        }
    }
    // float TweenTime = 0;
    protected void Update()
    {
        // 先做超时判定，再做点击命中判定（避免 truckObj==null 直接 return 导致无操作超时失效）
        if (this.itemData != null && !_skipRequested && GuideMgr.Instance != null)
        {
            if (HasUserInputDown())
            {
                _lastInputTime = Time.unscaledTime;
            }

            // 10 秒无任何输入：跳过当前步骤
            if (Time.unscaledTime - _lastInputTime >= InactivitySkipSeconds)
            {
                _skipRequested = true;
                GuideMgr.Instance.SkipCurrentGuideStep($"玩家 {InactivitySkipSeconds}s 无操作");
                return;
            }

            // 3 秒异常持续：跳过当前步骤（目前以“Button 类型且目标 UI 为空/失活”为异常来源）
            if (this.itemData.type == EGuideParaType.Button)
            {
                GameObject target = this.itemData.truckObj;
                bool missing = target == null || !target.activeInHierarchy;
                if (missing)
                {
                    _missingTargetTime += Time.unscaledDeltaTime;
                    if (_missingTargetTime >= ErrorSkipSeconds)
                    {
                        _skipRequested = true;
                        GuideMgr.Instance.SkipCurrentGuideStep($"目标UI缺失/失活持续 {ErrorSkipSeconds}s");
                        return;
                    }
                }
                else
                {
                    _missingTargetTime = 0f;
                }
            }
        }

        if (ShowTween)
        {
            // Debug.Log("ShowTween:" + ShowTween);
            if (_materia != null)
            {
                float time = Time.unscaledDeltaTime;

                Vector4 mateV4 = _materia.GetVector("_Origin");
                if (mateV4.z <= CurRadNum + 10)
                {
                    // Debug.Log("mateV4.z:" + mateV4.z);
                    ShowTween = false;
                    return;
                }
                mateV4.z = Mathf.Lerp(mateV4.z, CurRadNum, 15f * time);
                _materia.SetVector("_Origin", mateV4);
            }

        }
        // if (callback)
        // {
        //     if (Tweencallback != null)
        //     {
        //         Tweencallback();

        //     }
        //     callback = false;
        // }
        if (this.itemData == null || this.itemData.truckObj == null)
        {
            return;
        }
        if (Input.GetMouseButtonDown(0))
        {
            EventSystem eventSystem = EventSystem.current;
            PointerEventData pointerEventData = new PointerEventData(eventSystem);
            pointerEventData.position = Input.mousePosition;
            List<RaycastResult> uiRaycastResultCache = new List<RaycastResult>();
            eventSystem.RaycastAll(pointerEventData, uiRaycastResultCache);
            if (uiRaycastResultCache.Count != 0)
            {
                Debug.Log("当前对象：" + this.itemData.truckObj.name);
                string objName;
                Transform targetTrans = this.itemData.truckObj != null ? this.itemData.truckObj.transform : null;
                for (int i = 0; i < uiRaycastResultCache.Count; i++)
                {
                    GameObject hitObj = uiRaycastResultCache[i].gameObject;
                    objName = hitObj.name;
                    Debug.Log("点击：" + objName);
                    if ("GuideBg" == objName)
                    {
                        // 遮罩本身不算点击目标，跳过继续检查其它命中项
                        continue;
                    }
                    // 允许点击到目标本体、目标子节点（常见：Text/Icon）、或目标的父节点（某些UI结构会命中父节点Graphic）
                    if (targetTrans != null)
                    {
                        Transform hitTrans = hitObj.transform;
                        if (hitTrans == targetTrans || hitTrans.IsChildOf(targetTrans) || targetTrans.IsChildOf(hitTrans))
                        {
                            this.OnFinish();
                            return;
                        }
                    }

                }
                // uiRaycastResultCache[0].gameObject.name == this.itemData.truckObj.name
                // Debug.Log("点击：" + uiRaycastResultCache[0].gameObject.name + "点击数量：" + uiRaycastResultCache.Count);
                // if (this.MouseButtonDown != null)
                //     this.MouseButtonDown();

            }

        }
    }

    private static bool HasUserInputDown()
    {
        // 鼠标任意键按下
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
        {
            return true;
        }
        // 键盘任意键按下
        if (Input.anyKeyDown)
        {
            return true;
        }
        // 触摸开始（移动端）
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).phase == TouchPhase.Began)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public void OnDestroy()
    {
        CloseGuideMask();
    }
}
