using UnityEngine;
using UnityEngine.UIElements;
/// <summary>
/// 跟踪物件
/// 长工
/// 2023-06-20 16:30
/// </summary>
public class FollowMove3DTo3D : BaseFollowMove
{
    protected override void Update()
    {
        this.transform.position = this.target.position + this.offectPos;
    }
}