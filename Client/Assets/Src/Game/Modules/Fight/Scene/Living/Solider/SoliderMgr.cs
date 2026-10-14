using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 闀垮伐
/// 2025-05-05 17:41
/// </summary>
public class SoliderMgr : BaseMgr<SoliderMgr>, IMgr
{
    // 英雄页固定卡组容量。所有战斗内可随机生成兵种均从这个有序池读取。
    private const int CandidateSoliderCapacity = 8;
    //
    public SoliderVO vo;
    public MapData mapData;
    public SoliderCenterData data;

    private Dictionary<int, SoliderRef> soliderRefs;
    public Dictionary<int, Dictionary<int, Dictionary<int, SoliderRef>>> soliderRefsByTypeQualityLv;
    // private Dictionary<int, HomeBaseRef> homeBaseRefs;
    private Dictionary<int, int> relationGroupByType;
    private Dictionary<int, string> relationGroupDisplayNameById;
    private Dictionary<int, Dictionary<int, float>> relationRulesByGroup;
    private Dictionary<int, Dictionary<int, float>> relationOverridesByType;

    public event System.Action<FightBgItemData> UseCard;//
    public event System.Action<SoliderData> AddSolider;//
    public event System.Action<SoliderData, Vector3> AddSoliderByPos;//
    public event System.Action<SoliderRef, int, Vector3> AddSoliders;//

    /// <summary>
    /// 澶栭儴绯荤粺鍖栧彫鍞わ細宸叉瀯閫犲ソ鐨?SoliderData 鐩存帴鍏ュ満锛堜粎鎴戞柟浼氳Е鍙戝満鏅疄渚嬪寲锛夈€?    /// 鐢ㄩ€旓細RoundSkill 鍦ㄢ€滀笉闃诲甯冮樀/涓嶆殏鍋滄父鎴忊€濈殑妯″紡涓嬶紝闇€瑕佺珛鍒荤敓鎴愬崟浣嶏紝鑰屼笉鏄瓑閲嶅缓銆?    /// </summary>
    public void OnAddSoliderData(SoliderData soliderData)
    {
        if (soliderData == null) return;
        if (EnemyMgr.Instance != null)
        {
            EnemyMgr.Instance.OnAddData(soliderData);
        }
        // 鐩墠 AddSolider 浜嬩欢鍙敱鎴戞柟 SoliderCenter 鐩戝惉锛涙晫鏂硅嫢鏈夐渶瑕佸簲璧板悇鑷?Center 鐨勭敓鎴愰€昏緫
        if (soliderData.camp == ERoleCamp.A)
        {
            this.AddSolider?.Invoke(soliderData);
        }
    }
    public event System.Action<Solider> RemoveSolider;//
    public event System.Action<Solider, SkillRef> UpdataSoliderBySkill;//
    public event System.Action<Solider> UpdataSolider;//
    public event System.Action<MainSoliderItemData> UpSolider;//
    // public event System.Action<MainHomeBaseItem> UpHomeBase;//
    public event System.Action<List<SoliderRef>> ShowUnlockSolider;//
    public event System.Action<SoliderRef> ChangeSoliderByRef;//
    public event System.Action<MainSoliderItemData> ShowSoliderInfo;//

    public event System.Action ChangeRed;// 鏀瑰彉绾㈢偣

    public override void Init()
    {
        base.Init();

        this.vo = GameData.Instance.soliderVO;
        this.data = new SoliderCenterData();
        this.soliderRefs = RefMgr.Instance.GetSoliderRefs();
        this.soliderRefsByTypeQualityLv = new Dictionary<int, Dictionary<int, Dictionary<int, SoliderRef>>>();
        // this.soliderRefsByTypeLvQuality = new Dictionary<int, List<List<SoliderRef>>>();

        foreach (var item in this.soliderRefs.Values)
        {
            if (item.soliderType > 2000)//鎬墿
            {
                continue;
            }
            if (!this.soliderRefsByTypeQualityLv.ContainsKey(item.soliderType))
            {
                this.soliderRefsByTypeQualityLv.Add(item.soliderType, new Dictionary<int, Dictionary<int, SoliderRef>>());
            }
            if (!this.soliderRefsByTypeQualityLv[item.soliderType].ContainsKey(item.quality))
            {
                this.soliderRefsByTypeQualityLv[item.soliderType].Add(item.quality, new Dictionary<int, SoliderRef>());
            }
            this.soliderRefsByTypeQualityLv[item.soliderType][item.quality].Add(item.level, item);
            // this.soliderRefsByTypeQualityLv[item.soliderType][item.quality][item.level] = (item);
            // if (item.quality == 1 && item.level == 0)
            // {
            //     if (item.baseLevel == -1)
            //     {
            //         Debug.Log("item.type==" + item.soliderType);
            //         this.data.soliderLvs.Add(item.soliderType, 1);
            //     }
            //     else
            //     {
            //         if (!this.data.soliderUnlockLvs.ContainsKey(item.baseLevel))
            //         {
            //             this.data.soliderUnlockLvs.Add(item.baseLevel, new List<SoliderRef>());
            //         }
            //         this.data.soliderUnlockLvs[item.baseLevel].Add(item);

            //     }
            // }
        }
        this.relationGroupByType = new Dictionary<int, int>();
        this.relationGroupDisplayNameById = new Dictionary<int, string>();
        this.relationRulesByGroup = new Dictionary<int, Dictionary<int, float>>();
        this.relationOverridesByType = new Dictionary<int, Dictionary<int, float>>();

        Dictionary<int, RelationTypeGroupRef> relationTypeGroupRefs = RefMgr.Instance.GetRelationTypeGroupRefs();
        foreach (var item in relationTypeGroupRefs.Values)
        {
            this.relationGroupByType[item.unitType] = item.groupId;
            if (!this.relationGroupDisplayNameById.ContainsKey(item.groupId))
            {
                string displayName = item.displayName;
                if (string.IsNullOrEmpty(displayName))
                {
                    displayName = "分组" + item.groupId;
                }
                this.relationGroupDisplayNameById[item.groupId] = displayName;
            }
        }

        Dictionary<int, RelationGroupRuleRef> relationGroupRuleRefs = RefMgr.Instance.GetRelationGroupRuleRefs();
        foreach (var item in relationGroupRuleRefs.Values)
        {
            if (!this.relationRulesByGroup.TryGetValue(item.atkGroupId, out var map) || map == null)
            {
                map = new Dictionary<int, float>();
                this.relationRulesByGroup[item.atkGroupId] = map;
            }
            map[item.defGroupId] = item.valuePermille / 1000f;
        }

        Dictionary<int, RelationTypeOverrideRef> relationTypeOverrideRefs = RefMgr.Instance.GetRelationTypeOverrideRefs();
        foreach (var item in relationTypeOverrideRefs.Values)
        {
            if (!this.relationOverridesByType.TryGetValue(item.atkType, out var map) || map == null)
            {
                map = new Dictionary<int, float>();
                this.relationOverridesByType[item.atkType] = map;
            }
            map[item.defType] = item.valuePermille / 1000f;
        }
        // this.homeBaseRefs = new Dictionary<int, HomeBaseRef>();
        // Dictionary<int, HomeBaseRef> Refs = RefMgr.Instance.GetHomeBaseRefs();
        // foreach (var item in Refs.Values)
        // {
        //     this.homeBaseRefs.Add(item.level, item);
        // }
    }
    public override void InitData()
    {
        base.InitData();

        // this.data.homeBaseRef = this.GetHomeBaseRefByLv(this.vo.HomeBaseLv);
        // this.data.homeBaseData.SetRef(this.homeBaseRefs[this.vo.HomeBaseLv]);
        // this.data.homeBaseData.currRef = GetHomeBaseRefByLv(SoliderMgr.Instance.vo.HomeBaseLv);
        // this.data.homeBaseData.nextRef = GetHomeBaseRefByLv(SoliderMgr.Instance.vo.HomeBaseLv + 1);
        this.mapData = FightMgr.Instance.data;
        this.InitSoliderLvs();
        this.RepairCandidateSoliderTypes();

        // 鍏电瑙ｉ攣鏁版嵁鍔犺浇瀹屾垚鍚庯紝瑙﹀彂涓€娆♀€滈粯璁ゅ凡瑙ｉ攣纰庣墖姹犫€濈殑鍒濆鍖栵紙浠呭綋鍚敤纰庣墖瑙ｉ攣绯荤粺鏃剁敓鏁堬級
        if (PlayerMgr.Instance != null)
        {
            PlayerMgr.Instance.TryInitDefaultUnlockedFragments();
        }
    }

