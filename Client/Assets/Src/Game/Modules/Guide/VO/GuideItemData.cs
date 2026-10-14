using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 
/// 长工
/// 2024-10-30 11:16
/// </summary>
public class GuideItemData : BaseData
{
    //
    public string des;//描述
    public int id;//
    public EGuideTeamId teamId;//
    public int nextId;//
    public bool isStartNext;//
    public EGuideParaType type;//
    public GameObject truckObj;//
    // public GameObject truckObj2;//
    public UnityAction call;//
    public Vector2 desOffect;//
    //
    public GuideRef guideRef;
    //
    public int monsterNum;

    public override void Init()
    {
        base.Init();
        this.desOffect = new Vector2();
    }

    public override void OnReset()
    {
        base.OnReset();
        this.des = "";
        // this.id = 0;
        this.isStartNext = false;
        this.nextId = 0;
        this.type = EGuideParaType.Strong;
        this.truckObj = null;
        this.call = null;
        this.desOffect.x = 0;
        this.desOffect.y = 0;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetGuideRef(GuideRef guideRef)
    {
        this.OnReset();

        this.guideRef = guideRef;
        this.des = guideRef.des;
        this.nextId = guideRef.nextId;
        this.isStartNext = guideRef.isStartNext;
        this.type = (EGuideParaType)guideRef.paraType;
        this.id = guideRef.id;
        this.desOffect.x = guideRef.desX;
        this.desOffect.y = guideRef.desY;
        // if (guideRef.para2 != "")
        // {
        //     float[] xy = StringUtils.SpriteToFloat(guideRef.para2, ',');
        //     this.desOffect.x = xy[0];
        //     this.desOffect.y = xy[1];
        // }

        // this.nextId = guideRef.nextId;
        // this.nextId = guideRef.nextId;
        // this.nextId = guideRef.nextId;

    }
}