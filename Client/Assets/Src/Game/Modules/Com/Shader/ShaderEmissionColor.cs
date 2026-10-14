using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-01-10 17:15
/// </summary>
public class ShaderEmissionColor : MonoBehaviour
{
    [Header("初始颜色")]
    public Color initColor = Color.black;
    [Header("目标颜色")]
    public Color targetColor = Color.red;
    [Header("改变时长")]
    public float changeTime = 10f;//改变时间
    [Header("间隔时长")]
    public float intervalTime = 0f;
    //
    private Color speed;
    private float livingTime;
    private bool isInterval;//间隔
    private bool isBack;
    //
    private Material material;

    void Start()
    {
        // this.transform.localPosition = this.currPoint;
        // this.currPoint = this.transform.position;

        // vector3 = new Vector3(176.37f, 16.6F, 11.71F);
        this.speed = (this.targetColor - this.initColor) / this.changeTime;
        // this.shader = this.gameObject.GetComponent<Shader>();
        this.material = this.gameObject.GetComponent<MeshRenderer>().material;
    }
    void Update()
    {
        // this.moveLivingTime += Time.deltaTime;
        // if (this.moveLivingTime >= this.moveTime)
        // {
        //     this.moveLivingTime = 0;
        // }
        // this.transform.localPosition = this.initColor + this.speed * this.moveLivingTime;
        this.livingTime += Time.deltaTime;

        if (isInterval)
        {
            if (this.livingTime >= this.intervalTime)
            {
                this.livingTime = 0;
                this.isInterval = false;
            }
        }
        else
        {
            if (this.livingTime >= this.changeTime)
            {
                this.livingTime = 0;
                if (isBack)
                {
                    this.isInterval = true;
                    this.isBack = false;
                }
                else
                {
                    this.isBack = true;
                }
            }
            this.OnChangeColor();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeColor()
    {
        if (this.isBack)
        {
            material.SetColor("_EmissionColor", this.targetColor - this.speed * this.livingTime);
        }
        else
        {
            material.SetColor("_EmissionColor", this.initColor + this.speed * this.livingTime);
        }
    }
    private void OnEnable()
    {
        // Debug.Log("OnEnable ");
        // this.OnMove();
    }
    void OnDisable()//脚本被销毁
    {
        // Debug.Log("222");
        // this.transform.DOKill();
    }
}