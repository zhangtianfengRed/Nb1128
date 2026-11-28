using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 奖励
/// 长工
/// 2025-12-08 17:23
/// </summary>
public class MainRewardEffectView : BaseView
{
    /// <summary>
    /// 奖励飞行动画面板关闭时回调（用于结算弹窗串行）
    /// </summary>
    public static System.Action Closed;
    //
    private MainData data;

    //
    public Dictionary<int, BasePropListItemData> itemDatas;//
    // private FightBalanceItem[] items;
    private List<Image> icons;
    //
    private Transform box;
    private int iconIndex;
    private int iconLoadVersion;
    private ShopFragmentPortrait settlementPortraits;
    //
    // private List<int> nums;
    //
    private int moneyNum;
    private int scoreNum;
    private int itemNum;

    // DOTween 动画句柄（Hide/Close 时需要清理，避免复用 icon 时残留 tween）
    private readonly List<Tween> activeTweens = new List<Tween>();
    private bool cleaningEffects;

    // 音效节流：避免一次结算几十个 icon 同时播导致“糊成一团”
    private float lastUpdateSfxTime = -999f;
    private const float UpdateSfxMinInterval = 0.07f;

    // 目标图标缩放修复：频繁 punch 时如果 Kill 在中间态，scale 会残留变大
    private readonly Dictionary<Transform, Vector3> targetBaseScale = new Dictionary<Transform, Vector3>();

    // 兜底：防止 tween 被意外 Kill/回调丢失导致计数不归零、mask 残留
    private Coroutine watchdogCo;
    private float expectedMaxSeconds;

    // 坐标系修复：不同 Canvas/布局未刷新时，直接用 target.position 可能不对（常见表现：飞到左下角）
    private Canvas myCanvas;
    private RectTransform myCanvasRect;


    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.MainRewardEffect;

