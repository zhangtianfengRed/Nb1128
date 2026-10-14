using UnityEngine;
/// <summary>
/// 追踪移动2D
/// 长工
/// 2023-06-01 16:55
/// </summary>
public class TrackMove2D : MonoBehaviour
{
    protected Transform target;
    //移动速度
    public float speed = 8f;
    public FunctionUtils.Handler<Transform> callBack;

    public void Show(Transform target)
    {
        this.target = target;
    }
    public void Hide()
    {
        Destroy(this);
        Destroy(this.gameObject);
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
        pos.z = transform.position.z;
        transform.position = Vector3.MoveTowards(this.transform.position, pos, speed * Time.deltaTime);
        if (transform.position == pos)
        {
            this.Hide();
            return;
        }
    }

}