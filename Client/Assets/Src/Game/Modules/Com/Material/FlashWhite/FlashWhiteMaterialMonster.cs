using System.Collections;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-03-10 13:10
/// </summary>
public class FlashWhiteMaterialMonster : BaseFlashWhiteMaterial
{
    //
    private Vector3 originalScale;
    private Vector3 changeScale;
    public Transform materialBody;
    // public Material originalMaterial2;
    private Renderer[] originalRenderers;
    private Material[] originalMaterials;

    /// <summary>
    /// 
    /// </summary>
    public override void Init()
    {
        base.Init();
        this.materialBody = this.body.Find("Ani");
        // this.originalMaterial
        // this.SetOriginalMaterial(this.materialBody.GetComponentsInChildren<MeshRenderer>()[0].material);
        // this.originalMaterial2 = this.materialBody.GetComponentsInChildren<SkinnedMeshRenderer>()[0].material;

        this.originalRenderers = this.materialBody.GetComponentsInChildren<Renderer>();
        this.originalMaterials = new Material[this.originalRenderers.Length];

        for (int i = 0; i < this.originalRenderers.Length; i++)
        {
            this.originalMaterials[i] = this.originalRenderers[i].material;
        }

    }
    protected IEnumerator FlashWhiteCoroutine(Renderer spriteRenderer, Material original)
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
    protected IEnumerator FlashWhiteCoroutine2(SkinnedMeshRenderer spriteRenderer, Material original)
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
        // yield return new WaitForSeconds(0.05f); // 等待一段时间
        // spriteRenderer.material = this.originalMaterial;// 切换回原来的材质

        // yield return new WaitForSeconds(0.05f); // 等待一段时间
        // spriteRenderer.material = this.flashMaterial;// 切换回原来的材质

        yield return new WaitForSeconds(0.15f); // 等待一段时间
        // spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        a.localScale = this.originalScale;

    }
    public override void AddHitEffect()
    {
        Renderer item;

        for (int i = 0; i < this.originalRenderers.Length; i++)
        {
            item = this.originalRenderers[i];
            StopCoroutine(FlashWhiteCoroutine(item, this.originalMaterials[i]));
            StartCoroutine(FlashWhiteCoroutine(item, this.originalMaterials[i]));
        }


        // Transform body = this.materialBody;

        // MeshRenderer[] spriteRenderers = body.GetComponentsInChildren<MeshRenderer>();
        // MeshRenderer spriteRenderer;

        // for (int i = 0; i < spriteRenderers.Length; i++)
        // {
        //     spriteRenderer = spriteRenderers[i];
        //     if (spriteRenderer != null)
        //     {
        //         StopCoroutine(FlashWhiteCoroutine(spriteRenderer, this.originalMaterial));
        //         StartCoroutine(FlashWhiteCoroutine(spriteRenderer, this.originalMaterial));
        //     }
        // }
        // SkinnedMeshRenderer[] spriteRenderers2 = body.GetComponentsInChildren<SkinnedMeshRenderer>();
        // SkinnedMeshRenderer spriteRenderer2;

        // for (int i = 0; i < spriteRenderers2.Length; i++)
        // {
        //     spriteRenderer2 = spriteRenderers2[i];
        //     if (spriteRenderer2 != null)
        //     {
        //         StopCoroutine(FlashWhiteCoroutine2(spriteRenderer2, this.originalMaterial2));
        //         StartCoroutine(FlashWhiteCoroutine2(spriteRenderer2, this.originalMaterial2));
        //     }
        // }

        // StartCoroutine(this.ChangeScale(body));

    }
    public override void OnResetEffect()
    {
        Renderer item;

        for (int i = 0; i < this.originalRenderers.Length; i++)
        {
            item = this.originalRenderers[i];
            StopCoroutine(FlashWhiteCoroutine(item, this.originalMaterials[i]));
            item.material = this.originalMaterials[i];// 切换回原来的材质
        }

        // Transform body = this.materialBody;

        // MeshRenderer[] spriteRenderers = body.GetComponentsInChildren<MeshRenderer>();
        // MeshRenderer spriteRenderer;

        // for (int i = 0; i < spriteRenderers.Length; i++)
        // {
        //     spriteRenderer = spriteRenderers[i];
        //     if (spriteRenderer != null)
        //     {
        //         StopCoroutine(FlashWhiteCoroutine(spriteRenderer, this.originalMaterial));
        //         spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
        //     }
        // }

        // SkinnedMeshRenderer[] spriteRenderers2 = body.GetComponentsInChildren<SkinnedMeshRenderer>();
        // SkinnedMeshRenderer spriteRenderer2;

        // for (int i = 0; i < spriteRenderers.Length; i++)
        // {
        //     spriteRenderer2 = spriteRenderers2[i];
        //     if (spriteRenderer2 != null)
        //     {
        //         StopCoroutine(FlashWhiteCoroutine2(spriteRenderer2, this.originalMaterial2));
        //         spriteRenderer2.material = this.originalMaterial2;// 切换回原来的材质
        //     }
        // }
        // StopCoroutine(this.ChangeScale(body));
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

}