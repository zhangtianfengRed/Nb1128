using DG.Tweening;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-10-30 10:29
/// </summary>
public class BaseHome : BaseLiving
{
    public HomeData ItemData => this.livingData as HomeData;
    //
    // private HomeData itemData;
    protected int hitNum;
    // 本轮攻塔累计伤害（仅统计敌方小兵来源），随回合开始清零。
    // 标签文字与 baoza 背景图都内置于 HomeHpBarA/B 预制体（baoza/assaultDamageTxt），样式以预制体为准。
    private float roundAssaultDamage;
    private TextMeshProUGUI assaultDamageText;
    // baoza 是文字的背景图，整组一起显隐；受击回弹也整组弹出，背景与文字不会分离。
    private Transform assaultDamageGroup;
    private Vector3 assaultDamageGroupBaseScale = Vector3.one;
    // 延迟隐藏 baoza 组的计时 tween；每次受击重置，Reset/Hide 时杀掉，防止跨回合/跨状态误触发。
    private Tween assaultDamageHideTween;
    // 基地扣血飘字动画参数（视觉人工门禁可调）；预制体 LifeTime=1，动画时长需短于它，淡出完成后才被回收。
    private const float HOME_FLOAT_UP_DISTANCE = 0.8f;
    private const float HOME_FLOAT_SCALE_TO = 1.6f;
    private const float HOME_FLOAT_DURATION = 0.9f;
    private const float HOME_FLOAT_FADE_DURATION = 0.35f;
    // 血条组显示在基地图片顶缘之上，再留一点世界单位间隙；视觉人工门禁可调。
    private const float HOME_BAR_ABOVE_MARGIN = 0.1f;
    // 血条组在“贴基地顶缘”的基础上整体下移的画布像素数；视觉人工门禁可调。
    // 我方=16：贴住蓝方基地顶缘即可；
    // 敌方=88：Home02 的 jidi 精灵顶部含透明预留（bounds.max.y 高于可见建筑顶），
    // 按用户实测需再下移约 72px（画布 Y 911.5→840）才能贴住红方基地。
    private const float HOME_BAR_DROP_CANVAS_PX_CAMP_A = 16f;
    private const float HOME_BAR_DROP_CANVAS_PX_CAMP_B = 88f;
    // 伤害停止结算后 baoza 组延迟隐藏的秒数；期间再次受击则重新计时。视觉人工门禁可调。
    private const float ASSAULT_DAMAGE_HIDE_DELAY = 2f;
    // 基地扣血飘字出生点随机 X 偏移半径（UI 世界单位），与小兵冲锋落点偏移同思路；连续扣血不叠在同一点。
    private const float HOME_FLOAT_X_OFFSET_RADIUS = 0.6f;
    // 基地扣血飘字整体放大倍数，1=预制体授权观感。视觉人工门禁可调。
    private const float HOME_FLOAT_SIZE_MULTIPLIER = 2f;

    protected override void InitFun()
    {
        // this.lifeData.maxHP = this.livingData.hp * (this.livingData.hpPer + 1);
        this.UpdataAttribute();
        // this.lifeData.hpHeight = this.livingData.hpHeight;
        // this.camp = ERoleCamp.A;
        this.body = this.transform.Find("body");
        if (this.camp == ERoleCamp.A)
        {
            this.lifeData.barUrl = UIMgr.URL_UI + "Fight/HP/HomeHpBarA";
        }
        else
        {
            this.lifeData.barUrl = UIMgr.URL_UI + "Fight/HP/HomeHpBarB";
        }

    }

