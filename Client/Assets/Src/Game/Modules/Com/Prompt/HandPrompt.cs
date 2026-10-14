using UnityEngine;
/// <summary>
/// 手指提示
/// 长工
/// 2023-07-20 15:03
/// </summary>
public class HandPrompt : BaseUI
{
    //
    private Vector3 initPos;
    private Vector3 initScale;
    private Vector3 offectScale;
    public float timeMin = 1; //上下范围
    public float timeMax = 1; //上下范围
    public float speed = 0.2f;
    private float intervalTime;
    private float livingTime;
    private bool isDown;
    private bool isStart;

    public override void Init()
    {
        base.Init();

        this.initScale = this.transform.localScale;
        this.isDown = true;
        this.offectScale = Vector3.zero;

    }
    public override void Show()
    {
        base.Show();
        this.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
    }
    void Update()
    {
        if (!this.isShow)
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
        // Vector3 pos = this.transform.position;
        // if (this.isDown)
        // {
        //     pos.y -= this.speed * deltaTime;
        // }
        // else
        // {
        //     pos.y += this.speed * deltaTime;
        // }
        // this.transform.position = pos;

        // Vector3 pos = this.transform.position;
        if (this.isDown)
        {
            this.offectScale -= this.speed * deltaTime * Vector3.one;
        }
        else
        {
            this.offectScale += this.speed * deltaTime * Vector3.one;
        }
        // this.transform.position = pos;


        this.transform.localScale = this.initScale + this.offectScale;

    }
}