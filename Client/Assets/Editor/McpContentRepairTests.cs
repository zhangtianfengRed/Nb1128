using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class McpContentRepairTests
{
    private static JObject Row(string table, int id)
    {
        var rows = (JArray)JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Ref", table + ".json")))["datas"];
        return rows.Cast<JObject>().Single(row => (int)row["id"] == id);
    }

    [Test]
    public void Tutorial_StartBattle_UsesWarriorsWording()
    {
        Assert.That((string)Row("tb_guide_ref", 100050)["des"], Is.EqualTo("战士们，开始战斗吧"));
    }

    [TestCase(40030, 4, 201500030)]
    [TestCase(30025, 2, 200401005)]
    public void AuthorizedAffixes_AreTenPercent_AndStayOnTheirUnits(int affixId, int effectType, int unitId)
    {
        var affix = Row("tb_affix_ref", affixId);
        Assert.That((int)affix["effectType"], Is.EqualTo(effectType));
        Assert.That((int)affix["effectPara1"], Is.EqualTo(100));
        Assert.That((float)affix["effectPara1"] / 1000f, Is.EqualTo(0.1f).Within(0.000001f));
        Assert.That((string)affix["desc"], Does.Contain("10%"));
        Assert.That((int)Row("tb_unit_ref", unitId)["unlockAffixId"], Is.EqualTo(affixId));
    }

    [Test]
    public void ZeroSoundId_IsSilentBeforeInitialization_AndDoesNotEmitPlayback()
    {
        var manager = new SoundMgr();
        bool played = false;
        manager.PlayAudio += _ => played = true;
        Assert.That(manager.GetRefById(0), Is.Null);
        manager.Play(0);
        manager.PrewarmSoundId(0);
        Assert.That(played, Is.False);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void UnknownPositiveSoundId_StillReportsConfigurationError()
    {
        var manager = new SoundMgr();
        typeof(SoundMgr).GetField("soundDic", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(manager, new Dictionary<int, SoundRef>());
        LogAssert.Expect(LogType.Warning, "[SoundMgr] 未找到 SoundRef：id=987654");
        Assert.That(manager.GetRefById(987654), Is.Null);
        Assert.That(manager.GetRefById(987654), Is.Null, "Repeat lookups must remain log-once.");
        LogAssert.NoUnexpectedReceived();
    }

    [TestCase(1, "button")]
    [TestCase(10005, "die1")]
    public void RequiredAudio_ResolvesToImportedAndAddressableShortClip(int id, string name)
    {
        var sound = Row("tb_sound_ref", id);
        string path = "Assets/AddressablesContent/Audio/Sound/" + name + ".mp3";
        Assert.That((string)sound["path"], Is.EqualTo("Sound/" + name));
        Assert.That((string)sound["superposition"], Is.EqualTo("false"), "Mass deaths/clicks must not layer the same short clip.");
        Assert.That((float)sound["speed"], Is.GreaterThan(0));
        Assert.That((float)sound["volume"], Is.InRange(0f, 1f));
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        Assert.That(clip, Is.Not.Null);
        Assert.That(clip.length, Is.GreaterThan(0).And.LessThan(3));
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.forceToMono, Is.True);
        var entry = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
        Assert.That(entry, Is.Not.Null);
        Assert.That(entry.address, Is.EqualTo((string)sound["path"]));
        Assert.That(entry.labels.Contains("audio_all"), Is.True);
        Assert.That(entry.labels.Contains("cdn_all"), Is.True);
    }

    [Test]
    public void Sidebar_DefaultBranding_ReusesApprovedOriginalSprite_WithoutDuplicatingOverlay()
    {
        var loaded = typeof(AdBuildRuntimeConfig).GetField("loaded", BindingFlags.Static | BindingFlags.NonPublic);
        var data = typeof(AdBuildRuntimeConfig).GetField("data", BindingFlags.Static | BindingFlags.NonPublic);
        object oldLoaded = loaded.GetValue(null), oldData = data.GetValue(null);
        GameObject instance = null;
        try
        {
            data.SetValue(null, JsonUtility.FromJson("{\"app_id\":\"ttfb158da8640f364b07\"}", data.FieldType));
            loaded.SetValue(null, true);
            instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefab/Com/UI/DouyinSidebarTaskUI.prefab"));
            var branding = instance.GetComponent<NaoSidebarBranding>();
            var onEnable = typeof(NaoSidebarBranding).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
            onEnable.Invoke(branding, null);
            var guide = instance.transform.Find("guideImage");
            var overlay = guide.Find("TongjingBranding");
            Assert.That(overlay, Is.Not.Null);
            var icon = overlay.Find("Icon").GetComponent<UnityEngine.UI.Image>();
            Assert.That(AssetDatabase.GetAssetPath(icon.sprite), Is.EqualTo("Assets/Resources1/GUI/Loading/Title 6.png"));
            Assert.That(icon.preserveAspect, Is.True);
            Assert.That(icon.raycastTarget, Is.False);
            Assert.That(overlay.Find("CoverOldIcon").GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.False);
            instance.SetActive(false);
            instance.SetActive(true);
            onEnable.Invoke(branding, null);
            Assert.That(guide.childCount, Is.EqualTo(1));
            Assert.That(guide.Find("NaoBranding"), Is.Null);
        }
        finally
        {
            if (instance != null) Object.DestroyImmediate(instance);
            loaded.SetValue(null, oldLoaded);
            data.SetValue(null, oldData);
        }
    }
}
