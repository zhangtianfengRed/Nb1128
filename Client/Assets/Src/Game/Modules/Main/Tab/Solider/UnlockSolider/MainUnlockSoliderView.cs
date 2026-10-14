using System.Collections.Generic;
using System.Collections;
using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Spine.Unity;

/// <summary>
/// 主界面解锁士兵
/// 长工
/// 2025-05-21 17:21
/// </summary>
public class MainUnlockSoliderView : BaseView
{
    /// <summary>
    /// 所有解锁士兵展示完，用户点击确认关闭面板时回调
    /// </summary>
    public static System.Action AllClosed;
    //
    private List<SoliderRef> list;
    //
    private Transform box;
    private Button upBtn;
    private GameObject roleObj;
    private SoliderRef currRef;
    private int roleLoadToken;
    private Transform celebrationBanner;
    private Transform celebrationBurst;
    private TextMeshProUGUI titleTxt;
    private TextMeshProUGUI desTxt;
    private CanvasGroup bannerCanvasGroup;
    private Coroutine celebrationCoroutine;
    private Vector3 bannerRestScale = Vector3.one;
    private Vector3 burstRestScale = Vector3.one;
    private bool isAdvancing;
    private bool finalCloseSent;
    public override void Init()
    {
        base.Init();

        this.panelId = PanelId.UnlockSolider;
        this.box = this.transform.Find("Box");

        Button btn;
        btn = this.transform.Find("ConfirmBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnClose);
        this.upBtn = btn;

        this.celebrationBanner = this.box.Find("Image_Title");
        this.celebrationBurst = this.box.Find("Group_ImageEffect/Image_Rotate");
        if (this.celebrationBanner != null) this.bannerRestScale = this.celebrationBanner.localScale;
        if (this.celebrationBurst != null) this.burstRestScale = this.celebrationBurst.localScale;
        this.desTxt = this.box.Find("desTxt").GetComponent<TextMeshProUGUI>();
        this.InitCelebrationText();

    }
    public override void Show<T>(T t)
    {
        List<SoliderRef> input = t as List<SoliderRef>;
        this.list = input != null ? new List<SoliderRef>(input) : new List<SoliderRef>();
        this.finalCloseSent = false;
        base.Show(t);

        this.gameObject.SetActive(true);


        if (this.list.Count > 0)
        {
            this.InitData();
        }
        else
        {
            Debug.LogWarning("MainUnlockSoliderView.Show 收到空解锁列表，已直接收敛弹窗。");
            this.CloseSequenceOnce();
        }

        // 解锁弹窗显示后，关闭全局遮罩（奖励动画到解锁弹窗之间的过渡遮罩）
        FullScreenLoadingOverlay.Hide();

        // GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20003, this.upBtn.gameObject);
    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
        this.roleLoadToken++;
        this.isAdvancing = false;
        if (this.celebrationCoroutine != null)
        {
            this.StopCoroutine(this.celebrationCoroutine);
            this.celebrationCoroutine = null;
        }
        if (this.celebrationBanner != null) this.celebrationBanner.localScale = this.bannerRestScale;
        if (this.celebrationBurst != null) this.celebrationBurst.localScale = this.burstRestScale;
        if (this.bannerCanvasGroup != null) this.bannerCanvasGroup.alpha = 1f;
        this.RemoveRole();

        // if (GuideMgr.Instance.data.itemData.id == (int)EGuideId.ID_20004)
        //     GuideMgr.Instance.OnChangeGuide(EGuideId.ID_20004);
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        SoliderRef soliderRef = this.list[0];
        this.list.RemoveAt(0);
        this.InitRole(soliderRef);

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitRole(SoliderRef soliderRef)
    {
        this.RemoveRole();
        this.isAdvancing = true;
        if (this.upBtn != null) this.upBtn.interactable = false;
        this.currRef = soliderRef;
        if (this.desTxt != null)
        {
            this.desTxt.text = soliderRef.name + "\n<size=28><color=#FFE9A8>已加入英雄卡池</color></size>";
        }
        // if (this.roleObj != null)
        // {
        //     return;
        // }
        string url = soliderRef.link;
        this.roleLoadToken++;
        int token = this.roleLoadToken;
        if (string.IsNullOrEmpty(url))
        {
            this.FinishRoleLoad(token);
            return;
        }
        this.InitRoleAsync(soliderRef, url, token);
    }

    private async void InitRoleAsync(SoliderRef soliderRef, string url, int token)
    {
        try
        {
            GameObject prefab = await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(url);
            if (token != this.roleLoadToken || this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            {
                return;
            }

            GameObject preview = BadNorthUIPreview.Create(prefab, url, this.box.Find("RoleBox"), new Vector2(360f, 360f), new Vector2(0f, 125f));
            if (preview != null)
            {
                this.roleObj = preview;
                this.PlayCelebrationEnter(preview.transform, token);
                return;
            }
            GameObject obj = UIMgr.Instance.AddPrefab(url, this.box.Find("RoleBox").gameObject);
        // obj.transform.localScale = Vector3.one * 100;
        // obj.transform.localScale *= 300;

        obj.transform.localPosition = new Vector3(0, 0, 300);
        obj.AddComponent<SortingGroup>().sortingOrder = 10;

        FunctionUtils.SetLayerContainsChildren(obj.transform, FightEnum.UI);
        this.PlayRoleIdleAnimation(obj);

        // Transform spear = obj.transform.Find("body/Ani/GreenGoblin_Body/WeaponSocket/spear");
        // if (spear != null)
        //     spear.transform.localPosition = Vector3.zero;
        // SpriteRenderer[] sprites = obj.GetComponentsInChildren<SpriteRenderer>();
        // foreach (var item in sprites)
        // {
        //     item.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        // }
        this.roleObj = obj;
        this.PlayCelebrationEnter(obj.transform, token);
        }
        catch (Exception e)
        {
            Debug.LogError($"MainUnlockSoliderView.InitRoleAsync 加载失败 url={url}, err={e}");
            this.FinishRoleLoad(token);
        }
    }

    private void PlayRoleIdleAnimation(GameObject role)
    {
        if (role == null) return;
        SkeletonAnimation[] skeletonAnimations = role.GetComponentsInChildren<SkeletonAnimation>(true);
        foreach (SkeletonAnimation skeletonAnimation in skeletonAnimations)
        {
            skeletonAnimation.Initialize(false);
            if (skeletonAnimation.AnimationState != null && skeletonAnimation.Skeleton != null
                && skeletonAnimation.Skeleton.Data.FindAnimation("idle") != null)
            {
                skeletonAnimation.AnimationState.SetAnimation(0, "idle", true);
            }
        }
        SkeletonGraphic[] skeletonGraphics = role.GetComponentsInChildren<SkeletonGraphic>(true);
        foreach (SkeletonGraphic skeletonGraphic in skeletonGraphics)
        {
            skeletonGraphic.Initialize(false);
            if (skeletonGraphic.AnimationState != null && skeletonGraphic.SkeletonData != null
                && skeletonGraphic.SkeletonData.FindAnimation("idle") != null)
            {
                skeletonGraphic.AnimationState.SetAnimation(0, "idle", true);
            }
        }
    }

    private void FinishRoleLoad(int token)
    {
        if (token != this.roleLoadToken || this == null || this.gameObject == null || !this.gameObject.activeInHierarchy) return;
        this.isAdvancing = false;
        if (this.upBtn != null) this.upBtn.interactable = true;
    }

    private void InitCelebrationText()
    {
        if (this.celebrationBanner == null || this.desTxt == null) return;
        this.celebrationBanner.gameObject.SetActive(true);
        Transform existing = this.celebrationBanner.Find("UnlockTitleTxt");
        if (existing != null)
        {
            this.titleTxt = existing.GetComponent<TextMeshProUGUI>();
        }
        if (this.titleTxt == null)
        {
            GameObject titleObj = GameObject.Instantiate(this.desTxt.gameObject, this.celebrationBanner, false);
            titleObj.name = "UnlockTitleTxt";
            this.titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            RectTransform rect = titleObj.transform as RectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            // 飘带主体的视觉重心略低于 Rect 几何中心，标题向下微调到视觉中心。
            rect.anchoredPosition = new Vector2(0f, -10f);
            rect.sizeDelta = Vector2.zero;
        }
        this.titleTxt.text = "恭喜解锁";
        this.titleTxt.fontSize = 52f;
        this.titleTxt.enableAutoSizing = true;
        this.titleTxt.fontSizeMin = 30f;
        this.titleTxt.fontSizeMax = 56f;
        this.titleTxt.color = new Color(1f, 0.96f, 0.78f, 1f);
        this.titleTxt.raycastTarget = false;
        this.bannerCanvasGroup = this.celebrationBanner.GetComponent<CanvasGroup>();
        if (this.bannerCanvasGroup == null)
        {
            this.bannerCanvasGroup = this.celebrationBanner.gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void PlayCelebrationEnter(Transform roleTransform, int token)
    {
        if (this.celebrationCoroutine != null) this.StopCoroutine(this.celebrationCoroutine);
        this.celebrationCoroutine = this.StartCoroutine(this.CelebrationEnter(roleTransform, token));
    }

    private IEnumerator CelebrationEnter(Transform roleTransform, int token)
    {
        const float duration = 0.45f;
        Vector3 bannerScale = this.bannerRestScale;
        Vector3 burstScale = this.burstRestScale;
        Vector3 roleScale = roleTransform != null ? roleTransform.localScale : Vector3.one;
        if (this.celebrationBanner != null) this.celebrationBanner.localScale = bannerScale * 0.76f;
        if (this.celebrationBurst != null) this.celebrationBurst.localScale = burstScale * 0.35f;
        if (roleTransform != null) roleTransform.localScale = roleScale * 0.7f;
        if (this.bannerCanvasGroup != null) this.bannerCanvasGroup.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            if (this.celebrationBanner != null) this.celebrationBanner.localScale = Vector3.LerpUnclamped(bannerScale * 0.76f, bannerScale, eased);
            if (this.celebrationBurst != null) this.celebrationBurst.localScale = Vector3.LerpUnclamped(burstScale * 0.35f, burstScale, eased);
            if (roleTransform != null) roleTransform.localScale = Vector3.LerpUnclamped(roleScale * 0.7f, roleScale, eased);
            if (this.bannerCanvasGroup != null) this.bannerCanvasGroup.alpha = t;
            yield return null;
        }
        if (this.celebrationBanner != null) this.celebrationBanner.localScale = bannerScale;
        if (this.celebrationBurst != null) this.celebrationBurst.localScale = burstScale;
        if (roleTransform != null) roleTransform.localScale = roleScale;
        if (this.bannerCanvasGroup != null) this.bannerCanvasGroup.alpha = 1f;
        this.celebrationCoroutine = null;
        this.FinishRoleLoad(token);
    }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveRole()
    {
        if (this.roleObj != null)
        {
            GameObject.Destroy(this.roleObj);
            this.roleObj = null;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnClose()
    {
        if (this.isAdvancing || this.finalCloseSent) return;
        SoliderRef acknowledgedRef = this.currRef;
        this.isAdvancing = true;
        if (this.upBtn != null) this.upBtn.interactable = false;
        if (this.list.Count > 0)
        {
            this.InitData();
        }
        else
        {
            this.CloseSequenceOnce();
        }

        SoliderMgr.Instance.OnChangeSoliderByRef(acknowledgedRef);
    }

    private void CloseSequenceOnce()
    {
        if (this.finalCloseSent) return;
        this.finalCloseSent = true;
        try
        {
            AllClosed?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"MainUnlockSoliderView.AllClosed 回调失败: {e}");
        }
        // 顺序不可变：先让逻辑面板退出 IsShow，再推进战斗结算弹窗队列。
        base.OnClose();
        FightSettlementPopupQueue.NotifyUnlockSoliderClosed();
    }
}
