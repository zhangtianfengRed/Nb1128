using System.Collections;
using System.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-23 19:54
/// </summary>
public class FightBgCenter : BaseFightCenter
{
    //
    private GameObject parent;
    //
    private Transform leftTF;
    private Transform rightTF;
    //
    private FightBgBox itemA;
    private FightBgBox itemB;
    private FightBgItemDrag itemDrag;
    private Sprite originalMapSprite;
    private Vector3 originalMapScale;
    // 效果地块批量结算状态：开战同帧结算全部效果地块，召唤落地后再开打。
    // cardBatchRunning=true 期间，OnStartNextCard 事件（召唤落地回调/卡牌跳过通知）一律忽略。
    private bool cardBatchRunning;
    private bool cardBatchFinished;
    private Coroutine cardBatchRoutine;
    private FightUIMgr effectEventOwner;
    private FightBgMgr cardEventOwner;

    public override void Init()
    {
        base.Init();
        this.parent = this.transform.Find("Map").gameObject;
        this.RandomizeBattleMapBackground();
        this.mapData.fightBgData.dragPoint = this.parent.transform.Find("dragPoint").position;

        this.leftTF = this.parent.transform.Find("Zhalan/Left");
        this.rightTF = this.parent.transform.Find("Zhalan/Right");

        this.itemA = this.parent.transform.Find("boxA").GetComponent<FightBgBox>();
        this.itemA.camp = ERoleCamp.A;
        this.itemA.Init();
        this.mapData.fightBgData.itemDatasA = this.itemA.itemDatas;
        this.mapData.fightBgData.itemsA = this.itemA.items;
        this.itemB = this.parent.transform.Find("boxB").GetComponent<FightBgBox>();
        this.itemB.camp = ERoleCamp.B;
        this.itemB.Init();
        this.mapData.fightBgData.itemDatasB = this.itemB.itemDatas;

        if (GuideMgr.Instance.IsFirstFight())
        {
            this.itemDrag = this.gameObject.AddComponent<GuideFightBgItemDrag>();
        }
        else
        {
            this.itemDrag = this.gameObject.AddComponent<FightBgItemDrag>();
        }
        this.itemDrag.Init();
    }

    private string[] mapKeys = new string[]
    {
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_autumn_orchard.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_bamboo_courtyard.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_beach_festival.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_candy_castle.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_canyon_ruins.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_clockwork_workshop.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_cloud_temple.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_emerald_forest.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_ghost_swamp.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_ice_fortress.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_mushroom_garden.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_pirate_cove.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_starlight_ruins.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_sunlit_harbor.jpg",
        "Assets/AddressablesContent/GUI/Icon/Maps/battle_map_volcanic_citadel.jpg"
    };
    
    /// <summary>
    /// Selects a fresh battle map whenever a fight scene is created.  The assets
    /// live under a Resources folder so adding a new map only requires dropping
    /// another texture into GUI/Fight/Img/Maps.
    /// </summary>
    private async Task RandomizeBattleMapBackground()
    {
        var targetMaps = mapKeys[Random.Range(0, mapKeys.Length)];
        var selected = await ResMgr.Instance.GetOrLoadAddressableAsync<Texture2D>(targetMaps);

        SpriteRenderer renderer = this.parent.transform.Find("bg")?.GetComponent<SpriteRenderer>();
        
        if (this.originalMapSprite == null)
        {
            this.originalMapSprite = renderer.sprite;
            this.originalMapScale = renderer.transform.localScale;
        }

        Sprite randomizedSprite = Sprite.Create(
            selected,
            new Rect(0f, 0f, selected.width, selected.height),
            new Vector2(0.5f, 0.5f),
            100f);
        renderer.sprite = randomizedSprite;

        if (this.originalMapSprite != null &&
            randomizedSprite.bounds.size.x > 0f &&
            randomizedSprite.bounds.size.y > 0f)
        {
            renderer.transform.localScale = new Vector3(
                this.originalMapScale.x * this.originalMapSprite.bounds.size.x / randomizedSprite.bounds.size.x,
                this.originalMapScale.y * this.originalMapSprite.bounds.size.y / randomizedSprite.bounds.size.y,
                this.originalMapScale.z);
        }
    }
    