    /// <summary>
    /// 浠庡瓨妗ｏ紙SoliderVO.SoliderLvList锛夐噸鏂板姞杞藉叺绉嶇瓑绾?瑙ｉ攣鐘舵€侊紝骞堕€氱煡鐩稿叧UI鍒锋柊銆?    /// 鐢ㄩ€旓細GM/璋冭瘯鍦ㄨ繍琛屼腑淇敼浜嗗瓨妗ｅ悗锛岄伩鍏嶅繀椤婚噸鍚墠鑳界敓鏁堛€?    /// </summary>
    public void ReloadFromVO()
    {
        if (this.vo == null || this.data == null)
        {
            return;
        }
        this.InitSoliderLvs();
        this.RepairCandidateSoliderTypes();

        // 閫氱煡UI鍒锋柊锛歁ainSoliderView 鐩戝惉 ChangeSoliderByRef 骞朵細閲嶅缓鍒楄〃锛堝弬鏁板彲涓?null锛?        this.ChangeSoliderByRef?.Invoke(null);
        this.ChangeRed?.Invoke();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitSoliderLvs()
    {
        string list = this.vo.SoliderLvList;
        SoliderRef Ref;
        MainSoliderItemData itemData;

        // 重建/重置 itemDatas，避免重复 Add。
        if (this.data.itemDatas == null)
        {
            this.data.itemDatas = new Dictionary<int, MainSoliderItemData>();
        }

        foreach (var key in this.soliderRefsByTypeQualityLv.Keys)
        {
            if (!this.data.itemDatas.TryGetValue(key, out itemData) || itemData == null)
            {
                itemData = new MainSoliderItemData();
                this.data.itemDatas[key] = itemData;
            }

            // 优先取 quality=1/lv=0；若配置缺失则做兜底，避免 KeyNotFoundException。
            SoliderRef pickRef = null;
            if (this.soliderRefsByTypeQualityLv.TryGetValue(key, out var qualityMap) && qualityMap != null)
            {
                // 优先 quality=1，否则取任意可用 quality。
                if (!qualityMap.TryGetValue(1, out var lvMap) || lvMap == null)
                {
                    foreach (var kv in qualityMap)
                    {
                        lvMap = kv.Value;
                        if (lvMap != null)
                        {
                            break;
                        }
                    }
                }

                if (lvMap != null)
                {
                    // 优先 lv=0。
                    if (!lvMap.TryGetValue(0, out pickRef))
                    {
                        // 兜底取任意 level。
                        foreach (var kv in lvMap)
                        {
                            pickRef = kv.Value;
                            if (pickRef != null)
                            {
                                break;
                            }
                        }
                    }

                    // coinNum=-1 时尽量用 lv=1；若不存在则沿用已有 pickRef。
                    if (pickRef != null && pickRef.coinNum == -1)
                    {
                        if (lvMap.TryGetValue(1, out var lv1Ref) && lv1Ref != null)
                        {
                            pickRef = lv1Ref;
                        }
                    }
                }
            }

            if (pickRef == null)
            {
                Debug.LogWarning($"[SoliderMgr] InitSoliderLvs: missing unit ref for soliderType={key} (quality/level not found).");
                continue;
            }
            itemData.SetRef(pickRef);
        }

        // baseLevel=-1 是原有默认可用标记。合并到新旧存档；特殊三兵种已配置为
        // baseLevel=0，因此默认集合自然精确为八个，且旧档已有等级不会被覆盖。
        Dictionary<int, int> savedLevels = new Dictionary<int, int>();
        if (!string.IsNullOrWhiteSpace(list))
        {
            string[] listArr = list.Split(',');
            for (int i = 0; i < listArr.Length; i++)
            {
                string[] arr = listArr[i].Split(':');
                if (arr.Length != 2) continue;
                if (!int.TryParse(arr[0], out int type) || !int.TryParse(arr[1], out int lv)) continue;
                if (!this.data.itemDatas.ContainsKey(type)) continue;
                savedLevels[type] = lv;
            }
        }

        foreach (var pair in this.soliderRefsByTypeQualityLv)
        {
            if (savedLevels.ContainsKey(pair.Key)) continue;
            SoliderRef levelZeroRef = null;
            try { levelZeroRef = pair.Value[1][0]; } catch { levelZeroRef = null; }
            if (levelZeroRef == null || levelZeroRef.isHero || levelZeroRef.baseLevel != -1) continue;
            savedLevels[pair.Key] = 1;
        }

        foreach (var pair in savedLevels)
        {
            try
            {
                Ref = this.GetSoliderRefByTypeQualityLv(pair.Key, 1, pair.Value);
                this.data.itemDatas[pair.Key].SetRef(Ref);
            }
            catch
            {
                Debug.LogWarning($"[SoliderMgr] Ignore invalid saved unit level: type={pair.Key}, level={pair.Value}.");
            }
        }

        string normalizedList = "";
        foreach (var pair in savedLevels)
        {
            normalizedList += pair.Key + ":" + pair.Value + ",";
        }
        if (this.vo.SoliderLvList != normalizedList)
        {
            this.vo.SoliderLvList = normalizedList;
            Debug.Log("[SoliderMgr] Synced default playable units into save data.");
        }
    }

    /// <summary>
    /// 读取并修复有序八格候选池。旧存档没有该字段时，沿用原兵种页前两排的排序；
    /// 失效、重复或未解锁的 type 会被移除，并用当前已解锁兵种按原排序补齐。
    /// </summary>
    private void RepairCandidateSoliderTypes()
    {
        if (this.data == null || this.data.itemDatas == null || this.vo == null) return;
        if (this.data.candidateSoliderTypes == null)
        {
            this.data.candidateSoliderTypes = new List<int>();
        }

        List<int> repaired = new List<int>(CandidateSoliderCapacity);
        string saved = this.vo.CandidateSoliderTypeList;
        if (!string.IsNullOrEmpty(saved))
        {
            string[] parts = saved.Split(',');
            for (int i = 0; i < parts.Length && repaired.Count < CandidateSoliderCapacity; i++)
            {
                if (!int.TryParse(parts[i], out int type)) continue;
                if (!this.data.itemDatas.TryGetValue(type, out MainSoliderItemData item) || item == null || !item.IsUnlock()) continue;
                if (!repaired.Contains(type)) repaired.Add(type);
            }
        }

        List<MainSoliderItemData> orderedUnlocks = new List<MainSoliderItemData>();
        foreach (MainSoliderItemData item in this.data.itemDatas.Values)
        {
            if (item != null && item.currRef != null && item.IsUnlock()) orderedUnlocks.Add(item);
        }
        orderedUnlocks.Sort((a, b) =>
        {
            int order = b.currRef.order.CompareTo(a.currRef.order);
            return order != 0 ? order : a.type.CompareTo(b.type);
        });
        for (int i = 0; i < orderedUnlocks.Count && repaired.Count < CandidateSoliderCapacity; i++)
        {
            int type = orderedUnlocks[i].type;
            if (!repaired.Contains(type)) repaired.Add(type);
        }

        this.data.candidateSoliderTypes.Clear();
        this.data.candidateSoliderTypes.AddRange(repaired);
        string normalized = string.Join(",", repaired);
        if (this.vo.CandidateSoliderTypeList != normalized)
        {
            this.vo.CandidateSoliderTypeList = normalized;
        }
    }

    public List<int> GetCandidateSoliderTypes()
    {
        this.RepairCandidateSoliderTypes();
        return new List<int>(this.data.candidateSoliderTypes);
    }

    public bool TryReplaceCandidateSolider(int slotIndex, int replaceType)
    {
        this.RepairCandidateSoliderTypes();
        if (slotIndex < 0 || slotIndex >= this.data.candidateSoliderTypes.Count) return false;
        if (!this.data.itemDatas.TryGetValue(replaceType, out MainSoliderItemData item) || item == null || !item.IsUnlock()) return false;
        if (this.data.candidateSoliderTypes.Contains(replaceType)) return false;

        this.data.candidateSoliderTypes[slotIndex] = replaceType;
        this.vo.CandidateSoliderTypeList = string.Join(",", this.data.candidateSoliderTypes);
        return true;
    }

    // ---------------- 编辑队伍：候选池工作副本 ----------------
    // changeSoliderUI 的编辑操作不直接写存档：进入时 BeginCandidateSoliderEdit
    // 快照当前候选池；编辑期 TryReplaceCandidateSoliderDraft 只改副本并广播刷新；
    // btn_sure 调 EndCandidateSoliderEdit(true) 落盘，btn_back 调 (false) 丢弃。

    private List<int> candidateSoliderDraft;

    public bool IsCandidateSoliderEditing => this.candidateSoliderDraft != null;

    /// <summary>当前展示用候选池：编辑期返回工作副本，否则返回正式池。</summary>
    public List<int> GetCandidateSoliderTypesForDisplay()
    {
        if (this.IsCandidateSoliderEditing)
        {
            return new List<int>(this.candidateSoliderDraft);
        }
        return this.GetCandidateSoliderTypes();
    }

    public void BeginCandidateSoliderEdit()
    {
        this.RepairCandidateSoliderTypes();
        this.candidateSoliderDraft = new List<int>(this.data.candidateSoliderTypes);
    }

    /// <summary>编辑期替换槽位。仅修改工作副本；正式池与存档不受影响。</summary>
    public bool TryReplaceCandidateSoliderDraft(int slotIndex, int replaceType)
    {
        if (!this.IsCandidateSoliderEditing
            || slotIndex < 0 || slotIndex >= this.candidateSoliderDraft.Count) return false;
        if (!this.data.itemDatas.TryGetValue(replaceType, out MainSoliderItemData item) || item == null || !item.IsUnlock()) return false;
        if (this.candidateSoliderDraft.Contains(replaceType)) return false;

        this.candidateSoliderDraft[slotIndex] = replaceType;
        return true;
    }

    /// <summary>结束编辑。commit=true 把副本写回正式池与存档并广播刷新；false 丢弃副本。</summary>
    public void EndCandidateSoliderEdit(bool commit)
    {
        if (!this.IsCandidateSoliderEditing) return;

        List<int> draft = this.candidateSoliderDraft;
        this.candidateSoliderDraft = null;

        if (commit)
        {
            this.data.candidateSoliderTypes.Clear();
            this.data.candidateSoliderTypes.AddRange(draft);
            this.vo.CandidateSoliderTypeList = string.Join(",", draft);
            this.ChangeSoliderByRef?.Invoke(null);
            this.ChangeRed?.Invoke();
        }
    }
    // public void InitItemData()
    // {
    //     Dictionary<int, Dictionary<int, Dictionary<int, SoliderRef>>> soliderRefsByTypeQualityLv = SoliderMgr.Instance.soliderRefsByTypeQualityLv;
    //     MainSoliderItemData itemData;

    //     foreach (var key in soliderRefsByTypeQualityLv.Keys)
    //     {
    //         itemData = new MainSoliderItemData();
    //         itemData.currRef = SoliderMgr.Instance.GetCurrSoliderRefByType(key);
    //         itemData.nextRef = SoliderMgr.Instance.GetNextSoliderRefByType(key);
    //         itemData.type = key;

    //         this.itemDatas.Add(key, itemData);
    //     }
    // }

    public SoliderRef GetSoliderRef(int id)
    {
        return this.soliderRefs[id];
    }
    public SoliderRef GetSoliderRefByTypeQualityLv(int type, int quality, int lv)
    {
        return this.soliderRefsByTypeQualityLv[type][quality][lv];
    }
    public SoliderRef GetSoliderRefByTypeLv(int type, int lv)
    {
        // int lv = this.GetSoliderLvByType(type);
        int quality = 1;
        return this.soliderRefsByTypeQualityLv[type][quality][lv];
    }
    


    /// <summary>
    /// 鑾峰彇鏌愪釜鍏电 type 鍦ㄦ寚瀹?quality 涓嬬殑鏈€楂?level锛堢敤浜庨毦搴﹀骞呭皝椤讹級銆?    /// 鑻ユ壘涓嶅埌鍒欒繑鍥炰紶鍏?lv 鐨勫厹搴曞€?0銆?    /// </summary>
    public int GetMaxLevelByType_Unique(int type, int quality = 1)
    {
        if (this.soliderRefsByTypeQualityLv == null) return 0;
        if (!this.soliderRefsByTypeQualityLv.TryGetValue(type, out var qualityMap) || qualityMap == null) return 0;
        if (!qualityMap.TryGetValue(quality, out var lvMap) || lvMap == null || lvMap.Count == 0) return 0;

        int maxLv = 0;
        foreach (var kv in lvMap)
        {
            if (kv.Key > maxLv) maxLv = kv.Key;
        }
        return maxLv;
    }

    public SoliderRef GetCurrSoliderRefByType(int type)
    {
        int lv = this.GetSoliderLvByType(type);
        int quality = 1;
        return this.soliderRefsByTypeQualityLv[type][quality][lv];
    }
    public SoliderRef GetNextSoliderRefByType(int type, int lv)
    {
        // int lv = this.GetSoliderLvByType(type) + 1;
        int quality = 1;
        if (!this.soliderRefsByTypeQualityLv[type][quality].ContainsKey(lv))
        {
            return null;
        }
        return this.soliderRefsByTypeQualityLv[type][quality][lv];
    }
    public SoliderRef GetNextSoliderRef(SoliderRef Ref)
    {
        int lv = Ref.level;
        // int type = Ref.soliderType;
        // return this.GetNextSoliderRefByType(type, lv);

        int quality = Ref.quality + 1;
        if (!this.soliderRefsByTypeQualityLv[Ref.soliderType].ContainsKey(quality))
        {
            return null;
        }
        return this.soliderRefsByTypeQualityLv[Ref.soliderType][quality][lv];
    }
    // public HomeBaseRef GetHomeBaseRefByLv(int lv)
    // {
    //     if (this.homeBaseRefs.ContainsKey(lv))
    //     {
    //         return this.homeBaseRefs[lv];
    //     }
    //     return null;
    // }
    /// <summary>
    /// 
    /// </summary>
    public int GetSoliderLvByType(int type)
    {
        if (this.data.itemDatas.ContainsKey(type))
        {
            return this.data.itemDatas[type].currRef.level;
        }
        return 0;
    }
    public SoliderRef GetRandomSoliderRef()
    {
        // 英雄单位只能通过 RoundSkill 产生；无参随机也要过滤 isHero。
        int guard = 0;
        while (guard++ < 50)
        {
            Dictionary<int, Dictionary<int, SoliderRef>> refss = DictionaryUtils.RandomValue(this.soliderRefsByTypeQualityLv);
            SoliderRef soliderRef = null;
            try { soliderRef = refss[1][1]; } catch { soliderRef = null; }
            if (soliderRef == null) continue;
            if (soliderRef.isHero) continue;
            return soliderRef;
        }

        // 兜底：线性扫一个非英雄，避免死循环。
        foreach (var kv in this.soliderRefs)
        {
            var r = kv.Value;
            if (r != null && !r.isHero) return r;
        }
        return null;
    }
    public SoliderRef GetRandomSoliderRefNoType(int type, Dictionary<int, int> typeAndLvDic)
    {
        SoliderRef soliderRef = this.GetRandomSoliderRef(typeAndLvDic);
        int guard = 0;
        while (soliderRef != null && (soliderRef.soliderType == type || soliderRef.isHero) && guard++ < 50)
        {
            soliderRef = this.GetRandomSoliderRef(typeAndLvDic);
        }
        return soliderRef;
    }
    public SoliderRef GetRandomSoliderRefNoType(int type, List<BaseWeightRef> weaponRefs)
    {

        SoliderRef soliderRef = this.GetRandomSoliderRef(weaponRefs);

        // string str = "";
        // foreach (var item in weaponRefs)
        // {
        //     str += "id:" + item.id + " weight:" + item.weight;
        // }
        // Debug.Log("SoliderRef==" + str);

        int guard = 0;
        while (soliderRef != null && (soliderRef.soliderType == type || soliderRef.isHero) && guard++ < 50)
        {
            soliderRef = this.GetRandomSoliderRef(weaponRefs);
        }
        return soliderRef;
    }

    /// <summary>
    /// 
    /// </summary>
    public SoliderRef GetRandomSoliderRef(List<BaseWeightRef> newSoliderWeightRefs)
    {
        if (newSoliderWeightRefs == null || newSoliderWeightRefs.Count == 0) return null;

        // 英雄单位只能通过 RoundSkill 产生；这里要过滤 isHero。
        int guard = 0;
        while (guard++ < 50)
        {
            int index = NumberUtils.GetWeightIndex(newSoliderWeightRefs);
            if (index < 0 || index >= newSoliderWeightRefs.Count) break;
            BaseWeightRef baseWeight = newSoliderWeightRefs[index];
            if (baseWeight == null) continue;
            SoliderRef soliderRef = this.GetSoliderRef(baseWeight.id);
            if (soliderRef == null) continue;
            if (soliderRef.isHero) continue;
            return soliderRef;
        }

        // 兜底：线性扫一次非英雄，避免死循环。
        for (int i = 0; i < newSoliderWeightRefs.Count; i++)
        {
            var w = newSoliderWeightRefs[i];
            if (w == null) continue;
            SoliderRef r = null;
            try { r = this.GetSoliderRef(w.id); } catch { r = null; }
            if (r != null && !r.isHero) return r;
        }

        Debug.LogWarning("[SoliderMgr] GetRandomSoliderRef(weightRefs): no non-hero candidates. Hero units should only be created via RoundSkill.");
        // 最后兜底：回退到原逻辑，避免业务空指针。
        int idx0 = NumberUtils.GetWeightIndex(newSoliderWeightRefs);
        BaseWeightRef bw0 = newSoliderWeightRefs[Mathf.Clamp(idx0, 0, newSoliderWeightRefs.Count - 1)];
        return bw0 != null ? this.GetSoliderRef(bw0.id) : null;
    }
    /// <summary>
    /// 
    /// </summary>
    public SoliderRef GetRandomSoliderRef(Dictionary<int, int> typeAndLvDic)
    {
        if (typeAndLvDic == null || typeAndLvDic.Count == 0) return null;

        // 鑻遍泟鍗曚綅鍙兘閫氳繃 RoundSkill 浜х敓锛氶殢鏈衡€滃嚭鍏?瀹犵墿鈥濇椂杩囨护 isHero
        List<int> nonHeroTypes = new List<int>(typeAndLvDic.Count);
        foreach (var kv in typeAndLvDic)
        {
            int t = kv.Key;
            int lv = kv.Value;
            int quality = 1;
            SoliderRef r = null;
            try { r = this.soliderRefsByTypeQualityLv[t][quality][lv]; } catch { r = null; }
            if (r != null && !r.isHero)
            {
                nonHeroTypes.Add(t);
            }
        }

        int pickType = 0;
        if (nonHeroTypes.Count > 0)
        {
            pickType = nonHeroTypes[UnityEngine.Random.Range(0, nonHeroTypes.Count)];
        }
        else
        {
            Debug.LogWarning("[SoliderMgr] GetRandomSoliderRef(typeAndLvDic): no non-hero candidates. Hero units should only be created via RoundSkill.");
            pickType = DictionaryUtils.RandomKey(typeAndLvDic);
        }

        int pickLv = typeAndLvDic[pickType];
        return this.soliderRefsByTypeQualityLv[pickType][1][pickLv];
    }
    public List<SoliderRef> GetRandomSoliderRef(int len, Dictionary<int, int> typeAndLvDic)
    {
        List<SoliderRef> refs = new List<SoliderRef>(len);
        if (typeAndLvDic == null || typeAndLvDic.Count == 0 || len <= 0) return refs;

        // 只从非英雄里抽取，不重复 type。
        List<int> candidates = new List<int>(typeAndLvDic.Count);
        foreach (var kv in typeAndLvDic)
        {
            int t = kv.Key;
            int lv = kv.Value;
            SoliderRef r = null;
            try { r = this.soliderRefsByTypeQualityLv[t][1][lv]; } catch { r = null; }
            if (r != null && !r.isHero) candidates.Add(t);
        }

        if (candidates.Count == 0)
        {
            Debug.LogWarning("[SoliderMgr] GetRandomSoliderRef(len,typeAndLvDic): no non-hero candidates. Hero units should only be created via RoundSkill.");
            return refs;
        }

        int need = Mathf.Min(len, candidates.Count);
        for (int i = 0; i < need; i++)
        {
            int idx = UnityEngine.Random.Range(0, candidates.Count);
            int t = candidates[idx];
            candidates.RemoveAt(idx);
            int lv = typeAndLvDic[t];
            refs.Add(this.soliderRefsByTypeQualityLv[t][1][lv]);
        }
        return refs;
    }
    // public SoliderRef GetRandomSoliderRefNoType(int type)
    // {
    //     SoliderRef soliderRef = this.GetRandomSoliderRef();
    //     while (soliderRef.soliderType == type)
    //     {
    //         soliderRef = this.GetRandomSoliderRef();
    //     }
    //     return soliderRef;
    // }

    /// <summary>
    /// 
    /// </summary>
    // public void OnAddSolider(CardRef Ref, Vector3 vector3, ERoleCamp camp)
    // {
    //     SoliderData soliderData = new SoliderData();
    //     SoliderRef soliderRef = this.GetRandomSoliderRef();
    //     Debug.Log("OnAddSolider: id= " + soliderRef.id + " link=" + soliderRef.link);
    //     soliderData.SetRef(soliderRef);
    //     soliderData.camp = camp;
    //     EnemyMgr.Instance.OnAddData(soliderData);
    //     this.AddSoliderByPos?.Invoke(soliderData, vector3);
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddSolider(FightBgItemData bgItemData)
    {

        if (bgItemData.IsFull())
        {
            int length = bgItemData.roles.Count;
            int lv = 99;
            for (int i = 0; i < length; i++)
            {
                if (bgItemData.roles[i].ItemData.Ref.level < lv)
                {
                    lv = bgItemData.roles[i].ItemData.Ref.level;
                }
            }
            List<Solider> roles = new List<Solider>();
            int index = 0;
            for (int i = 0; i < length; i++)
            {
                if (bgItemData.roles[i].ItemData.Ref.level == lv && this.GetNextSoliderRef(bgItemData.roles[i].ItemData.Ref) != null)
                {
                    index++;
                    roles.Add(bgItemData.roles[i]);

                    if (index == TouchBallEnum.upNum)
                    {
                        break;
                    }
                }
            }
            foreach (var item in roles)
            {
                this.OnUpdataSolider(item);
            }
        }
        else
        {
            SoliderRef soliderRef;
            if (bgItemData.id == 0)
            {
                soliderRef = this.GetRandomSoliderRef();
            }
            else
            {
                // soliderRef = this.GetSoliderRef(bgItemData.id);
                soliderRef = this.GetNextSoliderRefByType(bgItemData.id, 1);
            }
            for (int i = 0; i < TouchBallEnum.birthNum; i++)
            {
                this.OnAddSolider(bgItemData, soliderRef);
            }
        }
    }
    public void OnAddSolider(FightBgItemData bgItemData, SoliderRef soliderRef)
    {
        // 鍏煎鏃ч€昏緫锛氶粯璁ゆ坊鍔犲埌鎴戞柟
        this.OnAddSolider(bgItemData, soliderRef, ERoleCamp.A);
    }

    /// <summary>
    /// 鎸囧畾闃佃惀娣诲姞澹叺锛堢敤浜?RoundSkill 绛夌郴缁熷寲鍙敜锛夈€?    /// </summary>
    public void OnAddSolider(FightBgItemData bgItemData, SoliderRef soliderRef, ERoleCamp camp)
    {
        if (bgItemData == null || soliderRef == null) return;

        SoliderData soliderData = new SoliderData();
        Debug.Log("OnAddSolider: id= " + soliderRef.id + " link=" + soliderRef.link);
        soliderData.SetRef(soliderRef);
        soliderData.camp = camp;
        soliderData.SetBgItemData(bgItemData);
        bgItemData.SetRef(soliderRef);
        // 閲嶈锛氬崰浣嶆暟鎹繀椤诲啓鍏?roleDatas锛屽惁鍒欐牸瀛愬閲?IsFull 璁＄畻浼氬け鐪?        bgItemData.AddRoleData(soliderData);
        EnemyMgr.Instance.OnAddData(soliderData);
        this.AddSolider?.Invoke(soliderData);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnUseCard(FightBgItemData itemData)
    {
        this.UseCard?.Invoke(itemData);
    }
    /// <summary>
    /// 
    /// </summary>
    // public SoliderRef GetRandomSoliderRef()
    // {
    //     int lv = 1;
    //     int quality = 1;
    //     Dictionary<int, Dictionary<int, SoliderRef>> refss = DictionaryUtils.RandomValue(this.soliderRefsByTypeQualityLv);
    //     SoliderRef soliderRef = refss[quality][lv];
    //     return soliderRef;
    // }
    // public void OnAddSoliders(int type, int quality, int num, Vector3 pos)
    // {
    //     int lv = this.GetSoliderLvByType(type);
    //     // SoliderData soliderData = new SoliderData();
    //     SoliderRef soliderRef = this.GetSoliderRefByTypeQualityLv(type, quality, lv);
    //     Debug.Log("OnAddSolider: id= " + soliderRef.id + " link=" + soliderRef.link);
    //     // soliderData.SetRef(soliderRef);
    //     // soliderData.camp = ERoleCamp.A;
    //     this.AddSoliders?.Invoke(soliderRef, num, pos);

    // }
    /// <summary>
    /// 妫€娴嬫爣绛?    /// </summary>
    public bool OnCheckTag(ERoleCamp camp)
    {
        List<SoliderData> soliderDatas;
        if (camp == ERoleCamp.A)
        {
            soliderDatas = this.mapData.enemyData.soliderDatasA;
        }
        else
        {
            soliderDatas = this.mapData.enemyData.soliderDatasB;
        }
        foreach (var item in soliderDatas)
        {
            item.OnResetTag();
        }
        bool flag = this.OnCheckSeriesAdd(soliderDatas);
        if (this.OnCheckSynergyAdd(soliderDatas))
        {
            flag = true;
        }
        return flag;
    }
    /// <summary>
    /// 鑾峰彇缇佺粖鍔犳垚
    /// </summary>
    public bool OnCheckSeriesAdd(List<SoliderData> soliderDatas)
    {
        bool flag = false;

        float val = 0;
        float seriesVal = PlayerMgr.Instance.GetGlobalVal(1000007) / 1000f;
        // SoliderData
        int key;
        Dictionary<int, List<SoliderData>> itemDataDiss = new Dictionary<int, List<SoliderData>>();
        foreach (var item in soliderDatas)
        {
            if (item.Ref.seriesType == 0)
            {
                continue;
            }
            key = item.Ref.seriesType;
            if (!itemDataDiss.ContainsKey(key))
            {
                itemDataDiss[key] = new List<SoliderData>();
            }
            itemDataDiss[key].Add(item);
        }
        List<int> ids = new List<int>();
        foreach (var items in itemDataDiss.Values)
        {
            ids.Clear();
            foreach (var item in items)
            {
                if (ids.IndexOf(item.Ref.id) == -1)
                {
                    ids.Add(item.Ref.id);
                }
            }
            if (ids.Count < 2)
            {
                continue;
            }
            val = seriesVal;
            foreach (var item in items)
            {
                item.seriesVal = val;
            }
            flag = true;
        }
        return flag;
    }
    /// <summary>
    /// 鑾峰彇缇佺粖鍔犳垚
    /// </summary>
    public bool OnCheckSynergyAdd(List<SoliderData> soliderDatas)
    {
        bool flag = false;
        float val = 0;
        float addVal = PlayerMgr.Instance.GetGlobalVal(1000008) / 1000f;
        // SoliderData
        int key;
        Dictionary<int, List<SoliderData>> itemDataDiss = new Dictionary<int, List<SoliderData>>();
        foreach (var item in soliderDatas)
        {
            if (!item.Ref.synergy)
            {
                continue;
            }
            key = item.Ref.id;
            if (!itemDataDiss.ContainsKey(key))
            {
                itemDataDiss[key] = new List<SoliderData>();
            }
            itemDataDiss[key].Add(item);
        }
        // List<int> ids = new List<int>();
        foreach (var items in itemDataDiss.Values)
        {
            // ids.Clear();
            // foreach (var item in items)
            // {
            //     if (ids.IndexOf(item.Ref.id) == -1)
            //     {
            //         ids.Add(item.Ref.id);
            //     }
            // }
            // if (ids.Count < 2)
            // {
            //     continue;
            // }
            val = (items.Count - 1) * addVal;
            foreach (var item in items)
            {
                item.synergyVal = val;
            }
            flag = true;
        }
        return flag;
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnRemoveSolider(Solider val)
    {
        this.RemoveSolider?.Invoke(val);
    }
    public void OnUpdataSolider(Solider val, SkillRef skillRef)
    {

        this.UpdataSoliderBySkill?.Invoke(val, skillRef);
    }
    public void OnUpdataSolider(Solider val)
    {
        this.UpdataSolider?.Invoke(val);
    }
    /// <summary>
    /// 鏄惁鑳藉崌绾?    /// </summary>
    public List<Solider> GetUpSoliders(List<Solider> roles)
    {
        List<Solider> roles2 = new List<Solider>();
        foreach (var item in roles)
        {
            if (item.State == EFightRoleState.Die)
            {
                continue;
            }
            if (this.CanUpSolider(item.ItemData.Ref))
            {
                roles2.Add(item);
                break;
            }
        }
        return roles2;
    }
    /// <summary>
    /// 婊¤冻鏉′欢
    /// </summary>
    public List<Solider> GetOtherSoliders(List<Solider> roles, CardRef Ref)
    {
        List<Solider> roles2 = new List<Solider>();
        foreach (var item in roles)
        {
            if (item.State == EFightRoleState.Die)
            {
                continue;
            }
            if (TouchBallMgr.Instance.CanUseCard(Ref, item))
            {
                roles2.Add(item);
                break;
            }
        }
        return roles2;
    }

    /// <summary>
    /// 
    /// </summary>
    private void SaveSoliderLvs()
    {
        string list = "";
        foreach (var item in this.data.itemDatas.Values)
        {
            list += item.currRef.soliderType.ToString() + ":" + item.currRef.level.ToString() + ",";
        }
        this.vo.SoliderLvList = list;
    }
    /// <summary>
    /// 鏄惁鑳藉崌绾?    /// </summary>
    public bool CanUpSolider(SoliderRef soliderRef)
    {
        // this.nextRef = SoliderMgr.Instance.GetNextSoliderRefByType(this.type, currRef.level + 1);
        if (this.GetNextSoliderRefByType(soliderRef.soliderType, soliderRef.level + 1) == null)
        {
            return false;
        }
        return true;
    }
    /// <summary>
    /// 鏄惁瑙ｉ攣
    /// </summary>
    public bool IsUnlock(SoliderRef currRef)
    {
        int lv = this.GetSoliderLvByType(currRef.soliderType);

        // if (currRef.level > 1)
        // {
        //     return true;
        // }
        // if (currRef.baseLevel <= this.data.homeBaseRef.level)
        // {
        //     return true;
        // }
        return lv != 0;
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnUnlockSolider(SoliderRef currRef)
    // {
    //     this.data.soliderLvs[currRef.soliderType] = 1;
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnUpSolider(MainSoliderItemData itemData)
    {
        // int type = val.itemData.currRef.soliderType;
        // this.data.soliderLvs[type] = val.itemData.nextRef.level;

        itemData.SetRef(itemData.nextRef);
        this.SaveSoliderLvs();
        // val.itemData.currRef = val.itemData.nextRef;
        // val.itemData.nextRef = this.GetNextSoliderRefByType(type);
        this.UpSolider?.Invoke(itemData);
        this.ChangeRed?.Invoke();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnShowSoliderInfo(MainSoliderItemData itemData)
    {
        this.ShowSoliderInfo?.Invoke(itemData);

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSoliderByRef(SoliderRef val)
    {
        this.ChangeSoliderByRef?.Invoke(val);

    }
    /// <summary>
    /// 妫€娴嬭В閿?    /// </summary>
    public void OnCheckUnlocks()
    {
        List<SoliderRef> newRefs = new List<SoliderRef>();
        foreach (var itemData in this.data.itemDatas.Values)
        {
            if (!itemData.IsUnlock())
            {
                if (this.IsSoliderRed(itemData))//鑷姩瑙ｉ攣
                {
                    PlayerMgr.Instance.UpdataMoney(-itemData.coinNum);
                    PropMgr.Instance.OnChangeItemNum(itemData.itemId, -itemData.fragmentNum);

                    itemData.SetRef(itemData.nextRef);
                    this.SaveSoliderLvs();
                    // return true;
                    Debug.Log("自动解锁:" + itemData.currRef.name);
                    newRefs.Add(itemData.currRef);
                }

            }
        }
        if (newRefs.Count > 0)
        {
            // 鏈夎В閿佸叺绉嶆椂锛屾樉绀洪伄缃╋紙涓嶆樉绀烘枃瀛楋級锛岄伩鍏嶅鍔卞姩鐢诲叧闂埌瑙ｉ攣寮圭獥鏄剧ず涔嬮棿鐨勬搷浣滈棿闅?            FullScreenLoadingOverlay.Show("", blockRaycasts: true);
            PanelOpen.MainUnlockSolider(newRefs);
            // this.ShowUnlockSolider?.Invoke(newRefs);
        }
    }

    /// <summary>
    /// 鑾峰彇鍔犳垚鍊?    /// </summary>
    public float GetRelationValue(int type, int type2)
    {
        // 鍏佽涓嶅瓨鍦ㄥ厠鍒跺叧绯伙細鎵句笉鍒板垯鎸夆€滄棤鍏嬪埗鈥濆鐞?        // FightValMgr 浣跨敤鐨勬槸 (1 + relationValue)锛屽洜姝ゆ棤鍏嬪埗搴旇杩斿洖 0
        if (type == 0 || type2 == 0) return 0f;
        if (this.relationOverridesByType != null
            && this.relationOverridesByType.TryGetValue(type, out var overrideMap)
            && overrideMap != null
            && overrideMap.TryGetValue(type2, out var overrideValue))
        {
            return overrideValue;
        }

        if (this.relationGroupByType == null || this.relationRulesByGroup == null) return 0f;
        if (!this.relationGroupByType.TryGetValue(type, out var atkGroupId)) return 0f;
        if (!this.relationGroupByType.TryGetValue(type2, out var defGroupId)) return 0f;
        if (!this.relationRulesByGroup.TryGetValue(atkGroupId, out var groupMap) || groupMap == null)
        {
            return 0f;
        }
        if (!groupMap.TryGetValue(defGroupId, out var v))
        {
            return 0f;
        }
        return v;
    }

    public bool TryGetRelationDisplayInfoByUnitType(int unitType, out int groupId, out string displayName)
    {
        groupId = 0;
        displayName = string.Empty;
        if (unitType <= 0 || this.relationGroupByType == null)
        {
            return false;
        }
        if (!this.relationGroupByType.TryGetValue(unitType, out groupId))
        {
            return false;
        }

        if (this.relationGroupDisplayNameById != null)
        {
            this.relationGroupDisplayNameById.TryGetValue(groupId, out displayName);
        }
        if (string.IsNullOrEmpty(displayName))
        {
            displayName = "分组" + groupId;
        }
        return true;
    }

    public bool TryGetRelationGroupIdByUnitType(int unitType, out int groupId)
    {
        groupId = 0;
        if (unitType <= 0 || this.relationGroupByType == null)
        {
            return false;
        }

        return this.relationGroupByType.TryGetValue(unitType, out groupId);
    }

    public string GetRelationDisplayNameByUnitType(int unitType)
    {
        return this.TryGetRelationDisplayInfoByUnitType(unitType, out _, out string displayName)
            ? displayName
            : string.Empty;
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnUpHomeBase(MainHomeBaseItem val)
    // {
    //     this.vo.HomeBaseLv = val.itemData.nextRef.level;
    //     // this.data.homeBaseRef = val.itemData.currRef = val.itemData.nextRef;
    //     val.itemData.SetRef(val.itemData.nextRef);
    //     // val.itemData.nextRef = this.GetHomeBaseRefByLv(val.itemData.currRef.level + 1);
    //     // this.UpHomeBase?.Invoke(val);


    //     List<SoliderRef> unlockSoliderRefs = new List<SoliderRef>();
    //     int lv = this.vo.HomeBaseLv;
    //     foreach (var key in this.data.itemDatas.Values)
    //     {
    //         if (key.currRef.level == 0 && key.currRef.baseLevel == lv)
    //         {
    //             unlockSoliderRefs.Add(key.currRef);
    //         }
    //     }

    //     if (unlockSoliderRefs.Count == 0)
    //     {
    //         return;
    //     }
    //     MainSoliderItemData itemData;
    //     foreach (var item in unlockSoliderRefs)
    //     {
    //         itemData = this.data.itemDatas[item.soliderType];
    //         itemData.SetRef(itemData.nextRef);
    //         // itemData.currRef = SoliderMgr.Instance.GetCurrSoliderRefByType(itemData.type);
    //         // itemData.nextRef = SoliderMgr.Instance.GetNextSoliderRefByType(itemData.type);
    //     }
    //     this.SetSoliderLvs();
    //     this.ShowUnlockSolider.Invoke(unlockSoliderRefs);
    //     this.ChangeRed?.Invoke();

    // }
    /// <summary>
    /// 
    /// </summary>
    // public SoliderRef GetNextUnlockSolider()
    // {
    //     int lv = this.vo.HomeBaseLv;
    //     SoliderRef currRef = null;
    //     foreach (var key in this.data.itemDatas.Values)
    //     {
    //         if (key.currRef.level == 0 && key.currRef.baseLevel > lv)
    //         {
    //             currRef = key.currRef;
    //             break;
    //         }
    //     }
    //     return currRef;
    // }
    /// <summary>
    /// 
    /// </summary>
    public bool IsRed()
    {
        // if (this.IsHomeBaseRed(this.data.homeBaseData))
        // {
        //     return true;
        // }
        foreach (var itemData in this.data.itemDatas.Values)
        {
            if (this.IsSoliderRed(itemData))
            {
                return true;
            }
        }

        return false;
    }
    // public bool IsHomeBaseRed(MainHomeBaseData val)
    // {
    //     if (val.nextRef == null)
    //     {
    //         return false;
    //     }
    //     int money = val.currRef.coinNum;
    //     return PlayerMgr.Instance.HasMoney(money, false);
    // }
    public bool IsSoliderRed(MainSoliderItemData val)
    {
        // if (val.currRef.level == 0)
        // {
        //     return false;
        // }
        // if (val.nextRef == null)
        // {
        //     return false;
        // }

        // if (!CanUpSolider(val.currRef))
        // {
        //     return false;
        // }
        // int money = val.currRef.coinNum;
        return val.IsCanUpgrade();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeRed()
    {
        this.ChangeRed?.Invoke();
    }
}


