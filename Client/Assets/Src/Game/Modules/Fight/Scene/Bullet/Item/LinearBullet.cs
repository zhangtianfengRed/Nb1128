/// <summary>
/// 
/// 长工
/// 2025-05-06 16:03
/// </summary>
public class LinearBullet : TrackBullet
{
    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    protected override void OnMove(float deltaTime) //移动到目标
    {
        if (this.data.target != null)
        {
            this.targetPos = this.data.target.GetHitPos();
        }
        base.OnMove(deltaTime);

    }
}