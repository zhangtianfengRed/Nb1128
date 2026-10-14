using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-03-07 11:22
/// </summary>
public class BuildingBarVal3D : BaseUI
{
    //
    private SpriteRenderer valImg;
    //
    // public float intervalTime = 5f;
    // private float livingTime;
    //
    private Vector2 size;
    private Vector2 scale;
    // public FunctionUtils.Handler callBack;
    private TextMesh valText;

    public override void Init()
    {
        base.Init();
        this.valImg = this.transform.Find("valImg").GetComponent<SpriteRenderer>();
        this.valText = this.transform.Find("txt").GetComponent<TextMesh>();


        this.size = this.valImg.size;
        this.scale = this.valImg.transform.localScale * this.size;
        this.Hide();
    }
    public override void Show()
    {
        base.Show();

        // this.gameObject.SetActive(true);
        // this.livingTime = 0;
        this.valImg.size = Vector2.zero;
    }
    public override void Hide()
    {
        base.Hide();
        // this.gameObject.SetActive(false);
    }
    // private void Update()
    // {
    //     if (!this.isShow)
    //     {
    //         return;
    //     }
    //     this.livingTime += Time.deltaTime;
    //     if (this.livingTime >= this.intervalTime)
    //     {
    //         this.Hide();
    //         if (this.callBack != null)
    //             this.callBack();
    //         return;
    //     }
    //     float bl = this.livingTime / this.intervalTime;
    //     this.valImg.size = new Vector2(this.size.x * bl, this.size.y);
    //     this.valImg.transform.localPosition = new Vector3((bl - 1) * this.scale.x / 2, 0, 0);
    // }
    /// <summary>
    /// 
    /// </summary>
    public void SetBl(int currVal, int valMax)
    {
        float bl;
        if (currVal >= valMax)
        {
            bl = 1f;
        }
        else
        {
            bl = (float)currVal / valMax;
        }
        this.valImg.size = new Vector2(this.size.x * bl, this.size.y);
        this.valImg.transform.localPosition = new Vector3((bl - 1) * this.scale.x / 2, 0, 0);

        this.valText.text = currVal + "/" + valMax;
    }
}