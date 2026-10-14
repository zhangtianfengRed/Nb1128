/// <summary>
/// 
/// 长工
/// 2023-10-18 11:13
/// </summary>
public class FollowMove2DTo2D : BaseFollowMove
{
    protected override void Update()
    {
        this.transform.position = this.target.position + this.offectPos;
    }
}