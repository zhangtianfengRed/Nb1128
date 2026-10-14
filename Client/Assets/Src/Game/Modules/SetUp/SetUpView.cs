using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2023-07-05 16:30
/// </summary>
public class SetUpView : BaseMaskView
{
    private SetUpData data;
    //
    private Button musicBtn;
    private Button soundBtn;
    private Button vibrateBtn;
    private TextMeshProUGUI versionTxt;
    private DingfengGMEntry dingfengGMEntry;
    
    // GM入口序列检测
    private enum GMSequenceType
    {
        Sound,      // 声音开关
        Vibrate,    // 震动开关
        Version     // 版本号按钮
    }
    
    // GM入口序列：声音2次，震动2次，声音2次，震动2次，版本号3次
    private readonly GMSequenceType[] gmSequence = new GMSequenceType[]
    {
        GMSequenceType.Sound, GMSequenceType.Sound,
        GMSequenceType.Vibrate, GMSequenceType.Vibrate,
        GMSequenceType.Sound, GMSequenceType.Sound,
        GMSequenceType.Vibrate, GMSequenceType.Vibrate,
        GMSequenceType.Version, GMSequenceType.Version, GMSequenceType.Version
    };
    
    private int gmSequenceIndex = 0;
    private float gmSequenceLastClickTime = 0f;
    private const float GM_SEQUENCE_TIMEOUT = 5f; // 5秒内未操作则重置序列

    public override void Init()
    {
        // Resolve the authored panel before BaseMaskView adds its namesake bg mask.
        Button close = this.transform.Find("bg/closeBtn").GetComponent<Button>();
        base.Init();

        this.panelId = PanelId.SetUp;
        this.data = SetUpMgr.Instance.data;

        close.onClick.AddListener(this.OnClose);

        Button btn;

        // 声音开关按钮（带GM序列检测）
        btn = this.transform.Find("soundBox/soundBtn").GetComponent<Button>();
        this.soundBtn = btn;
        btn.onClick.AddListener(this.OnSoundClick);

        // 震动开关按钮（带GM序列检测）
        btn = this.transform.Find("soundBox/vibrateBtn").GetComponent<Button>();
        this.vibrateBtn = btn;
        btn.onClick.AddListener(this.OnVibrateClick);

        // 版本号文本（添加点击事件用于GM序列检测）
        this.versionTxt = this.transform.Find("linkBox/versionTxt").GetComponent<TextMeshProUGUI>();
        this.versionTxt.text = "版本:" + this.GetVersion();
        
        // 给版本号文本添加点击事件
        Button versionBtn = this.versionTxt.GetComponent<Button>();
        if (versionBtn == null)
        {
            versionBtn = this.versionTxt.gameObject.AddComponent<Button>();
        }
        versionBtn.onClick.AddListener(this.OnVersionClick);

        dingfengGMEntry = DingfengGMEntry.Install(gameObject);

    }
    public override void Show()
    {
        base.Show();
        if (dingfengGMEntry) dingfengGMEntry.SetSettingsVisible(true);
        SetUpMgr.Instance.ChangeSound += this.OnChangeSound;
        SetUpMgr.Instance.ChangeVibrate += this.OnChangeVibrate;
        
        this.OnChangeSound();
        this.OnChangeVibrate();
        
        // 重置GM序列检测
        this.ResetGMSequence();
    }
    public override void Hide()
    {
        if (dingfengGMEntry) dingfengGMEntry.SetSettingsVisible(false);
        base.Hide();
        SetUpMgr.Instance.ChangeSound -= this.OnChangeSound;
        SetUpMgr.Instance.ChangeVibrate -= this.OnChangeVibrate;

    }
    /// <summary>
    /// 
    /// </summary>
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeSound()
    {
        // this.soundBtn.transform.Find("Icon").gameObject.SetActive(!this.data.isSoundClose);
        this.OnChangeBtn(this.soundBtn.transform, !this.data.isSoundClose);
    }
    private void OnChangeVibrate()
    {
        // this.vibrateBtn.transform.Find("Icon").gameObject.SetActive(!this.data.isVibrateClose);
        this.OnChangeBtn(this.vibrateBtn.transform, !this.data.isVibrateClose);
    }
    /// <summary>
    /// 
    /// </summary>
    /// <summary>
    /// 设置项显示逻辑：
    /// - 激活时：显示 bg、icon2；隐藏 icon1
    /// - 未激活：隐藏 bg、icon2；显示 icon1
    /// </summary>
    private void OnChangeBtn(Transform btnTf, bool isActive)
    {
        if (btnTf == null) return;

        Transform bg = btnTf.Find("bg");
        if (bg != null) bg.gameObject.SetActive(isActive);

        Transform icon1 = btnTf.Find("icon1");
        if (icon1 != null) icon1.gameObject.SetActive(!isActive);

        Transform icon2 = btnTf.Find("icon2");
        if (icon2 != null) icon2.gameObject.SetActive(isActive);

    }
    /// <summary>
    /// 用户协议
    /// </summary>
    private void OpenUserProtocol()
    {
        // LGSDKDevKit.DevKitBaseService.OpenUserProtocol();
        string url = "https://lf9-cdn-tos.draftstatic.com/obj/ies-hotsoon-draft/88888888/8560dd93-0941-48f6-b57c-08adb246c0cc.html";
        Application.OpenURL(url);
    }
    /// <summary>
    /// 用户协议
    /// </summary>
    private void OpenPrivacyProtocol()
    {
        // LGSDKDevKit.DevKitBaseService.OpenPrivacyProtocol();
        // PIPLView
        // UIMgr.Instance.ShowItem(UIMgr.URL_UI + "SetUp/PIPLViewUI", GameUI.Instance.ui);
        // PIPLManager.Instance.Open();
    }
    /// <summary>
    /// 
    /// </summary>
    private string GetVersion()
    {
#if UNITY_EDITOR
        return PlayerSettings.bundleVersion;
#else
    return Application.version;
#endif

    }
    
