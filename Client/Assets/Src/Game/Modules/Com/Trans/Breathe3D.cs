using UnityEngine;
/// <summary>
/// 上下呼吸3D
/// 长工
/// 2023-06-01 16:06
/// </summary>
public class Breathe3D : BaseUI
{
    public float timeMin = 3; //上下范围
    public float timeMax = 5; //上下范围
    public float speed = 0.005f;
    private float intervalTime;
    private float livingTime;
    private bool isDown;
    private bool isStart;

    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();
        this.OnStart();
    }
    public override void Hide()
    {
        base.Hide();
        this.isStart = false;
    }
    void Start()
    {
        this.OnStart();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnStart()
    {
        if (this.isStart)
        {
            return;
        }
        this.isStart = true;
        this.isDown = true;
        this.intervalTime = NumberUtils.GetRange(this.timeMin, this.timeMax);
        this.livingTime = this.intervalTime / 2f;

    }
    void Update()
    {
        if (!this.isStart)
        {
            return;
        }
        // float deltaTime = SeaViewMgr.Instance.GetDeltaTime();
        float deltaTime = Time.deltaTime;
        this.livingTime += deltaTime;
        if (this.livingTime >= this.intervalTime)
        {
            // this.Hide();
            // return;
            this.isDown = !this.isDown;
            if (this.isDown)
            {
                this.intervalTime = NumberUtils.GetRange(this.timeMin, this.timeMax);
            }

            this.livingTime = 0;
        }
        Vector3 pos = this.transform.position;
        if (this.isDown)
        {
            pos.y -= this.speed * deltaTime;
        }
        else
        {
            pos.y += this.speed * deltaTime;
        }
        this.transform.position = pos;
    }

}