using UnityEngine;
/// <summary>
/// 追踪移动3D
/// 长工
/// 2023-06-01 16:55
/// </summary>
public class TrackMove3D : BaseUI
{
    protected Transform target;
    //移动速度
    public float speed = 0.5f;
    public FunctionUtils.Handler<Transform> callBack;

    public override void Init()
    {
        base.Init();


    }
    public override void Show<T>(T t)
    {
        this.target = t as Transform;
        base.Show(t);
    }
    public override void Hide()
    {
        base.Hide();
        this.Dispose();
        if (this.callBack != null)
            this.callBack(this.target);

    }
    void Update()
    {
        // this.livingTime += Time.deltaTime;
        // if (this.livingTime >= this.intervalTime)
        // {
        //     this.Hide();
        //     return;
        // }
        // Vector3 pos = Vector3Utils.ScenesToUIPoint(this.target.position);
        // this.transform.position = this.currPos + (pos - this.currPos) * this.livingTime / this.intervalTime;
        Vector3 pos = this.target.position;
        // pos = Vector3Utils.ScenesToScenesPoint(pos, transform.position.z);
        // pos.z = transform.position.z;
        transform.position = Vector3.MoveTowards(gameObject.transform.position, pos, speed * Time.deltaTime);
        if (transform.position == pos)
        {
            this.Hide();
            return;
        }
    }

}