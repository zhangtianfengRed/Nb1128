using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class NaoSidebarBrandingContractTests
{
    private const string PrefabPath = "Assets/Resources/Prefab/Com/UI/DouyinSidebarTaskUI.prefab";

    [Test]
    public void PlatformGate_FailsClosedOutsideDouyin()
    {
#if DOUYIN_MINIGAME && !WECHAT_MINIGAME && !WEIXINMINIGAME
        Assert.That(DouyinSDKMgr.IsSidebarPlatformEnabled, Is.True);
#else
        Assert.That(DouyinSDKMgr.IsSidebarPlatformEnabled, Is.False);
        // These return before touching a manager, PlayerPrefs, or a player singleton.
        PanelOpen.DouyinSidebarTask();
        var manager = new DouyinSDKMgr();
        Assert.That(manager.ShouldShowSidebarButton(), Is.False);
        Assert.That(manager.TryReceiveTaskReward(out int amount), Is.False);
        Assert.That(amount, Is.Zero);
        bool rejected = false;
        manager.NavigateToSidebar(onFailed: (code, message) => rejected = true);
        Assert.That(rejected, Is.True);
#endif
    }

    [Test]
    public void Prefab_ReferencesApprovedIconWithBoundedTextureMemory()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var branding = prefab.GetComponent<NaoSidebarBranding>();
        Assert.That(branding, Is.Not.Null);
        var sprite = (Sprite)new SerializedObject(branding).FindProperty("icon").objectReferenceValue;
        Assert.That(sprite, Is.Not.Null);
        string path = AssetDatabase.GetAssetPath(sprite);
        Assert.That(path, Is.EqualTo("Assets/Resources1/GUI/DouyinSidebar/NaoSidebarIcon.png"));
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.maxTextureSize, Is.EqualTo(256));
        Assert.That(importer.mipmapEnabled, Is.False);
        Assert.That(importer.isReadable, Is.False);
        var font = (TMP_FontAsset)new SerializedObject(branding).FindProperty("brandFont").objectReferenceValue;
        Assert.That(font, Is.Not.Null);
        Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
        Assert.That(font.HasCharacters(NaoSidebarBranding.GameName, out uint[] missing, true, false), Is.True,
            "Nao game name must not render as missing-glyph boxes");
        Assert.That(font.fallbackFontAssetTable, Has.Count.EqualTo(1));
        Assert.That(AssetDatabase.GetAssetPath(font.fallbackFontAssetTable[0]),
            Is.EqualTo("Assets/Resources1/Font_Zh/AlibabaPuHuiTi-3-85-Bold SDF.asset"));
        Assert.That(font.fallbackFontAssetTable[0].fallbackFontAssetTable.Contains(font), Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Branding_IsNaoOnly_AndCoversBothOldIconAndName(bool nao)
    {
        var type = typeof(AdBuildRuntimeConfig);
        var loaded = type.GetField("loaded", BindingFlags.Static | BindingFlags.NonPublic);
        var data = type.GetField("data", BindingFlags.Static | BindingFlags.NonPublic);
        object oldLoaded = loaded.GetValue(null), oldData = data.GetValue(null);
        GameObject instance = null;
        try
        {
            string appId = nao ? AdBuildRuntimeConfig.NaoAppId : "ttfb158da8640f364b07";
            data.SetValue(null, JsonUtility.FromJson("{\"app_id\":\"" + appId + "\"}", data.FieldType));
            loaded.SetValue(null, true);
            instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            var branding = instance.GetComponent<NaoSidebarBranding>();
            var onEnable = typeof(NaoSidebarBranding).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
            onEnable.Invoke(branding, null);
            var overlay = instance.transform.Find("guideImage/NaoBranding");
            bool expected = nao && DouyinSDKMgr.IsSidebarPlatformEnabled;
            Assert.That(overlay != null, Is.EqualTo(expected));
            if (!expected) return;
            var label = overlay.Find("GameName").GetComponent<TextMeshProUGUI>();
            Assert.That(label.text, Is.EqualTo("脑子跟不上"));
            Assert.That(label.font.HasCharacters(label.text, out uint[] missing, true, false), Is.True);
            Assert.That(instance.transform.Find("taskDesc").GetComponent<TextMeshProUGUI>().font, Is.SameAs(label.font));
            Assert.That(label.raycastTarget, Is.False);
            var icon = overlay.Find("Icon").GetComponent<Image>();
            Assert.That(icon.sprite, Is.Not.Null);
            Assert.That(icon.raycastTarget, Is.False);
            var cover = (RectTransform)overlay.Find("CoverOldBrand");
            Assert.That(cover.anchorMin.x * 1888, Is.LessThanOrEqualTo(110));
            Assert.That(cover.anchorMax.x * 1888, Is.GreaterThanOrEqualTo(440));
            Assert.That(cover.anchorMin.y * 833, Is.LessThanOrEqualTo(34));
            Assert.That(cover.anchorMax.y * 833, Is.GreaterThanOrEqualTo(380));
            instance.SetActive(false);
            instance.SetActive(true);
            onEnable.Invoke(branding, null);
            Assert.That(instance.transform.Find("guideImage").childCount, Is.EqualTo(1), "Reopen must not duplicate overlays");
        }
        finally
        {
            if (instance != null) Object.DestroyImmediate(instance);
            loaded.SetValue(null, oldLoaded);
            data.SetValue(null, oldData);
        }
    }
}
