
using TMPro;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-07-10 10:25
/// </summary>
public class HomeCenter : BaseFightCenter
{
    //
    private BaseHome homeA;
    private BaseHome homeB;
    private HomeData homeDataA;
    private HomeData homeDataB;
    //
    // private Transform guideBox;
    // private bool isGuide;

    public override void Init()
    {
        base.Init();
        this.homeDataA = new HomeData();
        this.homeDataB = new HomeData();
        int hp = this.GetHomeHpByLevelOrGlobal();
        this.homeDataB.hp = this.homeDataA.hp = hp;
    }
    private int GetHomeHpByLevelOrGlobal()
    {
        int globalHp = PlayerMgr.Instance != null ? PlayerMgr.Instance.GetGlobalVal(1000003) : 0;
        int levelHp = 0;
        try
        {
            LevelRef levelRef = this.mapData != null && this.mapData.enemyData != null
                ? this.mapData.enemyData.levelRef
                : (LevelMgr.Instance != null && LevelMgr.Instance.data != null ? LevelMgr.Instance.data.currLevelRef : null);
            if (levelRef != null)
            {
                levelHp = levelRef.homeHp;
            }
        }
        catch
        {
            levelHp = 0;
        }
        return levelHp > 0 ? levelHp : globalHp;
    }
    public override void Show()
    {
        base.Show();
        EnemyMgr.Instance.ShowEmote -= this.OnShowEmote;
        EnemyMgr.Instance.ShowEmote += this.OnShowEmote;
    }
    public override void Hide()
    {
        base.Hide();
        EnemyMgr.Instance.ShowEmote -= this.OnShowEmote;
        // 兜底：若退出战斗/切场时 1s 延迟任务尚未触发，必须取消，避免离开后又启动引导。
        TimeManager.Instance.RemoveLoop(this.InitGuide);
        this.RemoveHomes();
    }

    private void OnDestroy()
    {
        EnemyMgr.Instance.ShowEmote -= this.OnShowEmote;
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitHome()
    {
        this.mapData.homeA = null;
        Transform box = this.transform;
        if (box == null)
        {
            return;
        }
        // if (this.mapData.enemyData.levelRef.arcadeHp == 0)
        // {
        //     FunctionUtils.DestroyChild(box.gameObject);
        //     return;
        // }
        // this.homeData.hp = this.mapData.enemyData.levelRef.arcadeHp;
        this.homeA = this.AddHome<HomeA>(box.Find("A/Home").gameObject, this.homeDataA, ERoleCamp.A);
        // this.homeA = box.Find("A/Home").GetChild(0).gameObject.AddComponent<BaseHome>();
        // this.homeA.Camp = ERoleCamp.A;
        // this.homeA.Init(this.homeDataA);
        // this.homeA.Show();
        // this.homeA =
        this.mapData.homeA = this.homeA;

        this.homeB = this.AddHome<HomeB>(box.Find("B/Home").gameObject, this.homeDataB, ERoleCamp.B);
        // this.homeB = box.Find("B").GetChild(0).gameObject.AddComponent<BaseHome>();
        // this.homeB.Camp = ERoleCamp.B;
        // this.homeB.Init(this.homeDataB);
        // this.homeB.Show();
        this.mapData.homeB = this.homeB;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowEmote(EFightEmoteType type)
    {
        if (!this || !this.isShow || !this.isActiveAndEnabled || !this.homeB) return;
        this.homeB.ShowEmote(type);
    }
    /// <summary>
    /// 
    /// </summary>
    // private void InitGuide()
    // {
    //     this.isGuide = false;

    //     if (this.homeA == null) return;
    //     if (GuideMgr.Instance.IsGuideById(EGuideId.ID_12001))
    //     {
    //         this.isGuide = true;
    //         GuideItemData itemData = GuideMgr.Instance.data.GetGuideItemDataById(EGuideId.ID_12001);
    //         string url = UIMgr.URL_UI + "Fight/Other/GuideTips";
    //         this.guideBox = UIMgr.Instance.AddPrefab(url, this.homeA.gameObject).transform;
    //         this.guideBox.Find("box/txt").GetComponent<TextMeshPro>().text = itemData.des;
    //         this.guideBox.localPosition = new Vector3(0, 2, 0);
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    private BaseHome AddHome<T>(GameObject parent, HomeData data, ERoleCamp camp) where T : BaseHome
    {
        // 红蓝方基地使用不同Prefab：蓝方=Home01，红方=Home02
        // 说明：按当前项目约定：Camp.A=蓝方，Camp.B=红方。
        string url = UIMgr.URL_UI + (camp == ERoleCamp.A ? "Fight/Home/Home01" : "Fight/Home/Home02");
        GameObject obj = UIMgr.Instance.AddPrefab(url, parent);
        BaseHome role;
        role = obj.AddComponent<T>();
        role.Camp = camp;
        role.Init(data);
        role.Show();
        return role;
    }

    /// <summary>
    /// 
    /// </summary>
    private void RemoveHomes()
    {
        // if (this.guideBox)
        // {
        //     GameObject.Destroy(this.guideBox.gameObject);
        //     this.guideBox = null;
        // }

        if (this.homeA)
        {
            this.homeA.Hide();
            this.homeA.Dispose();
            this.homeA = null;
        }
        if (this.homeB)
        {
            this.homeB.Hide();
            this.homeB.Dispose();
            this.homeB = null;
        }
    }
    public override void OnEnterLevelResult(bool flag)
    {
        base.OnEnterLevelResult(flag);

        // if (flag && this.isGuide)
        // {
        //     // if (GuideMgr.Instance.IsGuideById(EGuideId.ID_12001))
        //     {
        //         // GuideMgr.Instance.OnFinish(EGuideId.ID_12001);
        //     }
        // }
    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();
        this.homeA.OnStartFight();
        this.homeB.OnStartFight();
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        this.InitHome();
        TimeManager.Instance.Once(1f, this.InitGuide);

        // this.InitGuide();
    }

    public override void OnEndFight()
    {
        base.OnEndFight();
        TimeManager.Instance.RemoveLoop(this.InitGuide);
    }

    /// <summary>
    /// 
    /// </summary>
    private void InitGuide()
    {
        GuideMgr.Instance.OnStartGuideById(EGuideId.ID_10001);

    }
}