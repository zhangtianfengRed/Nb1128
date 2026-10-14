/// <summary>
/// 
/// 长工
/// 2023-10-18 11:14
/// </summary>
public class FollowMove3DTo2D : BaseFollowMove
{
    protected override void Update()
    {
        this.transform.position = this.target.position + this.offectPos;
    }
}