using System.Collections;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-10-15 11:45
/// </summary>
public class BaseEffectRole : BaseRole
{
    // private Material flashMaterial;
    // protected Material originalMaterial;
    protected ERoleCamp camp;
    public ERoleCamp Camp { get => camp; set => camp = value; }
    protected BaseFlashWhiteMaterial flashWhite;
    [SerializeField]
    protected LifeData lifeData;
    protected EFightRoleState state;
    public EFightRoleState State { get => state; set => state = value; }

    //
    protected string floatingUrl;

    public override void Init()
    {
        base.Init();
        // this.flashMaterial = ResMgr.Instance.GetAssetCache<Material>("Material/FlashWhiteMaterial");
        this.flashWhite = this.gameObject.AddComponent<FlashWhiteMaterialImg2>();
        this.flashWhite.Init();

        this.lifeData = new LifeData();
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void ShowFun()
    {
        this.lifeData.currHP = this.lifeData.maxHP;
        this.state = EFightRoleState.Wait;

        if (camp == ERoleCamp.A)
        {
            this.floatingUrl = "Prefab/Fight/Float/FloatText1";
        }
        else
        {
            this.floatingUrl = "Prefab/Fight/Float/FloatText2";
        }
    }
    public override void Hide()
    {
        base.Hide();

    }
    // protected IEnumerator FlashWhiteCoroutine(SpriteRenderer spriteRenderer, int num)
    // {
    //     spriteRenderer.material = flashMaterial; // 切换到新创建的白色材质
    //     yield return new WaitForSeconds(0.1f); // 等待一段时间
    //     spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
    //     num--;
    //     for (int i = 0; i < num; i++)
    //     {
    //         yield return new WaitForSeconds(0.1f); // 等待一段时间
    //         spriteRenderer.material = flashMaterial; // 切换到新创建的白色材质
    //         yield return new WaitForSeconds(0.1f); // 等待一段时间
    //         spriteRenderer.material = this.originalMaterial;// 切换回原来的材质
    //     }
    // }
    protected virtual void AddHitEffect()
    {
        this.flashWhite.AddHitEffect();
    }
    protected virtual void OnResetEffect()
    {
        this.flashWhite.OnResetEffect();

    }

    /// <summary>
    /// 改变血量
    /// </summary>
    public virtual void ChangeHp(HurtData hurtData)
    {
        float val = hurtData.hurtVal;
        // if (!this.isShow)
        // {
        //     return;
        // }
        return;
        if (val == 0)
        {
            return;
        }
        if (this.state == EFightRoleState.Die)
        {
            return;
        }
        // this.target
        this.ShowFloatingText(hurtData);
        this.lifeData.currHP -= val;
        if (val < 0)
        {
            if (this.lifeData.currHP > this.lifeData.maxHP)
            {
                this.lifeData.currHP = this.lifeData.maxHP;
            }
        }
        else
        {
            if (this.lifeData.currHP <= 0)
            {
                // this.sta
                this.RemoveBar();
                this.SetState(EFightRoleState.Die);
                // this.state = EFightRoleState.Die;
                // FightMgr.Instance.OnChangeKillNum();
                // this.OnDie();
                return;
            }
        }
        this.OnChangeHpBar(hurtData);


        // NumberImage.ShowView(-Mathf.FloorToInt(val), Vector3Utils.ScenesToUIPoint(vector3), NumberImageData.Get().Updata());
    }
    public virtual void SetState(EFightRoleState state)
    {
        this.state = state;
    }
    protected virtual void OnChangeHpBar(HurtData hurtData)
    {
        // if (this.lifeBar == null)
        // {
        //     this.initBar();
        // }
        // if (this.lifeBar != null)
        //     this.lifeBar.SetHp(this.lifeData.currHP, this.lifeData.maxHP);
    }

    public virtual void RemoveBar()
    {
        // if (this.lifeBar)
        // {
        //     EnemyMgr.Instance.OnChangeLifeBar(this.lifeBar, false);

        //     this.lifeBar.Hide();
        //     this.lifeBar.Dispose();
        //     this.lifeBar = null;
        // }
    }
    /// <summary>
    /// 显示飘字
    /// </summary>
    protected virtual void ShowFloatingText(HurtData hurtData)
    {
        float val = hurtData.hurtVal;
        Vector3 vector3 = this.transform.position;
        // vector3.y += this.lifeData.hpHeight;
        string str = "";
        string url = "";
        // if (val > 0)
        // {

        //     if (hurtData.isCritical)
        //     {
        //         FloatingText3D.ShowView("Prefab/Scene/Fight/Float/BaoJi_FloatText", -Mathf.FloorToInt(val) + "!", vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        //     }
        //     else
        //     {
        //         FloatingText3D.ShowView(this.floatingUrl, -Mathf.FloorToInt(val) + "", vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        //     }
        // }
        // else
        // {
        //     FloatingText3D.ShowView("Prefab/Scene/Fight/Float/FloatText1_1", "+" + (-Mathf.FloorToInt(val)), vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        // }

        switch (hurtData.floatType)
        {
            case EFloatType.Default:
                str = -Mathf.FloorToInt(val) + "";
                url = this.floatingUrl;
                break;
            case EFloatType.RanShao:
                str = -Mathf.FloorToInt(val) + "";
                url = "Prefab/Fight/Float/Ranshao_FloatText";
                break;
            case EFloatType.BaoJi:
                str = -Mathf.FloorToInt(val) + "!";
                url = "Prefab/Fight/Float/BaoJi_FloatText";
                break;
            case EFloatType.JiaXue:
                str = "+" + (-Mathf.FloorToInt(val));
                url = "Prefab/Fight/Float/JiaXue_FloatText";
                break;
        }

        // FloatingText3D.ShowView(url, str, vector3, FightMgr.Instance.data.enemyData.sceneContainer);
        FloatingText3D.ShowView(url, str, Vector3Utils.ScenesToUIPoint(vector3), GameUI.Instance.sceneTip);
        // FunctionUtils.SetLayerContainsChildren(this.transform, FightEnum.SceneLayer);

    }

}