    public override void Show()
    {
        base.Show();
        this.OnChangeHpBar();

    }
    public override void Hide()
    {
        this.body.DOKill();
        if (this.assaultDamageHideTween != null)
        {
            this.assaultDamageHideTween.Kill();
            this.assaultDamageHideTween = null;
        }
        base.Hide();
    }
    public override void OnChangeOrder()
    {
    }
    public override void ChangeHp(HurtData val)
    {
        // Debug.Log("Home.ChangeHp:" + val.hurtVal);
        base.ChangeHp(val);
        // base.ChangeHp 对无敌/已死亡目标不扣血（无敌清零 hurtVal、死亡直接早退），两者都不能计入累计。
        // 攻塔自爆扣血（BaseMonster.ToStartAttack）不带 sourceLiving；基地在回合内只会被敌方攻击，空来源按敌方计入。
        if (val != null && val.hurtVal > 0 && this.state != EFightRoleState.Die && (val.sourceLiving == null || val.sourceLiving.Camp != this.Camp))
        {
            this.AddRoundAssaultDamage(val.hurtVal);
        }
        if (this.state == EFightRoleState.Die)
        {
            return;
        }
        this.AddEffect("Effect/Boom");
        this.OnShake();

        this.OnSound(SoundId.HitHome);
        FunctionUtils.Vibrate();

        this.hitNum++;

    }
    protected override void OnChangeHpBar(HurtData hurtData = null)
    {
        base.OnChangeHpBar(hurtData);
        if (this.lifeBar != null)
        {
            this.TryResolveAssaultDamageLabel();
            this.lifeBar.SetHpValueTextVisible(true);
            this.ApplyHpValueTextLayout();
            this.SetLifeBarNotBlockRaycast();
        }
    }
    // 血条/底框/血量文字均为纯显示：整个血条组不参与 UI 射线检测。
    // 否则血条组叠在最后一行格子上时，按下小兵会被 UI 截走，
    // SquadDragOnSolider 收不到 OnBeginDrag，表现为“小队拖不动/点不出详情”。
    private void SetLifeBarNotBlockRaycast()
    {
        CanvasGroup canvasGroup = this.lifeBar.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = this.lifeBar.gameObject.AddComponent<CanvasGroup>();
        }
        canvasGroup.blocksRaycasts = false;
    }
    // 血量数字放到血条左侧：右缘贴血条左缘留 6px，纵向与血条居中，右对齐保证位数增长时仍贴住血条。
    private void ApplyHpValueTextLayout()
    {
        if (this.lifeBar == null)
        {
            return;
        }
        RectTransform nameRect = this.lifeBar.transform.Find("nameTxt") as RectTransform;
        if (nameRect == null)
        {
            return;
        }
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(0f, 0.5f);
        nameRect.pivot = new Vector2(1f, 0.5f);
        nameRect.anchoredPosition = new Vector2(-6f, 0f);
        TextMeshProUGUI tmp = nameRect.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.alignment = TextAlignmentOptions.Right;
        }
    }
    private void AddRoundAssaultDamage(float damage)
    {
        this.roundAssaultDamage += damage;
        this.UpdateAssaultDamageLabel();
    }
    // 从血条预制体解析累计伤害标签（baoza/assaultDamageTxt）；血条重建后旧节点随实例销毁，
    // 靠 Unity 假 null 触发重新查找。预制体节点默认可见且带 "-4" 占位文本，解析成功即整组隐藏，
    // 避免未受击时就露出占位符。
    private void TryResolveAssaultDamageLabel()
    {
        if (this.lifeBar == null || this.assaultDamageText != null)
        {
            return;
        }
        Transform labelNode = this.lifeBar.transform.Find("baoza/assaultDamageTxt");
        TextMeshProUGUI label = labelNode != null ? labelNode.GetComponent<TextMeshProUGUI>() : null;
        if (label == null)
        {
            return;
        }
        this.assaultDamageText = label;
        this.assaultDamageGroup = labelNode.parent;
        this.assaultDamageGroupBaseScale = this.assaultDamageGroup != null ? this.assaultDamageGroup.localScale : Vector3.one;
        if (this.assaultDamageGroup != null)
        {
            this.assaultDamageGroup.gameObject.SetActive(false);
        }
    }
    // 累计伤害标签随血条一起移动（baoza 挂在血条根下）；样式与位置全部由预制体决定，代码只写文字与显隐。
    private void UpdateAssaultDamageLabel()
    {
        this.TryResolveAssaultDamageLabel();
        if (this.assaultDamageText == null)
        {
            return;
        }
        if (this.assaultDamageGroup != null)
        {
            this.assaultDamageGroup.gameObject.SetActive(true);
        }
        this.assaultDamageText.text = "-" + NumberUtils.FormatNumber(Mathf.FloorToInt(this.roundAssaultDamage));
        // 每次累计增加，整个 baoza 组（背景图+文字）围绕自身中心回弹一下，比只弹文字的受击反馈更整体；
        // DOKill 防止连续受击叠加缩放动画；弹前先复位到预制体基准缩放。
        Transform groupNode = this.assaultDamageGroup;
        if (groupNode != null)
        {
            groupNode.DOKill();
            groupNode.localScale = this.assaultDamageGroupBaseScale;
            groupNode.DOPunchScale(new Vector3(this.assaultDamageGroupBaseScale.x, this.assaultDamageGroupBaseScale.y, 0f) * 0.35f, 0.25f, 1, 0.5f)
                .SetLink(groupNode.gameObject, LinkBehaviour.KillOnDisable);
        }
        // 每次伤害结算都重新计时：受击停止 ASSAULT_DAMAGE_HIDE_DELAY 秒后整组隐藏，不再挂到回合开始。
        if (this.assaultDamageHideTween != null)
        {
            this.assaultDamageHideTween.Kill();
        }
        this.assaultDamageHideTween = DOVirtual.DelayedCall(ASSAULT_DAMAGE_HIDE_DELAY, this.HideAssaultDamageGroup)
            .SetLink(this.gameObject, LinkBehaviour.KillOnDisable);
    }
    // 延迟回调触发时血条可能已随回合重建/销毁，Unity 假 null 判定让旧引用安全跳过。
    private void HideAssaultDamageGroup()
    {
        if (this.assaultDamageGroup != null)
        {
            this.assaultDamageGroup.gameObject.SetActive(false);
        }
    }
    public void ResetRoundAssaultDamage()
    {
        this.roundAssaultDamage = 0f;
        if (this.assaultDamageHideTween != null)
        {
            this.assaultDamageHideTween.Kill();
            this.assaultDamageHideTween = null;
        }
        if (this.assaultDamageGroup != null)
        {
            this.assaultDamageGroup.DOKill();
            this.assaultDamageGroup.localScale = this.assaultDamageGroupBaseScale;
            this.assaultDamageGroup.gameObject.SetActive(false);
        }
    }
    // 基地扣血与小兵共用飘字预制体，动画替换为向上移动、逐渐变大、结束前淡出，与互殴飘字区分。
    protected override void SpawnFloatingText(string url, string str, Vector3 uiPos)
    {
        // 随机 X 偏移让连续扣血的飘字左右错开，不全部叠在基地中心。
        uiPos.x += Random.Range(-HOME_FLOAT_X_OFFSET_RADIUS, HOME_FLOAT_X_OFFSET_RADIUS);
        Transform ft = FloatingText3D.ShowView(url, str, uiPos, GameUI.Instance.sceneTip);
        if (ft == null)
        {
            return;
        }
        FloatingText3D floatText = ft.GetComponentInChildren<FloatingText3D>(true);
        if (floatText != null)
        {
            floatText.PlayRiseUp(HOME_FLOAT_UP_DISTANCE, HOME_FLOAT_SCALE_TO, HOME_FLOAT_DURATION, HOME_FLOAT_FADE_DURATION, HOME_FLOAT_SIZE_MULTIPLIER);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShake()
    {
        Transform body = this.body;
        body.DOKill();
        body.localPosition = Vector3.zero; // 确保复位

        // this.body.DOShakeRotation(0.5f);
        //         this.body.DOShakePosition(duration: 0.3f,          // 持续时间
        //     strength: new Vector3(0.2f, 0.1f, 0f),  // 震动强度
        //     vibrato: 15,             // 震动频率
        //     randomness: 90,          // 随机性
        //     snapping: false,         // 是否吸附到整数位置
        //     fadeOut: true            // 是否淡出
        // );
        body.DOShakePosition(0.2f, strength: 0.1f, vibrato: 10, randomness: 90).OnComplete(() =>
        {
            body.localPosition = Vector3.zero; // 确保复位
        });

    }
    // public override Vector3 GetHpPos()
    // {
    //     Vector3 vector3 = this.transform.position;
    //     // vector3.y += this.LifeData.hpHeight;
    //     return vector3;
    // }
    public override void OnUpdateWait(float deltaTime)
    {
        if (this.state == EFightRoleState.Die)
        {
            return;
        }
        this.OnUpdate(deltaTime);
    }
    protected override void OnUpdate(float deltaTime)
    {
        this.OnChangeBarPos();

    }

    /// <summary>
    /// 我方与敌方基地：血条组（血条+血量数字+攻塔累计伤害标签）都贴在基地图片顶缘上方；
    /// 敌方血条此前停留在 hpPoint 预制位置（偏高），现与我方同规则定位。
    /// </summary>
    protected override void OnChangeBarPos()
    {
        base.OnChangeBarPos();
        if (this.lifeBar == null)
        {
            return;
        }

        Transform imageNode = this.body != null ? this.body.Find("jidi") : null;
        SpriteRenderer sr = imageNode != null ? imageNode.GetComponent<SpriteRenderer>() : null;
        if (sr == null || sr.sprite == null || !sr.enabled)
        {
            return;
        }

        Vector3 hpWorld = this.GetHpPos();
        // 防包围盒脏数据把血条打到屏幕外：精灵中心应贴近实体根（50 世界单位内），否则跳过本帧定位。
        if ((sr.bounds.center - this.transform.position).sqrMagnitude > 50f * 50f)
        {
            return;
        }

        float topWorldY = sr.bounds.max.y + HOME_BAR_ABOVE_MARGIN;
        // 组的底就是血条根节点自身的底（血量数字已移到血条左侧，纵向不再超出）；
        // 高度必须用 UI 世界单位（rect.height × lossyScale），不能混入画布像素 anchoredPosition。
        RectTransform rootRect = this.lifeBar.transform as RectTransform;
        if (rootRect == null)
        {
            return;
        }
        float groupBottomUi = rootRect.rect.height * 0.5f * rootRect.lossyScale.y;

        // x 取基地精灵中心而非 hpPoint，保证贴顶的同时水平居中。
        Vector3 edgeUi = Vector3Utils.ScenesToUIPoint(new Vector3(sr.bounds.center.x, topWorldY, hpWorld.z));

        Vector3 pos = this.lifeBar.transform.position;
        pos.y = edgeUi.y + groupBottomUi;
        // 视觉微调：整体下移画布像素（lossyScale 即“1 画布像素 = 多少 UI 世界单位”，随分辨率自适应），
        // 缩小血条与基地顶缘的间隙；敌我下移量不同（敌方精灵顶部含透明预留），数值属于视觉人工门禁可调。
        float homeBarDropPx = this.Camp == ERoleCamp.B ? HOME_BAR_DROP_CANVAS_PX_CAMP_B : HOME_BAR_DROP_CANVAS_PX_CAMP_A;
        pos.y -= homeBarDropPx * rootRect.lossyScale.y;
        this.lifeBar.transform.position = pos;
    }

    /// <summary>
    /// 
    /// </summary>
    public virtual void ShowEmote(EFightEmoteType type)
    {

    }
    public virtual void OnStartFight()
    {
        this.hitNum = 0;
        this.ResetRoundAssaultDamage();

    }

}
