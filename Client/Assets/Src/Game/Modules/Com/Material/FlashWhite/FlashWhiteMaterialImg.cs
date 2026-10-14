using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 闪烁白光特效
/// 长工
/// 2025-02-07 10:01
/// </summary>
public class FlashWhiteMaterialImg : BaseFlashWhiteMaterial
{

    protected IEnumerator FlashWhiteCoroutine(Image spriteRenderer)
    {
        // Material originalMaterial = spriteRenderer.material;
        spriteRenderer.material = flashMaterial; // 切换到新创建的白色材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        spriteRenderer.material = this.flashMaterial;// 切换回原来的材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
    }
    public override void AddHitEffect()
    {
        Transform body = this.body;
        Image spriteRenderer;

        for (int i = 0; i < body.childCount; i++)
        {
            spriteRenderer = body.GetChild(i).GetComponent<Image>();
            if (spriteRenderer != null)
            {
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer));
                StartCoroutine(FlashWhiteCoroutine(spriteRenderer));
            }
        }
    }
    public override void OnResetEffect()
    {
        Transform body = this.body;
        Image spriteRenderer;

        for (int i = 0; i < body.childCount; i++)
        {
            spriteRenderer = body.GetChild(i).GetComponent<Image>();
            if (spriteRenderer != null)
            {
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer));
                spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
            }
        }
    }

}