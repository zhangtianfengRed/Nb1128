using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 打磨
/// 长工
/// 2023-03-23 11:04
/// </summary>
public class MeshPolish : MonoBehaviour
{
    private Camera cam;

    public MeshPolishData data;
    //
    private int layer;
    private string colliderName;

    private Texture2D m_MyTex;
    private Material material;
    //
    private FunctionUtils.Handler<Transform> hitDirty;
    public void SetCam(Camera cam)
    {
        this.cam = cam;
        data = new MeshPolishData();
        data.Total = (int)(512 * 512);

    }
    /// <summary>
    /// 
    /// </summary>
    public void InitObj(GameObject obj3D, MeshCollider meshCollider, FunctionUtils.Handler<Transform> hitDirty = null)
    {
        // this.datasNum = 0;
        // this.datas = new Dictionary<string, MeshPolishData>();
        // this.objects = new List<Transform>();
        this.hitDirty = hitDirty;
        // this.layer = LayerMask.NameToLayer("erase");
        this.layer = 1 << LayerMask.NameToLayer("erase");
        Transform transform = obj3D.transform;
        MeshPolishData data = this.data;
        data.vectorDics.Clear();
        data.Count = 0;
        data.obj = obj3D;
        // data.sMax = (int)Mathf.Sqrt(83485 / Mathf.Pow(transform.localScale.x / 0.6F, 2));
        this.colliderName = meshCollider.name;
        this.material = meshCollider.transform.GetComponent<Renderer>().materials[1];

        Debug.Log("material" + this.material);
        // Renderer rend = hit.transform.GetComponent<Renderer>();

        // for (int i = 0; i < obj3D.transform.childCount; i++)
        // {
        //     transform = obj3D.transform.GetChild(i);
        //     if (transform.gameObject.activeSelf)
        //     {

        //         this.objects.Add(transform);
        //         data = new MeshPolishData();
        //         data.obj = transform.gameObject;
        //         data.allPixelAcount = (int)(1024 * 1024 * 0.7f);
        //         data.sMax = (int)Mathf.Sqrt(83485 / Mathf.Pow(transform.localScale.x / 0.6F, 2));
        //         this.datas[transform.name] = data;
        //         this.datasNum++;
        //     }
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnCollision(Vector3 vector3)
    {
        if (this.colliderName == "")
        {
            return;
        }
        RaycastHit hit;
        // RaycastHit hit = new RaycastHit();
        // RaycastHit[] hits;
        // Physics.Raycast(cam.ScreenPointToRay(vector3), out hit, 20);

        // Physics.BoxCast(vector3, Vector3.one, Vector3.forward)
        // Physics.CapsuleCast
        // hits = Physics.RaycastAll(cam.ScreenPointToRay(vector3), 20f);
        // hits = Physics.RaycastAll(vector3, 20f, this.layer);
        if (!Physics.Raycast(cam.ScreenPointToRay(vector3), out hit, 20f, this.layer))
            return;
        // if (hits.Length == 0)
        // {
        //     return;
        // }
        // string hitName = "";
        // int len = hits.Length;
        // for (int i = 0; i < len; i++)
        // {
        //     if (this.colliderName == (hits[i].transform.name))
        //     // if ("turtle_body" == (hits[i].transform.name))
        //     {
        //         hit = hits[i];
        //         break;
        //         // return null;
        //     }
        // }
        // Debug.Log("hit--" + hit);
        if (this.colliderName != hit.transform.name)
        {
            if (this.hitDirty != null)
                this.hitDirty(hit.transform);
            return;
        }
        // if (hit.collider == null)
        // {
        //     return;
        // }
        // Renderer rend = hit.transform.GetComponent<Renderer>();
        // Renderer rend = this.material;
        // MeshCollider meshCollider = hit.collider as MeshCollider;
        // MeshFilter meshFilter = hit.transform.GetComponent<MeshFilter>();
        Material material = this.material;
        // Debug.Log(meshFilter.sharedMesh.vertices.Length);

        // if (rend == null || rend.sharedMaterial == null || rend.sharedMaterial.mainTexture == null || meshCollider == null)
        //     return null;
        // Texture2D tex = rend.materials[1].mainTexture as Texture2D;

        Texture2D tex = material.mainTexture as Texture2D;
        if (tex == null)
        {
            Debug.Log("tex" + tex);
            return;
        }
        // Debug.Log("textureCoord" + hit.textureCoord);
        // if (hit.collider.name != hit.transform.name)
        // {
        //     return false;
        // }
        // Texture2D tex = rend.material.mainTexture as Texture2D;
        Vector2 pixelUV = hit.textureCoord;
        pixelUV.x *= tex.width;
        pixelUV.y *= tex.height;

        int vector2X = (int)pixelUV.x;
        int vector2Y = (int)pixelUV.y;
        // Debug.Log("pixelUV" + pixelUV);
        // tex.SetPixel(vector2X, vector2Y, Color.white);
        // tex.Apply();
        Texture2D m_MyTex = this.m_MyTex;
        if (m_MyTex == null)
        {
            m_MyTex = new Texture2D(tex.width, tex.height, TextureFormat.ARGB32, false);
            m_MyTex.SetPixels(tex.GetPixels());
        }

        this.m_MyTex = m_MyTex;
        // MeshPolishData data = this.datas[hit.transform.name];
        // Dictionary<int, Dictionary<int, bool>> vectorDics = this.vectorDicss[hit.transform.name];
        int sMax = data.sMax;
        Vector2Int newVector2 = new Vector2Int();
        for (int i = -sMax; i <= sMax; i++)
        {
            newVector2.x = vector2X + i;
            if (newVector2.x > tex.width || newVector2.x < 0)
            {
                break;
            }
            for (int j = -sMax; j <= sMax; j++)
            {
                newVector2.y = vector2Y + j;
                if (newVector2.y > tex.height || newVector2.y < 0)
                {
                    break;
                }
                float dis = Vector2.Distance(Vector2.zero, new Vector2(i, j));
                if (dis < sMax)
                {
                    newVector2.y = vector2Y + j;

                    if (!data.vectorDics.ContainsKey(newVector2.x) || !data.vectorDics[newVector2.x].ContainsKey(newVector2.y))
                    {
                        if (!data.vectorDics.ContainsKey(newVector2.x))
                        {
                            data.vectorDics[newVector2.x] = new Dictionary<int, bool>();
                        }
                        data.vectorDics[newVector2.x][newVector2.y] = true;
                        data.Count++;
                        // return true;
                        m_MyTex.SetPixel(newVector2.x, newVector2.y, Color.clear);
                    }
                }

            }
        }
        time++;
        if (time % 2 == 0)
        {
            return;
        }
        m_MyTex.Apply();
        material.mainTexture = m_MyTex;

        // SoundMgr.Instance.Play(SoundId.ErasePolish);
    }
    //
    private int time;

    /// <summary>
    /// 
    /// </summary>
    public void SetAllPixelFadeAlpha(MeshPolishData data)
    {
        // Debug.Log(m_PixelAcount);
        // if (this.allPixelAcount == 0)
        // {
        // return;
        // }
        if (data.Count >= data.Total)
        {
            // this.isOver = true;
            // this.OnComplete();
            // EventMgr.Dispatcher<GameObject>(GameEventType.Eraseopen, data.obj);
            GameLog.Log("清理完成" + this.name);
            // data.obj.SetActive(false);
            // this.cockNum++;
            // this.drawPoint2.

        }
    }
    /// <summary>
    /// 
    /// </summary>
    // private void hit()
    // {

    // }
    public void OnCheckMesh()
    {
        if (this.data != null)
            this.SetAllPixelFadeAlpha(this.data);
    }
    /// <summary>
    /// 
    /// </summary>
    public void Clear()
    {
        this.material.mainTexture = null;
        this.material.SetColor("_Color", Color.clear);
        Destroy(this.m_MyTex);
        this.m_MyTex = null;
        this.colliderName = "";
    }
}
public class MeshPolishData
{
    public Dictionary<int, Dictionary<int, bool>> vectorDics = new Dictionary<int, Dictionary<int, bool>>();
    public int Count = 0;
    public int Total = 0;
    public int sMax = 40;
    public GameObject obj;
}