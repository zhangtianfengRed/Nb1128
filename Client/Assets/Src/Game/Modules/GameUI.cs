using UnityEngine;

public class GameUI : Singleton<GameUI>
{
    public GameObject top;
    public GameObject tip;//界面tip
    public GameObject ui;//界面UI
    public GameObject sceneUI;//场景UI
    public GameObject sceneTip;//场景UI
    public Camera mainCamera;//主摄像头
    public Vector3 mainCameraPos;//主摄像头
    // public Camera orthCamera;//正交摄像头
    public Camera UIcamera;//UI摄像头
    public Camera sceneUIcamera;//sceneUI摄像头
    public RectTransform rectTransform;//UI摄像头
    public Canvas canvas;
    public Canvas sceneCanvas;

    public void Init()
    {
        UIMgr.Instance.canvas = this.canvas = GameObject.Find("Canvas").GetComponent<Canvas>();

        this.sceneCanvas = GameObject.Find("SceneCanvas").GetComponent<Canvas>();
        this.sceneUI = this.AddUI(this.sceneCanvas);
        this.sceneUI.name = "sceneUI";
        this.sceneTip = this.AddUI(this.sceneCanvas);
        this.sceneTip.name = "sceneTip";

        this.ui = this.AddUI(this.canvas);
        this.ui.name = "ui";
        this.tip = this.AddUI(this.canvas);
        this.tip.name = "tip";
        this.top = this.AddUI(this.canvas);
        this.top.name = "top";

        this.mainCamera = GameObject.Find("Main Camera").GetComponent<Camera>();
        this.sceneUIcamera = GameObject.Find("SceneCamera").GetComponent<Camera>();
        // this.orthCamera = GameObject.Find("OrthCamera").GetComponent<Camera>();
        this.UIcamera = GameObject.Find("UICamera").GetComponent<Camera>();
        this.rectTransform = this.canvas.GetComponent<RectTransform>();
        this.mainCameraPos = this.mainCamera.transform.position;
    }
    private GameObject AddUI(Canvas canvas)
    {
        GameObject obj = new GameObject();
        // GameObject.Instantiate(obj);
        obj.transform.SetParent(canvas.transform);
        RectTransform rect = obj.AddComponent<RectTransform>();
        // rect.rect.width = GameConfig.Instance.gameUIWidth;
        // rect.rect.height = GameConfig.Instance.gameUIHeight;
        // rect.sizeDelta = new Vector2(GameConfig.Instance.gameUIWidth, GameConfig.Instance.gameUIHeight);
        // rect.sizeDelta = new Vector2(GameConfig.Instance.stageWidth, GameConfig.Instance.stageHeight);
        // rect.sizeDelta = new Vector2(1080, 2412);
        // rect.position = new Vector3(0, 0, 0);
        // rect.pivot = new Vector2(0, 0);
        // rect.localScale = new Vector3(1, 1, 1);
        // rect.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left,0,100);
        // rect.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right,0,100);
        // rect.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top,0,100);
        // rect.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom,0,100);
        // rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,0,100);
        // rect.offsetMin = new Vector2(0.0f, 0.0f);
        // rect.offsetMax = new Vector2(1.0f, 1.0f);
        // rect.rect.left = 0;
        rect.localScale = Vector3.one;
        rect.localPosition = Vector3.zero; // 注意PosZ也要设置，否则有可能会不显示
        if (GameConfig.game1080)
        {
            rect.sizeDelta = new Vector2(GameConfig.Instance.uiWidth, GameConfig.Instance.uiHeight);
        }
        else
        {
            rect.sizeDelta = UIMgr.Instance.canvas.transform.GetComponent<RectTransform>().sizeDelta;
        }

        return obj;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnResetCamera()
    {
        this.mainCamera.transform.position = this.mainCameraPos;
    }
}
