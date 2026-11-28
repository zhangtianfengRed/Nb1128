using System;
using System.Collections.Generic;
using System.Reflection;

public class RefMgr : Singleton<RefMgr>
{
    // public RefMgr()
    // {
    // Debug.Log("单例RefMgr");
    // }
    private Dictionary<string, object> refDics = new Dictionary<string, object>();
#if UNITY_EDITOR
    // Domain Reload may be disabled: reload unit presentation config on each Play entry.
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetUnitRefsForEditorPlay()
    {
        Instance.refDics.Remove("tb_unit_ref");
    }
#endif

    private Dictionary<int, T> GetRef<T>(string str)
    {
        if (this.refDics.ContainsKey(str))
        {
            return this.refDics[str] as Dictionary<int, T>;
        }
        Dictionary<int, T> refDic = new Dictionary<int, T>();
        string url = "Ref/" + str;
        Refs<T> refs = JsonMgr.Instance.ReadJsonData<Refs<T>>(url);
        if (refs == null || refs.datas == null)
        {
            this.refDics.Add(str, refDic);
            return this.refDics[str] as Dictionary<int, T>;
        }
        T[] datas = refs.datas;
        foreach (var item in datas)
        {
            int id = (item as BaseRef).id;
            refDic.Add(id, item);
        }
        this.refDics.Add(str, (refDic));
        return this.refDics[str] as Dictionary<int, T>;
    }


    /// <summary>
    /// 根据属性名称获取属性值
    /// </summary>
    /// <param name="entity">实体</param>
    /// <param name="propertyName">属性名称</param>
    /// <returns></returns>
    public object GetPropertyValue<T>(T entity, string propertyName)
    {
        object result = null;
        Type entityType = typeof(T);
        try
        {
            PropertyInfo proInfo = entityType.GetProperty(propertyName);
            result = proInfo.GetValue(entity);
        }
        catch (Exception)
        {
        }
        return result;
    }

    public Dictionary<int, GuideRef> GetGuideRefs()
    {
        return this.GetRef<GuideRef>("tb_guide_ref") as Dictionary<int, GuideRef>;
    }
    public Dictionary<int, EventRef> GetEventRefs()
    {
        return this.GetRef<EventRef>("tb_event_ref") as Dictionary<int, EventRef>;
    }
    // public Dictionary<int, FishRef> GetFishRefs()
    // {
    //     return this.GetRef<FishRef>("tb_fish_ref") as Dictionary<int, FishRef>;
    // }
    public Dictionary<int, FishOpenRef> GetFishOpenRefs()
    {
        return this.GetRef<FishOpenRef>("tb_fishopen_ref") as Dictionary<int, FishOpenRef>;
    }
    // public Dictionary<int, ResearchbuildingRef> GetResearchbuildingRefs()
    // {
    //     return this.GetRef<ResearchbuildingRef>("tb_researchbuilding_ref") as Dictionary<int, ResearchbuildingRef>;
    // }
    // public Dictionary<int, VisitorbuildingRef> GetVisitorbuildingRefs()
    // {
    //     return this.GetRef<VisitorbuildingRef>("tb_visitorbuilding_ref") as Dictionary<int, VisitorbuildingRef>;
    // }
    // public Dictionary<int, SouvenirbuildingRef> GetSouvenirbuildingRefs()
    // {
    //     return this.GetRef<SouvenirbuildingRef>("tb_souvenirbuilding_ref") as Dictionary<int, SouvenirbuildingRef>;
    // }
    // public Dictionary<int, SightbuildingRef> GetSightbuildingRefs()
    // {
    //     return this.GetRef<SightbuildingRef>("tb_sightbuilding_ref") as Dictionary<int, SightbuildingRef>;
    // }
    // public Dictionary<int, FishtryRef> GetFishtryRefs()
    // {
    //     return this.GetRef<FishtryRef>("tb_fishtry_ref") as Dictionary<int, FishtryRef>;
    // }
    public Dictionary<int, TaskRef> GetTaskRefs()
    {
        return this.GetRef<TaskRef>("tb_task_ref") as Dictionary<int, TaskRef>;
    }

