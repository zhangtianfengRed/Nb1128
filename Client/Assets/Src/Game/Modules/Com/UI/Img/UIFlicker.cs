using UnityEngine;
/// <summary>
/// 闪烁
/// 长工
/// 2023-06-29 20:11
/// </summary>
public class UIFlicker : BaseUI
{
    //
    private CanvasGroup canvasGroup;
    //
    private bool isUp;
    //
    public float speed = 0.04f;
    public int num;

    public override void Init()
    {
        base.Init();
        canvasGroup = this.gameObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = this.gameObject.AddComponent<CanvasGroup>();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    void Update()
    {
        if (!this.isShow)
        {
            return;
        }
        if (isUp)
        {
            canvasGroup.alpha += this.speed;
            if (canvasGroup.alpha >= 1)
            {
                this.isUp = false;

            }
        }
        else
        {
            canvasGroup.alpha -= this.speed;
            if (canvasGroup.alpha <= 0f)
            {
                this.isUp = true;
                num--;
                if (num < 0)
                {
                    this.Hide();
                    Destroy(this);
                }
            }
        }
    }

    /// <summary>
    /// num 次数, time 间隔时间
    /// </summary>
    public static void Add(GameObject gameObject, int num, float speed = 0.06f)
    {
        UIFlicker flicker = gameObject.GetComponent<UIFlicker>();
        if (flicker == null)
        {
            flicker = gameObject.AddComponent<UIFlicker>();
            flicker.Init();
            flicker.Show();
        }
        flicker.num = num;
        flicker.speed = speed;
    }
}