    public override void Show()
    {
        RemoveOwnedEvents();
        base.Show();
        this.itemA.Show();
        this.itemB.Show();
        this.itemDrag.Show();
        effectEventOwner = FightUIMgr.Instance;
        cardEventOwner = FightBgMgr.Instance;
        effectEventOwner.FightStartEffect += this.OnStartEffect;
        cardEventOwner.StartNextCard += this.OnStartNextCard;

    }
    public override void Hide()
    {
        RemoveOwnedEvents();
        base.Hide();
        this.OnResetEffect();
        this.itemA.Hide();
        this.itemB.Hide();
        this.itemDrag.Hide();
        // 战斗收尾：终止未完成的批量结算协程并复位标记
        if (this.cardBatchRoutine != null)
        {
            this.StopCoroutine(this.cardBatchRoutine);
            this.cardBatchRoutine = null;
        }
        this.cardBatchRunning = false;
        this.cardBatchFinished = false;
        FightBgMgr.Instance.ResetSummonBatches();


    }

    private void RemoveOwnedEvents()
    {
        if (effectEventOwner != null) effectEventOwner.FightStartEffect -= this.OnStartEffect;
        if (cardEventOwner != null) cardEventOwner.StartNextCard -= this.OnStartNextCard;
        effectEventOwner = null;
        cardEventOwner = null;
    }

    private void OnDestroy()
    {
        // Direct scene unload bypasses Hide; child views are already being
        // destroyed, so release only this component's managed subscriptions.
        this.isShow = false;
        RemoveOwnedEvents();
    }

    // public override void OnEnterLevelResult(bool flag)
    // {
    //     base.OnEnterLevelResult(flag);

