using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-22 17:24
/// </summary>
public class FlyAwayEffect : BaseRoleAction
{
    private Vector3 centerPos = new Vector3(2.2f, 0.2f, 0); // 
    public Vector2 movePosX = new Vector2(1.2f, 2.2f); // 
    public Vector2 movePosY = new Vector2(0.2f, 0.4f); // 
    public float targetChangeY = -0.19f; // 飞行所需的时间
                                         // public Vector3 parabolaPos = new Vector3(2.2f, 0.2f, 0); // 飞行所需的时间
                                         //     起点：起点
                                         // 抛点：起点+move pos
                                         // 终点：X=（起点+1.5*move pos），Y=起点
                                         //

    public float moveDuration = 0.5f;
    public Vector2 rotateSpeed = new Vector2(3f, 7f); // 
    private float rotateSpeedZ = 1f;
    private bool isStart = false;
    //
    public Transform shadowTrans = null;//起点

    void Awake()
    {
        this.actionType = RoleActionType.die;
    }
    void Start()
    {
        // this.startTrans = this.transform.parent.parent.Find("Shadow");
        // if (this.startTrans == null)
        // {
        //     this.startTrans = this.transform;
        // }
        // this.targetPos += transform.position;
        this.centerPos.x = Random.Range(this.movePosX.x, this.movePosX.y);
        this.centerPos.y = Random.Range(this.movePosY.x, this.movePosY.y);
        this.rotateSpeedZ = Random.Range(rotateSpeed.x, rotateSpeed.y);
        // float tmepDistance = Vector3.Distance(transform.position, movePos);
        // float tempTime = tmepDistance / speed;
        // float riseTime, downTime;
        // riseTime = downTime = tempTime / 2;
        // verticalSpeed = g * riseTime;
        // transform.LookAt(movePos);  
        this.JumpTo(this.centerPos);
        // Debug.Log("JumpTo");
    }
    // private float time;
    void Update()
    {
        // if (transform.position.y > movePos.y)
        // {
        //     //finish  
        //     Debug.Log("finish");
        //     return;
        // }
        // time += Time.deltaTime;
        // float test = verticalSpeed - g * time;
        // transform.Translate(transform.forward * speed * Time.deltaTime, Space.World);
        // transform.Translate(transform.up * test * Time.deltaTime, Space.World);
        if (!isStart)
        {
            return;
        }
        transform.Rotate(new Vector3(0, 0, this.rotateSpeedZ), Space.World);
    }
    public void JumpTo(Vector3 centerPos)
    {
        this.isStart = true;
        Vector3 targetPos;
        // Vector3 centerPos = (transform.position + targetPos) / 2;
        // float distance = Vector3.Distance(transform.position, targetPos);
        // centerPos.y += (distance / 2);
        // transform.DOPath(new Vector3[] { transform.position, centerPos, targetPos }, moveDuration,
        // PathType.Linear).SetEase(Ease.OutQuad);

        Vector3 currPos = this.transform.position;
        targetPos = currPos;
        targetPos.x += 2.0f * centerPos.x;
        if (this.shadowTrans != null)
        {
            targetPos.y = this.shadowTrans.position.y;
        }
        else
        {
            targetPos.y += targetChangeY;
        }

        // float distance = Vector3.Distance(transform.position, targetPos);
        // centerPos.y += (distance / 2);

        transform.DOPath(new Vector3[] { currPos, centerPos + currPos, targetPos }, moveDuration,
        PathType.CatmullRom).SetEase(Ease.Linear).OnComplete(() =>
        {
            this.isStart = false;
        });
    }

}