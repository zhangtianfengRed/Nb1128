/// <summary>
/// 
/// 长工
/// 2023-04-02 17:33
/// </summary>
public class GMMgr : BaseMgr<GMMgr>, IMgr
{
    public static string BuildTime = "LastBuildTime";

    //
    public GMVO vo;
    public GMData data;

    public override void Init()
    {
        base.Init();

        this.vo = GameData.Instance.gmVO;
        this.data = new GMData();
    }
    public override void InitData()
    {
        base.InitData();

        this.data.isSkipGuide = this.vo.SkipGuide == 1;

        // FPS 显示：仅 Editor 生效。
        // 非 Editor：强制关闭（不改 GMVO 存档，避免影响回到 Editor 的调试习惯）。
#if UNITY_EDITOR
        this.OnChangeSkipFPS(this.vo.ShowFps == 1);
#else
        this.ApplyFpsEnabled(false);
#endif
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnAddFish(int placeId, int type, int lv)
    // {
    //     FishRef fishRef;
    //     fishRef = FishMgr.Instance.GetFishRefByType(placeId, type, lv);
    //     FishMgr.Instance.SetFishLvListByRef(fishRef, lv);
    //     PlaceMgr.Instance.OnChangeFishLv();
    // }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSkipGuide(bool val)
    {
        this.data.isSkipGuide = val;
        this.vo.SkipGuide = val ? 1 : 0;
        if (val)
        {
            // GuideMgr.Instance.vo.GuideId = (int)EGuideId.EndId;
            // GuideMgr.Instance.data.isGuide = false;
            // ModuleOpenMgr.Instance.OnChangeOpen();
        }

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSkipFPS(bool val)
    {
        // FPS 显示仅 Editor 生效：其他平台无论如何都不允许开启
        if (!PlatformFeatureGate.IsFPSEnabled())
        {
            ApplyFpsEnabled(false);
            return;
        }

        this.vo.ShowFps = val ? 1 : 0;

        // 兼容：若未通过 GameConfig.InitFps 显式注册，则这里兜底查找一次 FPS 组件
        ApplyFpsEnabled(val);
        if (val)
        {
            // GuideMgr.Instance.vo.GuideId = (int)EGuideId.EndId;
            // GuideMgr.Instance.data.isGuide = false;
            // ModuleOpenMgr.Instance.OnChangeOpen();
        }

    }

    private void ApplyFpsEnabled(bool enabled)
    {
        // 兼容：若未通过 GameConfig.InitFps 显式注册，则这里兜底查找一次 FPS 组件
        if (GameConfig.Instance != null && GameConfig.Instance.config != null && GameConfig.Instance.config.fps == null)
        {
            FPS fps = UnityEngine.Object.FindObjectOfType<FPS>(true);
            if (fps != null)
            {
                GameConfig.Instance.config.fps = fps;
            }
        }

        if (GameConfig.Instance != null && GameConfig.Instance.config != null && GameConfig.Instance.config.fps != null)
        {
            GameConfig.Instance.config.fps.enabled = enabled;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnClearData()
    {
        this.vo.IsClearData = 1;
    }
}