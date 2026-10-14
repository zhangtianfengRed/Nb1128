using TMPro;
using UnityEngine;

/// <summary>
/// 闪烁白光特效
/// </summary>
/// 长工
/// 2025-02-07 10:05
/// </summary>
public class BaseFlashWhiteMaterial : BaseUI
{
    protected Material flashMaterial;
    protected Material originalMaterial = null;
    //
    public Transform body;

    public override void Init()
    {
        base.Init();
        this.flashMaterial = ResMgr.Instance.GetAssetCache<Material>("Material/FlashWhiteMaterial");
        this.body = this.transform.Find("Body");


    }
    // void Start()
    // {
    //     this.flashMaterial = ResMgr.Instance.GetAssetCache<Material>("Material/FlashWhiteMaterial");
    //     this.body = this.transform.Find("Body");
    // }
    /// <summary>
    /// 
    /// </summary>
    public void SetOriginalMaterial(Material originalMaterial)
    {
        this.originalMaterial = originalMaterial;
    }

    public virtual void AddHitEffect()
    {
    }
    public virtual void OnResetEffect()
    {
    }

    public virtual void AddHitEffect(Transform box, Material original)
    {

    }
    public virtual void AddHitEffect(TextMeshPro txt)
    {

    }
    public virtual void OnChangeScale(Transform box)
    {

    }

}