using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2023-08-17 11:11
/// </summary>
public class FightView : BaseView
{
    public event System.Action Destroyed;

    private void OnDestroy()
    {
        var callback = Destroyed;
        Destroyed = null;
        callback?.Invoke();
    }
    private const bool EnableRealtimeOverlay = true;
    //
    private FightViewMiddle middle;
    private FightViewTop top;
    private FightViewRight right;
    private BaseFightView bottom;
    private FightRealtimeOverlayView realtimeOverlay;
#if UNITY_WEBGL && !UNITY_EDITOR
    private TapTapTopBanner tapTapBanner;
#endif
    // private RoleCenter roleCenter;
    // private BulletCenter bulletCenter;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.Fight;
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner = TapTapTopBanner.Attach(gameObject, PanelId.Fight);
#endif

        // Button btn;
        // btn = this.transform.Find("top/closeBtn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnClose);

        this.middle = this.gameObject.AddComponent<FightViewMiddle>();
        this.middle.Init();

        this.top = this.gameObject.AddComponent<FightViewTop>();
        this.top.Init();
        this.bottom = this.gameObject.AddComponent<FightViewBottom>();
        this.bottom.Init();
        this.right = this.gameObject.AddComponent<FightViewRight>();
        this.right.Init();
        if (EnableRealtimeOverlay)
        {
            this.realtimeOverlay = this.gameObject.AddComponent<FightRealtimeOverlayView>();
            this.realtimeOverlay.Init();
            this.realtimeOverlay.BindFightUiRoot(this.transform);
        }
        // this.roleCenter = this.gameObject.AddComponent<RoleCenter>();
        // this.roleCenter.Init();
        // this.bulletCenter = this.gameObject.AddComponent<BulletCenter>();
        // this.bulletCenter.Init();
    }
    public override void Show()
    {
        base.Show();
        SoliderInfoOverlay.Preload();
        // SpaceMgr.Instance.OnChangeViewUI(true);
        this.middle.Show();
        this.top.Show();
        this.bottom.Show();
        this.right.Show();
        this.realtimeOverlay?.Show();
        // this.roleCenter.Show();
        // this.bulletCenter.Show();

        // FightMgr.Instance.OnStartFight();
    }
    public override void Hide()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(false);
#endif
        base.Hide();
        SoliderInfoOverlay.HideIfOpen();
        this.middle.Hide();
        this.top.Hide();
        this.bottom.Hide();
        this.right.Hide();
        this.realtimeOverlay?.Hide();
        // this.roleCenter.Hide();
        // this.bulletCenter.Hide();

        // SpaceMgr.Instance.OnChangeViewUI(false);
        // FightMgr.Instance.OnEndFight();
    }
    public void OnEnterLevelResult(bool flag)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(false);
#endif
        this.top.OnEnterLevelResult(flag);
        this.right.OnEnterLevelResult(flag);
        this.middle.OnEnterLevelResult(flag);
        this.bottom.OnEnterLevelResult(flag);

    }
    public void OnStartNextLevelStep()
    {
        this.top.OnStartNextLevelStep();
        this.right.OnStartNextLevelStep();
        this.middle.OnStartNextLevelStep();
        this.bottom.OnStartNextLevelStep();
        // this.roleCenter.OnStartNextLevelStep();
        // this.bulletCenter.OnStartNextLevelStep();

    }

    public void OnStartArrange()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(false);
#endif
        SoliderInfoOverlay.Preload();
        try
        {
            if (this.top == null) Debug.LogError("[FightView.OnStartArrange] top is null");
            this.top?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightView.OnStartArrange] step=top failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.right == null) Debug.LogError("[FightView.OnStartArrange] right is null");
            this.right?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightView.OnStartArrange] step=right failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.middle == null) Debug.LogError("[FightView.OnStartArrange] middle is null");
            this.middle?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightView.OnStartArrange] step=middle failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.bottom == null) Debug.LogError("[FightView.OnStartArrange] bottom is null");
            this.bottom?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightView.OnStartArrange] step=bottom failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.realtimeOverlay == null) Debug.LogWarning("[FightView.OnStartArrange] realtimeOverlay is null");
            this.realtimeOverlay?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightView.OnStartArrange] step=realtimeOverlay failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
    }
    public void OnStopArrange()
    {
        SoliderInfoOverlay.HideIfOpen();
        this.top.OnStopArrange();
        this.right.OnStopArrange();
        this.middle.OnStopArrange();
        this.bottom.OnStopArrange();
    }
    public void OnStartAttack()
    {
        SoliderInfoOverlay.HideIfOpen();
        this.top.OnStartAttack();
        this.right.OnStartAttack();
        this.middle.OnStartAttack();
        this.bottom.OnStartAttack();
#if UNITY_WEBGL && !UNITY_EDITOR
        if (this.tapTapBanner != null)
            this.tapTapBanner.SetScreenVisible(!GuideMgr.Instance.IsFirstFight());
#endif
        // this.roleCenter.OnStartAttack();
        // this.bulletCenter.OnStartAttack();

    }
    public void OnStopAttack()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(false);
#endif
        this.top.OnStopAttack();
        this.right.OnStopAttack();
        this.middle.OnStopAttack();
        this.bottom.OnStopAttack();
        // this.roleCenter.OnStopAttack();
        // this.bulletCenter.OnStopAttack();

    }
    public void OnLevelStepStart()
    {
        this.top.OnLevelStepStart();
        this.right.OnLevelStepStart();
        this.middle.OnLevelStepStart();
        this.bottom.OnLevelStepStart();
    }
    public void OnLevelStepEnd()
    {
        this.top.OnLevelStepEnd();
        this.right.OnLevelStepEnd();
        this.middle.OnLevelStepEnd();
        this.bottom.OnLevelStepEnd();
        // this.roleCenter.OnLevelStepEnd();
        // this.bulletCenter.OnLevelStepEnd();
    }
    public void OnStartFight()
    {
        this.top.OnStartFight();
        this.right.OnStartFight();
        this.middle.OnStartFight();
        this.bottom.OnStartFight();
        this.realtimeOverlay?.OnStartFight();
        // this.roleCenter.OnStartFight();
        // this.bulletCenter.OnStartFight();
    }
    public void OnEndFight()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(false);
#endif
        SoliderInfoOverlay.HideIfOpen();
        this.top.OnEndFight();
        this.right.OnEndFight();
        this.middle.OnEndFight();
        this.bottom.OnEndFight();
        this.realtimeOverlay?.OnEndFight();
        // this.roleCenter.OnEndFight();
        // this.bulletCenter.OnEndFight();
    }
}
