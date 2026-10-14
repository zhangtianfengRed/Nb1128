using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 图片闪白
/// 长工
/// 2024-10-27 20:14
/// </summary>
public class ImageWhite : BaseUI
{
    //
    public float intervalTime = 0.5f;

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
    private Material newMaterial;
    private Material oldMaterial;
    //
    // private bool flag;

    /// <summary>
    /// 
    /// </summary>
    private void Awake()
    {
        this.newMaterial = ResMgr.Instance.GetAssetCache<Material>("Material/FlashWhiteMaterial");
    }
    /// <summary>
    /// 
    /// </summary>
    // public bool Grey
    // {
    //     get => flag;
    //     set
    //     {
    //         flag = value;
    //         this.OnChangeImage();
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnState()
    {
        Image[] images = GetComponentsInChildren<Image>();
        foreach (var image in images)
        {
            // image.material = flag ? newMaterial : null;
            StartCoroutine(FlashWhiteCoroutine(image));
        }
        Debug.Log("FlashWhiteCoroutine.OnState");

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStop()
    {
        Debug.Log("FlashWhiteCoroutine.OnStop");
        Image[] images = GetComponentsInChildren<Image>();
        foreach (var image in images)
        {
            image.material = null;
            // StopCoroutine(FlashWhiteCoroutine(image));
        }
        StopAllCoroutines();
    }
    protected IEnumerator FlashWhiteCoroutine(Image val)
    {
        val.material = this.newMaterial;// 切换回原来的材质
        yield return new WaitForSeconds(this.intervalTime); // 等待一段时间
        val.material = oldMaterial; // 切换到新创建的白色材质
        yield return new WaitForSeconds(this.intervalTime); // 等待一段时间

        StartCoroutine(FlashWhiteCoroutine(val));
    }

}