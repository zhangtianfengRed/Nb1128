using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 技能基类
/// 长工
/// 2023-08-23 16:41
/// </summary>
public class BaseSkill : MonoBehaviour
{
    //
    protected BaseSkillData data;
    //
    // protected float livingTime;
    // protected float intervalTime = 1f;

    // protected GameObject uiEffect;

    public void Init(BaseSkillData baseBuffData)
    {

        this.data = baseBuffData;
        // this.ShowSkillName();
        this.OnStart();
    }
    /// <summary>
    /// 
    // /// </summary>
    // protected virtual void Update()
    // {
    //     // this.livingTime += Time.deltaTime;
    //     // if (this.livingTime >= this.intervalTime)
    //     {
    //         // this.Hide();
    //         // this.livingTime = 0;
    //     }
    //     // if (this.uiEffect != null)
    //     // {
    //     //     Vector3 pos = this.data.fromTarget.transform.position;
    //     //     pos = Vector3Utils.ScenesToUIPoint(pos);
    //     //     this.uiEffect.transform.position = pos;
    //     // }

    // }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnUpdate(float deltaTime)
    {

    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void ShowSkillName()
    {
        // GameObject uiEffect = this.data.fromTarget.AddUIEffect("Prefab/UI/Fight/SkillTag", 1);
        // TextMeshProUGUI text = uiEffect.GetComponentInChildren<TextMeshProUGUI>();
        // text.text = this.data.Ref.name;

        FloatingText3D.ShowView("Prefab/TD/FloatText5", this.data.Ref.name, this.data.fromTarget.GetHpPos(), FightMgr.Instance.data.enemyData.sceneContainer);


    }
    /// <summary>
    /// 
    /// </summary>
    // protected virtual void RemoveUIEffect()
    // {
    //     if (this.uiEffect != null)
    //     {
    //         Destroy(this.uiEffect);
    //         this.uiEffect = null;
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnStart()
    {
        // this.baseBuffData.buffName
    }
    public virtual void Hide()
    {
        // this.RemoveUIEffect();
        Destroy(this);

    }
    protected virtual GameObject AddEffect(string url, GameObject parent)
    {
        if (parent == null)
        {
            return null;
        }
        // string url = "Particles/Elechain";
        GameObject obj = UIMgr.Instance.ShowItem(url, parent);
        return obj;
    }

    protected virtual void OnRemove()
    {
        SkillMgr.Instance.OnRemoveSkill(this);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnReset()
    {
        // this.livingTime = 0;
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnEnd()
    {
        this.Hide();
    }

    // protected virtual GameObject AddHitEffect(GameObject parent)
    // {
    //     if (parent == null)
    //     {
    //         return null;
    //     }
    //     string url = "Particles/Elechain";
    //     GameObject obj = UIMgr.Instance.ShowItem(url, parent);
    //     return obj;
    // }

}