using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class FadeModel
{
    // Start is called before the first frame update
    private GameObject model;//传入的模型
    // private float fadetime = 2f;//默认淡入时间为2s
    private List<Material> materials = new List<Material>();

    public FadeModel(GameObject model)
    {
        this.model = model;
        MeshRenderer[] meshrenderers = model.GetComponentsInChildren<MeshRenderer>();
        foreach (MeshRenderer mr in meshrenderers)
        {
            Material[] materals = mr.materials;

            foreach (Material m in materals)
            {
                if (!materials.Contains(m))
                {
                    // m.renderQueue
                    materials.Add(m);
                    SetMaterialRenderingMode(m, RenderingMode.Opaque);

                    //                   m.SetPass(0);
                }
            }
        }
        // MeshCollider meshCollider = model.GetComponent<MeshCollider>();
        // Graphics.DrawMeshNow(meshCollider.sharedMesh, Vector3.zero, Quaternion.identity);
        // meshCollider.sharedMesh.RecalculateBounds();

        // meshCollider.sharedMesh
        // Graphics.DrawMesh(
        //     meshCollider.sharedMesh, model.transform.localPosition,
        //     model.transform.localRotation, materials[0], 1); //14 = Map Layer

        // Graphics.DrawMeshNow(meshCollider.sharedMesh, Vector3.zero, Quaternion.identity);
        // this.OnRenderObject(model);
    }
    void OnRenderObject(GameObject model)
    {
        MeshCollider meshCollider = model.GetComponent<MeshCollider>();
        Mesh mesh = meshCollider.sharedMesh;

        // MeshRenderer meshRenderer = obj.GetComponent<MeshRenderer>();
        // meshRenderer.material.SetPass(0);

        GL.wireframe = true;

        GL.Color(new Color(1, 1, 0, 0.8F));
        GL.PushMatrix();
        GL.Begin(GL.TRIANGLES);
        for (int i = 0; i < mesh.triangles.Length - 2; i += 3)
        {
            GL.Vertex(mesh.vertices[mesh.triangles[i]]);
            GL.Vertex(mesh.vertices[mesh.triangles[i + 1]]);
            GL.Vertex(mesh.vertices[mesh.triangles[i + 2]]);
        }
        GL.End();
        GL.PopMatrix();

        GL.wireframe = false;

        // Material[] materals = obj.materials;
        // Material[] materals = mr.materials;

        // foreach (Material m in materals)
        // {
        //     if (!materials.Contains(m))
        //     {

        //     }
        // }

    }
    //隐藏模型的淡隐效果
    public void SetAlpha(float alpha)
    {
        for (int i = 0; i < materials.Count; i++)
        {
            Material m = materials[i];
            Color color = m.color;
            m.DOKill(m);
            m.color = new Color(color.r, color.g, color.b, alpha);//这里一定要重新设置下fade模式下的color a值 为1 不然 经过一次显示他会一直显示为0

            if (alpha == 1)
            {
                SetMaterialRenderingMode(m, RenderingMode.Opaque);
            }
            else
            {
                SetMaterialRenderingMode(m, RenderingMode.Fade);
            }
            // m.DOColor(new Color(color.r, color.g, color.b, 0.5), fadetime);
        }
        // this.ChangeModuleColor(1, 0, fadetime, RenderingMode.Fade);
    }
    //隐藏模型的淡隐效果
    public void hideModel(float fadetime)
    {
        // for (int i = 0; i < materials.Count; i++)
        // {
        //     Material m = materials[i];
        //     Color color = m.color;
        //     m.DOKill(m);
        //     m.color = new Color(color.r, color.g, color.b, 0.5);//这里一定要重新设置下fade模式下的color a值 为1 不然 经过一次显示他会一直显示为0
        //     SetMaterialRenderingMode(m, RenderingMode.Fade);
        //     // m.DOColor(new Color(color.r, color.g, color.b, 0.5), fadetime);
        // }
        this.ChangeModuleColor(1, 0, fadetime, RenderingMode.Fade);
    }
    //当我们隐藏完后还需要设置回来 不然他下次显示使用就是透明状态
    public void ShowModel()
    {
        for (int i = 0; i < materials.Count; i++)
        {
            Material m = materials[i];
            Color color = m.color;
            m.DOKill(m);
            SetMaterialRenderingMode(m, RenderingMode.Opaque);
        }
    }
    public void ShowModelFadeOut(float starA, float fromA, float fadetime)
    {
        // object opaque = RenderingFadeMode.Opaque;
        this.ChangeModuleColor(starA, fromA, fadetime, RenderingMode.Fade);

    }
    private void ChangeModuleColor(float starA, float fromA, float fadetime, RenderingMode renderingmode)
    {
        for (int i = 0; i < materials.Count; i++)
        {
            Material m = materials[i];
            Color color = m.color;
            m.DOKill(m);
            m.color = new Color(color.r, color.g, color.b, starA);//这里一定要重新设置下fade模式下的color a值 为1 不然 经过一次显示他会一直显示为0
            SetMaterialRenderingMode(m, renderingmode);
            Tween tw = m.DOColor(new Color(color.r, color.g, color.b, fromA), fadetime);
            // tw.OnComplete(OnComplete,).onStepComplete(m);
            tw.OnComplete(() => { SetMaterialRenderingMode(m, RenderingMode.Opaque); });//OnComplete方法，参数是Action类型的委托，在To方法执行完毕后调用
        }
    }

    private void OnComplete(Material m)
    {
        // Debug.Log(1);
        SetMaterialRenderingMode(m, RenderingMode.Opaque);
    }
    public void ChangeEmissionColor(float r, float g, float b, float intensity)
    {
        // r = 191;
        // g = 35;
        // b = 35;
        // intensity = 2.08F;
        float factor = Mathf.Pow(2, intensity);
        // float intensityMul = Mathf.Pow(2.0F, intensity);
        // intensityMul = Mathf.Pow(intensityMul, 2.2F);
        //   factor = intensity;  4 / Mathf.PI;
        // float factor = 0.002F;
        Color color = new Color(r / 255, g / 255, b / 255) * factor;
        // Color intensityColor;
        //= new Color();
        // this.DecomposeHdrColor(color, out intensityColor, out intensity);
        // Debug.Log(color);
        // Debug.Log(intensityColor);
        // Debug.Log(intensity);
        // float exposure = intensity / Mathf.Log(255f / 1) * Mathf.Log(2f);
        // color = color / exposure / intensity / intensity;
        // Debug.Log("r=" + r + "g=" + g + "b=" + b + "intensity=" + intensity + "factor=" + factor + "exposure=" + exposure);
        for (int i = 0; i < materials.Count; i++)
        {
            Material m = materials[i];
            // m.SetColor("_EmissionColor", InitCol);


            // material.SetColor(property, color);
            //    Color BColor
            // Color.HSVToRGB
            // m.SetColor("_EmissionColor", color);
            // m.SetVector("_EmissionColor", new Color(r / 255, g / 255, b / 255, 1.0f) * 1.08f);
            // mat.EnableKeyword(“_EMISSION”)
            // Color intensityColor = color * factor;
            // Color intensityColor = new Color(color.r * factor, color.g * factor, color.b * factor);
            m.SetVector("_EmissionColor", color);
            // m.SetColor("_intensity", intensity);
            // Lit.intensity = intensity;

            // Color color = m.color;
            // m.DOKill(m);
            // m.color = new Color(color.r, color.g, color.b, starA);//这里一定要重新设置下fade模式下的color a值 为1 不然 经过一次显示他会一直显示为0
            // setmaterialrenderingmode(m, renderingmode);
            // m.DOColor(new Color(color.r, color.g, color.b, fromA), fadetime);
        }
    }
    internal void DecomposeHdrColor(Color linearColorHdr, out Color baseLinearColor, out float exposure)
    {
        baseLinearColor = linearColorHdr;
        //-获取HDRColor的RGB中的最大值
        float maxColorComponent = linearColorHdr.maxColorComponent;
        //最大值小于1大于0.003921569（最小非0正数）或者等于0，则HDRColor就是Color
        if (maxColorComponent == 0f || (maxColorComponent <= 1f && maxColorComponent >= 0.003921569f))
        {
            exposure = 0f;
            baseLinearColor.r = (byte)Mathf.RoundToInt(linearColorHdr.r * 255f);
            baseLinearColor.g = (byte)Mathf.RoundToInt(linearColorHdr.g * 255f);
            baseLinearColor.b = (byte)Mathf.RoundToInt(linearColorHdr.b * 255f);
        }
        else
        {
            //-下面两行就是计算Indensity的方法
            float num = 191f / maxColorComponent;
            exposure = Mathf.Log(255f / num) / Mathf.Log(2f);
            //-下面是HDRColor到BloomColor的转换，所以10,1，1,1应该显示色为白色，Bloom偏红色
            baseLinearColor.r = System.Math.Min((byte)191, (byte)Mathf.CeilToInt(num * linearColorHdr.r));
            baseLinearColor.g = System.Math.Min((byte)191, (byte)Mathf.CeilToInt(num * linearColorHdr.g));
            baseLinearColor.b = System.Math.Min((byte)191, (byte)Mathf.CeilToInt(num * linearColorHdr.b));
        }
    }
    public enum RenderingMode
    {
        Opaque,
        Cutout,
        Fade,
        Transparent
    }
    //设置材质的渲染模式 这段在我之前的博客有讲 代码设置渲染模式
    private void SetMaterialRenderingMode(Material material, RenderingMode renderingMode)
    {
        switch (renderingMode)
        {
            case RenderingMode.Opaque:
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = -1;
                break;
            case RenderingMode.Cutout:
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                material.SetInt("_ZWrite", 1);
                material.EnableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 2450;
                break;
            case RenderingMode.Fade:
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
                break;
            case RenderingMode.Transparent:
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHABLEND_ON");
                material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
                break;
        }
    }


}
