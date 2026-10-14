using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-08-23 15:16
/// </summary>
public class BaseBuff : BaseRole
{
    //
    protected BaseBuffData data;
    //
    protected float livingTime;
    private bool isHide;

    public virtual BaseBuffData Data { get => data; }

    public void Init(BaseBuffData baseBuffData)
    {
        // base.Init();
        this.data = baseBuffData;
        // this.livingTime = baseBuffData.buffTime;
        this.OnStart();
    }
    /// <summary>
    /// 
    /// </summary>
    // void Start()
    // {
    //     this.OnStart();
    // }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void Update()
    {
        this.livingTime += Time.deltaTime;
        if (this.livingTime >= this.data.buffTime)
        {
            this.OnRemove();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnStart()
    {
        // this.baseBuffData.buffName
    }
    public override void Hide()
    {
        base.Hide();
        // this.isHide = true;
        Destroy(this);
        // Debug.Log(this.name + " 移除buff");
    }
    public void OnDestroy()
    {
        this.isHide = true;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnReset()
    {
        this.livingTime = 0;
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnRemove()
    {
        BuffMgr.Instance.OnRemoveBuff(this);
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnEnd()
    {
        if (this.isHide)
        {
            return;
        }
        this.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsOver()
    {
        if (this.data.target == null || this.data.target.State == EFightRoleState.Die)
        {
            return true;
        }
        return false;
    }
}