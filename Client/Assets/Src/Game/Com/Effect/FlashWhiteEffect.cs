using System.Collections;
using UnityEngine;

/// <summary>
/// 闪白
/// 长工
/// 2024-10-11 16:09
/// </summary>
public class FlashWhiteEffect : MonoBehaviour
{
    [SerializeField] private Material flashMaterial;
    private Material originalMaterial;
    private float flashDuration = 0.3f; // 闪光持续时间

    void Start()
    {
        originalMaterial = GetComponent<SpriteRenderer>().material;
        // flashMaterial = GetComponent<SpriteRenderer>().material;

        this.PlayFlashEffect();
    }

    public void PlayFlashEffect()
    {
        StartCoroutine(FlashWhiteCoroutine());
    }

    private IEnumerator FlashWhiteCoroutine()
    {
        // 切换到新创建的白色材质
        GetComponent<SpriteRenderer>().material = flashMaterial;
        yield return new WaitForSeconds(flashDuration); // 等待一段时间
        // 切换回原来的材质
        GetComponent<SpriteRenderer>().material = originalMaterial;
    }

}