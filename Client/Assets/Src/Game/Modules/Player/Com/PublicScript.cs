using DG.Tweening;
using UnityEngine;
/// <summary>
/// 公共脚本
/// 长工
/// 2023-07-14 15:30
/// </summary>
public class PublicScript : BaseUI
{
    public static PublicScript Instance;

    //
    public LoggerManager loggerManager;
    public SceneClick sceneClick;
    public TipsCenter tipsCenter;
    public SoundCenter soundCenter;

    private float nextAudioHealthCheckTime = 0f;
    public override void Init()
    {
        base.Init();

        PublicScript.Instance = this;

        // 后台运行：
        // - 当前工程 ProjectSettings 里 runInBackground=0（默认不后台跑）
        // - 微信 WASM 构建流程也会强制 PlayerSettings.runInBackground=false
        // 这里仅对 Editor/Standalone 做运行时兜底，避免切后台/失焦后 Update/LateUpdate 停止，表现为“不能后台运行”。
#if UNITY_EDITOR || UNITY_STANDALONE
        Application.runInBackground = true;
#endif

        if (GameConfig.gameDebug)
        {
            this.loggerManager = this.gameObject.AddComponent<LoggerManager>();
            this.loggerManager.Init();
            this.loggerManager.isDebug = GameConfig.gameDebug;
        }
        this.sceneClick = this.gameObject.AddComponent<SceneClick>();
        this.sceneClick.Init();

        this.tipsCenter = this.gameObject.AddComponent<TipsCenter>();
        this.tipsCenter.Init();

        this.soundCenter = this.gameObject.AddComponent<SoundCenter>();
        this.soundCenter.Init();


        DOTween.defaultEaseType = Ease.Linear;
    }
    public override void Show()
    {
        base.Show();
        this.soundCenter.Show();
    }
    // public override void Hide()
    // {
    //     base.Hide();

    // }
    void Update()
    {
        // 低频自检：处理“玩久了/切前后台/广告打断后音效消失”
        // 设计目标：不依赖各 SDK 的回调是否完善，尽量自动恢复音频输出。
        if (Time.unscaledTime >= this.nextAudioHealthCheckTime)
        {
            this.nextAudioHealthCheckTime = Time.unscaledTime + 5f;
            this.AudioHealthCheck();
        }
    }

    private void OnApplicationPause(bool pause)
    {
        if (!pause)
        {
            this.AudioHealthCheck(force: true);
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            this.AudioHealthCheck(force: true);
        }
    }

    private void OnApplicationQuit()
    {
        try
        {
            DataReportMgr.Instance.TrackInterruptedLevelEndOnQuit();
            DataReportMgr.Instance.TrackLoginFlow(2);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[PublicScript] OnApplicationQuit analytics failed: " + e.Message);
        }
    }

    private void AudioHealthCheck(bool force = false)
    {
        // 若玩家关闭了声音，就不做“恢复播放”动作，但仍确保 AudioListener 状态一致。
        bool isSoundClose = SetUpMgr.Instance != null && SetUpMgr.Instance.data != null && SetUpMgr.Instance.data.isSoundClose;

        // 一些平台/SDK 可能把 AudioListener.pause 置 true 后未恢复，导致全局无声
        if (AudioListener.pause)
        {
            AudioListener.pause = false;
        }

        // 项目没有单独的音量滑杆，volume 被外部置 0 时需要兜底恢复（避免长时间后“突然没声”）
        if (AudioListener.volume <= 0.0001f && !isSoundClose)
        {
            AudioListener.volume = 1f;
        }

        if (this.soundCenter != null)
        {
            // 确保事件订阅与 BGM 状态正确
            this.soundCenter.EnsureAudioAlive();
        }
        else if (force)
        {
            // 极端兜底：SoundCenter 丢失时重建（理论上不该发生）
            this.soundCenter = this.gameObject.AddComponent<SoundCenter>();
            this.soundCenter.Init();
            this.soundCenter.Show();
        }
    }

}
