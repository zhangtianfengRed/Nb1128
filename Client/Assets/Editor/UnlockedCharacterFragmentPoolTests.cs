using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class UnlockedCharacterFragmentPoolTests
{
    [Test]
    public void Pool_ContainsOnlyUnlockedCharacterFragmentItemIds_DeduplicatedAndSorted()
    {
        var unlockedUnit = CreateItem(type: 1001, itemId: 7102, level: 3);
        var unlockedHero = CreateItem(type: 1014, itemId: 7101, level: 1);
        var duplicateFragment = CreateItem(type: 9999, itemId: 7101, level: 2);
        var lockedCharacter = CreateItem(type: 1015, itemId: 7103, level: 0);
        var invalidFragment = CreateItem(type: 1016, itemId: 0, level: 1);

        int[] result = PlayerMgr.BuildUnlockedCharacterFragmentIdArray(
            new List<MainSoliderItemData>
            {
                unlockedUnit,
                null,
                lockedCharacter,
                invalidFragment,
                duplicateFragment,
                unlockedHero,
            });

        Assert.That(result, Is.EqualTo(new[] { 7101, 7102 }));
        Assert.That(System.Array.IndexOf(result, unlockedUnit.type), Is.EqualTo(-1),
            "The reward pool must contain fragment item ids, never ordinary unit type ids.");
        Assert.That(System.Array.IndexOf(result, lockedCharacter.itemId), Is.EqualTo(-1));
    }

    [Test]
    public void Pool_WhenNoCharacterIsUnlocked_IsEmptyWithoutFallback()
    {
        int[] result = PlayerMgr.BuildUnlockedCharacterFragmentIdArray(
            new[]
            {
                CreateItem(type: 1014, itemId: 7201, level: 0),
                CreateItem(type: 1015, itemId: 7202, level: 0),
            });

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void BattlePool_IncludesOnlyUnlockedCharactersAndThreeLockedExceptions()
    {
        int[] result = PlayerMgr.BuildBattleEligibleCharacterFragmentIdArray(new[]
        {
            CreateItem(type: 1001, itemId: 7001, level: 1),
            CreateItem(type: 1018, itemId: 7018, level: 0),
            CreateItem(type: 1022, itemId: 7022, level: 0),
            CreateItem(type: 1023, itemId: 7023, level: 0),
            CreateItem(type: 1024, itemId: 7024, level: 0),
        });

        Assert.That(result, Is.EqualTo(new[] { 7001, 7018, 7022, 7023 }));
        Assert.That(PlayerMgr.BuildUnlockedCharacterFragmentIdArray(new[]
        {
            CreateItem(type: 1018, itemId: 7018, level: 0),
        }), Is.Empty, "Generic shop/package pool must not inherit the battle-only exception.");
    }

    [Test]
    public void RandomFragmentEntrypoints_DoNotContainLegacyFullPoolFallbacks()
    {
        string sourceRoot = Path.Combine(Application.dataPath, "Src", "Game", "Modules");
        string propSource = File.ReadAllText(Path.Combine(sourceRoot, "Player", "PropMgr.cs"));
        string shopSource = File.ReadAllText(Path.Combine(sourceRoot, "Shop", "ShopMgr.cs"));
        string fightSource = File.ReadAllText(Path.Combine(sourceRoot, "Fight", "Statistics", "FightStatisticsMgr.cs"));

        Assert.That(propSource, Does.Not.Contain("foreach (var soliderRef in this.soliderRefs.Values)"));
        Assert.That(shopSource, Does.Not.Contain("private int GetRandomFragmentId()"));
        Assert.That(fightSource, Does.Not.Contain("typeAndLvDic.Keys.ToArray()"));

        const string poolApi = "GetUnlockedCharacterFragmentIdArray()";
        Assert.That(propSource, Does.Contain(poolApi));
        Assert.That(shopSource, Does.Contain(poolApi));
        Assert.That(fightSource, Does.Contain("GetBattleEligibleCharacterFragmentIdArray()"));
        Assert.That(fightSource, Does.Not.Contain(poolApi));
    }

    [Test]
    public void WeChatXiaobingStartup_UsesSdkSupportedHeapAndDisablesReleaseOnlyPeaks()
    {
        string buildConfig = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Configs", "BuildToolConfig_WX_Xiaobing.asset"));
        string adapter = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Adapters", "WeChatPlatformBuilder.cs"));
        string mainSource = File.ReadAllText(Path.Combine(Application.dataPath, "Src", "Main.cs"));
        string mainScene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes", "Main.unity"));

        Assert.That(buildConfig, Does.Contain("wechatMemorySizeMb: 496"));
        Assert.That(adapter, Does.Contain("ProjectConf.MemorySize")
            .And.Contain("beforeMemorySize")
            .And.Contain("memorySizeProp.intValue = beforeMemorySize.Value"));
        Assert.That(mainScene, Does.Contain("gameDebug: 0")
            .And.Contain("enableUiDependencyPrewarmInBackground: 0")
            .And.Contain("enableUiLoadPrewarmInBackground: 0"));
        Assert.That(mainSource, Does.Contain("this.gameDebug && Debug.isDebugBuild")
            .And.Contain("if (enableUiDependencyPrewarmInBackground)")
            .And.Contain("enableUiLoadPrewarmInBackground = false"));
    }

    [Test]
    public void ShopFirstInitialization_SetsDatesBeforeSingleRefresh_AndExpectedEmptyPoolsStaySilent()
    {
        string shopSource = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Shop", "ShopMgr.cs"));

        Assert.That(shopSource, Does.Contain("this.vo.LastRefreshDate = DateTime.Now.Date.ToString(\"yyyy-MM-dd\");")
            .And.Contain("this.vo.DailyRewardDate = DateTime.Now.Date.ToString(\"yyyy-MM-dd\");"));
        Assert.That(shopSource, Does.Contain("IsExpectedUnavailableShopItem(shopRef)"));
        Assert.That(shopSource, Does.Contain("WarnUnexpectedUnavailableShopItem(shopRef, \"全量刷新\")")
            .And.Contain("WarnUnexpectedUnavailableDailyRewardItem(rewardRef, \"每日奖励全量刷新\")")
            .And.Contain("IsExpectedUnavailableDailyRewardItem(rewardRef)"),
            "Full Shop/DailyReward refresh must silence only initialized empty pools and warn on abnormal state.");
        Assert.That(shopSource, Does.Not.Contain("碎片池为空 shopId=")
            .And.Not.Contain("每日英雄碎片未生成")
            .And.Not.Contain("每日随机已拥有英雄碎片未生成")
            .And.Not.Contain("随机角色碎片生成失败：PlayerMgr 未初始化")
            .And.Not.Contain("每日英雄碎片生成失败：PlayerMgr 未初始化")
            .And.Not.Contain("每日随机英雄碎片生成失败：PlayerMgr 未初始化"),
            "Generation helpers must not duplicate warnings owned by the refresh/backfill caller.");
        Assert.That(shopSource, Does.Not.Contain("GetRandomFragmentId()"),
            "Empty pools must remain empty and must not fall back to all configured characters.");
    }

    [Test]
    public void ShopDailyRefreshDecision_CoversFirstDaySameDayCrossDayAndInvalidDate()
    {
        var today = new DateTime(2026, 8, 31);
        Assert.That(ShopMgr.ResolveDailyRefreshDecision("", today), Is.EqualTo(ShopDailyRefreshDecision.Initialize));
        Assert.That(ShopMgr.ResolveDailyRefreshDecision("2026-08-31", today), Is.EqualTo(ShopDailyRefreshDecision.None));
        Assert.That(ShopMgr.ResolveDailyRefreshDecision("2026-08-30", today), Is.EqualTo(ShopDailyRefreshDecision.Refresh));
        Assert.That(ShopMgr.ResolveDailyRefreshDecision("bad-date", today), Is.EqualTo(ShopDailyRefreshDecision.Refresh));
        Assert.That(ShopMgr.ResolveDailyRefreshDecision("2026-09-01", today), Is.EqualTo(ShopDailyRefreshDecision.None),
            "Preserve the existing behavior for a future stored date instead of repeatedly refreshing on clock rollback.");
    }

    [Test]
    public void WeChatConfigRestoreContract_DetectsAnyMismatchedPersistedValue()
    {
        Type builderType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("BuildTool.Adapters.WeChatPlatformBuilder", throwOnError: false))
            .FirstOrDefault(type => type != null);
        Assert.That(builderType, Is.Not.Null);

        MethodInfo method = builderType.GetMethod("RestoredValuesMatch", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);

        object[] restored =
        {
            "/old-dst", "/old-dst",
            "old-appid", "old-appid",
            false, false,
            768, 768,
            "old-cdn", "old-cdn",
            "old-stream", "old-stream",
        };
        Assert.That((bool)method.Invoke(null, restored), Is.True);

        restored[6] = 496;
        Assert.That((bool)method.Invoke(null, restored), Is.False,
            "A stale heap override must fail restore verification and therefore fail the build.");
    }

    [Test]
    public void DefaultRoster_ConfigIsExactlyEight_AndSpecialUnitsNeedFiveFragments()
    {
        string path = Path.Combine(Application.dataPath, "Resources", "Ref", "tb_unit_ref.json");
        JArray rows = (JArray)JObject.Parse(File.ReadAllText(path))["datas"];
        int[] defaults = rows
            .Where(x => (int)x["quality"] == 1 && (int)x["level"] == 0
                && (int)x["isHero"] == 0 && (int)x["baseLevel"] == -1)
            .Select(x => (int)x["soliderType"]).OrderBy(x => x).ToArray();
        Assert.That(defaults, Is.EqualTo(new[] { 1001, 1002, 1003, 1004, 1017, 1019, 1020, 1021 }));

        foreach (int type in new[] { 1018, 1022, 1023 })
        {
            JToken row = rows.First(x => (int)x["quality"] == 1 && (int)x["level"] == 0
                && (int)x["soliderType"] == type);
            Assert.That((int)row["fragmentNum"], Is.EqualTo(5));
            Assert.That((int)row["coinNum"], Is.EqualTo(0));
            Assert.That((int)row["baseLevel"], Is.EqualTo(0));
        }

        string itemDataSource = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Main", "Tab", "Solider", "VO", "MainSoliderItemData.cs"));
        string soliderMgrSource = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Fight", "Scene", "Living", "Solider", "SoliderMgr.cs"));
        Assert.That(itemDataSource, Does.Contain("HasItem(this.itemId, this.fragmentNum)"),
            "At four fragments the configured five-fragment threshold must remain false.");
        Assert.That(soliderMgrSource, Does.Contain("OnChangeItemNum(itemData.itemId, -itemData.fragmentNum)"),
            "The fifth fragment must be consumed by the existing automatic unlock path.");
        string guideSource = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Guide", "GuideMgr.cs"));
        Assert.That(soliderMgrSource, Does.Contain("levelZeroRef.baseLevel != -1"));
        Assert.That(soliderMgrSource, Does.Contain("if (savedLevels.ContainsKey(pair.Key)) continue;"),
            "Existing save entries must win over the automatic default merge.");
        Assert.That(soliderMgrSource, Does.Contain("foreach (var pair in savedLevels)")
            .And.Contain("GetSoliderRefByTypeQualityLv(pair.Key, 1, pair.Value)"),
            "Saved levels must be applied verbatim after merging missing defaults.");
        Assert.That(soliderMgrSource, Does.Not.Contain("IsTutorialCompletedGuideId")
            .And.Not.Contain("GrantTutorialCompletionDefaultRoster")
            .And.Not.Contain("GetBattleCandidateSoliderTypes"));
        Assert.That(guideSource, Does.Not.Contain("GrantTutorialCompletionDefaultRoster")
            .And.Not.Contain("ShouldUseTransientDefaultBattleRoster"));
        string enemySource = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Fight", "VO", "EnemyData.cs"));
        Assert.That(enemySource, Does.Contain("GetCandidateSoliderTypes()")
            .And.Not.Contain("GetBattleCandidateSoliderTypes()")
            .And.Not.Contain("GetBattleCandidateSoliderLevel(type)"));
    }

    [Test]
    public void HeroPageRemainingOrder_IsSpecialThenRankThenStableFallback()
    {
        var items = new List<MainSoliderItemData>
        {
            CreateItem(1099, 7099, 0, order: 10),
            CreateItem(1023, 7023, 0),
            CreateItem(1005, 7005, 0),
            CreateItem(1022, 7022, 0),
            CreateItem(1018, 7018, 0),
            CreateItem(1006, 7006, 0),
            CreateItem(1098, 7098, 0, order: 20),
        };
        MainSoliderView.SortRemainingItemsForHeroPage(items,
            new Dictionary<int, int> { [7006] = 3, [7005] = 2 });

        Assert.That(items.Select(x => x.type).ToArray(),
            Is.EqualTo(new[] { 1018, 1022, 1023, 1005, 1006, 1098, 1099 }));
    }

    [Test]
    public void MilestonePassReward_RemainsAnExplicitDirectGrantException()
    {
        string fightPath = Path.Combine(
            Application.dataPath,
            "Src", "Game", "Modules", "Fight", "Statistics", "FightStatisticsMgr.cs");
        string source = File.ReadAllText(fightPath);

        Assert.That(source, Does.Contain("levelRef.passRewardItemId"));
        Assert.That(source, Does.Contain("levelRef.passRewardNum"));
        Assert.That(source, Does.Not.Contain("IsUnlockedCharacterFragment(itemId)"));
    }

    private static MainSoliderItemData CreateItem(int type, int itemId, int level, int order = 0)
    {
        return new MainSoliderItemData
        {
            type = type,
            itemId = itemId,
            level = level,
            currRef = new SoliderRef { level = level, soliderType = type, itemId = itemId, order = order },
        };
    }

}
