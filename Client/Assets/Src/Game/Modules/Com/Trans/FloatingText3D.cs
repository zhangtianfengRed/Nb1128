using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 通用飘字（3D->UI 世界坐标）：
/// - 动画完全由引用的 DOTweenAnimation 组件控制（可多个、可在子节点上）
/// - 本脚本只负责：SetText + 播放动画 + 生命周期（realtime）销毁
/// </summary>
public class FloatingText3D : MonoBehaviour
{
    [Header("生命周期")]
    public float LifeTime = 0.5f;

    [Header("初始 Offset（出生点偏移）")]
    [Tooltip("在播放 DOTweenAnimation / Code Jump 之前，先对飘字整体施加一个偏移。\n" +
             "常用于让飘字不要完全压在头顶点上，或实现随机散开。")]
    [SerializeField] private bool enableInitialOffset = false;

    [Tooltip("初始偏移使用的坐标系：\n- 勾选：使用 localPosition（适合 RectTransform/UI 层级）\n- 不勾选：使用 position（世界坐标，适合当前 ScenesToUIPoint 的返回坐标）")]
    [SerializeField] private bool initialOffsetUseLocal = false;

    [Tooltip("固定初始偏移")]
    [SerializeField] private Vector3 initialOffset = Vector3.zero;

    [Tooltip("启用随机初始偏移（在固定 initialOffset 基础上再叠加随机）")]
    [SerializeField] private bool randomInitialOffset = false;

    [Tooltip("随机初始偏移范围（x/y 为半径上限，z 通常为 0）。使用 Random.insideUnitCircle 生成。")]
    [SerializeField] private Vector2 randomInitialOffsetRadius = new Vector2(0.15f, 0.10f);

    [Header("DOTweenAnimation 驱动")]
    [Tooltip("可手动指定要播放的 DOTweenAnimation；为空时可自动从子节点收集")]
    [SerializeField] private List<DOTweenAnimation> animations = new List<DOTweenAnimation>();

    [Tooltip("当 animations 为空时自动收集：默认只收集自身组件；开启后才会递归子节点（包含未激活对象）。\n" +
             "注意：如果 prefab 子节点上残留了其它 DOTweenAnimation（尤其是非 Relative 的 Move/LocalMove），可能导致飘字被拉到父节点原点。")]
    [SerializeField] private bool autoCollectInChildren = false;

    [Tooltip("播放时使用 DORestart(fromHere=true)（适合在不同出生点复用/或使用相对动画）")]
    [SerializeField] private bool restartFromHere = true;

    [Tooltip("若为 true，则调用 RewindThenRecreateTweenAndPlay（适合运行时修改过 DOTweenAnimation 参数的情况）")]
    [SerializeField] private bool recreateBeforePlay = false;

    [Tooltip("启用时自动播放（常用）")]
    [SerializeField] private bool playOnStart = true;

    [Header("代码 Jump（可与其它 DOTweenAnimation 叠加：建议只叠加 Scale/Fade 等非位移动画）")]
    [Tooltip("启用后，脚本会额外执行一个 DOJump，随机跳到周围落点。\n" +
             "注意：DOJump 会修改 Transform.position，因此不要同时播放任何会改 position/localPosition 的 DOTweenAnimation（Move/LocalMove/PunchPosition/ShakePosition）。")]
    [SerializeField] private bool enableCodeJump = false;

    [Tooltip("随机落点半径（世界坐标/UI相机世界坐标单位）。最终落点 = start + Random.insideUnitCircle * radius")]
    [SerializeField] private Vector2 jumpDistanceRange = new Vector2(0.2f, 0.6f);

    [Tooltip("跳跃高度")]
    [SerializeField] private float jumpPower = 0.4f;

    [Tooltip("跳跃耗时（秒）")]
    [SerializeField] private float jumpDuration = 0.35f;

    [Tooltip("跳跃次数（一般 1 就是抛物线）")]
    [SerializeField] private int jumpNum = 1;

