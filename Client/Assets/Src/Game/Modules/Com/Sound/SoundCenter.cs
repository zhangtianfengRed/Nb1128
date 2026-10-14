using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-06-06 10:35
/// </summary>
public class SoundCenter : BaseUI
{
    private GameSoundData data;

    //
    private bool isSubscribed = false;

    public override void Init()
    {
        base.Init();
        this.data = SoundMgr.Instance.data;
        // 复用 SoundCenter 作为协程宿主（SoundMgr 不再额外挂 Runner 组件）
        SoundMgr.Instance.SetCoroutineHost(this);
    }
    public override void Show()
    {
        base.Show();
        this.SubscribeIfNeeded();

        // 首次进入主界面时，可能 MainPanel 已触发过 OnChangeBgMusic(true)，但 SoundCenter 还没订阅导致错过。
        // 这里主动补播一次“最近一次请求的BGM类型”，保证首次能听到音乐。
        this.OnCamerasChange(SoundMgr.Instance.LastBgMusicFlag);
        this.OnChangeSound(); // 同步一次当前“声音”开关状态（会影响BGM与音效）
    }
    public override void Hide()
    {
        base.Hide();
        this.UnsubscribeIfNeeded();

    }

    /// <summary>
    /// 外部兜底调用：确保事件已订阅，且 BGM 状态与设置一致。
    /// 用于处理：切前后台/SDK 打断/异常解绑导致的“玩久了音效消失”。
    /// </summary>
    public void EnsureAudioAlive()
    {
        this.SubscribeIfNeeded();
        SoundMgr.Instance.EnsureAudioAlive();
    }

    private void SubscribeIfNeeded()
    {
        if (this.isSubscribed) return;
        // 订阅全局事件（SoundMgr 发事件，SoundCenter 真正播放）
        SoundMgr.Instance.ChangeBgMusic += this.OnCamerasChange;
        SoundMgr.Instance.PlayAudio += this.OnPlayAudio;
        SoundMgr.Instance.ChangeBgMusicClose += this.OnChangeBgMosicClose;
        SetUpMgr.Instance.ChangeMusic += this.OnChangeMusic;
        SetUpMgr.Instance.ChangeSound += this.OnChangeSound;
        this.isSubscribed = true;
    }

    private void UnsubscribeIfNeeded()
    {
        if (!this.isSubscribed) return;
        SoundMgr.Instance.ChangeBgMusic -= this.OnCamerasChange;
        SoundMgr.Instance.PlayAudio -= this.OnPlayAudio;
        SoundMgr.Instance.ChangeBgMusicClose -= this.OnChangeBgMosicClose;
        SetUpMgr.Instance.ChangeMusic -= this.OnChangeMusic;
        SetUpMgr.Instance.ChangeSound -= this.OnChangeSound;
        this.isSubscribed = false;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeMusic()
    {
        // 项目需求：不提供单独 Music 开关，声音开关覆盖音乐。
        // 这里保持兼容：无论触发了 Music 还是 Sound，都统一走 OnChangeSound 来控制“音效+BGM”。
        this.OnChangeSound();
    }
    private void OnChangeSound()
    {
        bool val = SetUpMgr.Instance.data.isSoundClose;
        if (val)
        {
            // 停止所有音效并归还到池，避免占用导致后续“没声”
            SoundMgr.Instance.StopAllSfx();
        }
        // 声音开关同样控制BGM
        // 若当前还未设置过clip（比如首次进入时被静音），这里会确保切到正确的BGM并按开关暂停/播放
        SoundMgr.Instance.ApplyBgmMuteBySetting();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeBgMosicClose()
    {
        SoundMgr.Instance.ApplyBgmMuteBySetting();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCamerasChange(bool flag)
    {
        SoundMgr.Instance.PlayBgmByFlag(flag);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnPlayAudio(SoundRef val)
    {
        if (val == null) return;
        SoundMgr.Instance.PlaySfx(val);
    }
}