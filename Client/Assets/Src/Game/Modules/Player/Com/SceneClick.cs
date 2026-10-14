using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>
/// 
/// 长工
/// 2023-08-25 21:16
/// </summary>
public class SceneClick : MonoBehaviour
{
    public event System.Action<string, FunctionUtils.Handler<string>, bool> SceneClickEvent;//场景点击
    public void OnSceneClickEvent(string name, FunctionUtils.Handler<string> handler, bool flag)
    {
        this.SceneClickEvent(name, handler, flag);
    }
    //
    public static SceneClick Instance;
    public event System.Action MouseButtonDown;//场景点击
    public event System.Action MouseButtonUp;//场景点击

    // public delegate void VoidDelegate();
    // public VoidDelegate callBack = null;
    protected Camera cam;
    private Vector3 lastPos;
    private Vector3 currentPos;
    //
    public Dictionary<string, FunctionUtils.Handler<string>> callBacks;
    private string pierceName;
    private bool isPierceUI;//是否穿透UI
    //
    private string currName;

    public void Init()
    {
        this.cam = this.GetComponent<Camera>();
        this.callBacks = new Dictionary<string, FunctionUtils.Handler<string>>();
        this.currName = this.pierceName = "";
        SceneClick.Instance = this;

        this.SceneClickEvent += OnSceneClick;
    }
    // public override void Init()
    // {
    //     base.Init();
    //     this.cam = GameUI.Instance.mainCamera;
    //     this.callBacks = new Dictionary<string, FunctionUtils.Handler>();
    //     this.pierceName = "";
    // }
    // public override void Show()
    // {
    //     base.Show();
    //     SeaMgr.Instance.SceneClick += OnSceneClick;
    // SeaMgr.Instance.SceneClickPierceUI += OnSceneClickPierceUI;
    // }
    // public override void Hide()
    // {
    //     base.Hide();
    //     SeaMgr.Instance.SceneClick -= OnSceneClick;
    // SeaMgr.Instance.SceneClickPierceUI -= OnSceneClickPierceUI;

    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnSceneClickPierceUI(string name)
    // {
    //     this.pierceName = name;
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnSceneClick(string name, FunctionUtils.Handler<string> handler, bool flag)
    {
        if (flag)
        {
            this.callBacks[name] = handler;
        }
        else
        {
            if (this.callBacks.ContainsKey(name))
            {
                this.callBacks.Remove(name);
            }
        }
    }
    void Update()
    {
        // if (SeaMgr.Instance.OrStop())
        // if (SeaMgr.Instance.OrStopCamerasNum() && this.pierceName == "")
        // {
        //     return;
        // }
        if (Input.GetMouseButtonDown(0))
        {
            EventSystem eventSystem = EventSystem.current;
            PointerEventData pointerEventData = new PointerEventData(eventSystem);
            pointerEventData.position = Input.mousePosition;
            List<RaycastResult> uiRaycastResultCache = new List<RaycastResult>();
            eventSystem.RaycastAll(pointerEventData, uiRaycastResultCache);
            if (uiRaycastResultCache.Count == 0)
            {
                if (this.MouseButtonDown != null)
                    this.MouseButtonDown();

            }
            // Camera camera = this.gameObject.GetComponent<Camera>();
            // this.fieldOfView = camera.fieldOfView;

            // currentPos = Input.mousePosition;
            // timer = 0;
            RaycastHit hitInfo;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out hitInfo, 200f))
            {
                //划出射线 只有在Scene视图中才能看到
                // Debug.DrawLine(ray.origin, hitInfo.point);
                GameObject go = hitInfo.collider.gameObject;
                // print(btnName);
                // screenSpace = cam.WorldToScreenPoint(go.transform.position);
                // offset = go.transform.position - cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, Input.mousePosition.z));
                //物体的名字
                // raycastName = go.name;
                //组件的名字
                if (this.callBacks.ContainsKey(go.name))
                {
                    lastPos = Input.mousePosition;
                    this.currName = go.name;
                    if (this.pierceName != "")
                    {
                        if (this.currName == this.pierceName)
                        {
                            this.isPierceUI = true;
                        }
                        else
                        {
                            return;
                        }
                    }

                }
            }
        }

        // click = mouseSingleClick ? Input.GetMouseButtonDown(0) : Input.GetMouseButton(0);
        if (Input.GetMouseButtonUp(0))
        {
            if (this.MouseButtonUp != null)
                this.MouseButtonUp();
            if (this.currName == "")
            {
                return;
            }
            currentPos = Input.mousePosition;
            float mathY = Mathf.Abs(currentPos.y - lastPos.y);
            if (mathY > 10f)
            {
                return;
            }
            if (this.isPierceUI)
            {
                this.callBacks[this.pierceName](this.pierceName);
                this.pierceName = "";
                this.isPierceUI = false;
                return;
            }
            lastPos = Vector3.zero;
            EventSystem eventSystem = EventSystem.current;
            PointerEventData pointerEventData = new PointerEventData(eventSystem);
            pointerEventData.position = Input.mousePosition;
            List<RaycastResult> uiRaycastResultCache = new List<RaycastResult>();
            eventSystem.RaycastAll(pointerEventData, uiRaycastResultCache);
            if (uiRaycastResultCache.Count != 0)
            {
                //点击到UI
                // return;
                GameObject go = uiRaycastResultCache[0].gameObject;
                if (go.GetComponent<RectTransform>() != null)
                {
                    return;
                }
            }


            // Debug.Log("鼠标：" + go.name + "点击：" + this.currName);
            //组件的名字
            // if (go.name == this.currName)
            {
                if (this.callBacks.ContainsKey(this.currName))
                {
                    GameLog.Log("点击：" + this.currName);
                    this.callBacks[this.currName](this.currName);
                    this.currName = "";
                }
                // Debug.Log("22");
                // if (callBack != null)
                // {
                //     callBack();
                // }
            }

        }
    }
}