/// <summary>
/// 设置界面
/// 长工
/// 2023-07-05 19:54
/// </summary>
public class SetUpMgr : BaseMgr<SetUpMgr>, IMgr
{
    //
    public SetUpVO vo;
    public SetUpData data;

    public event System.Action ChangeMusic;
    public event System.Action ChangeSound;
    public event System.Action ChangeVibrate;

    public override void Init()
    {
        base.Init();
        this.vo = GameData.Instance.setUpVO;
        this.data = new SetUpData();
    }
    public override void InitData()
    {
        base.InitData();

        // 需求：不提供单独 Music 开关，声音开关覆盖音乐。
        // 统一以 Sound 为准，Music 仅做兼容存储。
        bool close = this.vo.Sound == 1;
        this.data.isSoundClose = close;
        this.data.isMusicClose = close;
        this.vo.Music = close ? 1 : 0;
        this.data.isVibrateClose = this.vo.Vibrate == 1;

        // 将设置立即应用到全局音频输出（兜底：场景中若存在未走 SoundCenter 的 AudioSource，也能被静音）
        this.ApplySoundSettingToAudioListener();
    }

    private void ApplySoundSettingToAudioListener()
    {
        // Unity 全局音量倍率：[0,1]
        // 声音关闭：全局静音；声音开启：恢复为 1（项目无音量滑杆）
        UnityEngine.AudioListener.volume = this.data != null && this.data.isSoundClose ? 0f : 1f;
        // 避免被外部/SDK 置 pause 后不恢复导致全局无声
        if (UnityEngine.AudioListener.pause)
        {
            UnityEngine.AudioListener.pause = false;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMusic()
    {
        // 不再单独提供 Music：保持兼容，统一走 Sound 开关
        this.OnChangeSound();
    }
    public void OnChangeSound()
    {
        this.data.isSoundClose = !this.data.isSoundClose;
        this.data.isMusicClose = this.data.isSoundClose;
        this.vo.Sound = this.data.isSoundClose ? 1 : 0;
        this.vo.Music = this.data.isMusicClose ? 1 : 0;

        this.ApplySoundSettingToAudioListener();

        // 触发两个事件，保证所有订阅方都能更新
        this.ChangeSound?.Invoke();
        this.ChangeMusic?.Invoke();
    }
    public void OnChangeVibrate()
    {
        this.data.isVibrateClose = !this.data.isVibrateClose;
        this.vo.Vibrate = this.data.isVibrateClose ? 1 : 0;

        this.ChangeVibrate?.Invoke();
    }
}