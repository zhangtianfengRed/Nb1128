using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-01-10 17:15
/// </summary>
public class PositionMove : MonoBehaviour
{
    //
    public Vector3 movePoint;
    public Vector3 currPoint;
    // public Vector3 revertScale = Vector3.one;
    public Vector3 revertRotation = Vector3.one;

    public Vector3 currRotation = Vector3.zero;

    public float moveTime = 10f;
    //
    private Vector3 speed;
    private float moveLivingTime = 0;
    public bool isRevert;
    private bool toRevert;
    void Start()
    {
        this.transform.localPosition = this.currPoint;
        this.transform.localEulerAngles = this.currRotation;
        // this.currRotation = this.transform.localEulerAngles;
        // this.currScale = this.transform.localEulerAngles;

        // this.revertScale = this.transform.localScale;

        // this.currPoint = this.transform.position;

        // vector3 = new Vector3(176.37f, 16.6F, 11.71F);
        this.speed = (this.movePoint - this.currPoint) / this.moveTime;
    }
    void Update()
    {
        if (toRevert)
        {
            this.moveLivingTime -= Time.deltaTime;
            if (this.moveLivingTime <= 0)
            {
                if (isRevert)
                {
                    toRevert = false;
                    this.transform.localEulerAngles = this.currRotation;
                }
                else
                {
                    this.moveLivingTime = 0;
                }
            }
        }
        else
        {
            this.moveLivingTime += Time.deltaTime;
            if (this.moveLivingTime >= this.moveTime)
            {
                if (isRevert)
                {
                    toRevert = true;
                    this.transform.localEulerAngles = this.revertRotation;
                }
                else
                {
                    this.moveLivingTime = 0;
                }
            }
        }

        this.transform.localPosition = this.currPoint + this.speed * this.moveLivingTime;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnMove()
    {
        this.transform.DOLocalMove(movePoint, this.moveTime)
        .SetLoops(99);
        // .OnComplete(() =>
        // {
        //     this.transform.position = this.currPoint;
        //     this.OnMove();
        // });

    }
    // private void OnEnable()
    // {
    //     // Debug.Log("OnEnable ");
    //     // this.OnMove();
    //     Debug.Log(this.name);
    //     Debug.Log(this.transform.localPosition);
    // }
    void OnDisable()//脚本被销毁
    {
        // Debug.Log("222");
        // this.transform.DOKill();
    }
}