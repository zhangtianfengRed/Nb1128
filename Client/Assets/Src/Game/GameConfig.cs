using UnityEngine;

public class GameConfig : Singleton<GameConfig>
{
    public static bool gameDebug;
    public static bool game1080;
    public Config config;
    public int uiWidth = 1080;//ui实际
    public int uiHeight = 1350;
    public float uiSize = 1;
    public float uiSizeY = 1;
    public float gameUIWidth;//ui实际
    public float gameUIHeight;
    public float halfUIWidth;//ui实际一半
    public float halfUIHeight;
    public float sceneWidth;//场景
    public float sceneHeight;//场景
    public float stageWidth;//实际舞台
    public float stageHeight;//实际舞台
    public float cameraY;//像素比例
    public float uiBL;//像素比例
    public float YZProportion;//像素比例
    public float XZProportion2;//像素比例
    public float yToXcoefficient;//Y转成X系数

    public void Init()
    {
        this.config = new Config();
        this.stageWidth = Screen.width;
        this.stageHeight = Screen.height;
        this.gameUIWidth = this.uiWidth;
        this.gameUIHeight = this.stageHeight * this.uiWidth / this.stageWidth;
        this.uiBL = this.uiWidth / this.stageWidth;
        // this.uiSize = this.stageWidth / this.uiWidth;
        // this.uiSizeY = this.stageHeight / this.uiHeight;

        this.uiSizeY = this.stageWidth / this.uiWidth;
        this.uiSize = this.stageHeight / this.uiHeight;

        this.XZProportion2 = this.stageWidth / this.stageHeight;
        this.yToXcoefficient = Mathf.Tan(18 * Mathf.Deg2Rad) * 2;
        this.YZProportion = this.uiWidth / this.uiHeight;

        this.halfUIWidth = this.stageWidth / 2;
        this.halfUIHeight = this.stageHeight / 2;

        // this.stageWidth 
        Debug.Log(Screen.safeArea);
        // Debug.Log(Camera.main.transform.lossyScale);

        GameLog.Log("gameUIWidth=" + gameUIWidth + "gameUIHeight=" + gameUIHeight +
         "WHProportion=" + YZProportion + "yToXcoefficient=" + yToXcoefficient
         + "uiBL=" + uiBL + "uiSize=" + uiSize + "uiSizeY=" + uiSizeY
         );
        // for (int i = 0; i < 1000; i++)
        // {
        //     Debug.Log(UnityEngine.Random.Range(1, 3));
        // }
    }
    public void UpdateWidth(float y)
    {
        // this.uiBL
        this.cameraY = y;
        // float yy = Mathf.Sqrt(Mathf.Pow(y, 2) + Mathf.Pow(y, 2)); //* 2.6F;
        float xx = this.yToXcoefficient * y;

        // this.sceneWidth = xx;
        this.sceneHeight = xx / this.YZProportion; //* 2;
        this.sceneWidth = this.sceneHeight * this.XZProportion2; //* 2;
        // this.sceneHeight = xx / 0.625F; //* 2;

        Debug.Log("y=" + y + "sceneWidth=" + this.sceneWidth + "sceneHeight=" + this.sceneHeight + "xx=" + xx);
    }
    public float UpdateHeightByScene(float y)
    {
        y = this.cameraY - y;
        // float xx = Mathf.Sqrt(Mathf.Pow(y, 2) + Mathf.Pow(y, 2)); //* 2.6F;
        float xx = this.yToXcoefficient * y;

        float zz = xx / this.YZProportion;
        return zz;
    }
    public float UpdateWidthByScene(float y)
    {
        y = this.cameraY - y;
        // float xx = Mathf.Sqrt(Mathf.Pow(y, 2) + Mathf.Pow(y, 2)); //* 2.6F;
        float xx = this.yToXcoefficient * y;

        return xx;
    }
    public Vector3 UpdateVector3(Vector3 v3)
    {
        return v3 * uiBL;
    }
    public Vector3 GetUIVector3(Vector3 pos, float w, float h)
    {
        w *= this.uiSize;
        h *= this.uiSize;
        if (pos.x < w)
        {
            pos.x = w;
        }
        else if (pos.x + w > GameConfig.Instance.stageWidth)
        {
            pos.x = GameConfig.Instance.stageWidth - w;
        }
        if (pos.y < h)
        {
            pos.y = h;
        }
        else if (pos.y + h > GameConfig.Instance.stageHeight)
        {
            pos.y = GameConfig.Instance.stageHeight - h;
        }
        return pos;
    }
    /// <summary>
    /// 
    /// </summary>
    public float GetCanvasW()
    {
        return this.stageWidth / this.uiSizeY;
    }
    /// <summary>
    /// 
    /// </summary>
    public void InitFps(FPS fps, bool flag)
    {
        // fps.isOpen = flag;
        this.config.fps = fps;
#if UNITY_EDITOR
        this.config.fps.enabled = flag;
#else
        // FPS 显示仅 Editor 生效：其他平台强制不显示
        this.config.fps.enabled = false;
#endif
    }
}
public class Config
{
    public FPS fps;
    public bool VibrationOn = true;
    public bool isDebug = true;
    //版本号
    public string version = "22092301";

}