    [Tooltip("跳跃缓动")]
    [SerializeField] private Ease jumpEase = Ease.OutQuad;

    [Tooltip("使用独立更新（不受 timeScale 影响）。若你希望暂停时飘字仍动/仍跳，建议开启。")]
    [SerializeField] private bool jumpIndependentUpdate = true;

    [Tooltip("开启时：在启用 code jump 的情况下，自动跳过所有会改 position/localPosition 的 DOTweenAnimation，避免属性冲突导致飞到原点。")]
    [SerializeField] private bool skipMoveAnimationsWhenJump = true;

    private Coroutine destroyRoutine;
    private TextMeshProUGUI tmp;
    private Tween jumpTween;
    // 预制体根节点的美术授权缩放（各飘字预制体根缩放非 1，如 0.6）；Awake 时缓存，复位/放大都以它为基准。
    private Vector3 poolScale = Vector3.one;

    private void Awake()
    {
        // Awake 先于首次 OnEnable，此时缩放仍是预制体授权值。
        this.poolScale = this.transform.localScale;
    }

    private void OnEnable()
    {
        ResetForPoolReuse();

        // 统一设置渲染层级（保持旧行为）
        MeshRenderer spriteRenderer = this.GetComponent<MeshRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = 10000;
        }

        if (playOnStart)
        {
            Play();
        }

