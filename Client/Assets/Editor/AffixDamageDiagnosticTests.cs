using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Random = UnityEngine.Random;

// Isolated modifier hotpath: no managers initialized, no save data or battle events dispatched.
public sealed class AffixDamageDiagnosticTests
{
    private delegate void ApplyDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurt);
    private AffixMgr manager;
    private FightAffixRuntimeData runtime;
    private ApplyDamage apply;
    private GameObject attackerObject, targetObject;
    private BaseLiving attacker, target;
    private bool previousLogging;
    private Random.State previousRandom;


    [SetUp]
    public void SetUp()
    {
        previousLogging = BattleLogger.IsEnabled;
        previousRandom = Random.state;
        manager = new AffixMgr();
        runtime = (FightAffixRuntimeData)typeof(AffixMgr).GetField("runtime", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
        apply = (ApplyDamage)Delegate.CreateDelegate(typeof(ApplyDamage), manager,
            typeof(AffixMgr).GetMethod("ApplyRuntimeDamageModifiers", BindingFlags.Instance | BindingFlags.NonPublic));
        attackerObject = new GameObject("DamageDiagnosticTest_Attacker");
        targetObject = new GameObject("DamageDiagnosticTest_Target");
        attackerObject.SetActive(false);
        targetObject.SetActive(false);
        attacker = attackerObject.AddComponent<BaseLiving>();
        target = targetObject.AddComponent<BaseLiving>();
        attacker.id = 1;
        target.id = 2;
        attacker.livingData = new LivingData();
        target.livingData = new LivingData();
    }

    [TearDown]
    public void TearDown()
    {
        BattleLogger.IsEnabled = previousLogging;
        Random.state = previousRandom;
        UnityEngine.Object.DestroyImmediate(attackerObject);
        UnityEngine.Object.DestroyImmediate(targetObject);
    }

    private static AffixAppliedModifier Mod(EAffixEffectType type, float value, float second = 0f)
    {
        return new AffixAppliedModifier { affixId = 123, effectType = type, value1 = value, value2 = second };
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LoggingSwitchPreservesDamageAndRandomSequence(bool hero)
    {
        target.livingData.isHero = hero;
        runtime.modifiersByUnitId[1] = new List<AffixAppliedModifier>
        {
            Mod(EAffixEffectType.AddDamagePercent, .1f),
            Mod(EAffixEffectType.AddDamageRandomPercent, .4f, .2f),
            null,
            Mod(EAffixEffectType.AddDamageToHeroPercent, .3f),
            Mod(EAffixEffectType.AddDamageToNonHeroPercent, .5f),
            Mod(EAffixEffectType.AddDamageRandomPercent, -.1f, .1f)
        };
        runtime.modifiersByUnitId[2] = new List<AffixAppliedModifier> { Mod(EAffixEffectType.ReduceNonHeroDamageTakenPercent, .2f) };
        Random.InitState(58319);
        var initial = Random.state;
        float expectedAdd = .1f;
        expectedAdd += Random.Range(.2f, .4f);
        expectedAdd += hero ? .3f : .5f;
        expectedAdd += Random.Range(-.1f, .1f);
        var expectedState = Random.state;
        // Match production's two float field writes, not a single extended-precision expression.
        var expectedHurt = new HurtData { hurtVal = 100f };
        expectedHurt.hurtVal *= 1f + expectedAdd;
        expectedHurt.hurtVal *= Mathf.Max(0f, 1f - .2f);
        HurtData loggingDisabledResult = null;
        foreach (bool enabled in new[] { false, true })
        {
            Random.state = initial;
            BattleLogger.IsEnabled = enabled;
            var hurt = new HurtData { hurtVal = 100f, formulaParams = new DamageFormulaParams() };
            apply(attacker, target, ref hurt);
            Assert.That(hurt.hurtVal, Is.EqualTo(expectedHurt.hurtVal).Within(.00002f));
            Assert.That(hurt.formulaParams.addMul, Is.EqualTo(expectedAdd).Within(.0000002f));
            Assert.That(hurt.formulaParams.reduceMul, Is.EqualTo(.2f).Within(.0000002f));
            Assert.AreEqual(expectedState, Random.state, "Diagnostic toggle must not alter RNG calls or order.");
            if (!enabled)
            {
                loggingDisabledResult = hurt;
                Assert.IsNull(hurt.formulaParams.persistentAffixMulTrace);
            }
            else
            {
                Assert.AreEqual(loggingDisabledResult.hurtVal, hurt.hurtVal, "Logging must preserve exact computed damage.");
                Assert.AreEqual(loggingDisabledResult.formulaParams.addMul, hurt.formulaParams.addMul);
                Assert.AreEqual(loggingDisabledResult.formulaParams.reduceMul, hurt.formulaParams.reduceMul);
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EnabledTraceRetainsExactFormattingAndDestination(bool withFormula)
    {
        runtime.modifiersByUnitId[1] = new List<AffixAppliedModifier> { Mod(EAffixEffectType.AddDamagePercent, .1f) };
        runtime.modifiersByUnitId[2] = new List<AffixAppliedModifier> { Mod(EAffixEffectType.ReduceNonHeroDamageTakenPercent, .2f) };
        BattleLogger.IsEnabled = true;
        var hurt = new HurtData { hurtVal = 100f, battleLogCause = "existing", formulaParams = withFormula ? new DamageFormulaParams() : null };
        apply(attacker, target, ref hurt);
        string expected = "攻击方·持久词缀增伤参与项:\n  · 词缀[123](id=123) 造成伤害%+" + .1f.ToString("F3") +
            "\n\n防守方·持久词缀减伤参与项:\n  · 词缀[123](id=123) 非英雄攻击减免%+" + .2f.ToString("F3");
        Assert.AreEqual(withFormula ? expected : "existing\n" + expected,
            withFormula ? hurt.formulaParams.persistentAffixMulTrace : hurt.battleLogCause);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DisabledTraceAllocatesNoManagedBytesInIsolatedHotpath(bool withModifiers)
    {
        var counterMethod = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", Type.EmptyTypes);
        if (counterMethod == null) Assert.Ignore("This runtime has no per-thread allocation counter; use Profiler instead.");
        var allocated = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), counterMethod);
        // Some Unity Mono versions expose this API but always return zero. Validate it with
        // strongly retained, observable objects before interpreting any hotpath measurements.
        var retainedBuilders = new StringBuilder[2000];
        allocated();
        long positiveStart = allocated();
        for (int i = 0; i < retainedBuilders.Length; i++)
            retainedBuilders[i] = new StringBuilder(128);
        long oldBuilderFloor = allocated() - positiveStart;
        int retainedCapacity = 0;
        foreach (var builder in retainedBuilders) retainedCapacity += builder.Capacity;
        GC.KeepAlive(retainedBuilders);
        Assert.AreEqual(256000, retainedCapacity, "Positive-control allocations must remain observable.");
        if (oldBuilderFloor <= 0)
            Assert.Ignore("Per-thread allocation counter failed retained-object positive control (" + oldBuilderFloor +
                " bytes). Allocation result is NOT MEASURED; Unity Profiler GC.Alloc verification remains required.");
        if (withModifiers)
        {
            runtime.modifiersByUnitId[1] = new List<AffixAppliedModifier>
            {
                Mod(EAffixEffectType.AddDamagePercent, .1f),
                Mod(EAffixEffectType.AddDamageRandomPercent, .1f, .2f),
                Mod(EAffixEffectType.AddDamageToNonHeroPercent, .2f)
            };
            runtime.modifiersByUnitId[2] = new List<AffixAppliedModifier> { Mod(EAffixEffectType.ReduceNonHeroDamageTakenPercent, .1f) };
        }
        BattleLogger.IsEnabled = false;
        var hurt = new HurtData { formulaParams = new DamageFormulaParams() };
        for (int i = 0; i < 100; i++) { hurt.hurtVal = 100f; apply(attacker, target, ref hurt); }
        allocated();
        long start = allocated();
        for (int i = 0; i < 1000; i++) { hurt.hurtVal = 100f; apply(attacker, target, ref hurt); }
        long disabledBytes = allocated() - start;
        // Positive control above is the conservative old-path floor (two builders per call).
        TestContext.WriteLine("1000 calls: disabled=" + disabledBytes + " bytes; old two-builder floor=" + oldBuilderFloor + " bytes");
        Assert.AreEqual(0L, disabledBytes, "Only this isolated modifier method is measured, not the whole attack.");
        Assert.Greater(oldBuilderFloor, disabledBytes);
    }
}

public sealed class SquadStarAttributeTests
{
    [TestCase(1001, 1, false, 1, 6)]
    [TestCase(1001, 2, false, 1, 6)]
    [TestCase(1001, 3, false, 6, 1)]
    [TestCase(1002, 2, false, 6, 1)]
    [TestCase(1002, 3, false, 6, 1)]
    [TestCase(1011, 2, true, 1, 6)]
    [TestCase(1011, 3, true, 1, 6)]
    public void StarConsolidationUsesTroopAndRank(int type, int quality, bool isHero, int multiplier, int capacity)
    {
        var reference = new SoliderRef { soliderType = type, quality = quality, isHero = isHero, att = 20, hp = 50, frequency = 2400, maxNum = 6 };
        var unit = new SoliderData();
        unit.SetRef(reference);
        Assert.That(unit.att, Is.EqualTo(20 * multiplier));
        Assert.That(unit.hp, Is.EqualTo(50 * multiplier));
        Assert.That(unit.currAttSpeed, Is.EqualTo(2.4f).Within(.001f));
        Assert.That(unit.maxNum, Is.EqualTo(capacity));
        Assert.That(unit.IsFinalStar, Is.EqualTo(!isHero && quality == 3));

        var tile = new FightBgItemData();
        tile.Init();
        tile.SetRef(reference);
        tile.AddRoleData(unit);
        Assert.That(tile.maxNum, Is.EqualTo(capacity));
        Assert.That(tile.IsFull(), Is.EqualTo(capacity == 1));

        unit.UpdataAttribute();
        Assert.That(unit.att, Is.EqualTo(20 * multiplier));
        Assert.That(unit.hp, Is.EqualTo(50 * multiplier));
    }

    [Test]
    public void FinalStarCatalogCoversAllTwentyNormalSoldiers()
    {
        int[] types = { 1001, 1002, 1003, 1004, 1005, 1006, 1007, 1008, 1009, 1010,
            1017, 1018, 1019, 1020, 1021, 1022, 1023, 1024, 1025, 1026 };
        Assert.That(FinalStarSkillCatalog.All.Length, Is.EqualTo(types.Length));
        foreach (int type in types)
        {
            FinalStarSkillSpec skill = FinalStarSkillCatalog.Get(type);
            Assert.That(skill, Is.Not.Null, $"Soldier type {type}");
            Assert.That(skill.Cooldown, Is.GreaterThan(0f));
            Assert.That(skill.Description, Is.Not.Empty);
        }
    }
}