        this.data = MainMgr.Instance.data;
        this.box = this.transform.Find("Icons");
        var settlementTemplate = Resources.Load<GameObject>("Prefab/Fight/SettlementRewardItem");
        this.settlementPortraits = settlementTemplate != null ? settlementTemplate.GetComponent<ShopFragmentPortrait>() : null;
        this.myCanvas = this.GetComponentInParent<Canvas>();
        this.myCanvasRect = this.myCanvas != null ? this.myCanvas.transform as RectTransform : null;
        // this.items = this.box.GetComponentsInChildren<FightBalanceItem>();
        this.icons = new List<Image>();
        for (int i = 0; i < this.box.childCount; i++)
        {
            this.icons.Add(this.box.GetChild(i).GetComponent<Image>());
        }
        // this.nums = new List<int>();
        // this.icons = this.box.GetComponentsInChildren<Image>();
    }
    public override void Show()
    {
        base.Show();

        this.expectedMaxSeconds = 0f;
        if (this.watchdogCo != null)
        {
            StopCoroutine(this.watchdogCo);
            this.watchdogCo = null;
        }
        this.itemDatas = FightStatisticsMgr.Instance.data.fightStatisticsDate.itemDatas;
        // 直接退出/无结算奖励等情况：数据可能为空，避免空引用导致界面无法关闭
        if (this.itemDatas == null || this.itemDatas.Count == 0)
        {
            this.OnClose();
            return;
        }
        this.ShowItems();

        // 等一帧让 MainUI 布局（尤其是底部 Tab/顶部资源栏）完成刷新，再计算 toPos，避免拿到 (0,0)
        StartCoroutine(this.PlayEffectsAfterLayoutReady());
        // StartCoroutine(this.OnEffects());

    }
    public override void Hide()
    {
        base.Hide();

        CleanupEffects();
    }

    private void OnDisable() => CleanupEffects();
    private void OnDestroy() => CleanupEffects();

    private void CleanupEffects()
    {
        if (cleaningEffects) return;
        cleaningEffects = true;
        this.iconLoadVersion++;
        try
        {

        if (this.watchdogCo != null)
        {
            StopCoroutine(this.watchdogCo);
            this.watchdogCo = null;
        }
        this.ResetAllTargetScale();
        // 停止并清理 tween（避免界面关闭后仍在飞，或复用 icon 时位置/alpha 被 tween 影响）
        for (int i = 0; i < this.activeTweens.Count; i++)
        {
            try { this.activeTweens[i]?.Kill(); } catch { }
        }
        this.activeTweens.Clear();

        if (this.icons != null) foreach (var item in this.icons)
        {
            if (item != null)
            {
                try { item.transform.DOKill(); } catch { }
                item.gameObject.SetActive(false);
            }
        }
        this.iconIndex = 0;
        this.moneyNum = 0;
        this.scoreNum = 0;
        this.itemNum = 0;
        StopAllCoroutines();
        }
        finally { cleaningEffects = false; }
    }

    protected override void OnClose()
    {
        base.OnClose();
        try
        {
            Closed?.Invoke();
        }
        catch { }

        // 尝试显示结算队列中的后续弹窗（如果有）
        FightSettlementPopupQueue.NotifyMainRewardEffectClosed();
    }
    /// <summary>
    /// 
    /// </summary>
    private void ShowItems()
    {
        // int index = 0;
        // FightBalanceItem item;
        // foreach (var itemData in this.itemDatas.Values)
        // {
        //     item = this.items[index];
        //     item.Show(itemData);
        //     item.transform.position = itemData.pos;
        //     index++;
        // }
        // int length = this.items.Length;
        // for (int i = index; i < length; i++)
        // {
        //     this.items[i].Hide();
        // }
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnEffects()
    {
        // float time = 0.1f;

        int length;
        bool hasAnyEffect = false;
        // Vector3 toPos;
        if (this.itemDatas == null || this.itemDatas.Count == 0)
        {
            this.OnClose();
            return;
        }
        // 固定顺序：金币 -> 积分 -> 其他（避免 Dictionary.Values 的随机顺序导致节奏不稳定）
        List<BasePropListItemData> ordered = new List<BasePropListItemData>(this.itemDatas.Values);
        ordered.Sort((a, b) =>
        {
            int pa = GetRewardPriority(a);
            int pb = GetRewardPriority(b);
            if (pa != pb) return pa.CompareTo(pb);
            int ia = (a != null && a.Ref != null) ? a.Ref.id : 0;
            int ib = (b != null && b.Ref != null) ? b.Ref.id : 0;
            return ia.CompareTo(ib);
        });

        foreach (var itemData in ordered)
        {
            if (itemData == null || itemData.Ref == null)
            {
                continue;
            }
            if (itemData.num == 0)
            {
                // 0 数量不需要播放飞行动画，跳过即可（不能 return，否则会导致界面不关闭）
                continue;
            }
            length = itemData.num;
            if (length > 10)
            {
                length = 10;
            }
            Vector3 toPos;
            UnityAction action;
            Vector3 fromPos;
            fromPos = itemData.pos;

            if (itemData.Ref.id == (int)EPlayerResourseType.Gold)
            {
                if (this.data == null || this.data.moneyTF == null)
                {
                    continue;
                }
                toPos = this.GetPosInMyCanvas(this.data.moneyTF);
                action = this.OnChangeMoney;
                this.moneyNum += length;
                hasAnyEffect = true;
            }
            else if (itemData.Ref.id == (int)EPlayerResourseType.Score)
            {
                if (this.data == null || this.data.scoreTF == null)
                {
                    continue;
                }
                toPos = this.GetPosInMyCanvas(this.data.scoreTF);
                action = this.OnChangeScore;

                if (length < 0)
                {
                    // 负分不飞 icon，延迟触发一次变更；同时把计数置为 1，避免提前关闭
                    this.scoreNum += 1;
                    TimeManager.Instance.Once(0.2f, this.OnChangeScore);
                    continue;
                }
                this.scoreNum += length;
                hasAnyEffect = true;

            }
            else
            {
                if (this.data == null || this.data.soliderTF == null)
                {
                    continue;
                }
                toPos = this.GetPosInMyCanvas(this.data.soliderTF);
                action = this.OnChangeSolider;
                this.itemNum += length;
                hasAnyEffect = true;

            }
            // Debug.Log("toPos=" + toPos);
            this.InitIcons(length, itemData.Ref, fromPos, toPos, action);
            // length -= 1;
            // for (int i = 0; i < length; i++)
            // {
            //     this.InitIcon(itemData.Ref, fromPos, toPos, null);
            // }
            // this.InitIcon(itemData.Ref, fromPos, toPos, action);
            // Debug.Log(toPos);
            // yield return new WaitForSeconds(time);

        }
        // yield return new WaitForSeconds(time);

        // 没有任何可播放的奖励（全部为 0 或为空）：直接关闭，避免卡住遮挡
        if (!hasAnyEffect && this.scoreNum <= 0 && this.itemNum <= 0 && this.moneyNum <= 0)
        {
            this.OnClose();
        }
    }

    private IEnumerator PlayEffectsAfterLayoutReady()
    {
        // 1) 让 MainPanel.Show()/各 View.Show() 有机会跑完，绑定 moneyTF/soliderTF 等
        yield return null;

        // 2) 强制刷新布局（否则某些机型/帧序下 RectTransform.position 仍是旧值/0）
        try { Canvas.ForceUpdateCanvases(); } catch { }
        yield return null;

        // 若 soliderTF 仍是 (0,0)，再等一帧（TabControl 初始化/动画可能延后）
        bool waitOneMoreFrame = false;
        try
        {
            Vector3 p = this.data != null && this.data.soliderTF != null ? this.GetPosInMyCanvas(this.data.soliderTF) : Vector3.zero;
            if (Mathf.Abs(p.x) < 0.01f && Mathf.Abs(p.y) < 0.01f)
            {
                waitOneMoreFrame = true;
            }
        }
        catch
        {
            // ignore
        }

        if (waitOneMoreFrame)
        {
            yield return null;
            try { Canvas.ForceUpdateCanvases(); } catch { }
        }

        this.OnEffects();
        // realtime watchdog：确保不因偶发 tween kill/丢回调而卡住 mask
        this.watchdogCo = StartCoroutine(this.WatchdogClose());
    }

    private Vector3 GetPosInMyCanvas(Transform target)
    {
        if (target == null || this.myCanvasRect == null)
        {
            return target != null ? target.position : Vector3.zero;
        }

        Canvas targetCanvas = null;
        try { targetCanvas = target.GetComponentInParent<Canvas>(); } catch { }

        Camera targetCam = null;
        if (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            targetCam = targetCanvas.worldCamera;
        }

        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(targetCam, target.position);

        Camera myCam = null;
        if (this.myCanvas != null && this.myCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            myCam = this.myCanvas.worldCamera;
        }

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(this.myCanvasRect, screenPos, myCam, out Vector3 world))
        {
            return world;
        }
        return target.position;
    }

    private static int GetRewardPriority(BasePropListItemData d)
    {
        if (d == null || d.Ref == null) return 999;
        if (d.Ref.id == (int)EPlayerResourseType.Gold) return 0;
        if (d.Ref.id == (int)EPlayerResourseType.Score) return 1;
        return 2;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeScore()
    {
        this.scoreNum--;
        // 每次到达都给一个小 punch，增强“叮叮叮到账”的手感
        this.PunchTarget(this.data != null ? this.data.scoreTF : null);

        if (this.scoreNum > 0)
        {
            // if (img.name != this.scoreNum.ToString())
            {
                return;
            }
        }
        Debug.Log("改变分数");
        PlayerMgr.Instance.OnChangeScore();
        this.OnCloses();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeMoney()
    {

        this.moneyNum--;
        this.PunchTarget(this.data != null ? this.data.moneyTF : null);
        if (this.moneyNum != 0)
        {
            // Debug.Log("金币==" + img.name + "===" + this.moneyNum.ToString());

            return;
        }
        Debug.Log("改变金币");

        PlayerMgr.Instance.OnChangeMoney();
        this.OnCloses();

    }
    private void OnChangeSolider()
    {

        this.itemNum--;
        this.PunchTarget(this.data != null ? this.data.soliderTF : null);
        if (this.itemNum != 0)
        {
            // Debug.Log("碎片==" + img.name + "===" + this.itemNum.ToString());

            return;
        }
        Debug.Log("改变碎片");
        SoliderMgr.Instance.OnCheckUnlocks();
        SoliderMgr.Instance.OnChangeRed();
        this.OnCloses();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCloses()
    {
        if (cleaningEffects) return;
        if (this.scoreNum > 0 || this.itemNum > 0 || this.moneyNum > 0)
        {
            return;
        }
        this.OnClose();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitIcons(int count, ItemRef itemRef, Vector3 fromPos, Vector3 toPos, UnityAction action)
    {
        // 一起飞出，但速度曲线不同：
        // - 起飞时刻一致（先 burst 一下），飞行阶段每个 icon 的时长/曲线略不同 -> 不同步到达目标
        float radius = 0.9f;
        float burstTime = 0.10f;
        float angle = (360f / count);
        Sprite portrait = this.settlementPortraits != null ? this.settlementPortraits.GetPortrait(itemRef.id) : null;

        for (int i = 0; i < count; i++)
        {
            Image img;

            img = this.GetImg(itemRef.icon, portrait);
            img.transform.position = fromPos;
            // reset (复用 Image 时恢复 alpha/scale/rotation)
            var c = img.color;
            c.a = 1f;
            img.color = c;
            img.transform.localScale = Vector3.one;
            img.transform.rotation = Quaternion.identity;
            try { img.transform.DOKill(); } catch { }
            // img.name = count.ToString();
            // 转换为弧度
            float rad = (i * angle + NumberUtils.GetRange(-10, 10)) * Mathf.Deg2Rad;
            // Debug.Log("i=" + i + "angle=" + i * angle);
            // 计算目标位置
            Vector3 direction = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0);
            Vector3 burstPos = direction * (radius + NumberUtils.GetRange(-0.25f, 0.25f)) + fromPos;

            // 归一化索引：用于生成不同的时长/曲线（确保“不同步到达”且可控）
            float t01 = (count <= 1) ? 0f : (i / (float)(count - 1));

            // 单 icon 的分段序列：Burst -> Fly（Fly 部分各自不同）
            Sequence seq = DOTween.Sequence().SetUpdate(true);
            seq.Append(img.transform.DOMove(burstPos, burstTime).SetEase(Ease.OutQuad));
            seq.Join(img.transform.DOScale(1.06f, burstTime).From(0.92f).SetEase(Ease.OutBack));

            Tween fly = this.BuildFlyTween(img, burstPos, toPos, t01);
            if (fly != null) seq.Append(fly);

            // 关键：无论 Complete 还是 Kill，都必须“只结算一次”，否则会出现：计数不归零 => mask 残留
            bool finished = false;
            System.Action<bool> finishOnce = (bool playSfx) =>
            {
                if (finished) return;
                finished = true;

                if (playSfx) this.TryPlayUpdateSfx();
                if (img != null)
                {
                    img.gameObject.SetActive(false);
                    var cc = img.color; cc.a = 1f; img.color = cc;
                    img.transform.localScale = Vector3.one;
                }
                try { action?.Invoke(); } catch { }
            };

            seq.OnComplete(() => finishOnce(true));
            // tween 被意外 kill（例如外部 DOKill / 对象销毁）时，也要保证计数能归零以关闭 mask
            seq.OnKill(() => finishOnce(false));

            this.activeTweens.Add(seq);

            // 估算本 icon 最大持续时间，用于 watchdog（取上界，宁可稍晚一点）
            // BuildFlyTween 内部：pop+settle+flyTime+absorb(最多 0.16)；这里加一点 buffer
            float per = burstTime + 0.06f + 0.05f + 0.80f + 0.20f;
            if (per > this.expectedMaxSeconds) this.expectedMaxSeconds = per;
        }

        // for (int i = 0; i < count; i++)
        // {
        //     this.InitIcon(itemData.Ref, fromPos, toPos, null);
        // }
        // this.InitIcon(itemData.Ref, fromPos, toPos, action);

    }
    /// <summary>
    /// 
    /// </summary>
    // 构建“有力度”的飞行 tween（曲线+旋转+尾段渐隐）
    private Tween BuildFlyTween(Image img, Vector3 fromPos, Vector3 toPos, float t01)
    {
        if (img == null) return null;

        // 曲线控制点：中点沿垂直方向偏移一点，形成更“有力”的弧线
        Vector3 dir = (toPos - fromPos);
        float dist = dir.magnitude;
        if (dist < 0.0001f)
        {
            return null;
        }
        Vector3 dirN = dir / dist;
        Vector3 perp = Vector3.Cross(dirN, Vector3.forward);
        float curve = Mathf.Clamp(dist * 0.35f, 0.35f, 1.2f) * NumberUtils.GetRange(-100, 100) / 100f;
        Vector3 mid = (fromPos + toPos) * 0.5f + perp * curve;

        // 飞行时间：整体更利落，并加入“同起飞不同到达”的差异（t01 0..1）
        // - t01 越大，飞行略慢；同时曲线不同（Ease 不同）
        float baseTime = Mathf.Clamp(0.18f + dist * 0.05f, 0.20f, 0.48f);
        float jitter = NumberUtils.GetRange(-10, 10) / 100f; // -0.10..0.10
        // 差异更大：0.70x ~ 1.55x（再叠一点 jitter），到达错峰更明显
        float factor = Mathf.Lerp(0.70f, 1.55f, Mathf.Clamp01(t01 + jitter * 0.35f));
        float flyTime = Mathf.Clamp(baseTime * factor, 0.18f, 0.80f);

        // 组合动画：轻微“kick”+曲线飞行+接近目标时收束缩放（纳入感）
        // 注意：不做渐隐（用户要求去掉渐隐）
        float popTime = 0.06f;
        float settleTime = 0.05f;
        float rotZ = NumberUtils.GetRange(-45, 45);
        Ease flyEase;
        if (t01 < 0.33f) flyEase = Ease.InQuad;
        else if (t01 < 0.66f) flyEase = Ease.InCubic;
        else flyEase = Ease.InQuint;

        DG.Tweening.Sequence seq = DOTween.Sequence();
        // kick + settle：避免 scale 长时间停留在较大值
        seq.Append(img.transform.DOScale(1.10f, popTime).From(0.94f).SetEase(Ease.OutBack));
        seq.Join(img.transform.DORotate(new Vector3(0, 0, rotZ), popTime, RotateMode.FastBeyond360).SetEase(Ease.OutQuad));
        seq.Append(img.transform.DOScale(1.0f, settleTime).SetEase(Ease.OutQuad));

        // 主飞行：强加速（更有力度）
        seq.Append(img.transform.DOPath(new Vector3[] { fromPos, mid, toPos }, flyTime, PathType.CatmullRom, PathMode.Ignore)
            .SetEase(flyEase));

        // “纳入感”：非常接近目标时收束缩放（不做渐隐）
        float absorbStart = popTime + settleTime + flyTime * 0.78f;
        float absorbDur = Mathf.Clamp(flyTime * 0.22f, 0.08f, 0.16f);
        seq.Insert(absorbStart, img.transform.DOScale(0.24f, absorbDur).SetEase(Ease.InBack));
        return seq;
    }

    private void TryPlayUpdateSfx()
    {
        float now = Time.unscaledTime;
        if (now - this.lastUpdateSfxTime < UpdateSfxMinInterval)
        {
            return;
        }
        this.lastUpdateSfxTime = now;
        try
        {
            SoundMgr.Instance.Play(SoundId.Update);
        }
        catch { }
    }

    private void PunchTarget(Transform tf)
    {
        // Killing a flight tween invokes its completion bookkeeping; don't spawn
        // a new target punch from that callback while the owner is closing.
        if (cleaningEffects || tf == null) return;
        try
        {
            // 只 kill 自己的 punch，避免干掉其它 UI tween。
            // 同时修复：Kill 在中间态会导致 scale 残留变大，所以先恢复到 baseScale。
            this.RememberTargetBaseScale(tf);
            if (this.targetBaseScale.TryGetValue(tf, out var baseScale))
            {
                tf.localScale = baseScale;
            }
            string id = $"MainRewardEffectView_Punch_{tf.GetInstanceID()}";
            DOTween.Kill(id);
            Vector3 punch = baseScale * 0.12f;
            tf.DOPunchScale(punch, 0.18f, 10, 0.85f)
                .SetLink(tf.gameObject, LinkBehaviour.KillOnDisable)
                .SetUpdate(true)
                .SetId(id)
                .OnKill(() =>
                {
                    // 被 Kill 时也必须恢复到 baseScale，避免变大残留
                    try
                    {
                        if (tf != null && this.targetBaseScale.TryGetValue(tf, out var bs))
                        {
                            tf.localScale = bs;
                        }
                    }
                    catch { }
                })
                .OnComplete(() =>
                {
                    try
                    {
                        if (tf != null && this.targetBaseScale.TryGetValue(tf, out var bs))
                        {
                            tf.localScale = bs;
                        }
                    }
                    catch { }
                });
        }
        catch { }
    }

    private void RememberTargetBaseScale(Transform tf)
    {
        if (tf == null) return;
        if (!this.targetBaseScale.ContainsKey(tf))
        {
            this.targetBaseScale[tf] = tf.localScale;
        }
    }

    private void ResetAllTargetScale()
    {
        try
        {
            foreach (var kv in this.targetBaseScale)
            {
                Transform tf = kv.Key;
                if (tf != null)
                {
                    DOTween.Kill($"MainRewardEffectView_Punch_{tf.GetInstanceID()}");
                    tf.localScale = kv.Value;
                }
            }
            this.targetBaseScale.Clear();
        }
        catch { }
    }

    private IEnumerator WatchdogClose()
    {
        // 没有预估值时给一个默认上限
        float wait = this.expectedMaxSeconds > 0.01f ? this.expectedMaxSeconds : 1.6f;
        // 加一个缓冲，避免极端机型卡顿导致误杀
        wait += 0.8f;
        yield return new WaitForSecondsRealtime(wait);

        // 若仍未关闭，说明计数未归零（常见于回调丢失/被 kill）
        if (this.gameObject != null && this.gameObject.activeInHierarchy)
        {
            if (this.scoreNum > 0 || this.itemNum > 0 || this.moneyNum > 0)
            {
                Debug.LogWarning($"[MainRewardEffectView] Watchdog force close. money={moneyNum}, score={scoreNum}, item={itemNum}");
                // 强制关闭遮罩，避免卡住主界面交互
                this.OnClose();
            }
        }
        this.watchdogCo = null;
    }
    /// <summary>
    /// 
    /// </summary>
    private Image GetImg(string iconKey, Sprite portrait)
    {
        Image img;
        if (this.icons.Count > iconIndex)
        {
            img = this.icons[iconIndex];
            img.gameObject.SetActive(true);
        }
        else
        {
            img = GameObject.Instantiate(this.icons[0], this.box);
            this.icons.Add(img);

        }
        iconIndex++;
        if (portrait != null)
        {
            img.sprite = portrait;
            img.enabled = true;
        }
        else
        {
            _ = this.LoadFlightIconAsync(img, iconKey);
        }

        return img;
    }

    private async System.Threading.Tasks.Task LoadFlightIconAsync(Image image, string iconKey)
    {
        image.sprite = null;
        image.enabled = false;
        if (string.IsNullOrEmpty(iconKey)) return;
        int loadVersion = this.iconLoadVersion;
        Sprite sprite = await SpriteLoader.LoadSpriteAsync(iconKey);
        if (image == null || loadVersion != this.iconLoadVersion) return;

        image.sprite = sprite;
        image.enabled = sprite != null;
    }
    void SpreadItems()
    {
        // int count = items.Length;

        // for (int i = 0; i < count; i++)
        // {
        //     // 计算角度（等间距分布）
        //     float angle = i * (360f / count);

        //     // 转换为弧度
        //     float rad = angle * Mathf.Deg2Rad;

        //     // 计算目标位置
        //     Vector3 direction = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad));
        //     Vector3 targetPosition = direction * radius;

        //     // 开始协程移动物品
        //     StartCoroutine(MoveToPosition(items[i], targetPosition, spreadSpeed));
        // }
    }

    // IEnumerator MoveToPosition(GameObject item, Vector3 targetPos, float speed)
    // {
    //     Vector3 startPos = item.transform.position;
    //     float time = 0f;

    //     while (time < 1f)
    //     {
    //         time += Time.deltaTime * speed;
    //         item.transform.position = Vector3.Lerp(startPos, targetPos, time);
    //         yield return null;
    //     }
    // }

}