        // 生命周期：用 realtime，保证 timeScale=0 时也能按时销毁
        if (destroyRoutine != null)
        {
            StopCoroutine(destroyRoutine);
            destroyRoutine = null;
        }
        destroyRoutine = StartCoroutine(DestroyAfterRealtime(LifeTime));
    }

    private void OnDisable()
    {
        // 池化复用：Disable 时杀掉所有 tween，避免下次启用时残留到“透明/缩放为 0/飞到别处”等状态
        KillAllTweensInHierarchy();
        // RiseUp 的 DOFade 挂在 TMP 上（非 Transform），KillAllTweensInHierarchy 清不到；alpha 由 ResetForPoolReuse 恢复。
        if (this.tmp != null)
        {
            this.tmp.DOKill();
        }
        // 避免挂在对象池/反复启用时残留协程
        if (destroyRoutine != null)
        {
            StopCoroutine(destroyRoutine);
            destroyRoutine = null;
        }
        if (jumpTween != null)
        {
            jumpTween.Kill(false);
            jumpTween = null;
        }
    }

    /// <summary>
    /// 对象池复用兜底：
    /// - die/alpha/scale 等动画可能把状态停在“不可见”
    /// - 下次复用若仅 DORestart(fromHere) 很可能从不可见开始，表现为“飘字看不到”
    /// 这里统一把常见可见性状态恢复，再由 Play() 播动画。
    /// </summary>
    private void ResetForPoolReuse()
    {
        KillAllTweensInHierarchy();

        // 池内基地/小兵实例共用：恢复授权缩放，清掉 RiseUp 等留下的池内残留。
        this.transform.localScale = this.poolScale;

        // 1) CanvasGroup：alpha 恢复
        var cgs = this.GetComponentsInChildren<CanvasGroup>(true);
        if (cgs != null)
        {
            for (int i = 0; i < cgs.Length; i++)
            {
                var cg = cgs[i];
                if (cg == null) continue;
                cg.alpha = 1f;
            }
        }

        // 2) TMP：alpha/颜色恢复
        var tmps = this.GetComponentsInChildren<TMP_Text>(true);
        if (tmps != null)
        {
            for (int i = 0; i < tmps.Length; i++)
            {
                var t = tmps[i];
                if (t == null) continue;
                t.alpha = 1f;
                Color c = t.color;
                c.a = 1f;
                t.color = c;
            }
        }

        // 3) UI Graphic：颜色恢复（部分旧 prefab 可能用 Image/Text）
        var gs = this.GetComponentsInChildren<Graphic>(true);
        if (gs != null)
        {
            for (int i = 0; i < gs.Length; i++)
            {
                var g = gs[i];
                if (g == null) continue;
                Color c = g.color;
                c.a = 1f;
                g.color = c;
                g.enabled = true;
            }
        }

        // 4) Renderer：确保启用
        var rs = this.GetComponentsInChildren<Renderer>(true);
        if (rs != null)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null) continue;
                r.enabled = true;
            }
        }
    }

    private void KillAllTweensInHierarchy()
    {
        try
        {
            var tfs = this.GetComponentsInChildren<Transform>(true);
            if (tfs == null) return;
            for (int i = 0; i < tfs.Length; i++)
            {
                var tf = tfs[i];
                if (tf == null) continue;
                tf.DOKill(false);
            }
        }
        catch
        {
            // ignore
        }
    }

    public void SetText(string val)
    {
        if (tmp == null) tmp = this.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) tmp.text = val;
    }

    /// <summary>
    /// 基地扣血专用动画：清掉预制体自带的随机跳跃/动画，改为“向上移动 + 逐渐变大 + 结束前淡出”。
    /// sizeMultiplier：整体缩放倍数（起点与终点同倍放大，1=预制体授权观感）。
    /// 到 LifeTime 仍由 OnEnable 启动的 realtime 协程回收。
    /// </summary>
    public void PlayRiseUp(float upDistance, float scaleTo, float duration, float fadeDuration, float sizeMultiplier = 1f)
    {
        if (this.jumpTween != null)
        {
            this.jumpTween.Kill(false);
            this.jumpTween = null;
        }
        this.KillAllTweensInHierarchy();
        // 动画基准缩放 = 预制体授权缩放 × 调用方放大倍数；起点、终点、复位都以它为基准（池化复用安全）。
        Vector3 baseScale = this.poolScale * Mathf.Max(0.01f, sizeMultiplier);
        this.transform.localScale = baseScale;

        Vector3 startPos = this.transform.position;
        float moveDuration = Mathf.Max(0.01f, duration);
        this.transform.DOMove(startPos + new Vector3(0f, upDistance, 0f), moveDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        this.transform.DOScale(baseScale * Mathf.Max(0.01f, scaleTo), moveDuration).SetEase(Ease.OutQuad).SetUpdate(true);

        if (this.tmp == null) this.tmp = this.GetComponentInChildren<TextMeshProUGUI>(true);
        float fade = Mathf.Clamp(fadeDuration, 0f, moveDuration);
        if (this.tmp != null && fade > 0f)
        {
            this.tmp.DOFade(0f, fade).SetDelay(moveDuration - fade).SetUpdate(true);
        }
    }

    /// <summary>
    /// 播放引用的 DOTweenAnimation（可多个）
    /// </summary>
    public void Play()
    {
        ApplyInitialOffsetIfNeeded();
        EnsureAnimations();
        // 1) 先播放配置的 DOTweenAnimation（建议只用 Scale/Fade 等）
        if (animations != null && animations.Count > 0)
        {
            for (int i = 0; i < animations.Count; i++)
            {
                DOTweenAnimation anim = animations[i];
                if (anim == null) continue;

                if (recreateBeforePlay)
                {
                    anim.RewindThenRecreateTweenAndPlay();
                }
                else
                {
                    anim.DORestart(restartFromHere);
                }
            }
        }

        // 2) 再做代码 Jump（随机落点）
        if (enableCodeJump)
        {
            PlayRandomJump();
        }
    }

    private void ApplyInitialOffsetIfNeeded()
    {
        if (!enableInitialOffset) return;

        Vector3 off = initialOffset;
        if (randomInitialOffset)
        {
            // 以椭圆半径的方式控制 x/y
            Vector2 r = new Vector2(Mathf.Max(0f, randomInitialOffsetRadius.x), Mathf.Max(0f, randomInitialOffsetRadius.y));
            Vector2 p = Random.insideUnitCircle;
            off += new Vector3(p.x * r.x, p.y * r.y, 0);
        }

        if (off == Vector3.zero) return;
        if (initialOffsetUseLocal)
        {
            this.transform.localPosition += off;
        }
        else
        {
            this.transform.position += off;
        }
    }

    private void PlayRandomJump()
    {
        if (jumpTween != null)
        {
            jumpTween.Kill(false);
            jumpTween = null;
        }

        // 这里实现“最小跳跃距离”：
        // - 随机一个方向（单位圆）
        // - 距离在 [min,max] 之间取值
        float minD = Mathf.Max(0f, jumpDistanceRange.x);
        float maxD = Mathf.Max(minD, jumpDistanceRange.y);
        float d = Random.Range(minD, maxD);
        Vector2 dir = Random.insideUnitCircle;
        if (dir.sqrMagnitude < 1e-6f)
        {
            // 极小概率：抽到 0 向量时给个兜底方向
            float a = Random.Range(0f, Mathf.PI * 2f);
            dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
        else
        {
            dir.Normalize();
        }
        Vector2 off2 = dir * d;
        Vector3 startPos = this.transform.position;
        Vector3 endPos = startPos + new Vector3(off2.x, off2.y, 0);

        int n = Mathf.Clamp(jumpNum, 1, 10);
        float dur = Mathf.Max(0.01f, jumpDuration);
        float power = Mathf.Max(0f, jumpPower);

        // DOJump：抛物线跳跃（numJumps=1 最像“跳一下”）
        jumpTween = this.transform
            .DOJump(endPos, power, n, dur)
            .SetEase(jumpEase)
            .SetUpdate(jumpIndependentUpdate);
    }

    private void EnsureAnimations()
    {
        if (animations != null && animations.Count > 0) return;
        // 自动收集（尽量安全）：
        // - 默认只取自身，避免子节点里残留的 DOTweenAnimation 误触发导致“飞到原点”
        // - 过滤掉 autoPlay=true 的动画：它们会自行播放，且重启可能带来位置跳变
        DOTweenAnimation[] found = autoCollectInChildren
            ? this.GetComponentsInChildren<DOTweenAnimation>(true)
            : this.GetComponents<DOTweenAnimation>();
        if (found == null || found.Length == 0)
        {
            animations = new List<DOTweenAnimation>();
            return;
        }
        animations = new List<DOTweenAnimation>(found.Length);
        for (int i = 0; i < found.Length; i++)
        {
            DOTweenAnimation a = found[i];
            if (a == null) continue;
            if (!a.isActive || !a.isValid) continue;
            if (a.autoPlay) continue;
            if (enableCodeJump && skipMoveAnimationsWhenJump && IsPositionAnimation(a))
            {
                continue;
            }
            animations.Add(a);
        }
    }

    private static bool IsPositionAnimation(DOTweenAnimation a)
    {
        // 这些动画类型都会影响位置，从而与 DOJump 冲突
        switch (a.animationType)
        {
            case DOTweenAnimation.AnimationType.Move:
            case DOTweenAnimation.AnimationType.LocalMove:
            case DOTweenAnimation.AnimationType.PunchPosition:
            case DOTweenAnimation.AnimationType.ShakePosition:
                return true;
            default:
                return false;
        }
    }

    private IEnumerator DestroyAfterRealtime(float seconds)
    {
        if (seconds > 0)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }
        if (this != null && this.gameObject != null)
        {
            FightPoolMgr.Instance.Despawn(this.gameObject);
        }
    }

    public static Transform ShowView(string url, string val, Vector3 pos, GameObject parent)
    {
        Transform parentTf = parent != null ? parent.transform : null;
        string poolKey = FightPoolMgr.MakeKey(url, nameof(FloatingText3D));
        GameObject obj = FightPoolMgr.Instance.Spawn(
            poolKey,
            url,
            parentTf,
            FightPoolCategory.FloatingText,
            worldPositionStays: false,
            maxCache: -1,
            activate: false
        );
        if (obj == null) return null;
        FloatingText3D ft = obj.GetComponentInChildren<FloatingText3D>(true);
        if (ft != null) ft.SetText(val);
        Transform word = obj.transform;
        word.position = pos;
        obj.SetActive(true);
        return word;
    }
}
