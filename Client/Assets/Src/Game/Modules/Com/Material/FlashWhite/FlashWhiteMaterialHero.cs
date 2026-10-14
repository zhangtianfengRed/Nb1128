using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-02-28 11:26
/// </summary>
public class FlashWhiteMaterialHero : BaseFlashWhiteMaterial
{
    //
    private Vector3 originalScale;
    private Vector3 changeScale;
    public Transform materialBody;

    /// <summary>
    /// 
    /// </summary>
    public override void Init()
    {
        base.Init();
        if (this.materialBody != null)
        {
            // this.SetOriginalMaterial(this.materialBody.GetComponent<MeshRenderer>()[0].material);
            this.changeScale = Vector3.one * 1.3f;
            this.originalScale = this.body.localScale;
        }
    }
    protected IEnumerator FlashWhiteCoroutine(MeshRenderer spriteRenderer, Material original)
    {
        // Material originalMaterial = spriteRenderer.material;
        spriteRenderer.material = flashMaterial; // 切换到新创建的白色材质
        // spriteRenderer.transform.localScale = this.changeScale;
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        spriteRenderer.material = original;// 切换回原来的材质

        yield return new WaitForSeconds(0.05f); // 等待一段时间
        spriteRenderer.material = this.flashMaterial;// 切换回原来的材质

        yield return new WaitForSeconds(0.05f); // 等待一段时间
        spriteRenderer.material = original;// 切换回原来的材质
        // spriteRenderer.transform.localScale = this.originalScale;

    }
    protected IEnumerator ChangeScale(Transform a)
    {
        // Material originalMaterial = spriteRenderer.material;
        // spriteRenderer.material = flashMaterial; // 切换到新创建的白色材质
        a.localScale = this.changeScale;
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        // spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        a.localScale = this.originalScale;

        yield return new WaitForSeconds(0.05f); // 等待一段时间
        // spriteRenderer.material = this.flashMaterial;// 切换回原来的材质
        a.localScale = this.changeScale;

        yield return new WaitForSeconds(0.05f); // 等待一段时间
        // spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        a.localScale = this.originalScale;

    }
    public override void AddHitEffect()
    {
        // return;
        Transform body = this.materialBody;

        MeshRenderer[] spriteRenderers = body.GetComponentsInChildren<MeshRenderer>();
        MeshRenderer spriteRenderer;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderer = spriteRenderers[i];
            if (spriteRenderer != null)
            {
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer, this.originalMaterial));
                StartCoroutine(FlashWhiteCoroutine(spriteRenderer, this.originalMaterial));
            }
        }
        // StartCoroutine(this.ChangeScale(body));

    }
    public override void OnResetEffect()
    {
        // return;
        Transform body = this.materialBody;

        MeshRenderer[] spriteRenderers = body.GetComponentsInChildren<MeshRenderer>();
        MeshRenderer spriteRenderer;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderer = spriteRenderers[i];
            if (spriteRenderer != null)
            {
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer, this.originalMaterial));
                spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
            }
        }


        StopCoroutine(this.ChangeScale(body));
        body.localScale = this.originalScale;
    }

    public override void AddHitEffect(Transform box, Material original)
    {
        MeshRenderer[] spriteRenderers = box.GetComponentsInChildren<MeshRenderer>();
        MeshRenderer spriteRenderer;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderer = spriteRenderers[i];
            if (spriteRenderer != null)
            {
                StopCoroutine(FlashWhiteCoroutine(spriteRenderer, original));
                StartCoroutine(FlashWhiteCoroutine(spriteRenderer, original));
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnChangeScale(Transform box)
    {
        base.OnChangeScale(box);
        StopCoroutine(this.ChangeScale(body));
        StartCoroutine(this.ChangeScale(body));
    }
    public override void AddHitEffect(TextMeshPro txt)
    {
        StopCoroutine(this.FlashWhiteCoroutine(txt));
        StartCoroutine(this.FlashWhiteCoroutine(txt));
    }

    protected IEnumerator FlashWhiteCoroutine(TextMeshPro txt)
    {
        Color color = txt.color;
        color.a = 0;
        txt.color = color; // 切换到新创建的白色材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        color.a = 1;
        txt.color = color; // 切换到新创建的白色材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        color.a = 0;
        txt.color = color; // 切换到新创建的白色材质
        yield return new WaitForSeconds(0.05f); // 等待一段时间
        color.a = 1;
        txt.color = color; // 切换到新创建的白色材质
        // spriteRenderer.transform.localScale = this.originalScale;

    }
}