    // public Dictionary<int, TreasureRef> GetTreasureRefs()
    // {
    //     return this.GetRef<TreasureRef>("tb_treasure_ref") as Dictionary<int, TreasureRef>;
    // }
    // public Dictionary<int, PriceRef> GetPriceRefs()
    // {
    //     return this.GetRef<PriceRef>("tb_price_ref") as Dictionary<int, PriceRef>;
    // }
    // public Dictionary<int, StoryRef> GetStoryRefs()
    // {
    //     return this.GetRef<StoryRef>("tb_story_ref") as Dictionary<int, StoryRef>;
    // }
    // public Dictionary<int, ZawuRef> GetZawuRefs()
    // {
    //     return this.GetRef<ZawuRef>("tb_zawu_ref") as Dictionary<int, ZawuRef>;
    // }
    // public Dictionary<int, FishLevelRef> GetFishLevelRefs()
    // {
    //     return this.GetRef<FishLevelRef>("tb_fishlevel_ref") as Dictionary<int, FishLevelRef>;
    // }
    // public Dictionary<int, WorkerRef> GetWorkerRefs()
    // {
    //     return this.GetRef<WorkerRef>("tb_worker_ref") as Dictionary<int, WorkerRef>;
    // }
    // public Dictionary<int, LiftRef> GetLiftRefs()
    // {
    //     return this.GetRef<LiftRef>("tb_lift_ref") as Dictionary<int, LiftRef>;
    // }
    // public Dictionary<int, FishresearchRef> GetFishresearchRefs()
    // {
    //     return this.GetRef<FishresearchRef>("tb_fishresearch_ref") as Dictionary<int, FishresearchRef>;
    // }
    // public Dictionary<int, SightRef> GetSightRefs()
    // {
    //     return this.GetRef<SightRef>("tb_sight_ref") as Dictionary<int, SightRef>;
    // }
    // public Dictionary<int, TouristRef> GetTouristRefs()
    // {
    //     return this.GetRef<TouristRef>("tb_tourist_ref") as Dictionary<int, TouristRef>;
    // }
    public Dictionary<int, SoundRef> GetSoundRefs()
    {
        return this.GetRef<SoundRef>("tb_sound_ref") as Dictionary<int, SoundRef>;
    }
    // public Dictionary<int, RubbishRef> GetRubbishRefs()
    // {
    //     return this.GetRef<RubbishRef>("tb_rubbish_ref") as Dictionary<int, RubbishRef>;
    // }
    public Dictionary<int, MonsterRef> GetMonsterRefs()
    {
        return this.GetRef<MonsterRef>("tb_monster_ref") as Dictionary<int, MonsterRef>;
    }
    public Dictionary<int, LevelRef> GetLevelRefs()
    {
        return this.GetRef<LevelRef>("tb_level_ref") as Dictionary<int, LevelRef>;
    }
    public Dictionary<int, StrategyRef> GetStrategyRefs()
    {
        return this.GetRef<StrategyRef>("tb_Strategy_ref") as Dictionary<int, StrategyRef>;
    }
    public Dictionary<int, EquipRef> GetEquipRefs()
    {
        return this.GetRef<EquipRef>("tb_equip_ref") as Dictionary<int, EquipRef>;
    }
    public Dictionary<int, EquipValueRef> GetEquipValueRefs()
    {
        return this.GetRef<EquipValueRef>("tb_equipvalue_ref") as Dictionary<int, EquipValueRef>;
    }
    public Dictionary<int, ProbabilityRef> GetProbabilityRefs()
    {
        return this.GetRef<ProbabilityRef>("tb_probability_ref") as Dictionary<int, ProbabilityRef>;
    }
    public Dictionary<int, ProlevelRef> GetProlevelRefs()
    {
        return this.GetRef<ProlevelRef>("tb_prolevel_ref") as Dictionary<int, ProlevelRef>;
    }
    public Dictionary<int, GradeRef> GetGradeRefs()
    {
        return this.GetRef<GradeRef>("tb_grade_ref") as Dictionary<int, GradeRef>;
    }
    public Dictionary<int, MonsterSetRef> GetMonsterSetRefs()
    {
        return this.GetRef<MonsterSetRef>("tb_monsterset_ref") as Dictionary<int, MonsterSetRef>;
    }
    public Dictionary<int, HeroRef> GetHeroRefs()
    {
        return this.GetRef<HeroRef>("tb_hero_ref");
    }
    public Dictionary<int, BoxRef> GetBoxRefs()
    {
        return this.GetRef<BoxRef>("tb_box_ref") as Dictionary<int, BoxRef>;
    }
    public Dictionary<int, WeaponRef> GetWeaponRefs()
    {
        return this.GetRef<WeaponRef>("tb_weapon_ref") as Dictionary<int, WeaponRef>;
    }
    public Dictionary<int, FrontWeaponRef> GetFrontWeapons()
    {
        return this.GetRef<FrontWeaponRef>("tb_frontweapon_ref");
    }
    public Dictionary<int, ChoiceRef> GetChoiceRefs()
    {
        return this.GetRef<ChoiceRef>("tb_choice_ref");
    }
    public Dictionary<int, CardRef> GetCardRefs()
    {
        return this.GetRef<CardRef>("tb_card_ref");
    }
    public Dictionary<int, SkillRef> GetSkillRefs()
    {
        return this.GetRef<SkillRef>("tb_skill_ref");
    }
    public Dictionary<int, DropRef> GetDropRefs()
    {
        return this.GetRef<DropRef>("tb_drop_ref");
    }
    public Dictionary<int, ItemRef> GetItemRefs()
    {
        return this.GetRef<ItemRef>("tb_item_ref");
    }
    public Dictionary<int, BuffRef> GetBuffRefs()
    {
        return this.GetRef<BuffRef>("tb_buff_ref");
    }
    public Dictionary<int, DrumBuffPoolRef> GetDrumBuffPoolRefs()
    {
        return this.GetRef<DrumBuffPoolRef>("tb_drum_buffpool_ref");
    }
    public Dictionary<int, IncreaseRef> GetIncreases()
    {
        return this.GetRef<IncreaseRef>("tb_increase_ref");
    }
    public Dictionary<int, CubeRef> GetCubeRefs()
    {
        return this.GetRef<CubeRef>("tb_cube_ref");
    }
    public Dictionary<int, ChoiceTimesRef> GetChoiceTimesRefs()
    {
        return this.GetRef<ChoiceTimesRef>("tb_choicetimes_ref");
    }
    public Dictionary<int, GlobalRef> GetGlobalRefs()
    {
        return this.GetRef<GlobalRef>("tb_global_ref");
    }
    /// <summary>
    /// 难度循环配置表：每行=一个循环档位（按 id 升序做循环）。
    /// </summary>
    public Dictionary<int, DifficultyWaveStepRef> GetDifficultyWaveStepRefs()
    {
        return this.GetRef<DifficultyWaveStepRef>("tb_difficulty_wave_step_ref");
    }
    public Dictionary<int, SoliderRef> GetSoliderRefs()
    {
        return this.GetRef<SoliderRef>("tb_unit_ref");
    }
    public Dictionary<int, CardRef> GetBuildingRefs()
    {
        return this.GetRef<CardRef>("tb_card_ref");
    }
    public Dictionary<int, ChoiceNumsRef> GetChoiceNumsRefs()
    {
        return this.GetRef<ChoiceNumsRef>("tb_choicenums_ref");
    }

