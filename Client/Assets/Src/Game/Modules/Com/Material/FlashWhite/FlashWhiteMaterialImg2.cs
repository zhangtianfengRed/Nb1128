using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2025-02-08 11:08
/// </summary>
public class FlashWhiteMaterialImg2 : BaseFlashWhiteMaterial
{
    //
    private Shader shader;
    private Material currMaterial;

    private void SetKeyword(Material currMaterial, string keyword, bool state = false)
    {
        // if (destroyed) return;
        // if (currMaterial == null)
        // {
        //     FindCurrMaterial();
        //     if (currMaterial == null)
        //     {
        //         MissingRenderer();
        //         return;
        //     }
        // }
        if (!state) currMaterial.DisableKeyword(keyword);
        else currMaterial.EnableKeyword(keyword);
    }
    protected IEnumerator FlashWhiteCoroutine(Material currMaterial)
    {
        // Material originalMaterial = spriteRenderer.material;
        // spriteRenderer.material = flashMaterial; // 切换到新创建的白色材质
        this.SetKeyword(currMaterial, "HITEFFECT_ON", true);
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        this.SetKeyword(currMaterial, "HITEFFECT_ON");

        // spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        this.SetKeyword(currMaterial, "HITEFFECT_ON", true);

        // spriteRenderer.material = this.flashMaterial;// 切换回原来的材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
                                                // spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        this.SetKeyword(currMaterial, "HITEFFECT_ON");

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
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer.material));
                StartCoroutine(FlashWhiteCoroutine(spriteRenderer.material));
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
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer.material));
                spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
            }
        }
    }

}