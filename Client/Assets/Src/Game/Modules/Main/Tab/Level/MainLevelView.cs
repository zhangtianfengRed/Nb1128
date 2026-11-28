using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using System.Threading.Tasks;
using Spine.Unity;

/// <summary>
/// 
/// 长工
/// 2024-10-12 10:16
/// </summary>
public class MainLevelView : BaseMainTabView
{
    private const int RolePositionCount = 10;
    private const float CenterRoleScale = 1.15f;         // C位温和放大；角色换位时自动按站位应用
    private const float MiddleSmallRoleScale = 0.85f;    // 中间两个小的

    //
    private LevelData data;

    //
    protected GameObject ui;
    //
    // private LevelRef currLevelRef;
    private Button fightBtn;
    private GameObject bg;
    
    // 角色显示相关
    // 角色位置列表：0-9共10个位置（0=C位；1,2=前排；3-7=后排5个；8,9=中间两个小的）
    private List<Transform> rolePositions;
    private List<GameObject> roleObjects; // 角色对象列表
    private int rolesLoadToken;
    private Sprite formationShadowSprite;
    private int unlockCardLoadToken;
    private Image unlockCardImage;
    private Sprite unlockCardSprite;
    private AsyncOperationHandle<Sprite> unlockCardHandle;
    //