    // }
    /// <summary>
    /// 效果地块批量结算：开战时同帧结算所有可触发的效果地块（数据顺序 A 先 B 后，保持确定性），
    /// 各批召唤小兵同时起飞；全部落地（落地回调计数等待 + 3s 超时兜底）后再由 FinishCardBatch 收尾开打。
    /// OnStartNextCard 事件此后只会收到“落地回调/卡牌跳过通知”，一律忽略。
    /// </summary>
    private void OnStartNextCard()
    {
        if (!this || !this.isShow || !this.isActiveAndEnabled) return;
        if (this.cardBatchFinished || this.cardBatchRunning)
        {
            return;
        }
        this.cardBatchRunning = true;
        this.cardBatchRoutine = this.StartCoroutine(this.StartAllCards());
    }
    /// <summary>
    /// 
    /// </summary>
    private IEnumerator StartAllCards()
    {
        while (true)
        {
            FightBgItem item = this.itemA.OnStartNextCard();
            if (item)
            {
                item.OnUseCard();
                continue;
            }
            item = this.itemB.OnStartNextCard();
            if (item)
            {
                item.OnUseCard();
                continue;
            }
            break;
        }
        // 等待全部召唤批次落地（每批最后一只的落地回调递减计数）；
        // Parabola2D 飞行时长帧率相关（30fps 约 1.1s），不能固定 0.6s；3 秒超时兜底防计数泄漏卡死。
        float waitTimeout = 3f;
        while (FightBgMgr.Instance != null && !FightBgMgr.Instance.AllSummonBatchesLanded && waitTimeout > 0f)
        {
            waitTimeout -= Time.unscaledDeltaTime;
            yield return null;
        }
        this.FinishCardBatch();
    }
    /// <summary>
    /// 
    /// </summary>
    private void FinishCardBatch()
    {
        if (this.cardBatchFinished)
        {
            return;
        }
        this.cardBatchFinished = true;
        this.itemA.OnHideCard();
        this.itemB.OnHideCard();
        FightBgMgr.Instance.OnEndNextCard();
        FightMgr.Instance.OnStartAttack();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnStartEffect()
    {
        if (!this || !this.isShow || !this.isActiveAndEnabled) return;
        float time = 2f;
        float changeX = 6f;
        this.leftTF.DOLocalMoveX(changeX, time).SetEase(Ease.Linear);
        this.rightTF.DOLocalMoveX(-changeX, time).SetEase(Ease.Linear);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnStopEffect()
    {
        float time = 1f;
        this.leftTF.DOLocalMoveX(0, time).SetEase(Ease.Linear);
        this.rightTF.DOLocalMoveX(0, time).SetEase(Ease.Linear);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnResetEffect()
    {
        this.leftTF.localPosition = Vector3.zero;
        this.rightTF.localPosition = Vector3.zero;
    }
    public override void OnLevelStepEnd()
    {
        base.OnLevelStepEnd();
    }
    public override void OnLevelStepStart()
    {
        base.OnLevelStepStart();

    }
    public override void OnStartNextLevelStep()
    {
        base.OnStartNextLevelStep();

    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();
        // 上一回合开战时会隐藏整块布阵网格；进入下一回合布阵时先恢复它。
        this.itemA.gameObject.SetActive(true);
        this.itemB.gameObject.SetActive(true);
        this.itemA.Show();
        this.itemB.Show();
        this.itemA.OnStartArrange();
        this.itemB.OnStartArrange();
        this.itemDrag.Show();

    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();

        try
        {
            if (this.itemA == null) Debug.LogError("[FightBgCenter.OnStopArrange] itemA is null");
            this.itemA?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightBgCenter.OnStopArrange] step=itemA failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.itemB == null) Debug.LogError("[FightBgCenter.OnStopArrange] itemB is null");
            this.itemB?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightBgCenter.OnStopArrange] step=itemB failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.itemDrag == null) Debug.LogError("[FightBgCenter.OnStopArrange] itemDrag is null");
            this.itemDrag?.Hide();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightBgCenter.OnStopArrange] step=itemDrag.Hide failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        try
        {
            if (FightBgMgr.Instance == null) Debug.LogError("[FightBgCenter.OnStopArrange] FightBgMgr.Instance is null");
            // 每轮开战前重置批量结算标记，同帧触发所有效果地块
            this.cardBatchRunning = false;
            this.cardBatchFinished = false;
            FightBgMgr.Instance?.ResetSummonBatches();
            FightBgMgr.Instance?.OnStartNextCard();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightBgCenter.OnStopArrange] step=FightBgMgr.OnStartNextCard failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        // StartCoroutine(this.StartNextCard(time));

    }

    public override void OnStartAttack()
    {
        base.OnStartAttack();
        this.itemA.OnStartAttack();
        this.itemB.OnStartAttack();
        
        // 战斗开始后，隐藏所有地块的ADTips
        foreach (var item in this.itemA.items)
        {
            item.HideADTips();
        }
        foreach (var item in this.itemB.items)
        {
            item.HideADTips();
        }

        // OnStartAttack 由所有地块卡结算、所有小兵生成完成后触发。
        // 仅隐藏布阵网格的 GameObject，不清空格子数据或影响已经生成的小兵。
        this.itemA.gameObject.SetActive(false);
        this.itemB.gameObject.SetActive(false);
    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        this.OnStopEffect();
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnStartFight()
    {
        base.OnStartFight();
        
        // 战斗开始时，重置所有地块的颜色状态（未激活的地块使用原始颜色）
        foreach (var item in this.itemA.items)
        {
            item.UpdateADTipsVisibility();
            item.UpdateTriggerStateColor();
        }
        foreach (var item in this.itemB.items)
        {
            item.UpdateADTipsVisibility();
            item.UpdateTriggerStateColor();
        }
    }
    public override void OnEndFight()
    {
        base.OnEndFight();
        StopAllCoroutines();

    }
}
