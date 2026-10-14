using DG.Tweening;

/// <summary>
/// 角色移动动作
/// 长工
/// 2024-09-19 20:30
/// </summary>
public class RoleAttAction : BaseRoleAction
{
    public float duration = 0.5f; // 动画持续时间
    // public int vibrato = 10; // 振幅的强度
    public Ease ease = Ease.Linear; // 动画的缓动函数
    //
    public float bigScaleNumX = 1.1f;
    public float bigscaleNumY = 1.1f;
    public float smallScaleNumX = 0.9f;
    public float smallScaleNumY = 0.9f;
    void Awake()
    {
        this.actionType = RoleActionType.attack;
    }
    /// <summary>
    /// 
    /// </summary>
    void Start()
    {
        float currScaleX = this.transform.localScale.x;
        float currScaleY = this.transform.localScale.y;
        this.smallScaleNumX *= currScaleX;
        this.smallScaleNumY *= currScaleY;
        this.bigScaleNumX *= currScaleX;
        this.bigscaleNumY *= currScaleY;
        this.DoMove();
    }
    // public float shakeDuration = 0.5f; // 抖动的持续时间
    // public float shakeStrength = 0.05f; // 抖动的强度
    // public int vibrato = 10; // 抖动的振幅
    // public Ease easeType = Ease.Flash; // 动画的缓动函数

    /// <summary>
    /// 
    /// </summary>
    private void DoMove()
    {
        // 旋转动画
        // transform.DORotate(new Vector3(0, 90, 0), duration, RotateMode.Fast).SetEase(ease).SetLoops(-1, LoopType.Yoyo);

        // 缩放动画
        // transform.DOScale(1.2f, duration / 2).SetEase(ease).SetLoops(-1, LoopType.Yoyo);
        // transform.DOScaleX(this.scaleNum, duration).SetEase(ease).SetLoops(-1, LoopType.Yoyo);

        // DOShakePosition(shakeDuration, shakeStrength, vibrato, easeType);
        // transform.DOShakeScale(6f, 0.15f, 2, 20).SetLoops(-1, LoopType.Yoyo);
        // transform.DOShakeScale (1f, 0.3f, 8, 80).SetLoops(-1, LoopType.Yoyo);
        this.DOScale();

    }
    /// <summary>
    /// 
    /// </summary>
    private void DOScale()
    {
        transform.DOScaleX(this.bigScaleNumX, duration).SetEase(ease);
        transform.DOScaleY(this.smallScaleNumY, duration).SetEase(ease);
        transform.DOScaleX(this.smallScaleNumX, duration).SetEase(ease).SetDelay(duration);
        transform.DOScaleY(this.bigscaleNumY, duration).SetEase(ease).SetDelay(duration).onComplete = this.DOScale;
    }
}