    public override void Init()
    {
        this.ui = this.transform.Find("middle").gameObject;
        base.Init();
        // this.outVec = this.initVec + Vector3.up * 300;

        this.data = LevelMgr.Instance.data;
        Button btn;
        btn = this.ui.transform.Find("fightBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnShowFight);
        this.fightBtn = btn;
        btn = this.ui.transform.Find("leftBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnLeft);
        btn = this.ui.transform.Find("rightBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnRight);

        // 初始化角色位置
        this.InitRolePositions();

        // this.InitItems();
    }
    public override void Show()
    {
        base.Show();


        PlayerMgr.Instance.ChangeScore += this.OnChangeScore;
        SoliderMgr.Instance.UpSolider += this.OnUpSolider; // 监听兵种升级事件
        this.ShowLevel(LevelMgr.Instance.data.levelRef);
        
        // 显示角色
        this.ShowRoles();

        // if (GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20001, this.fightBtn.gameObject))
        // {
        GuideMgr.Instance.OnStartGuideById(EGuideId.ID_30002, this.fightBtn.gameObject);
        // }
        // this.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        base.Hide();
        this.ClearUnlockCard();
        PlayerMgr.Instance.ChangeScore -= this.OnChangeScore;
        SoliderMgr.Instance.UpSolider -= this.OnUpSolider;
        
        // 清理角色
        this.ClearRoles();

        // this.gameObject.SetActive(false);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeScore()
    {
        // isFirstLevel=true 时：先展示“上一关满进度”，动画结束后切到当前关卡进度（并立刻清掉 isFirstLevel，避免后续刷新一直显示上一关满格）
        LevelRef displayLevelRef = this.data.levelRef;
        if (this.data.isFirstLevel && this.data.levelRef != null)
        {
            LevelRef last = LevelMgr.Instance.GetLastLevelRef(this.data.levelRef.id);
            if (last != null)
            {
                displayLevelRef = last;
            }
        }

        int max = displayLevelRef != null ? displayLevelRef.currPoint : 0;
        if (max < 0) max = 0;

        int currNum;
        if (this.data.isFirstLevel)
        {
            currNum = max;
        }
        else
        {
            currNum = LevelMgr.Instance.vo.LevelStep;
            if (currNum < 0) currNum = 0;
            if (max > 0 && currNum > max) currNum = max;
        }

        float bl = (max > 0) ? ((float)currNum / max) : 0f;
        if (bl < 0f) bl = 0f;
        if (bl > 1f) bl = 1f;

        Transform box = this.ui.transform.Find("box/ScoreBox");
        if (box == null) return;

        Transform txtTrans = box.Find("txt");
        if (txtTrans != null)
        {
            txtTrans.GetComponent<TextMeshProUGUI>().text = currNum + "/" + max;
        }

        Image fillImage = this.GetScoreFillImage(box);
        if (fillImage != null)
        {
            // 防止多次触发导致旧 tween 还在跑，出现“条/数字不同步”
            fillImage.DOKill();
            Tween progressTween = fillImage.type == Image.Type.Sliced
                ? DOTween.To(() => fillImage.rectTransform.anchorMax.x,
                    value => SetSlicedScoreProgress(fillImage, value), bl, 0.5f).SetTarget(fillImage)
                : fillImage.DOFillAmount(bl, 0.5f);
            progressTween.OnComplete(() =>
            {
                if (this.data.isFirstLevel)
                {
                    // 切到新关卡展示（并确保后续任意 ChangeScore 刷新都按当前关卡来）
                    this.data.isFirstLevel = false;
                    this.ShowLevel(this.data.levelRef);
                }
            });
        }

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnLeft()
    {
        this.ShowLevel(LevelMgr.Instance.GetLastLevelRef(this.data.currLevelRef.id));
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRight()
    {
        this.ShowLevel(LevelMgr.Instance.GetLevelRef(this.data.currLevelRef.nextId));
    }
    /// <summary>
    /// 
    /// </summary>
    private void ShowLevel(LevelRef levelRef)
    {
        if (levelRef == null)
        {
            return;
        }
        this.OnShowScore(levelRef);
        bool flag = LevelMgr.Instance.IsOpen(levelRef);

        Transform box = this.ui.transform.Find("box");
        // LevelRef levelRef = LevelMgr.Instance.data.levelRef;
        // Image image;
        // image = box.Find("icon").GetComponent<Image>();
        // image.sprite = ResMgr.Instance.GetAssetCache<Sprite>(levelRef.iconLink);
        string url = levelRef.iconLink;
        if (this.bg != null && this.bg.name != url)
        {
            GameObject.Destroy(this.bg);
            this.bg = null;
        }
        // url = "Prefab/UI/Main/Level/Level1";
        if (this.bg == null)
        {
            this.bg = UIMgr.Instance.AddPrefab(url, box.Find("bg").gameObject);
            this.bg.name = url;
        }

        TextMeshProUGUI nameTxt;
        nameTxt = box.Find("nameTxt").GetComponent<TextMeshProUGUI>();
        nameTxt.text = url switch
        {
            "Prefab/Main/Level/Level01" => "黑铁斥候",
            "Prefab/Main/Level/Level02" => "青铜新兵",
            "Prefab/Main/Level/Level03" => "白银卫士",
            "Prefab/Main/Level/Level04" => "黄金战士",
            "Prefab/Main/Level/Level05" => "铂金骑士",
            "Prefab/Main/Level/Level07" => "钻石军师",
            "Prefab/Main/Level/Level08" => "翡翠游侠",
            "Prefab/Main/Level/Level09" => "大师统帅",
            "Prefab/Main/Level/Level10" => "宗师将军",
            "Prefab/Main/Level/Level11" => "王者校尉",
            "Prefab/Main/Level/Level12" => "最强王者",
            "Prefab/Main/Level/Level13" => "天梯无双",
            _ => levelRef.scoreName ?? string.Empty,
        };

        // 显示阶段名
        Transform scoreNameTrans = box.Find("ScoreBox/ScoreName");
        if (scoreNameTrans != null)
        {
            TextMeshProUGUI scoreNameTxt = scoreNameTrans.GetComponent<TextMeshProUGUI>();
            if (scoreNameTxt != null)
            {
                scoreNameTxt.text = levelRef.scoreName ?? "";
            }
        }

        this.ClearUnlockCard();
        Transform unlockBox = box.Find("UnlockBox");
        int roleType = levelRef.unlockFragmentId;
        bool showUnlock = !string.IsNullOrEmpty(levelRef.unlockIcon)
            && RecoveredRoleCatalog.GetCardAddress(roleType, 1) != null;
        unlockBox.gameObject.SetActive(showUnlock);
        if (showUnlock)
        {
            this.unlockCardImage = unlockBox.Find("icon").GetComponent<Image>();
            var role = SoliderMgr.Instance.GetCurrSoliderRefByType(roleType);
            unlockBox.Find("RoleName").GetComponent<TextMeshProUGUI>().text = role.name;
            this.LoadUnlockCardAsync(RecoveredRoleCatalog.GetCardAddress(roleType, role.level), this.unlockCardLoadToken);
        }
        this.data.currLevelRef = levelRef;

        if (!GameConfig.Instance.config.isDebug)
            this.fightBtn.gameObject.SetActive(flag);
    }
    /// <summary>
    /// 
    /// </summary>
    private async void LoadUnlockCardAsync(string address, int token)
    {
        AsyncOperationHandle<Sprite> pending = default;
        try
        {
            pending = Addressables.LoadAssetAsync<Sprite>(address);
            Sprite source = await pending.Task;
            if (this == null || token != this.unlockCardLoadToken || this.unlockCardImage == null
                || pending.Status != AsyncOperationStatus.Succeeded || source == null) return;

            this.unlockCardSprite = MainSoliderItem.CropRecoveredCard(source);
            this.unlockCardImage.sprite = this.unlockCardSprite;
            this.unlockCardImage.enabled = true;
            this.unlockCardHandle = pending;
            pending = default;
        }
        catch (System.Exception exception)
        {
            if (this != null && token == this.unlockCardLoadToken)
                Debug.LogWarning($"Unable to display upcoming unlock card {address}: {exception}");
        }
        finally
        {
            if (pending.IsValid()) Addressables.Release(pending);
        }
    }

    private void ClearUnlockCard()
    {
        this.unlockCardLoadToken++;
        if (this.unlockCardImage != null)
        {
            this.unlockCardImage.sprite = null;
            this.unlockCardImage.enabled = false;
        }
        if (this.unlockCardSprite != null) Destroy(this.unlockCardSprite);
        this.unlockCardSprite = null;
        if (this.unlockCardHandle.IsValid()) Addressables.Release(this.unlockCardHandle);
        this.unlockCardHandle = default;
    }

    private void OnDestroy() => this.ClearUnlockCard();

    private void OnShowScore(LevelRef levelRef)
    {
        // 如果当前显示的是首次关卡，使用上一个关卡的引用来计算进度
        LevelRef targetLevelRef = levelRef;
        bool isCurrentLevelFirst = this.data.isFirstLevel && this.data.levelRef != null && levelRef.id == this.data.levelRef.id;
        if (isCurrentLevelFirst)
        {
            targetLevelRef = LevelMgr.Instance.GetLastLevelRef(this.data.levelRef.id);
            if (targetLevelRef == null)
            {
                targetLevelRef = levelRef;
            }
        }

        int currNum;
        int max = targetLevelRef.currPoint;
        float bl;
        if (isCurrentLevelFirst)
        {
            currNum = max;
            bl = 1;
        }
        else
        {
            currNum = LevelMgr.Instance.vo.LevelStep;
            if (currNum < 0) currNum = 0;
            if (max > 0 && currNum > max) currNum = max;
            bl = (max > 0) ? ((float)currNum / max) : 0f;
        }
        if (max < 0) max = 0;
        if (bl < 0f) bl = 0f;
        if (bl > 1f) bl = 1f;

        Transform box = this.ui.transform.Find("box/ScoreBox");
        if (box == null)
        {
            return;
        }
        
        // 更新文本
        Transform txtTrans = box.Find("txt");
        if (txtTrans != null)
        {
            txtTrans.GetComponent<TextMeshProUGUI>().text = currNum + "/" + max;
        }
        
        Image fillImage = this.GetScoreFillImage(box);
        if (fillImage != null)
        {
            fillImage.DOKill();
            if (fillImage.type == Image.Type.Sliced)
            {
                SetSlicedScoreProgress(fillImage, bl);
            }
            else
            {
                fillImage.fillAmount = bl;
            }
        }
    }

    private static void SetSlicedScoreProgress(Image fillImage, float progress)
    {
        RectTransform fillRect = fillImage.rectTransform;
        Vector2 anchorMax = fillRect.anchorMax;
        anchorMax.x = progress;
        fillRect.anchorMax = anchorMax;
        fillImage.enabled = progress > 0f;
    }

    /// <summary>
    /// 关卡进度条 FillImage：兼容两种层级（历史结构 / 新结构）。
    /// </summary>
    private Image GetScoreFillImage(Transform scoreBox)
    {
        if (scoreBox == null) return null;

        // 新结构（当前 OnShowScore 使用的）
        Transform fillNode = scoreBox.Find("Slider/Bg/FillArea/Fill");
        if (fillNode == null)
        {
            // 旧结构（部分 prefab 可能仍是这个）
            fillNode = scoreBox.Find("Slider/FillArea/Fill");
        }
        if (fillNode == null) return null;
        return fillNode.GetComponent<Image>();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowFight()
    {
        // if (!BagMgr.Instance.IsUseWeapon())
        // {
        //     PromptMgr.Instance.ShowRollPrompt("YOU MUST CARRY 1 CANNON");
        //     return;
        // }

        PanelMgr.Instance.HidePanel(PanelId.Main);
        PanelOpen.FightPVPLoading();
        // PanelOpen.Fight();
    }
    
    /// <summary>
    /// 初始化角色位置节点
    /// 位置节点在 MainLevelUI 的 CenterBox 下，共10个位置（0-9）
    /// 路径：MainLevelUI/CenterBox
    /// </summary>
    private void InitRolePositions()
    {
        this.rolePositions = new List<Transform>();
        this.roleObjects = new List<GameObject>();
        
        // 节点位置：MainLevelUI的CenterBox下（即this.ui/CenterBox）
        Transform centerBox = this.ui.transform.Find("CenterBox");
        if (centerBox == null)
        {
            // 如果不存在 CenterBox，创建一个
            GameObject centerBoxObj = new GameObject("CenterBox");
            centerBoxObj.transform.SetParent(this.ui.transform);
            RectTransform rectTransform = centerBoxObj.AddComponent<RectTransform>();
            rectTransform.localPosition = Vector3.zero;
            rectTransform.localScale = Vector3.one;
            centerBox = centerBoxObj.transform;
        }
        
        // 加载手动配置的位置节点：0-9共10个位置
        // 位置0为C位（中间），位置1,2为前排，位置3-7为后排（5个），位置8,9为中间小位（2个）
        this.LoadCenterBoxPositions(centerBox);
        
        // 确保有10个位置
        while (this.rolePositions.Count < RolePositionCount)
        {
            this.rolePositions.Add(this.CreatePositionNode(centerBox, "Pos" + this.rolePositions.Count));
        }
        
        // 初始化角色对象列表
        for (int i = 0; i < RolePositionCount; i++)
        {
            if (i >= this.roleObjects.Count)
            {
                this.roleObjects.Add(null);
            }
        }

    }

    // Only controls overlap order. The authored Pos0-Pos9 locations remain untouched.
    private void ApplyFormationLayerOrder()
    {
        // Rear ranks -> leader -> oversized foreground pair.
        int[] drawOrder = new int[] { 7, 4, 5, 3, 8, 0, 6, 9, 1, 2 };
        foreach (int index in drawOrder)
        {
            if (index >= 0 && index < this.rolePositions.Count)
            {
                this.rolePositions[index].SetAsLastSibling();
            }
        }
    }
    
    /// <summary>
    /// 加载 CenterBox 下的位置节点（0-9共10个位置）
    /// 支持两种配置方式：
    /// 1. 通过 RolePositions 节点（包含所有位置节点的列表）
    /// 2. 直接查找 CenterBox 下的 Pos0-Pos9 节点
    /// </summary>
    private void LoadCenterBoxPositions(Transform centerBox)
    {
        // 方式1：查找 RolePositions 节点，收集其下的所有子节点作为位置节点
        Transform rolePositionsNode = centerBox.Find("RolePositions");
        if (rolePositionsNode != null && rolePositionsNode.childCount > 0)
        {
            // 收集所有子节点作为位置节点（按顺序，最多10个）
            int count = Mathf.Min(RolePositionCount, rolePositionsNode.childCount);
            for (int i = 0; i < count; i++)
            {
                Transform pos = rolePositionsNode.GetChild(i);
                if (pos != null && pos.gameObject.activeSelf)
                {
                    this.rolePositions.Add(pos);
                }
                else
                {
                    // 如果节点不存在或不活跃，创建一个占位节点
                    this.rolePositions.Add(this.CreatePositionNode(rolePositionsNode, "Pos" + i));
                }
            }
            
            // 如果节点数量不足10个，创建剩余的位置节点
            while (this.rolePositions.Count < RolePositionCount)
            {
                this.rolePositions.Add(this.CreatePositionNode(rolePositionsNode, "Pos" + this.rolePositions.Count));
            }
            
            return;
        }
        
        // 方式2：直接查找 CenterBox 下的位置节点（Pos0-Pos9）
        for (int i = 0; i < RolePositionCount; i++)
        {
            Transform pos = centerBox.Find("Pos" + i);
            if (pos != null && pos.gameObject.activeSelf)
            {
                this.rolePositions.Add(pos);
            }
            else
            {
                // 如果节点不存在，创建一个
                this.rolePositions.Add(this.CreatePositionNode(centerBox, "Pos" + i));
            }
        }
    }
    
    /// <summary>
    /// 创建位置节点
    /// </summary>
    private Transform CreatePositionNode(Transform parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent);
        RectTransform rectTransform = obj.AddComponent<RectTransform>();
        rectTransform.localPosition = Vector3.zero;
        rectTransform.localScale = Vector3.one;
        return obj.transform;
    }
    
    
    /// <summary>
    /// 显示角色
    /// 填充规则：
    /// 位置0（中间/C位）：显示兵种ID（soliderType）最大的角色，放大
    /// 其他位置：不允许重复显示（按 soliderType 去重），按“前排 -> 中间小位 -> 后排”顺序依次填充
    /// </summary>
    private void ShowRoles()
    {
        if (this.rolePositions == null || this.rolePositions.Count < RolePositionCount)
        {
            return;
        }

        // token：防止上一次 ShowRoles 的异步加载在本次刷新后回填错误
        this.rolesLoadToken++;

        // 每次刷新先清理，避免旧位残留（同时配合 token 取消旧异步回填）
        this.ClearRoles();
        
        // 获取解锁的兵种列表
        List<MainSoliderItemData> unlockSoliders = this.GetUnlockSoliders();
        if (unlockSoliders.Count == 0)
        {
            return;
        }

        // 1) 按兵种ID（soliderType）去重：同一兵种只展示一次
        Dictionary<int, MainSoliderItemData> uniqueByType = new Dictionary<int, MainSoliderItemData>();
        foreach (var solider in unlockSoliders)
        {
            if (solider == null || solider.currRef == null)
            {
                continue;
            }
            int type = solider.type; // == currRef.soliderType
            if (!uniqueByType.ContainsKey(type))
            {
                uniqueByType[type] = solider;
            }
            else
            {
                // 同类型重复数据时，优先展示等级更高的（更“像玩家当前拥有的”）
                MainSoliderItemData existed = uniqueByType[type];
                if (existed == null || existed.currRef == null || solider.currRef.level > existed.currRef.level)
                {
                    uniqueByType[type] = solider;
                }
            }
        }

        if (uniqueByType.Count == 0)
        {
            return;
        }

        List<MainSoliderItemData> uniqueList = new List<MainSoliderItemData>(uniqueByType.Values);

        // 恢复初始预制体版本：C 位取 ID 最大的角色，其余按原始顺序填充。
        MainSoliderItemData centerSolider = null;
        int maxType = int.MinValue;
        foreach (var solider in uniqueList)
        {
            if (solider != null && solider.type > maxType)
            {
                maxType = solider.type;
                centerSolider = solider;
            }
        }

        if (centerSolider != null)
        {
            this.LoadRole(centerSolider, 0, CenterRoleScale);
            uniqueList.Remove(centerSolider);
        }

        uniqueList.Sort((a, b) => b.type.CompareTo(a.type));
        int[] fillOrder = new int[] { 1, 2, 8, 9, 7, 4, 5, 3, 6 };
        int itemIndex = 0;
        foreach (int positionIndex in fillOrder)
        {
            if (itemIndex >= uniqueList.Count)
            {
                break;
            }

            float scale = positionIndex == 8 || positionIndex == 9 ? MiddleSmallRoleScale : 1f;
            this.LoadRole(uniqueList[itemIndex++], positionIndex, scale);
        }
    }
    
    /// <summary>
    /// 填充前排（位置1,2）：随机选择2个近战单位（每种兵种只显示一只）
    /// </summary>
    private MainSoliderItemData TakeRoleByType(List<MainSoliderItemData> candidates, int soliderType)
    {
        for (int i = 0; i < candidates.Count; i++)
        {
            MainSoliderItemData candidate = candidates[i];
            if (candidate != null && candidate.currRef != null && candidate.currRef.soliderType == soliderType)
            {
                candidates.RemoveAt(i);
                return candidate;
            }
        }

        return null;
    }

    private MainSoliderItemData TakeRoleByLink(List<MainSoliderItemData> candidates, string linkKeyword)
    {
        for (int i = 0; i < candidates.Count; i++)
        {
            MainSoliderItemData candidate = candidates[i];
            if (candidate != null && candidate.currRef != null && !string.IsNullOrEmpty(candidate.currRef.link) &&
                candidate.currRef.link.IndexOf(linkKeyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                candidates.RemoveAt(i);
                return candidate;
            }
        }

        return null;
    }

    private bool LoadFormationRole(MainSoliderItemData itemData, int positionIndex, float scale = 1f)
    {
        if (itemData == null)
        {
            return false;
        }

        this.LoadRole(itemData, positionIndex, scale);
        return true;
    }

    private void FillFrontRow(List<MainSoliderItemData> meleeSoliders, Dictionary<int, int> soliderTypeCount)
    {
        // 筛选可用的近战单位（每个兵种最多出现1次）
        List<MainSoliderItemData> availableMelee = new List<MainSoliderItemData>();
        foreach (var solider in meleeSoliders)
        {
            int type = solider.currRef.soliderType;
            int count = soliderTypeCount.ContainsKey(type) ? soliderTypeCount[type] : 0;
            if (count < 1)
            {
                availableMelee.Add(solider);
            }
        }
        
        // 随机选择2个
        int frontRowCount = Mathf.Min(2, availableMelee.Count);
        for (int i = 0; i < frontRowCount; i++)
        {
            int randomIndex = Random.Range(0, availableMelee.Count);
            MainSoliderItemData selected = availableMelee[randomIndex];
            availableMelee.RemoveAt(randomIndex);
            
            // 位置1,2对应索引1,2
            this.LoadRole(selected, i + 1);
            
            // 更新计数
            int type = selected.currRef.soliderType;
            if (soliderTypeCount.ContainsKey(type))
            {
                soliderTypeCount[type]++;
            }
            else
            {
                soliderTypeCount[type] = 1;
            }
        }
    }
    
    /// <summary>
    /// 填充中间小位（位置8,9）：优先远程，后近战（每种兵种只显示一只）
    /// </summary>
    private void FillMiddleSmallRow(List<MainSoliderItemData> rangedSoliders, List<MainSoliderItemData> meleeSoliders, Dictionary<int, int> soliderTypeCount)
    {
        List<int> middlePositions = new List<int> { 8, 9 };
        int filled = 0;

        // 先远程
        foreach (var s in rangedSoliders)
        {
            if (filled >= middlePositions.Count)
            {
                break;
            }
            
            int type = s.currRef.soliderType;
            int count = soliderTypeCount.ContainsKey(type) ? soliderTypeCount[type] : 0;
            if (count >= 1)
            {
                continue;
            }
            
            this.LoadRole(s, middlePositions[filled], MiddleSmallRoleScale);
            filled++;
            soliderTypeCount[type] = 1;
        }

        // 再近战
        foreach (var s in meleeSoliders)
        {
            if (filled >= middlePositions.Count)
            {
                break;
            }
            
            int type = s.currRef.soliderType;
            int count = soliderTypeCount.ContainsKey(type) ? soliderTypeCount[type] : 0;
            if (count >= 1)
            {
                continue;
            }
            
            this.LoadRole(s, middlePositions[filled], MiddleSmallRoleScale);
            filled++;
            soliderTypeCount[type] = 1;
        }
    }

    /// <summary>
    /// 填充后排（位置3-7，共5个）：先选择2个远程单位，然后随机选择剩余位置（每种兵种只显示一只）
    /// 未填充满时优先放在中间位置（Pos7），然后中间两侧（4,5），最后两边（3,6）
    /// </summary>
    private void FillBackRow(List<MainSoliderItemData> rangedSoliders, List<MainSoliderItemData> meleeSoliders, Dictionary<int, int> soliderTypeCount)
    {
        // 后排位置列表：优先 Pos7（中间），然后 Pos4/Pos5（中间两侧），最后 Pos3/Pos6（两边）
        List<int> backRowPositions = new List<int> { 7, 4, 5, 3, 6 };
        List<int> usedPositions = new List<int>();
        
        // 先填充2个远程单位，优先放在中间位置，每种兵种只显示一只
        int rangedCount = Mathf.Min(2, rangedSoliders.Count);
        for (int i = 0; i < rangedCount; i++)
        {
            // 筛选可用的远程单位（每个兵种最多出现1次）
            List<MainSoliderItemData> availableRanged = new List<MainSoliderItemData>();
            foreach (var solider in rangedSoliders)
            {
                int soliderType = solider.currRef.soliderType;
                int count = soliderTypeCount.ContainsKey(soliderType) ? soliderTypeCount[soliderType] : 0;
                if (count < 1)
                {
                    availableRanged.Add(solider);
                }
            }
            
            if (availableRanged.Count == 0)
            {
                break; // 没有可用的远程单位了
            }
            
            // 获取下一个可用的位置（优先中间）
            int nextPosition = GetNextAvailablePosition(backRowPositions, usedPositions);
            if (nextPosition == -1)
            {
                break; // 没有可用的位置了
            }
            
            // 随机选择一个
            int randomIndex = Random.Range(0, availableRanged.Count);
            MainSoliderItemData selected = availableRanged[randomIndex];
            
            this.LoadRole(selected, nextPosition);
            usedPositions.Add(nextPosition);
            
            // 更新计数
            int selectedType = selected.currRef.soliderType;
            if (soliderTypeCount.ContainsKey(selectedType))
            {
                soliderTypeCount[selectedType]++;
            }
            else
            {
                soliderTypeCount[selectedType] = 1;
            }
        }
        
        // 然后随机选择剩余位置，从所有可用兵种中选择（远程+近战），每种兵种只显示一只
        // 合并所有可用兵种（远程+近战）
        List<MainSoliderItemData> allAvailable = new List<MainSoliderItemData>();
        foreach (var solider in rangedSoliders)
        {
            int soliderType = solider.currRef.soliderType;
            int count = soliderTypeCount.ContainsKey(soliderType) ? soliderTypeCount[soliderType] : 0;
            if (count < 1)
            {
                allAvailable.Add(solider);
            }
        }
        foreach (var solider in meleeSoliders)
        {
            int soliderType = solider.currRef.soliderType;
            int count = soliderTypeCount.ContainsKey(soliderType) ? soliderTypeCount[soliderType] : 0;
            if (count < 1)
            {
                allAvailable.Add(solider);
            }
        }
        
        // 随机选择剩余位置（优先中间位置）
        while (usedPositions.Count < backRowPositions.Count && allAvailable.Count > 0)
        {
            // 筛选当前可用的兵种（移除已达到上限的）
            allAvailable.RemoveAll(s => 
            {
                int soliderType = s.currRef.soliderType;
                int count = soliderTypeCount.ContainsKey(soliderType) ? soliderTypeCount[soliderType] : 0;
                return count >= 1;
            });
            
            if (allAvailable.Count == 0)
            {
                break; // 没有可用的兵种了
            }
            
            // 获取下一个可用的位置（优先中间）
            int nextPosition = GetNextAvailablePosition(backRowPositions, usedPositions);
            if (nextPosition == -1)
            {
                break; // 没有可用的位置了
            }
            
            int randomIndex = Random.Range(0, allAvailable.Count);
            MainSoliderItemData selected = allAvailable[randomIndex];
            
            this.LoadRole(selected, nextPosition);
            usedPositions.Add(nextPosition);
            
            // 更新计数
            int selectedType = selected.currRef.soliderType;
            if (soliderTypeCount.ContainsKey(selectedType))
            {
                soliderTypeCount[selectedType]++;
            }
            else
            {
                soliderTypeCount[selectedType] = 1;
            }
        }
    }
    
    /// <summary>
    /// 获取下一个可用的位置（从位置列表中选择第一个未使用的位置）
    /// </summary>
    private int GetNextAvailablePosition(List<int> positionList, List<int> usedPositions)
    {
        foreach (int pos in positionList)
        {
            if (!usedPositions.Contains(pos))
            {
                return pos;
            }
        }
        return -1; // 没有可用的位置
    }
    
    /// <summary>
    /// 获取解锁的兵种列表
    /// </summary>
    private List<MainSoliderItemData> GetUnlockSoliders()
    {
        List<MainSoliderItemData> unlockList = new List<MainSoliderItemData>();
        
        foreach (var itemData in SoliderMgr.Instance.data.itemDatas.Values)
        {
            // 主界面是原有 16 种兵的固定展示位；新增兵种只在英雄卡池和战斗中可用。
            if (itemData.type >= 1001 && itemData.type <= 1016 && itemData.IsUnlock())
            {
                unlockList.Add(itemData);
            }
        }
        
        return unlockList;
    }
    
    /// <summary>
    /// 获取星级（quality）最高的兵种
    /// 如果星级相同，则选择等级（level）最高的
    /// </summary>
    private MainSoliderItemData GetHighestQualitySolider(List<MainSoliderItemData> soliders)
    {
        if (soliders == null || soliders.Count == 0)
        {
            return null;
        }
        
        MainSoliderItemData highest = soliders[0];
        foreach (var solider in soliders)
        {
            // 先比较星级（quality）
            if (solider.currRef.quality > highest.currRef.quality)
            {
                highest = solider;
            }
            else if (solider.currRef.quality == highest.currRef.quality)
            {
                // 如果星级相同，比较等级（level）
                if (solider.currRef.level > highest.currRef.level)
                {
                    highest = solider;
                }
            }
        }
        
        return highest;
    }
    
    /// <summary>
    /// 加载角色
    /// </summary>
    /// <param name="itemData">兵种数据</param>
    /// <param name="positionIndex">位置索引（0-9）</param>
    /// <param name="additionalScale">站位缩放倍数（默认1.0；C位不再额外放大）</param>
    private void LoadRole(MainSoliderItemData itemData, int positionIndex, float additionalScale = 1.0f)
    {
        if (itemData == null || positionIndex < 0 || positionIndex >= this.rolePositions.Count)
        {
            return;
        }

        // 主界面恢复使用原始角色预制体；不再用立绘图片替代。
        // 获取角色预制体路径
        string url = itemData.currRef.link;
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        float roleScale = additionalScale * this.GetMainHeroScale(itemData.currRef.soliderType);

        int token = this.rolesLoadToken;
        this.LoadRoleAsyncImpl(url, positionIndex, roleScale, token);
    }

    /// <summary>
    /// 英雄预制体的根节点与 Spine 原始尺寸并不一致。主界面按各自的原始尺寸校准，
    /// 使六名英雄都略大于普通兵，而不会出现关羽等单个英雄异常占满画面的情况。
    /// </summary>
    private float GetMainHeroScale(int soliderType)
    {
        switch (soliderType)
        {
            case 1011: return 0.70f; // 雅典娜
            case 1012: return 0.85f; // 关羽
            case 1013: return 0.50f; // 凯撒
            case 1014: return 1.10f; // 罗宾汉
            case 1015: return 0.55f; // 查理
            case 1016: return 1.10f; // 贾诩
            default: return 1f;
        }
    }

    private bool TryLoadHeroPortrait(MainSoliderItemData itemData, int positionIndex, float additionalScale)
    {
        string portraitPath = this.GetPortraitPath(itemData);
        if (string.IsNullOrEmpty(portraitPath))
        {
            return false;
        }

        Texture2D texture = Resources.Load<Texture2D>(portraitPath);
        Transform parent = this.rolePositions[positionIndex];
        if (texture == null || parent == null)
        {
            return false;
        }

        if (positionIndex < this.roleObjects.Count && this.roleObjects[positionIndex] != null)
        {
            GameObject.Destroy(this.roleObjects[positionIndex]);
            this.roleObjects[positionIndex] = null;
        }

        GameObject portraitRoot = new GameObject("FormationPortrait", typeof(RectTransform));
        RectTransform rootRect = portraitRoot.GetComponent<RectTransform>();
        rootRect.SetParent(parent, false);
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;

        Vector2 portraitSize = this.GetMainPortraitSize(positionIndex);
        GameObject groundShadow = new GameObject("GroundShadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform shadowRect = groundShadow.GetComponent<RectTransform>();
        shadowRect.SetParent(portraitRoot.transform, false);
        shadowRect.anchorMin = new Vector2(0.5f, 0.5f);
        shadowRect.anchorMax = new Vector2(0.5f, 0.5f);
        shadowRect.pivot = new Vector2(0.5f, 0.5f);
        shadowRect.anchoredPosition = new Vector2(0f, -portraitSize.y * 0.36f);
        shadowRect.sizeDelta = new Vector2(portraitSize.x * 0.72f, Mathf.Max(34f, portraitSize.y * 0.11f));
        Image shadowImage = groundShadow.GetComponent<Image>();
        shadowImage.sprite = this.GetFormationShadowSprite();
        shadowImage.color = new Color(0.02f, 0.07f, 0.11f, 0.38f);
        shadowImage.raycastTarget = false;

        GameObject portrait = new GameObject("HeroPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = portrait.GetComponent<RectTransform>();
        rect.SetParent(portraitRoot.transform, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = portraitSize;

        Image image = portrait.GetComponent<Image>();
        image.sprite = Sprite.Create(texture, this.GetPortraitRect(itemData, portraitPath, texture), new Vector2(0.5f, 0.5f), 100f);
        image.preserveAspect = true;
        image.color = new Color(0.94f, 0.96f, 1f, 1f);
        image.raycastTarget = false;
        Shadow portraitShadow = portrait.AddComponent<Shadow>();
        portraitShadow.effectColor = new Color(0.01f, 0.05f, 0.09f, 0.48f);
        portraitShadow.effectDistance = new Vector2(5f, -8f);
        portraitShadow.useGraphicAlpha = true;
        Outline portraitOutline = portrait.AddComponent<Outline>();
        portraitOutline.effectColor = new Color(0.03f, 0.10f, 0.16f, 0.55f);
        portraitOutline.effectDistance = new Vector2(1.4f, -1.4f);
        portraitOutline.useGraphicAlpha = true;

        while (positionIndex >= this.roleObjects.Count)
        {
            this.roleObjects.Add(null);
        }

        this.roleObjects[positionIndex] = portraitRoot;
        return true;
    }

    private Sprite GetFormationShadowSprite()
    {
        if (this.formationShadowSprite != null)
        {
            return this.formationShadowSprite;
        }

        const int width = 96;
        const int height = 32;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float normalizedX = (x / (float)(width - 1) - 0.5f) * 2f;
                float normalizedY = (y / (float)(height - 1) - 0.5f) * 2f;
                float distance = normalizedX * normalizedX + normalizedY * normalizedY;
                float alpha = Mathf.Clamp01(1f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        texture.Apply();
        this.formationShadowSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        return this.formationShadowSprite;
    }

    private string GetHeroPortraitPath(int soliderType)
    {
        switch (soliderType)
        {
            case 1011: return "GUI/FormationPortraitV2/zhaoyun";
            case 1012: return "GUI/FormationPortraitV2/guanyu";
            case 1013: return "GUI/FormationPortraitV2/caocao";
            case 1014: return "GUI/FormationPortraitV2/zhouyu";
            case 1015: return "GUI/FormationPortraitV2/lvbu";
            case 1016: return "GUI/FormationPortraitV2/jiaxu";
            default: return null;
        }
    }

    private string GetPortraitPath(MainSoliderItemData itemData)
    {
        string heroPortraitPath = this.GetHeroPortraitPath(itemData.currRef.soliderType);
        if (!string.IsNullOrEmpty(heroPortraitPath))
        {
            return heroPortraitPath;
        }

        string unitPrefabPath = itemData.currRef.link;
        if (string.IsNullOrEmpty(unitPrefabPath)) return null;
        if (unitPrefabPath.IndexOf("Blue_Sword", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/sword";
        if (unitPrefabPath.IndexOf("Blue_Spear", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/spear";
        if (unitPrefabPath.IndexOf("Blue_Bow", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/bow";
        if (unitPrefabPath.IndexOf("Blue_Shield", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/shield";
        if (unitPrefabPath.IndexOf("Blue_Assassin", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/assassin";
        if (unitPrefabPath.IndexOf("Blue_Priest", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/priest";
        if (unitPrefabPath.IndexOf("Blue_Mage", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/mage";
        if (unitPrefabPath.IndexOf("Blue_Knight", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/knight";
        if (unitPrefabPath.IndexOf("Blue_Tank", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/tank";
        if (unitPrefabPath.IndexOf("Blue_Pao", System.StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/FormationPortraitV2/pao";
        return null;
    }

    private Rect GetPortraitRect(MainSoliderItemData itemData, string portraitPath, Texture2D texture)
    {
        // V2 is full-canvas. Keep legacy crop values below so changing the resource
        // directory back restores the original composition without any asset edits.
        if (portraitPath.IndexOf("GUI/FormationPortraitV2/", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return new Rect(0f, 0f, texture.width, texture.height);
        }

        int soliderType = itemData.currRef.soliderType;
        if (soliderType >= 1011 && soliderType <= 1016)
        {
            switch (soliderType)
            {
                case 1011: return new Rect(15f, 117f, 1023f, 1372f);
                case 1012: return new Rect(15f, 13f, 1001f, 1510f);
                case 1013: return new Rect(22f, 119f, 994f, 1322f);
                case 1014: return new Rect(34f, 0f, 987f, 1537f);
                case 1015: return new Rect(0f, 20f, 1024f, 1410f);
                case 1016: return new Rect(91f, 30f, 885f, 1438f);
            }
        }

        string unitPrefabPath = itemData.currRef.link;
        if (unitPrefabPath.IndexOf("Blue_Sword", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(106f, 263f, 774f, 1105f);
        if (unitPrefabPath.IndexOf("Blue_Spear", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(216f, 206f, 625f, 1200f);
        if (unitPrefabPath.IndexOf("Blue_Bow", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(95f, 294f, 770f, 1071f);
        if (unitPrefabPath.IndexOf("Blue_Shield", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(35f, 343f, 962f, 958f);
        if (unitPrefabPath.IndexOf("Blue_Assassin", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(55f, 381f, 926f, 867f);
        if (unitPrefabPath.IndexOf("Blue_Priest", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(86f, 180f, 908f, 1217f);
        if (unitPrefabPath.IndexOf("Blue_Mage", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(80f, 204f, 857f, 1217f);
        if (unitPrefabPath.IndexOf("Blue_Knight", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(124f, 219f, 785f, 1180f);
        if (unitPrefabPath.IndexOf("Blue_Tank", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(60f, 342f, 939f, 910f);
        if (unitPrefabPath.IndexOf("Blue_Pao", System.StringComparison.OrdinalIgnoreCase) >= 0) return new Rect(45f, 297f, 935f, 994f);
        return new Rect(0f, 0f, texture.width, texture.height);
    }

    private Vector2 GetMainPortraitSize(int positionIndex)
    {
        Vector2 baseSize;
        if (positionIndex == 0)
        {
            // The leader stands on the middle axis, behind the foreground guards.
            baseSize = new Vector2(470f, 555f);
        }
        else if (positionIndex == 1 || positionIndex == 2)
        {
            // Two foreground guards are the closest and largest figures.
            baseSize = new Vector2(560f, 660f);
        }
        else if (positionIndex == 6)
        {
            // The siege cart sits low at the left edge, between front and middle depth.
            baseSize = new Vector2(310f, 360f);
        }
        else if (positionIndex == 9)
        {
            // One low centre fighter helps bridge the leader and front pair.
            baseSize = new Vector2(360f, 425f);
        }
        else if (positionIndex == 8 || positionIndex == 3)
        {
            // Two shoulder fighters sit above the leader's flanks.
            baseSize = new Vector2(300f, 355f);
        }
        else
        {
            // Rear ranks remain compact so the presentation reads as depth, not a circle.
            baseSize = new Vector2(210f, 250f);
        }

        return baseSize;
    }

    private async void LoadRoleAsyncImpl(string url, int positionIndex, float additionalScale, int token)
    {
        try
        {
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(url);
            if (token != this.rolesLoadToken || this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            {
                return;
            }

            if (positionIndex < 0 || positionIndex >= this.rolePositions.Count)
            {
                return;
            }

            // 清理旧的角色对象（等待新资源 ready 后再清理，避免加载失败导致“空位”）
            if (positionIndex < this.roleObjects.Count && this.roleObjects[positionIndex] != null)
            {
                GameObject.Destroy(this.roleObjects[positionIndex]);
                this.roleObjects[positionIndex] = null;
            }

            // 加载角色
            Transform parent = this.rolePositions[positionIndex];
            GameObject roleObj = UIMgr.Instance.AddPrefab(url, parent.gameObject);
            if (roleObj == null)
            {
                return;
            }

            roleObj.transform.localPosition = Vector3.zero;

            // 营地角色使用原展示基准的 40%，再应用队位和英雄系数。
            // 缩放时不能设置z，只缩放x和y轴
            float baseScale = 66f;
            float finalScale = baseScale * additionalScale;
            bool nativePreview = KingsLeagueUIPreview.PrepareWorldPreview(roleObj);
            roleObj.transform.localScale = new Vector3(finalScale, finalScale, nativePreview ? finalScale : 1f);

            roleObj.name = url;

            // 设置层为Scene
            FunctionUtils.SetLayerContainsChildren(roleObj.transform, FightEnum.SceneUI);

            // 添加 SortingGroup 组件
            SortingGroup sortingGroup = roleObj.GetComponent<SortingGroup>();
            if (sortingGroup == null)
            {
                sortingGroup = roleObj.AddComponent<SortingGroup>();
            }

            // 按实际纵深排序：保留相邻站位的细微高度差，避免同层时武器被炮车遮住。
            RectTransform slotRect = parent as RectTransform;
            float slotY = slotRect != null ? slotRect.anchoredPosition.y : 0f;
            // 保持所有预制体在场景背景之前，同时保留每个站位的纵深差。
            sortingGroup.sortingOrder = 100 + Mathf.RoundToInt((172f - slotY) * 10f);

            // 角色创建完成后循环播放 Spine 的 idle 动画。
            if (!nativePreview) this.PlayRoleIdleAnimation(roleObj);

            // 确保列表大小足够
            while (positionIndex >= this.roleObjects.Count)
            {
                this.roleObjects.Add(null);
            }

            this.roleObjects[positionIndex] = roleObj;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"MainLevelView.LoadRoleAsyncImpl 加载失败 url={url}, err={e}");
        }
    }
    
    /// <summary>
    /// 循环播放角色 Spine 组件的 idle 动画。
    /// </summary>
    private void PlayRoleIdleAnimation(GameObject roleObj)
    {
        if (roleObj == null)
        {
            return;
        }

        var spinePlay = false;
        SkeletonAnimation[] skeletonAnimations = roleObj.GetComponentsInChildren<SkeletonAnimation>(true);
        foreach (SkeletonAnimation skeletonAnimation in skeletonAnimations)
        {
            skeletonAnimation.Initialize(false);
            if (skeletonAnimation.AnimationState != null &&
                skeletonAnimation.Skeleton != null &&
                skeletonAnimation.Skeleton.Data.FindAnimation("idle") != null)
            {
                skeletonAnimation.AnimationState.SetAnimation(0, "idle", true);
                spinePlay = true;
            }
        }

        // 部分 UI 角色使用 SkeletonGraphic，同样设置为循环 idle。
        SkeletonGraphic[] skeletonGraphics = roleObj.GetComponentsInChildren<SkeletonGraphic>(true);
        foreach (SkeletonGraphic skeletonGraphic in skeletonGraphics)
        {
            skeletonGraphic.Initialize(false);
            if (skeletonGraphic.AnimationState != null &&
                skeletonGraphic.SkeletonData != null &&
                skeletonGraphic.SkeletonData.FindAnimation("idle") != null)
            {
                skeletonGraphic.AnimationState.SetAnimation(0, "idle", true);
                spinePlay = true;
            }
        }
        
        if (spinePlay) return;
        
        // 优先尝试使用 BaseAnimation 组件（参考英雄界面的实现）
        BaseAnimation baseAnimation = roleObj.GetComponentInChildren<BaseAnimation>();
        if (baseAnimation != null)
        {
            // 检查是否有 dance 动作（通过检查子对象中的 BaseRoleAction 组件）
            BaseRoleAction[] actions = roleObj.GetComponentsInChildren<BaseRoleAction>();
            bool hasDance = false;
            foreach (var action in actions)
            {
                if (action.actionType == RoleActionType.dance)
                {
                    hasDance = true;
                    break;
                }
            }
            
            if (hasDance)
            {
                baseAnimation.PlayAnim(RoleActionType.dance);
            }
            else
            {
                // 如果没有 dance 动画，使用 idle
                baseAnimation.PlayAnim(RoleActionType.idle);
            }
            return;
        }
        
        // 如果没有 BaseAnimation，尝试获取 Animator 组件
        Animator animator = roleObj.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            // 检查是否有 dance 动画
            string danceAnimName = RoleActionType.dance.ToString();
            int danceStateId = Animator.StringToHash(danceAnimName);
            if (animator.HasState(0, danceStateId))
            {
                animator.Play(danceAnimName, 0, 0);
            }
            else
            {
                // 如果没有 dance 动画，使用 idle
                animator.Play(RoleActionType.idle.ToString(), 0, 0);
            }
        }
    }
    
    /// <summary>
    /// 清理角色
    /// </summary>
    private void ClearRoles()
    {
        if (this.roleObjects != null)
        {
            foreach (var roleObj in this.roleObjects)
            {
                if (roleObj != null)
                {
                    GameObject.Destroy(roleObj);
                }
            }
            this.roleObjects.Clear();
        }
        
        if (this.roleObjects == null)
        {
            this.roleObjects = new List<GameObject>();
        }
        
        // 重新初始化对象列表
        for (int i = 0; i < this.rolePositions.Count; i++)
        {
            if (i >= this.roleObjects.Count)
            {
                this.roleObjects.Add(null);
            }
            else
            {
                this.roleObjects[i] = null;
            }
        }
    }
    
    /// <summary>
    /// 兵种升级时的回调
    /// </summary>
    private void OnUpSolider(MainSoliderItemData itemData)
    {
        // 兵种升级后，重新显示角色
        this.ClearRoles();
        this.ShowRoles();
    }
}
