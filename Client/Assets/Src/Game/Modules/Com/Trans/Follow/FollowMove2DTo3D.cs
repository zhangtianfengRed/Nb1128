using System.Runtime.CompilerServices;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-18 11:14
/// </summary>
public class FollowMove2DTo3D : BaseFollowMove
{
    protected override void Update()
    {
        this.transform.position = Vector3Utils.ScenesToUIPoint(this.target.position) + this.offectPos;
    }
    /// <summary>
    /// 
    /// </summary>
}