using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-03-27 23:07
/// </summary>
public class FloatingText2D : MonoBehaviour
{
    // ===== Legacy(旧飘字)参数：用于兼容现有 prefab =====
    public Vector3 PositionMult;
    public Vector3 PositionDirection;
    private Vector3 positionTemp;
    public float LifeTime = 1;
    private Coroutine destroyRoutine;

    // ===== DOTween 通用飘字参数（可在 prefab 上配置）=====
    [Header("DOTween (通用飘字)")]
    [SerializeField] private bool useDOTween = true;
    [SerializeField] private bool useUnscaledTime = true;
    [SerializeField] private bool useLegacyDisplacement = true;
    [SerializeField] private Vector3 moveOffset = new Vector3(0, 0.4f, 0);
    [SerializeField] private bool useCurvedPath = true;
    [SerializeField] private Ease moveEase = Ease.OutQuad;

    [Header("随机偏移（起点抖动）")]
    [SerializeField] private bool randomStartOffset = true;
    [SerializeField] private Vector2 randomStartOffsetRange = new Vector2(0.15f, 0.10f);

    [Header("缩放/淡出")]
    [SerializeField] private bool scalePop = true;
    [SerializeField] private float scaleFromMul = 0.9f;
    [SerializeField] private float scaleInTime = 0.10f;
    [SerializeField] private Ease scaleEase = Ease.OutBack;
    [SerializeField] private bool fadeOut = true;
    [SerializeField] private float fadeOutTime = 0.15f;
    [SerializeField] private float fadeOutDelayRatio = 0.65f;

    private Sequence seq;
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI tmp;
    private Vector3 baseScale;

    void Start()
    {
        positionTemp = this.transform.position;
        baseScale = this.transform.localScale;

        if (useDOTween)
        {
            PlayTween();
        }
        // 暂停(timeScale=0)时也需要按真实时间销毁
        if (destroyRoutine != null)
        {
            StopCoroutine(destroyRoutine);
            destroyRoutine = null;
        }
        destroyRoutine = StartCoroutine(DestroyAfterRealtime(LifeTime));

        // MeshRenderer spriteRenderer = this.GetComponent<MeshRenderer>();
        // if (spriteRenderer != null)
        //     spriteRenderer.sortingOrder = 10000;

    }
    /// <summary>
    /// 
    /// </summary>
    public void Destroy(GameObject gameObject)
    {
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetText(string val, GameObject obj)
    {
        if (tmp == null) tmp = this.GetComponent<TextMeshProUGUI>();
        if (tmp != null) tmp.text = val;
        // 销毁交由自身协程处理（realtime），避免暂停时不销毁

    }

    private void OnDisable()
    {
        KillTween();
        if (destroyRoutine != null)
        {
            StopCoroutine(destroyRoutine);
            destroyRoutine = null;
        }
    }

    private void PlayTween()
    {
        KillTween();

        Vector3 startPos = this.transform.position;
        if (randomStartOffset)
        {
            float rx = Random.Range(-randomStartOffsetRange.x, randomStartOffsetRange.x);
            float ry = Random.Range(-randomStartOffsetRange.y, randomStartOffsetRange.y);
            startPos += new Vector3(rx, ry, 0);
            this.transform.position = startPos;
        }

        Vector3 offset = useLegacyDisplacement ? ComputeLegacyDisplacement(LifeTime) : moveOffset;
        Vector3 endPos = startPos + offset;
        Vector3 midPos = startPos + ComputeLegacyDisplacement(LifeTime * 0.5f);

        if (fadeOut)
        {
            if (canvasGroup == null) canvasGroup = this.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = this.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
        }

        seq = DOTween.Sequence();

        Tween moveTween;
        if (useCurvedPath)
        {
            Vector3[] path = new Vector3[] { startPos, midPos, endPos };
            moveTween = this.transform.DOPath(path, Mathf.Max(0.01f, LifeTime), PathType.CatmullRom, PathMode.Ignore)
                .SetEase(moveEase);
        }
        else
        {
            moveTween = this.transform.DOMove(endPos, Mathf.Max(0.01f, LifeTime)).SetEase(moveEase);
        }
        moveTween.SetUpdate(useUnscaledTime);
        seq.Join(moveTween);

        if (scalePop)
        {
            this.transform.localScale = baseScale * Mathf.Max(0.01f, scaleFromMul);
            Tween scaleTween = this.transform.DOScale(baseScale, Mathf.Max(0.01f, scaleInTime)).SetEase(scaleEase).SetUpdate(useUnscaledTime);
            seq.Join(scaleTween);
        }
        else
        {
            this.transform.localScale = baseScale;
        }

        if (fadeOut && canvasGroup != null)
        {
            float delay = Mathf.Clamp(LifeTime * fadeOutDelayRatio, 0f, Mathf.Max(0f, LifeTime - fadeOutTime));
            Tween fadeTween = canvasGroup.DOFade(0f, Mathf.Max(0.01f, fadeOutTime)).SetDelay(delay).SetUpdate(useUnscaledTime);
            seq.Join(fadeTween);
        }
    }

    private Vector3 ComputeLegacyDisplacement(float t)
    {
        return PositionDirection * t + 0.5f * PositionMult * t * t;
    }

    private void KillTween()
    {
        if (seq != null)
        {
            seq.Kill(false);
            seq = null;
        }
        if (this != null && this.transform != null)
        {
            this.transform.DOKill(false);
        }
        if (canvasGroup != null)
        {
            canvasGroup.DOKill(false);
        }
    }

    private System.Collections.IEnumerator DestroyAfterRealtime(float seconds)
    {
        if (seconds > 0)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }
        if (this != null && this.gameObject != null)
        {
            GameObject.Destroy(this.gameObject);
        }
    }

    public static Transform ShowView(string url, string val, Vector3 pos, GameObject parent)
    {

        // string url = "Prefab/TD/FloatText";
        GameObject obj = GameObject.Instantiate(ResMgr.Instance.GetAssetCache<GameObject>(url));//优化-使用管理池创建
        Transform word = obj.transform;//设置字体挂点
        word.SetParent(parent.transform, false);
        obj.GetComponentInChildren<FloatingText2D>().SetText(val.ToString(), obj);

        // word.SetSiblingIndex(0);
        // word.localScale = Vector3.one * scale;

        // pos = FloatImageMgr.Instance.WorldPointToUILocalPoint(pos, obj.transform);
        // pos.y += 30;
        word.position = pos;
        // float posY = pos.y + 10;
        // posY = 1000;
        // DOTween(word, data);
        // if (data.isSound)
        //     SoundMgr.Instance.Play(SoundMgr.Instance.GetResourseId(data.resType));
        return word;
    }
}