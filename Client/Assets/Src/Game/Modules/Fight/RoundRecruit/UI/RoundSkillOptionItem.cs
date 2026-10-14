using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// RoundSkill 选项（兼容旧 prefab 名称 RoundSkillOptionItem）：
/// - 名称显示技能名称
/// - 描述显示技能描述
/// - 若为“召唤兵种”技能，则在 iconRoot 中展示兵种 prefab（参照局外展示逻辑）
/// - 通过 Toggle 控制选中状态（单选/多选由外部 RoundSkillView 逻辑控制）
/// </summary>
public class RoundSkillOptionItem : BaseUI
{
    [Header("Refs (bind in prefab)")]
    [SerializeField] private TMP_Text nameTxt;
    [SerializeField] private TMP_Text desTxt;
    [SerializeField] private Toggle toggle;
    [SerializeField] private Transform iconRoot;
    [SerializeField] private Image iconImage; // 非召唤技能可用（可不配）
    [Header("Rarity BG (bind 4 nodes)")]
    [SerializeField] private Image rarityBg0;
    [SerializeField] private Image rarityBg1;
    [SerializeField] private Image rarityBg2;
    [SerializeField] private Image rarityBg3;

    private int index;
    private RoundSkillOption data;
    private System.Action<int, bool> onToggle;

    private GameObject iconObj;
    private int iconLoadToken;
    private Tween appearTween;

    public override void Init()
    {
        base.Init();
        BindEvents();
    }

    public void SetData(int index, RoundSkillOption data, System.Action<int, bool> onToggle)
    {
        this.index = index;
        this.data = data;
        this.onToggle = onToggle;

        if (!ValidateRefs())
        {
            // 允许部分缺失时仍可显示（只是不渲染图标/文本），但不能崩溃
        }

        string n = "";
        string d = "";
        if (data != null && data.skillRef != null)
        {
            n = !string.IsNullOrEmpty(data.skillRef.chineseName) ? data.skillRef.chineseName : data.displayName;
            d = !string.IsNullOrEmpty(data.skillRef.des) ? data.skillRef.des : data.des;
        }
        else if (data != null)
        {
            n = data.displayName;
            d = data.des;
        }
        if (nameTxt != null) nameTxt.text = n ?? "";
        if (desTxt != null) desTxt.text = d ?? "";

        if (toggle != null)
        {
            toggle.SetIsOnWithoutNotify(false);
        }

        int rarity = 0;
        if (data != null)
        {
            if (data.skillRef != null) rarity = data.skillRef.rarity;
            else rarity = data.rarity;
        }
        ApplyRarityTargetGraphic(rarity);
        RefreshIcon();
    }

    public void SetSelected(bool selected)
    {
        // 背景高亮走 Toggle 自带 Transition（ColorTint/SpriteSwap），这里不再手动改色
    }

    public void SetToggleOn(bool on)
    {
        if (toggle != null) toggle.SetIsOnWithoutNotify(on);
    }

