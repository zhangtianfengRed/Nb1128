/// <summary>
/// 
/// 长工
/// 2025-04-30 21:02
/// </summary>
public class TouchBallView : BaseFightCenter
{
    //
    private TouchBallDragView dragView;
    private TouchBallMapView mapView;

    public override void Init()
    {
        base.Init();

        if (GuideMgr.Instance.IsFirstFight())
        {
            this.dragView = this.gameObject.AddComponent<GuideTouchBallDragView>();
        }
        else
        {
            this.dragView = this.gameObject.AddComponent<TouchBallDragView>();
        }
        this.dragView.Init();
        this.mapView = this.gameObject.AddComponent<TouchBallMapView>();
        this.mapView.Init();
    }
    public override void Show()
    {
        base.Show();
        this.dragView.Show();
        this.mapView.Show();

    }
    public override void Hide()
    {
        base.Hide();
        this.dragView.Hide();
        this.mapView.Hide();

    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();
        this.dragView.OnStartArrange();
        this.mapView.OnStartArrange();

    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();
        this.dragView.OnStopArrange();
        this.mapView.OnStopArrange();
    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();
        this.dragView.OnStartAttack();
        this.mapView.OnStartAttack();

    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        this.dragView.OnStopAttack();
        this.mapView.OnStopAttack();
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        this.mapView.OnStartFight();
        this.dragView.OnStartFight();
    }
    public override void OnEndFight()
    {
        base.OnEndFight();
        this.mapView.OnEndFight();
        this.dragView.OnEndFight();

    }

}