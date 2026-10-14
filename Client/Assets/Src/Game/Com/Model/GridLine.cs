
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridLine : MonoBehaviour
{
    // Mesh mesh;
    // Material mat;
    private Material glMat;
    /** 初始显示alhpa值 */
    public float starAlpha;
    public float endAlpha;
    public float livingTime;
    private int r;
    private int g;
    private int b;
    // public Color gridColor = new Color(0.4f, 0.4f, 0.4f);
    // private float livingTime;
    // private List<int> indices;
    private Vector3[] vertices;
    private int[] triangles;
    private int[] butriangles;
    void Start()
    {
        MeshCollider meshCollider = this.gameObject.GetComponent<MeshCollider>();

        // MeshOptimization.Optimization2(this.transform.position, meshCollider.sharedMesh, 0.5F, out this.vertices, out this.triangles);
        // int[] bs = MeshOptimization.butriangles;
        // int butrianglesIndex
        // butriangles = new int[bs.Length];
        // for (int i = 0; i < bs.Length; i++)
        // {
        // if (bs[i] > 0)
        // {
        // butriangles[i] = bs[i];
        // }
        // }
        // meshCollider.inflateMesh
        // Debug.Log(meshCollider.sharedMesh.triangles.Length);
        // List<int> indices = new List<int>();
        // for (int i = 0; i < meshCollider.sharedMesh.triangles.Length; i++)
        // {
        //     indices.Add(meshCollider.sharedMesh.triangles[i]);
        // }
        // ConvexHullAlgorithm.Execute(ref indices, meshCollider.sharedMesh.vertices, Camera.main.transform.position);
        // this.indices = indices;
        // Debug.Log(indices.Count);
        // this.Show();
    }
    void OnRenderObject()
    {
        if (this.starAlpha < this.endAlpha)
        {
            this.Hide();
            return;
        }
        MeshCollider meshCollider = this.gameObject.GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            this.Hide();
            return;
        }
        // MeshFilter meshCollider = this.gameObject.GetComponent<MeshFilter>();
        Mesh mesh = meshCollider.sharedMesh;

        this.SetMaterialPass();
        // this.CreateLineMaterial();

        GL.PushMatrix();
        // Debug.Log(mesh.triangles.Length);
        GL.wireframe = true;
        // GL.Color(new Color(255, 0, 0, 1F));
        GL.MultMatrix(this.gameObject.transform.localToWorldMatrix);
        // GL.LoadOrtho();
        GL.Begin(GL.LINES);
        // GL.Begin(3);
        //线条颜色
        this.starAlpha -= Time.deltaTime * this.livingTime;
        // GL.Color(new Color(0.0f, 0.0f, 0.8f, this.starAlpha));
        GL.Color(new Color(this.r, this.g, this.b, this.starAlpha));
        // GL.Color(Color.red);
        // Vector3[] vertices = this.vertices;
        // int[] triangles = this.triangles;
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        // for (int i = 0; i < vertices.Length; i++)
        // {
        //     GL.Vertex(vertices[i]);
        //     GL.Vertex(Vector3.zero);
        // }
        for (int i = 0; i < triangles.Length - 2; i += 3)
        {
            GL.Vertex(vertices[triangles[i]]);
            GL.Vertex(vertices[triangles[i + 1]]);

            GL.Vertex(vertices[triangles[i + 1]]);
            GL.Vertex(vertices[triangles[i + 2]]);

            GL.Vertex(vertices[triangles[i + 2]]);
            GL.Vertex(vertices[triangles[i]]);
        }
        // for (int i = 0; i < butriangles.Length - 1; i += 2)
        // {
        //     if (butriangles[i] == 0)
        //     {
        //         break;
        //     }
        //     GL.Vertex(vertices[butriangles[i]]);
        //     GL.Vertex(vertices[butriangles[i + 1]]);

        //     GL.Vertex(vertices[butriangles[i + 1]]);
        //     GL.Vertex(vertices[butriangles[i]]);
        // }
        GL.End();
        GL.PopMatrix();
        GL.wireframe = false;
    }
    private void SetMaterialPass()
    {
        if (glMat == null)
        {
            glMat = new Material(Shader.Find("Hidden/Internal-Colored"));
            glMat.hideFlags = HideFlags.HideAndDontSave;
            glMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            glMat.SetInt("_ZWrite", 0);

            // Unity has a built-in shader that is useful for drawing
            // simple colored things. In this case, we just want to use
            // a blend mode that inverts destination colors.            
            // var shader = Shader.Find("Hidden/Internal-Colored");
            // glMat = new Material(shader);
            // glMat.hideFlags = HideFlags.HideAndDontSave;
            // // Set blend mode to invert destination colors.
            // glMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusDstColor);
            // glMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            // // Turn off backface culling, depth writes, depth test.
            // glMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            // glMat.SetInt("_ZWrite", 0);
            // glMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);

        }

        glMat.SetPass(0);
    }
    //创建线条材质
    void CreateLineMaterial()
    {

        if (!glMat)
        {

            // Unity has a built-in shader that is useful for drawing

            // simple colored things.
            Shader shader = Shader.Find("Hidden/Internal-Colored");

            glMat = new Material(shader);

            glMat.hideFlags = HideFlags.HideAndDontSave;

            // Turn on alpha blending

            glMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);

            glMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            // Turn backface culling off

            glMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);

            // Turn off depth writes

            glMat.SetInt("_ZWrite", 0);

        }
        else
        {
            glMat.hideFlags = HideFlags.HideAndDontSave;

            // Turn on alpha blending

            glMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);

            glMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            // Turn backface culling off

            glMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);

            // Turn off depth writes

            glMat.SetInt("_ZWrite", 0);
        }
        glMat.SetPass(0);
    }
    private void SetPass()
    {
        MeshRenderer[] meshrenderers = this.gameObject.GetComponentsInChildren<MeshRenderer>();
        foreach (MeshRenderer mr in meshrenderers)
        {
            Material[] materals = mr.materials;

            foreach (Material m in materals)
            {

                m.SetPass(0);
            }
        }
    }
    public void Show(int r, int g, int b, float time)
    {
        this.r = r;
        this.g = g;
        this.b = b;
        this.starAlpha = 0.4f;
        this.endAlpha = 0.1f;
        // float time = 1.0f;
        this.livingTime = (this.starAlpha - this.endAlpha) / time;

        
    }
    public void Hide()
    {
        GL.End();

        Destroy(this);
        // GL.Clear(false, false);
    }
}
