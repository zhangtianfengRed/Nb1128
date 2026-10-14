using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-18 11:08
/// </summary>
public class BaseFollowMove : MonoBehaviour
{
    protected Transform target;
    protected Vector3 offectPos;

    public virtual void SetTarget(Transform target, Vector3 vector3)
    {
        this.offectPos = vector3;
        this.target = target;

        this.Update();
    }
    public virtual void SetTarget(Transform target)
    {
        this.offectPos = Vector3.zero;
        this.target = target;

        this.Update();
    }
    // public void SetChangePos(Vector3 vector3)
    // {
    //     this.offectPos = vector3;
    // }
    public void Hide()
    {
        //销毁组件所在的物体
        Destroy(this.gameObject);
        // if (this.callBack != null)
        //     this.callBack(fishRef);
    }
    protected virtual void Update()
    {
        this.transform.position = this.target.position + this.offectPos;
    }

    public static void Add<T>(GameObject obj, Transform target, Vector3 vector3) where T : BaseFollowMove
    {
        obj.AddComponent<T>().SetTarget(target.transform, vector3);

        // obj.transform.DOMove

    }
    public static void Add<T>(GameObject obj, Transform target) where T : BaseFollowMove
    {
        obj.AddComponent<T>().SetTarget(target.transform);
    }

}