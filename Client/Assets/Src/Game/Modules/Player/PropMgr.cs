using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-04-18 16:31
/// </summary>
public class PropMgr : BaseMgr<PropMgr>, IMgr
{
    public PropVO vo;
    public PropsData data;

    private Dictionary<int, DropRef> dropRefs;
    private Dictionary<int, ItemRef> itemRefs;
    private Dictionary<int, List<ItemRef>> itemRefByTypes;
    private Dictionary<int, BoxRef> boxRefs;
    private Dictionary<int, SoliderRef> soliderRefs;//英雄配置，用于获取碎片ID列表

    // 最近一次“发放并收集实际获得”的结果（用于UI展示解包结果）
    public List<PopupData.ItemStack> LastCollectedGains { get; private set; }

    public event System.Action RemoveAllProp;//移除所有道具
    public event System.Action ChangePropRed;//改变道具
    public event System.Action<BasePropData> AddProp;//道具
    public event System.Action<BaseProp> RemoveProp;//
    public override void Init()
    {
        base.Init();
        // this.propTypeToIcon = new Dictionary<EPropType, string>();
        // this.propTypeToIcon[EPropType.Hammer] = "GUI/Icon/hummer";
        // this.propTypeToIcon[EPropType.Money] = "GUI/Sea/icon_05";

        this.vo = GameData.Instance.propVO;
        this.data = new PropsData();

        this.dropRefs = RefMgr.Instance.GetDropRefs();
        foreach (var item in this.dropRefs.Values)
        {
            item.fragments = new int[] { item.fragment1, item.fragment2, item.fragment3 };
            item.fragmentWeights = new int[] { item.fragmentWeight1, item.fragmentWeight2, item.fragmentWeight3 };
        }

        this.itemRefs = RefMgr.Instance.GetItemRefs();

        this.itemRefByTypes = new Dictionary<int, List<ItemRef>>();
        foreach (var item in this.itemRefs.Values)
        {
            if (!this.itemRefByTypes.ContainsKey(item.type))
            {
                this.itemRefByTypes[item.type] = new List<ItemRef>();
            }
            this.itemRefByTypes[item.type].Add(item);
        }

        // 加载英雄配置，用于获取碎片ID列表
        this.soliderRefs = RefMgr.Instance.GetSoliderRefs();
    }
    public override void InitData()
    {
        base.InitData();
        this.InitItems();
        this.MigrateCurrencyItemsToPlayerResources();
        // string equipBagList = this.vo.EquipBagList;
        // if (equipBagList == "")
        // {
        //     return;
        // }

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitItems()
    {
        string list = this.vo.ItemListStr;
        if (list == "")
        {
            this.data.itemDic[1003] = 5;
            this.data.itemDic[1004] = 5;
            return;
        }
        // this.data.itemDic[1005] = 5;

        string[] disStrs = StringUtils.SpriteToString(list, ';');
        int[] diss;
        bool hasCleanedInvalidItems = false;
        int length = disStrs.Length - 1;
        for (int i = 0; i < length; i++)
        {
            diss = StringUtils.SpriteToInt(disStrs[i], ',');
            if (diss == null || diss.Length < 2)
            {
                hasCleanedInvalidItems = true;
                continue;
            }

            int itemId = diss[0];
            int itemNum = diss[1];
            if (itemId <= 0 || itemNum <= 0)
            {
                hasCleanedInvalidItems = true;
                continue;
            }

            if (this.itemRefs == null || !this.itemRefs.ContainsKey(itemId))
            {
                hasCleanedInvalidItems = true;
                Debug.LogWarning($"[PropMgr] 清理存档中不存在于配置表的物品数据 itemId={itemId} num={itemNum}");
                continue;
            }

            this.data.itemDic[itemId] = itemNum;
        }
        // foreach (var item in this.data.itemDic)
        // {
        //     list += item.Key.ToString() + "," + item.Value.ToString() + ";";
        // }
        // this.vo.ItemListStr = list;
        if (hasCleanedInvalidItems)
        {
            this.OnSaveItems();
        }
    }

    /// <summary>
    /// 货币型道具（ItemId=1/2/3）在配置表里以 ItemRef 形式存在，但权威存储在 PlayerVO（Money/Diamond/Score）。
    /// 为兼容历史存档：若背包里出现了这些 ID，则迁移到 PlayerMgr 并从背包移除。
    /// </summary>
    private void MigrateCurrencyItemsToPlayerResources()
    {
        if (PlayerMgr.Instance == null || PlayerMgr.Instance.vo == null)
        {
            return;
        }
        if (this.data == null || this.data.itemDic == null || this.data.itemDic.Count == 0)
        {
            return;
        }

        bool changed = false;

        int goldId = (int)EPlayerResourseType.Gold;
        int diamondId = (int)EPlayerResourseType.Dimond;
        int scoreId = (int)EPlayerResourseType.Score;

        int v;
        if (this.data.itemDic.TryGetValue(goldId, out v) && v != 0)
        {
            PlayerMgr.Instance.UpdataMoney(v);
            this.data.itemDic.Remove(goldId);
            changed = true;
        }
        if (this.data.itemDic.TryGetValue(diamondId, out v) && v != 0)
        {
            PlayerMgr.Instance.ChangeDiamond(v);
            this.data.itemDic.Remove(diamondId);
            changed = true;
        }
        if (this.data.itemDic.TryGetValue(scoreId, out v) && v != 0)
        {
            PlayerMgr.Instance.OnChangeScore(v);
            PlayerMgr.Instance.OnChangeScore();
            this.data.itemDic.Remove(scoreId);
            changed = true;
        }

        if (changed)
        {
            this.OnSaveItems();
            this.ChangePropRed?.Invoke();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public DropRef GetRef(int id)
    {
        return this.dropRefs[id];
    }
    public ItemRef GetItemRef(int id)
    {
        return this.itemRefs[id];
    }
    public BoxRef GetBoxRef(int id)
    {
        return this.boxRefs[id];
    }
    public ItemRef GetRandomItemRef(EPropType type)
    {
        List<ItemRef> itemRefs = this.itemRefByTypes[(int)type];
        return itemRefs[NumberUtils.GetRange(0, itemRefs.Count - 1)];
    }
    /// <summary>
    /// 
    /// </summary>
    public ItemRef GetMoneyRef(EPlayerResourseType ePlayerResourseType)
    {
        return this.GetItemRef((int)ePlayerResourseType);
    }
    /// <summary>
    /// 
    /// </summary>
    // public string GetIconById(int id)
    // {
    //     return this.GetIconByType((EPropType)(id));
    // }
    // public string GetIconByType(EPropType type)
    // {
    //     return this.propTypeToIcon[type];
    // }

    public void OnAddProp(BasePropData data)
    {
        // if (data.type == EPropType.Equip)
        // {
        //     this.OnChangeEquipBag((data as PropEquipData).data, true);
        // }
        if (this.data.IsCardMax()) return;
        this.data.cardNum++;

        this.AddProp(data);
    }
    public void OnRemoveProp(BaseProp data)
    {
        // if (data.Data.type == EPropType.Equip)
        // {
        //     this.OnChangeEquipBag((data.Data as PropEquipData).data, false);
        // }
        this.data.cardNum--;
        this.RemoveProp(data);
    }

    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeEquipBag(EquipItemData itemData, bool flag)
    // {
    //     if (flag)
    //     {
    //         this.data.bagItemDatas.Add(itemData);
    //     }
    //     else
    //     {
    //         this.data.bagItemDatas.Remove(itemData);
    //     }
    //     this.vo.EquipBagList = this.GetEquipBagListStr();
    // }
    /// <summary>
    /// 
    /// </summary>
    public bool HasItem(int id, int num)
    {
        return this.GetItemNum(id) >= num;
    }
    /// <summary>
    /// 
    /// </summary>
    public int GetItemNum(int id)
    {
        // 货币型道具：与 PlayerVO 同步（避免“金币作为物品”和“金币作为货币”两套不一致）
        if (id == (int)EPlayerResourseType.Gold && PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            return PlayerMgr.Instance.vo.Money;
        }
        if (id == (int)EPlayerResourseType.Dimond && PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            return PlayerMgr.Instance.vo.Diamond;
        }
        if (id == (int)EPlayerResourseType.Score && PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            return PlayerMgr.Instance.vo.Score;
        }

        if (this.data.itemDic.ContainsKey(id))
        {
            return this.data.itemDic[id];
        }
        return 0;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnSaveItems()
    {
        string list = "";
        foreach (var item in this.data.itemDic)
        {
            // if (item.Value <= 0)
            // {
            //     continue;
            // }
            list += item.Key.ToString() + "," + item.Value.ToString() + ";";
        }
        this.vo.ItemListStr = list;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeItemNum(int id, int num)
    {
        // 货币型道具：不进入背包字典，统一走 PlayerMgr（权威余额）
        if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            if (id == (int)EPlayerResourseType.Gold)
            {
                PlayerMgr.Instance.UpdataMoney(num);
                return;
            }
            if (id == (int)EPlayerResourseType.Dimond)
            {
                PlayerMgr.Instance.ChangeDiamond(num);
                return;
            }
            if (id == (int)EPlayerResourseType.Score)
            {
                PlayerMgr.Instance.OnChangeScore(num);
                PlayerMgr.Instance.OnChangeScore();
                return;
            }
        }

        // 如果是添加物品（num > 0），检查是否需要解包
        if (num > 0)
        {
            ItemRef itemRef = this.GetItemRef(id);
            if (itemRef != null && itemRef.unpackType > 0)
            {
                // 根据解包类型进行处理
                switch (itemRef.unpackType)
                {
                    case 1: // 从英雄碎片中随机获取指定数量
                        this.UnpackFromFragmentRandom(id, num, itemRef);
                        // 打包物品不添加到背包，直接返回
                        return;
                    case 2: // 只能开出已解锁的角色碎片
                        this.UnpackFromUnlockedFragmentRandom(id, num, itemRef);
                        return;
                    case 3: // 等级区间内随机宝石
                        this.UnpackRandomGem(id, num, itemRef);
                        return;
                    case 4: // 只能开出已拥有英雄的碎片
                        this.UnpackFromUnlockedHeroFragmentRandom(id, num, itemRef);
                        return;
                }
            }
        }

        // 普通物品或移除物品的逻辑
        if (this.data.itemDic.ContainsKey(id))
        {
            this.data.itemDic[id] += num;
            if (this.data.itemDic[id] <= 0)
            {
                this.data.itemDic.Remove(id);
            }
        }
        else
        {
            this.data.itemDic[id] = num;
        }
        this.OnSaveItems();
        this.ChangePropRed?.Invoke();
    }

    /// <summary>
    /// 发放物品并收集“实际获得”的物品列表（用于解包类物品弹窗展示）
    /// - 若是普通物品：返回自身 (id,num)
    /// - 若是解包物品：返回解包后的随机结果（聚合后的 itemId->num）
    /// - 支持嵌套解包（递归），避免弹窗显示中间包
    /// </summary>
    public List<PopupData.ItemStack> OnChangeItemNumCollectGains(int id, int num)
    {
        Dictionary<int, int> acc = new Dictionary<int, int>();
        bool bagChanged = false;
        this.ChangeItemNumInternal(id, num, acc, ref bagChanged, 0);
        if (bagChanged)
        {
            this.OnSaveItems();
            this.ChangePropRed?.Invoke();
        }

        if (acc.Count == 0)
        {
            this.LastCollectedGains = new List<PopupData.ItemStack>();
            return this.LastCollectedGains;
        }
        List<PopupData.ItemStack> list = new List<PopupData.ItemStack>(acc.Count);
        foreach (var kv in acc)
        {
            if (kv.Value != 0)
            {
                list.Add(new PopupData.ItemStack(kv.Key, kv.Value));
            }
        }
        this.LastCollectedGains = list;
        return list;
    }

    /// <summary>
    /// 批量发放物品并收集“实际获得”的物品列表（聚合）。
    /// 适用于：一次性发放多条奖励（例如每日奖励多格、战斗掉落等），且其中可能包含解包物品。
    /// </summary>
    public List<PopupData.ItemStack> OnChangeItemsCollectGains(IReadOnlyList<PopupData.ItemStack> items)
    {
        Dictionary<int, int> acc = new Dictionary<int, int>();
        bool bagChanged = false;

        if (items != null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                PopupData.ItemStack s = items[i];
                this.ChangeItemNumInternal(s.itemId, s.num, acc, ref bagChanged, 0);
            }
        }

        if (bagChanged)
        {
            this.OnSaveItems();
            this.ChangePropRed?.Invoke();
        }

        List<PopupData.ItemStack> list = new List<PopupData.ItemStack>();
        foreach (var kv in acc)
        {
            if (kv.Value != 0)
            {
                list.Add(new PopupData.ItemStack(kv.Key, kv.Value));
            }
        }
        this.LastCollectedGains = list;
        return list;
    }

    private void ChangeItemNumInternal(int id, int num, Dictionary<int, int> acc, ref bool bagChanged, int depth)
    {
        if (num == 0)
        {
            return;
        }
        // 防御：避免异常配置导致无限递归
        if (depth > 8)
        {
            Debug.LogWarning($"[PropMgr] 解包递归过深，已中止。id={id} num={num}");
            return;
        }

        // 货币型道具：不进入背包字典，统一走 PlayerMgr（权威余额）
        if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            if (id == (int)EPlayerResourseType.Gold)
            {
                PlayerMgr.Instance.UpdataMoney(num);
                if (num > 0) AddAcc(acc, id, num);
                return;
            }
            if (id == (int)EPlayerResourseType.Dimond)
            {
                PlayerMgr.Instance.ChangeDiamond(num);
                if (num > 0) AddAcc(acc, id, num);
                return;
            }
            if (id == (int)EPlayerResourseType.Score)
            {
                PlayerMgr.Instance.OnChangeScore(num);
                PlayerMgr.Instance.OnChangeScore();
                if (num > 0) AddAcc(acc, id, num);
                return;
            }
        }

        // 添加物品（num > 0）：检查是否需要解包
        if (num > 0)
        {
            if (id <= 0)
            {
                Debug.LogWarning($"[PropMgr] ChangeItemNumInternal 跳过无效道具 id={id} num={num} depth={depth}");
                return;
            }

            if (this.itemRefs == null || !this.itemRefs.ContainsKey(id))
            {
                Debug.LogWarning($"[PropMgr] ChangeItemNumInternal 无 ItemRef id={id} num={num} depth={depth}");
                return;
            }

            ItemRef itemRef = this.GetItemRef(id);
            if (itemRef != null && itemRef.unpackType > 0)
            {
                switch (itemRef.unpackType)
                {
                    case 1: // 从英雄碎片中随机获取指定数量
                        this.UnpackFromFragmentRandomCollect(id, num, itemRef, acc, ref bagChanged, depth + 1);
                        return;
                    case 2: // 只能开出已解锁的角色碎片
                        this.UnpackFromUnlockedFragmentRandomCollect(id, num, itemRef, acc, ref bagChanged, depth + 1);
                        return;
                    case 3: // 等级区间内随机宝石
                        this.UnpackRandomGemCollect(id, num, itemRef, acc, ref bagChanged, depth + 1);
                        return;
                    case 4: // 只能开出已拥有英雄的碎片
                        this.UnpackFromUnlockedHeroFragmentRandomCollect(id, num, itemRef, acc, ref bagChanged, depth + 1);
                        return;
                }
            }
        }

        // 普通物品：直接进背包
        if (this.data.itemDic.ContainsKey(id))
        {
            this.data.itemDic[id] += num;
            if (this.data.itemDic[id] <= 0)
            {
                this.data.itemDic.Remove(id);
            }
        }
        else
        {
            this.data.itemDic[id] = num;
        }
        bagChanged = true;
        if (num > 0)
        {
            AddAcc(acc, id, num);
        }
    }

    private static void AddAcc(Dictionary<int, int> acc, int id, int num)
    {
        if (acc == null) return;
        if (acc.ContainsKey(id)) acc[id] += num;
        else acc[id] = num;
    }

    private void UnpackFromFragmentRandomCollect(int packageItemId, int packageNum, ItemRef itemRef, Dictionary<int, int> acc, ref bool bagChanged, int depth)
    {
        int[] fragmentIds = this.GetUnlockedCharacterFragmentPool(packageItemId);
        if (fragmentIds.Length == 0)
        {
            return;
        }

        int fragmentCount = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < fragmentCount; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, fragmentIds.Length - 1);
                int randomFragmentId = fragmentIds[randomIndex];
                this.ChangeItemNumInternal(randomFragmentId, 1, acc, ref bagChanged, depth);
            }
        }
    }

    private void UnpackFromUnlockedFragmentRandomCollect(int packageItemId, int packageNum, ItemRef itemRef, Dictionary<int, int> acc, ref bool bagChanged, int depth)
    {
        int[] unlocked = this.GetUnlockedCharacterFragmentPool(packageItemId);
        if (unlocked.Length == 0) return;

        int fragmentCount = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < fragmentCount; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, unlocked.Length - 1);
                int randomFragmentId = unlocked[randomIndex];
                this.ChangeItemNumInternal(randomFragmentId, 1, acc, ref bagChanged, depth);
            }
        }
    }

    /// <summary>
    /// 只从真实已拥有英雄池独立随机；每一份包都会单独抽取，因此一次奖励可以包含不同英雄。
    /// </summary>
    private void UnpackFromUnlockedHeroFragmentRandomCollect(int packageItemId, int packageNum, ItemRef itemRef, Dictionary<int, int> acc, ref bool bagChanged, int depth)
    {
        int[] unlockedHeroes = this.GetUnlockedHeroFragmentPool(packageItemId);
        if (unlockedHeroes.Length == 0) return;

        int fragmentCount = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < fragmentCount; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, unlockedHeroes.Length - 1);
                this.ChangeItemNumInternal(unlockedHeroes[randomIndex], 1, acc, ref bagChanged, depth);
            }
        }
    }
    /// <summary>
    /// 从英雄碎片中随机获取指定数量
    /// </summary>
    private void UnpackFromFragmentRandom(int packageItemId, int packageNum, ItemRef itemRef)
    {
        int[] fragmentIds = this.GetUnlockedCharacterFragmentPool(packageItemId);
        if (fragmentIds.Length == 0)
        {
            return;
        }

        // unpackPara1: 每次解包获取的碎片数量
        int fragmentCount = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        
        // 对每个打包物品进行解包
        for (int i = 0; i < packageNum; i++)
        {
            // 随机获取指定数量的碎片
            for (int j = 0; j < fragmentCount; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, fragmentIds.Length - 1);
                int randomFragmentId = fragmentIds[randomIndex];
                // 递归调用，支持嵌套打包
                this.OnChangeItemNum(randomFragmentId, 1);
            }
        }
    }

    /// <summary>
    /// 只能从“已解锁碎片池”中随机解包
    /// </summary>
    private void UnpackFromUnlockedFragmentRandom(int packageItemId, int packageNum, ItemRef itemRef)
    {
        int[] unlocked = this.GetUnlockedCharacterFragmentPool(packageItemId);
        if (unlocked.Length == 0) return;

        int fragmentCount = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;

        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < fragmentCount; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, unlocked.Length - 1);
                int randomFragmentId = unlocked[randomIndex];
                this.OnChangeItemNum(randomFragmentId, 1);
            }
        }
    }

    /// <summary>只从真实已拥有英雄池随机解包；普通兵不可进入该商业化奖励。</summary>
    private void UnpackFromUnlockedHeroFragmentRandom(int packageItemId, int packageNum, ItemRef itemRef)
    {
        int[] unlockedHeroes = this.GetUnlockedHeroFragmentPool(packageItemId);
        if (unlockedHeroes.Length == 0) return;

        int fragmentCount = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < fragmentCount; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, unlockedHeroes.Length - 1);
                this.OnChangeItemNum(unlockedHeroes[randomIndex], 1);
            }
        }
    }

    private int[] GetUnlockedCharacterFragmentPool(int packageItemId)
    {
        int[] pool = PlayerMgr.Instance != null
            ? PlayerMgr.Instance.GetUnlockedCharacterFragmentIdArray()
            : new int[0];
        if (pool == null || pool.Length == 0)
        {
            Debug.LogWarning($"[PropMgr] 角色碎片包未发放：已解锁角色碎片池为空 packageItemId={packageItemId}");
            return new int[0];
        }

        return pool;
    }

    private int[] GetUnlockedHeroFragmentPool(int packageItemId)
    {
        int[] pool = PlayerMgr.Instance != null
            ? PlayerMgr.Instance.GetUnlockedHeroFragmentIdArray()
            : new int[0];
        if (pool == null || pool.Length == 0)
        {
            Debug.LogWarning($"[PropMgr] 已拥有英雄碎片包未发放：英雄碎片池为空 packageItemId={packageItemId}");
            return new int[0];
        }

        return pool;
    }

    private List<int> GetGemItemIdsForUnpack(ItemRef itemRef)
    {
        if (itemRef == null)
        {
            return new List<int>();
        }

        if (GemMgr.Instance != null)
        {
            return GemMgr.Instance.GetGemItemIdsInLevelRange(itemRef.unpackPara2, itemRef.unpackPara3);
        }

        GemMgr.NormalizeGemUnpackLevelRange(itemRef.unpackPara2, itemRef.unpackPara3, out int lo, out int hi);
        List<int> pool = new List<int>(16);
        if (this.itemRefs == null)
        {
            return pool;
        }

        foreach (KeyValuePair<int, ItemRef> kv in this.itemRefs)
        {
            ItemRef r = kv.Value;
            if (r == null || r.gemType <= 0 || r.id <= 0)
            {
                continue;
            }

            if (r.gemLevel >= lo && r.gemLevel <= hi)
            {
                pool.Add(r.id);
            }
        }

        return pool;
    }

    private void UnpackRandomGemCollect(int packageItemId, int packageNum, ItemRef itemRef, Dictionary<int, int> acc, ref bool bagChanged, int depth)
    {
        List<int> pool = this.GetGemItemIdsForUnpack(itemRef);
        if (pool == null || pool.Count == 0)
        {
            Debug.LogWarning($"解包类型3：等级区间内无宝石配置 packItemId={packageItemId} para2={itemRef.unpackPara2} para3={itemRef.unpackPara3}");
            return;
        }

        int gemsPerPack = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < gemsPerPack; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, pool.Count - 1);
                int gemId = pool[randomIndex];
                this.ChangeItemNumInternal(gemId, 1, acc, ref bagChanged, depth);
            }
        }
    }

    private void UnpackRandomGem(int packageItemId, int packageNum, ItemRef itemRef)
    {
        List<int> pool = this.GetGemItemIdsForUnpack(itemRef);
        if (pool == null || pool.Count == 0)
        {
            Debug.LogWarning($"解包类型3：等级区间内无宝石配置 packItemId={packageItemId} para2={itemRef.unpackPara2} para3={itemRef.unpackPara3}");
            return;
        }

        int gemsPerPack = itemRef.unpackPara1 > 0 ? itemRef.unpackPara1 : 1;
        for (int i = 0; i < packageNum; i++)
        {
            for (int j = 0; j < gemsPerPack; j++)
            {
                int randomIndex = NumberUtils.GetRange(0, pool.Count - 1);
                int gemId = pool[randomIndex];
                this.OnChangeItemNum(gemId, 1);
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangePlace(int placeId)
    {
        // this.data.currDropZawuRef = FishbowlMgr.Instance.GetFirstZawuRefByPlaceId(placeId);
        // this.vo.PlaceDropList = "";
        // this.data.zawuList.Clear();
        // this.vo.DigDropList = "";
        this.data.OnReset();

        // this.OnChangeProp();
        this.ChangePropRed();
        this.RemoveAllProp();
    }

    public void OnStartAttack()
    {
        this.data.OnResetCard();
    }
}
