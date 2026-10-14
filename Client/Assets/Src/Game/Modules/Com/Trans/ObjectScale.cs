using DG.Tweening;
using UnityEngine;

/// <summary>
/// 对象缩放
/// 长工
/// 2024-10-28 12:32
/// </summary>
public class ObjectScale : MonoBehaviour
{
    public float duration = 0.5f; // 动画持续时间
    // public int vibrato = 10; // 振幅的强度
    public Ease ease = Ease.Linear; // 动画的缓动函数
    //
    public float bigScaleNumX = 1.1f;
    public float bigscaleNumY = 1.1f;
    public float smallScaleNumX = 0.9f;
    public float smallScaleNumY = 0.9f;
    public Vector2 rotateSpeed = new Vector2(0f, 0f); // 
    private float rotateSpeedZ = 0f;
    private bool isStartRotate;


    void Awake()
    {
        // this.actionType = RoleActionType.Move;
        // moveData.speed = (moveData.movePoint - moveData.currPoint) / moveData.moveTime;
        // this.isMove = moveData.speed != Vector3.zero;
        // this.positionMove = this.GetComponent<PositionMove>();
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

        this.rotateSpeedZ = Random.Range(rotateSpeed.x, rotateSpeed.y);
        this.isStartRotate = this.rotateSpeedZ != 0;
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
    void Update()
    {
        if (this.isStartRotate)
        {
            transform.Rotate(new Vector3(0, 0, this.rotateSpeedZ), Space.World);
        }
    }
    void OnDisable()//脚本被销毁
    {
        // Debug.Log("222");
        this.transform.DOKill();
    }

}