    /// <summary>
    /// RoundSkill：回合技能选择配置表。
    /// </summary>
    public Dictionary<int, RoundSkillRef> GetRoundSkillRefs()
    {
        return this.GetRef<RoundSkillRef>("tb_round_skill_ref");
    }
    public Dictionary<int, RelationTypeGroupRef> GetRelationTypeGroupRefs()
    {
        return this.GetRef<RelationTypeGroupRef>("tb_relationTypeGroup_ref");
    }
    public Dictionary<int, RelationGroupRuleRef> GetRelationGroupRuleRefs()
    {
        return this.GetRef<RelationGroupRuleRef>("tb_relationGroupRule_ref");
    }
    public Dictionary<int, RelationTypeOverrideRef> GetRelationTypeOverrideRefs()
    {
        return this.GetRef<RelationTypeOverrideRef>("tb_relationTypeOverride_ref");
    }
    public Dictionary<int, NameRef> GetNameRefs()
    {
        return this.GetRef<NameRef>("tb_name_ref");
    }
    public Dictionary<int, ShopRef> GetShopRefs()
    {
        return this.GetRef<ShopRef>("tb_shop_ref");
    }
    public Dictionary<int, DailyRewardRef> GetDailyRewardRefs()
    {
        return this.GetRef<DailyRewardRef>("tb_dailyreward_ref");
    }
    public Dictionary<int, AffixRef> GetAffixRefs()
    {
        return this.GetRef<AffixRef>("tb_affix_ref");
    }

}