    /// <summary>
    /// 声音开关点击事件（带GM序列检测）
    /// </summary>
    private void OnSoundClick()
    {
        // 执行原有的声音切换逻辑
        SetUpMgr.Instance.OnChangeSound();
        
        // 检测GM序列
        this.CheckGMSequence(GMSequenceType.Sound);
    }
    
    /// <summary>
    /// 震动开关点击事件（带GM序列检测）
    /// </summary>
    private void OnVibrateClick()
    {
        // 执行原有的震动切换逻辑
        SetUpMgr.Instance.OnChangeVibrate();
        
        // 检测GM序列
        this.CheckGMSequence(GMSequenceType.Vibrate);
    }
    
    /// <summary>
    /// 版本号按钮点击事件
    /// </summary>
    private void OnVersionClick()
    {
        // 检测GM序列
        this.CheckGMSequence(GMSequenceType.Version);
    }
    
    /// <summary>
    /// 检测GM入口序列
    /// </summary>
    private void CheckGMSequence(GMSequenceType clickType)
    {
        if (DingfengGMAccess.IsCurrentProduct) { ResetGMSequence(); return; }
        float currentTime = Time.time;
        
        // 如果距离上次点击超过超时时间，重置序列
        if (currentTime - this.gmSequenceLastClickTime > GM_SEQUENCE_TIMEOUT)
        {
            this.ResetGMSequence();
        }
        
        this.gmSequenceLastClickTime = currentTime;
        
        // 检查当前点击是否匹配序列中的下一步
        if (this.gmSequenceIndex < this.gmSequence.Length && 
            this.gmSequence[this.gmSequenceIndex] == clickType)
        {
            this.gmSequenceIndex++;
            
            // 序列完成，打开GM界面（绕过平台限制，确保所有包都可以打开）
            if (this.gmSequenceIndex >= this.gmSequence.Length)
            {
                this.ResetGMSequence();
                // 直接打开GM界面，绕过PlatformFeatureGate检查，确保所有包都可以通过此方式打开
                PanelMgr.Instance.ShowPanel<GMPanel>(PanelId.GM);
            }
        }
        else
        {
            // 序列不匹配，重置
            this.ResetGMSequence();
            
            // 如果当前点击是序列的第一步，重新开始
            if (this.gmSequence.Length > 0 && this.gmSequence[0] == clickType)
            {
                this.gmSequenceIndex = 1;
                this.gmSequenceLastClickTime = currentTime;
            }
        }
    }
    
    /// <summary>
    /// 重置GM序列检测
    /// </summary>
    private void ResetGMSequence()
    {
        this.gmSequenceIndex = 0;
        this.gmSequenceLastClickTime = 0f;
    }
}