    private void BindEvents()
    {
        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(OnToggleChanged);
            toggle.onValueChanged.AddListener(OnToggleChanged);
        }
    }

    private void OnToggleChanged(bool isOn)
    {
        this.onToggle?.Invoke(this.index, isOn);
    }

    private bool ValidateRefs()
    {
        if (toggle == null)
        {
            Debug.LogError("[RoundSkillOptionItem] Prefab refs missing. Please bind toggle in inspector.", this);
            return false;
        }
        if (rarityBg0 == null || rarityBg1 == null || rarityBg2 == null || rarityBg3 == null)
        {
            Debug.LogError("[RoundSkillOptionItem] Prefab refs missing. Please bind rarityBg0~3 in inspector.", this);
            return false;
        }
        return true;
    }

    private void ClearIcon()
    {
        if (iconObj != null)
        {
            GameObject.Destroy(iconObj);
            iconObj = null;
        }
    }

    private void OnDisable()
    {
        iconLoadToken++;
        KillAppearTween();
    }

    private void OnEnable()
    {
        // The eye button can hide the panel while a preview is still loading.
        if (data != null) RefreshIcon();
    }

    private void OnDestroy()
    {
        iconLoadToken++;
        KillAppearTween();
    }

    private void KillAppearTween()
    {
        if (appearTween != null)
        {
            appearTween.Kill();
            appearTween = null;
        }
        // 兜底：避免外部没有持有 tween 句柄时残留（例如热更/域重载）
        if (this != null && this.transform != null)
        {
            this.transform.DOKill();
        }
    }

    /// <summary>
    /// 选项出现动画：缩放弹出（用于 RoundSkillView 打开/刷新时）。
    /// </summary>
    public void PlayAppearAnim(float delaySeconds, float durationSeconds, float startScale)
    {
        KillAppearTween();
        if (this == null || this.gameObject == null) return;

        // 只在激活状态播放；未激活时交由上层 SetActive 后再调用
        if (!this.gameObject.activeInHierarchy) return;

        float d = Mathf.Max(0.01f, durationSeconds);
        float start = Mathf.Clamp(startScale, 0.01f, 1f);
        float delay = Mathf.Max(0f, delaySeconds);

        this.transform.localScale = new Vector3(start, start, 1f);
        appearTween = this.transform
            .DOScale(1f, d)
            .SetDelay(delay)
            .SetEase(Ease.OutBack)
            .SetUpdate(true); // 不受 timeScale 影响（面板出现通常会 pause）
    }

    private void RefreshIcon()
    {
        int token = ++iconLoadToken;
        ClearIcon();
        if (iconImage != null)
        {
            iconImage.sprite = null;
        }
        if (data == null || data.skillRef == null)
        {
            if (data != null && iconImage != null && !string.IsNullOrEmpty(data.icon))
            {
                LoadIconSpriteAsync(data.icon, token);
            }
            return;
        }

        // 召唤士兵技能：展示士兵 prefab
        if (data.skillRef.type == (int)ESkillType.RoundSummonSolider)
        {
            if (iconRoot == null) return;
            int unitRefId = data.previewUnitRefId;
            if (unitRefId == 0) return;

            SoliderRef soliderRef = SoliderMgr.Instance.GetSoliderRef(unitRefId);
            if (soliderRef == null) return;

            string url = soliderRef.link;
            if (string.IsNullOrEmpty(url)) return;

            LoadIconPrefabAsync(url, soliderRef.soliderType, token);
            return;
        }

        // 其它技能：优先用 iconImage 显示技能图标（若不配则忽略）
        if (iconImage != null && !string.IsNullOrEmpty(data.skillRef.icon))
        {
            LoadIconSpriteAsync(data.skillRef.icon, token);
        }
    }

    private bool IsCurrentIconLoad(int token)
    {
        return this != null && token == iconLoadToken && gameObject.activeInHierarchy;
    }

    private async void LoadIconSpriteAsync(string key, int token)
    {
        if (iconImage != null) iconImage.enabled = false;
        try
        {
            Sprite sprite = await SpriteLoader.LoadSpriteAsync(key);
            if (!IsCurrentIconLoad(token) || iconImage == null) return;
            iconImage.sprite = sprite;
            iconImage.enabled = sprite != null;
        }
        catch (System.Exception e)
        {
            if (IsCurrentIconLoad(token))
                Debug.LogError($"[RoundSkillOptionItem] LoadIconSpriteAsync failed key={key}, err={e}");
        }
    }

    private void ApplyRarityTargetGraphic(int rarity)
    {
        int r = Mathf.Clamp(rarity, 0, 3);
        // 只启用当前稀有度背景，并把它设置为 Toggle.targetGraphic，让 Toggle 自带 Transition 接管高亮
        rarityBg0.gameObject.SetActive(r == 0);
        rarityBg1.gameObject.SetActive(r == 1);
        rarityBg2.gameObject.SetActive(r == 2);
        rarityBg3.gameObject.SetActive(r == 3);

        Image target = r switch
        {
            0 => rarityBg0,
            1 => rarityBg1,
            2 => rarityBg2,
            _ => rarityBg3
        };
        toggle.targetGraphic = target;
        // 切换 targetGraphic 后，确保初始颜色为 NormalColor（避免残留旧状态颜色）
        if (toggle.transition == Selectable.Transition.ColorTint && target != null)
        {
            target.color = toggle.colors.normalColor;
        }
    }

    private async void LoadIconPrefabAsync(string url, int soliderType, int token)
    {
        try
        {
            GameObject prefab = await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(url);
            if (!IsCurrentIconLoad(token) || iconRoot == null)
            {
                return;
            }

            ClearIcon();
            iconObj = BadNorthUIPreview.Create(prefab, url, iconRoot, new Vector2(210f, 210f), new Vector2(0f, 70f));
            if (iconObj != null) return;
            iconObj = UIMgr.Instance.AddPrefab(url, iconRoot.gameObject);
            if (iconObj == null) return;

            iconObj.transform.localPosition = new Vector3(0, 0, 300);
            // 三选一卡面的英雄预览使用独立校准。英雄预制体的原始尺寸差异很大，
            // 不能直接沿用普通兵的 150 倍，否则会溢出卡面；此处不影响局内单位。
            float previewScale = 150f * GetHeroPreviewScale(soliderType);
            iconObj.transform.localScale = new Vector3(previewScale, previewScale, 1f);
            iconObj.AddComponent<SortingGroup>().sortingOrder = 10;
            FunctionUtils.SetLayerContainsChildren(iconObj.transform, FightEnum.UI);

            // Some cached combat prefabs are inactive. Initialize only after activation.
            iconObj.SetActive(true);

            // 选择界面：角色需要播放 idle 动画（并且面板通常会 pause timeScale，所以需要 UnscaledTime）
            TryPlayIdleAnim(iconObj);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RoundSkillOptionItem] LoadIconPrefabAsync failed url={url}, err={e}");
        }
    }

    /// <summary>
    /// 三选一卡面专用的英雄预览倍率。值按预制体原始尺寸归一化，使六个英雄
    /// 在相同尺寸的选项卡中保持接近的视觉高度。
    /// </summary>
    private static float GetHeroPreviewScale(int soliderType)
    {
        switch (soliderType)
        {
            case 1011: return 0.50f; // 雅典娜
            case 1012: return 0.40f; // 关羽
            case 1013: return 0.55f; // 凯撒
            case 1014: return 0.80f; // 罗宾汉
            case 1015: return 0.65f; // 查理
            case 1016: return 0.80f; // 贾诩
            default: return 1f;
        }
    }

    private void TryPlayIdleAnim(GameObject roleObj)
    {
        if (roleObj == null) return;

        // Current soldier prefabs use Spine and retain an inactive legacy Animator.
        // Animate the visible representation; never activate the old model just to query it.
        bool spinePlayed = false;
        foreach (var skeleton in roleObj.GetComponentsInChildren<SkeletonAnimation>())
        {
            if (!skeleton.isActiveAndEnabled) continue;
            skeleton.Initialize(false);
            skeleton.UnscaledTime = true;
            if (skeleton.AnimationState != null && skeleton.Skeleton != null &&
                skeleton.Skeleton.Data.FindAnimation("idle") != null)
            {
                skeleton.AnimationState.SetAnimation(0, "idle", true);
                spinePlayed = true;
            }
        }
        if (spinePlayed) return;

        // 1) 优先尝试 BaseAnimation（UI 动作系统）
        BaseAnimation baseAnimation = roleObj.GetComponentInChildren<BaseAnimation>();
        if (baseAnimation != null)
        {
            // 确保已 Init（某些展示 prefab 只挂了组件但未手动 Init）
            try { baseAnimation.Init(); } catch { }
            try { baseAnimation.PlayAnim(RoleActionType.idle); } catch { }
            return;
        }

        // 2) 尝试 Animator（Mecanim）
        // 角色预览可能会把节点先 Hide/SetActive(false)，默认 GetComponentInChildren 不包含 inactive，
        // 会在真机/部分时序下取不到 Animator。这里显式 includeInactive=true。
        Animator animator = roleObj.GetComponentInChildren<Animator>(true);
        if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.speed = 1f;
            if (!animator.isInitialized) animator.Rebind();
            if (!animator.isInitialized || animator.layerCount == 0) return;
            string idleName = RoleActionType.idle.ToString();
            int idleStateId = Animator.StringToHash(idleName);
            if (animator.HasState(0, idleStateId))
            {
                animator.Play(idleName, 0, 0);
            }
        }
    }

    /// <summary>
    /// 将该 UI 选项的位置投影到战斗世界坐标，用作“召唤起跳点”。
    /// </summary>
    public Vector3 GetSpawnFromWorldPos()
    {
        try
        {
            // 1) 取 UI->Screen 的相机（Overlay 模式可传 null；Camera 模式优先用 Canvas.worldCamera）
            Camera uiCam = null;
            try
            {
                Canvas c = this.GetComponentInParent<Canvas>();
                if (c != null)
                {
                    if (c.renderMode != RenderMode.ScreenSpaceOverlay)
                    {
                        uiCam = c.worldCamera;
                    }
                }
            }
            catch { uiCam = null; }
            if (uiCam == null && GameUI.Instance != null)
            {
                // 兜底：部分场景/平台可能 Canvas.worldCamera 未设置，但仍存在 UICamera
                uiCam = GameUI.Instance.UIcamera;
            }

            // 2) 取 Screen->World 的场景相机：优先 SceneCamera，其次 Main Camera
            Camera sceneCam = null;
            if (GameUI.Instance != null)
            {
                sceneCam = GameUI.Instance.sceneUIcamera != null ? GameUI.Instance.sceneUIcamera : GameUI.Instance.mainCamera;
            }
            if (sceneCam == null)
            {
                // 兜底：单例可能缓存了已销毁的引用（WebGL/二次进战斗常见）
                try
                {
                    var go = GameObject.Find("SceneCamera");
                    if (go != null) sceneCam = go.GetComponent<Camera>();
                }
                catch { }
            }
            if (sceneCam == null)
            {
                sceneCam = Camera.main;
            }
            if (sceneCam == null) return Vector3.zero;

            Vector3 uiWorld = this.transform.position;
            Vector3 screen = RectTransformUtility.WorldToScreenPoint(uiCam, uiWorld);
            float zDist = Mathf.Abs(sceneCam.transform.position.z - 0f);
            Vector3 world = sceneCam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, zDist));
            world.z = 0;

            // 兜底：若投影结果异常（例如 NaN/Infinity），用屏幕中心作为起点，避免“从屏幕外飞进来”
            if (float.IsNaN(world.x) || float.IsNaN(world.y) || float.IsInfinity(world.x) || float.IsInfinity(world.y))
            {
                Vector3 mid = sceneCam.ScreenToWorldPoint(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, zDist));
                mid.z = 0;
                return mid;
            }

            return world;
        }
        catch
        {
            return Vector3.zero;
        }
    }
}
