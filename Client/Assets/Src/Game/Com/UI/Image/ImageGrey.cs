using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-10-25 16:05
/// </summary>
public class ImageGrey : MonoBehaviour
{
    //
    private Material greyMaterial;
    //
    private bool grey;

    /// <summary>
    /// 
    /// </summary>
    private void Awake()
    {
        this.greyMaterial = ResMgr.Instance.GetAssetCache<Material>("Material/GreyMaterial");
    }
    /// <summary>
    /// 
    /// </summary>
    public bool Grey
    {
        get => grey;
        set
        {
            grey = value;
            this.OnChangeImage();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeImage()
    {
        Image[] images = GetComponentsInChildren<Image>();
        foreach (var image in images)
        {

            image.material = grey ? greyMaterial : null;
        }
    }
}