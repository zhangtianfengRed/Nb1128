using System;
using System.Globalization;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.TestTools;

public sealed class DingfengHiddenGMTests
{
    private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
    private object originalData;
    private object originalLoaded;
    private FieldInfo data;
    private FieldInfo loaded;

    [SetUp] public void SetUp()
    {
        data = typeof(AdBuildRuntimeConfig).GetField("data", PrivateStatic);
        loaded = typeof(AdBuildRuntimeConfig).GetField("loaded", PrivateStatic);
        originalData = data.GetValue(null);
        originalLoaded = loaded.GetValue(null);
    }
    [TearDown] public void TearDown()
    {
        data.SetValue(null, originalData);
        loaded.SetValue(null, originalLoaded);
    }
    private void Product(string id)
    {
        object config = Activator.CreateInstance(data.FieldType, true);
        data.FieldType.GetField("wechat_app_id").SetValue(config, id);
        data.SetValue(null, config);
        loaded.SetValue(null, true);
    }

    [TestCase("2026-01-01T15:59:59Z", "03913150")]
    [TestCase("2026-01-01T16:00:00Z", "87135531")]
    [TestCase("2024-02-28T16:00:00Z", "33715871")]
    [TestCase("2025-01-01T00:00:00Z", "01442283")]
    public void MatchesPublicWebVectors(string utc, string expected)
    {
        var now = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);
        Assert.That(DingfengGMAccess.Password(now), Is.EqualTo(expected));
        Assert.That(DingfengGMAccess.IsValid(expected, now), Is.True);
    }

    [TestCase(null)] [TestCase("")] [TestCase("3913150")] [TestCase("03913150 ")]
    [TestCase("０３９１３１５０")] [TestCase("a3913150")] [TestCase("00000000")]
    public void InvalidPasswordsAreRejected(string value)
    {
        Assert.That(DingfengGMAccess.IsValid(value, DateTimeOffset.Parse("2026-01-01T15:59:59Z")), Is.False);
    }

    [Test] public void YesterdayPasswordExpiresAtBeijingMidnight()
    {
        Assert.That(DingfengGMAccess.IsValid("03913150", DateTimeOffset.Parse("2026-01-01T16:00:00Z")), Is.False);
    }

    [TestCase("wx6fa25d2079a71097")] [TestCase("wx5cefe41aeab223dc")]
    [TestCase("wx4d6062397df765c0")] [TestCase("ttd651a0ec4837399007")]
    [TestCase("")]
    public void OtherProductsRetainExistingAccess(string id)
    {
        Product(id);
        Assert.That(DingfengGMAccess.IsCurrentProduct, Is.False);
        Assert.That(DingfengGMAccess.CanOpen, Is.True);
        Assert.That(DingfengGMAccess.OpenWithPassword("01442283", DateTimeOffset.Parse("2025-01-01T00:00:00Z")), Is.False);
    }

    [Test] public void AllDingfengPanelEntryOverloadsFailClosedWithoutPassword()
    {
        Product(AdBuildRuntimeConfig.DingfengAppId);
        Assert.That(DingfengGMAccess.CanOpen, Is.False);
        var manager = new PanelMgr();
        Assert.That(manager.ShowPanel<GMPanel>(PanelId.GM), Is.Null);
        Assert.That(manager.ShowPanel<GMPanel>(PanelId.GM, 1), Is.Null);
        Assert.That(manager.ShowPanel<GMPanel>(PanelId.GM, 1, 2), Is.Null);
        Assert.That(manager.ShowPanelAsync<GMPanel>(PanelId.GM, 1, 2).Result, Is.Null);
        Assert.That(manager.GetPanelList(), Is.Empty);
        var panel = new GMPanel();
        panel.Init(); panel.Show(); panel.Show(1); panel.Show(1, 2);
        Assert.That(panel.View, Is.Null);
        Assert.That(panel.IsShow, Is.False);
        Assert.That(DingfengGMAccess.OpenWithPassword("bad", DateTimeOffset.UtcNow), Is.False);
        Assert.That(DingfengGMAccess.CanOpen, Is.False);
    }

    [Test] public void FiveValidTapsTriggerOnce()
    {
        var sequence = new DingfengGMTapSequence();
        for (int i = 0; i < 4; i++) Assert.That(sequence.Tap(true, i * 0.3), Is.False);
        Assert.That(sequence.Tap(true, 1.2), Is.True);
        Assert.That(sequence.Tap(true, 1.5), Is.False);
    }

    [Test] public void OutsideTapTimeoutAndLifecycleResetBreakSequence()
    {
        var sequence = new DingfengGMTapSequence();
        for (int i = 0; i < 4; i++) sequence.Tap(true, i * 0.3);
        Assert.That(sequence.Tap(false, 1.2), Is.False);
        Assert.That(sequence.Tap(true, 1.4), Is.False);
        sequence.Reset();
        for (int i = 0; i < 4; i++) sequence.Tap(true, i * 0.3);
        Assert.That(sequence.Tap(true, 3.01), Is.False);
        sequence.Reset();
        Assert.That(sequence.Tap(true, 3.1), Is.False);
    }

    private static object Field(object owner, string name) => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    private static void Call(object owner, string name) => owner.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, null);

    [Test] public void ActualDialogBlocksOnlyWhileVisibleAndCanReopen()
    {
        Product(AdBuildRuntimeConfig.DingfengAppId);
        var owner = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefab/SetUp/SetUpUI.prefab"));
        try
        {
            var entry = DingfengGMEntry.Install(owner);
            Assert.That(DingfengGMEntry.Install(owner), Is.SameAs(entry));
            Assert.That(owner.GetComponentsInChildren<DingfengGMEntry>(true).Length, Is.EqualTo(1));
            Assert.That(owner.GetComponentsInChildren<GraphicRaycaster>().Length, Is.Zero);
            entry.SetSettingsVisible(true);
            Call(entry, "ShowDialog");
            var dialog = (GameObject)Field(entry, "dialog");
            Canvas canvas = dialog.GetComponent<Canvas>();
            Assert.That(canvas.isRootCanvas, Is.True);
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(canvas.sortingOrder, Is.EqualTo(32760));
            Assert.That(dialog.GetComponent<Image>().raycastTarget, Is.True);
            Assert.That(dialog.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            var box = dialog.transform.Find("Password panel");
            Assert.That(((RectTransform)box).sizeDelta, Is.EqualTo(new Vector2(780, 1040)));
            var one = box.Find("1").GetComponent<Button>();
            for (int i = 0; i < 12; i++) one.onClick.Invoke();
            Assert.That((string)Field(entry, "password"), Is.EqualTo("11111111"));
            box.Find("删除").GetComponent<Button>().onClick.Invoke();
            Assert.That((string)Field(entry, "password"), Is.EqualTo("1111111"));
            box.Find("确定").GetComponent<Button>().onClick.Invoke();
            Assert.That((string)Field(entry, "password"), Is.Empty);
            Assert.That((GameObject)Field(entry, "dialog"), Is.SameAs(dialog));
            Assert.That(((TextMeshProUGUI)Field(entry, "message")).text, Is.EqualTo("口令不正确，请重新输入"));
            box.Find("取消").GetComponent<Button>().onClick.Invoke();
            Assert.That((GameObject)Field(entry, "dialog"), Is.Null);
            Call(entry, "ShowDialog");
            var reopened = (GameObject)Field(entry, "dialog");
            Assert.That(reopened, Is.Not.Null);
            Assert.That((string)Field(entry, "password"), Is.Empty);
            Call(entry, "ShowDialog");
            Assert.That((GameObject)Field(entry, "dialog"), Is.SameAs(reopened));
            Assert.That(reopened.GetComponents<GraphicRaycaster>().Length, Is.EqualTo(1));
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); }
    }

    [UnityTest] public IEnumerator SettingsPrefabRaycastClicksOpenDialogAndHideResetsEntry()
    {
        Product(AdBuildRuntimeConfig.DingfengAppId);
        var canvasObject = new GameObject("Settings test canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var eventObject = new GameObject("Settings test events", typeof(EventSystem));
        var owner = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefab/SetUp/SetUpUI.prefab"), canvasObject.transform);
        var originalSettings = SetUpMgr.Instance.data;
        var view = owner.AddComponent<SetUpView>();
        try
        {
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            // CanvasScaler and the native canvas depth ordering need an editor
            // update/render before a real GraphicRaycaster can see this canvas.
            yield return null;
            Canvas.ForceUpdateCanvases();
            SetUpMgr.Instance.data = new SetUpData();
            // Execute actual Init/Show, including the duplicate bg inserted by
            // BaseMaskView and the production hotspot installation path.
            view.Init();
            view.Show();
            var entry = DingfengGMEntry.Install(owner);
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry.transform.parent.name, Is.EqualTo("Bg"));
            Assert.That(((RectTransform)entry.transform.parent).sizeDelta.x, Is.GreaterThan(990));
            Assert.That(owner.GetComponent<DingfengGMEntry>(), Is.Null, "No global observer on settings root");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Bounds hotspotBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(owner.transform, entry.transform);
            foreach (string path in new[] { "soundBox/soundBtn", "soundBox/vibrateBtn", "linkBox/versionTxt" })
            {
                Bounds control = RectTransformUtility.CalculateRelativeRectTransformBounds(owner.transform, owner.transform.Find(path));
                bool overlap = hotspotBounds.min.x < control.max.x && hotspotBounds.max.x > control.min.x && hotspotBounds.min.y < control.max.y && hotspotBounds.max.y > control.min.y;
                Assert.That(overlap, Is.False, "Hotspot overlaps " + path);
            }
            Bounds closeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(owner.transform, entry.transform.parent.parent.Find("closeBtn"));
            Assert.That(hotspotBounds.max.y, Is.LessThan(closeBounds.min.y));
            var point = RectTransformUtility.WorldToScreenPoint(null, entry.transform.TransformPoint(new Vector3(60, 60)));
            var pointer = new PointerEventData(eventObject.GetComponent<EventSystem>()) { position = point, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            canvasObject.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), "screen=" + Screen.width + "x" + Screen.height + " point=" + point + " depth=" + entry.GetComponent<Image>().depth + " culled=" + entry.GetComponent<Image>().canvasRenderer.cull + " graphics=" + SystemInfo.graphicsDeviceType);
            Assert.That(hits[0].gameObject, Is.SameAs(entry.gameObject), "Visible panel bottom-left must hit the actual Button");
            for (int i = 0; i < 4; i++) ExecuteEvents.Execute(entry.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(Field(entry, "dialog"), Is.Null);
            // A stray synthetic release must not clear four already completed clicks.
            ExecuteEvents.Execute(entry.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(entry.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(Field(entry, "dialog"), Is.Not.Null);
            view.Hide();
            Assert.That(Field(entry, "dialog"), Is.Null);
            for (int i = 0; i < 5; i++) entry.GetComponent<Button>().onClick.Invoke();
            Assert.That(Field(entry, "dialog"), Is.Null, "Closed settings cannot trigger entry");
            for (int cycle = 0; cycle < 3; cycle++)
            {
                view.Show();
                Assert.That(DingfengGMEntry.Install(owner), Is.SameAs(entry));
                for (int i = 0; i < 4; i++) entry.GetComponent<Button>().onClick.Invoke();
                Assert.That(Field(entry, "dialog"), Is.Null, "No accumulated listeners/taps across openings");
                view.Hide();
            }
        }
        finally { view.Hide(); SetUpMgr.Instance.data = originalSettings; UnityEngine.Object.DestroyImmediate(canvasObject); UnityEngine.Object.DestroyImmediate(eventObject); }
    }

    [TestCase("wx6fa25d2079a71097")] [TestCase("wx5cefe41aeab223dc")]
    public void SettingsHotspotIsNotInstalledForOtherProducts(string appId)
    {
        Product(appId);
        var owner = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefab/SetUp/SetUpUI.prefab"));
        try { Assert.That(DingfengGMEntry.Install(owner), Is.Null); Assert.That(owner.GetComponentsInChildren<DingfengGMEntry>(true), Is.Empty); }
        finally { UnityEngine.Object.DestroyImmediate(owner); }
    }

    [Test] public void DialogFontCoversEveryCharacter()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources1/Font_Zh/AlibabaPuHuiTi-3-85-Bold SDF.asset");
        Assert.That(font, Is.Not.Null);
        foreach (char c in "GM 入口请输入今日 8 位口令不正确，请重新输入删除确定取消0123456789*_")
            Assert.That(font.HasCharacter(c), Is.True, "Missing glyph: " + c);
    }

    private sealed class ThrowingGMPanel : GMPanel
    {
        public bool WasAuthorized;
        public override void Show()
        {
            WasAuthorized = DingfengGMAccess.CanOpen;
            throw new InvalidOperationException("test initialization failure");
        }
    }

    [Test] public void AuthorizationIsRevokedEvenWhenPanelOpeningThrows()
    {
        Product(AdBuildRuntimeConfig.DingfengAppId);
        var panels = PanelMgr.Instance.GetPanelList();
        bool existed = panels.TryGetValue(PanelId.GM, out BasePanel original);
        var fake = new ThrowingGMPanel();
        panels[PanelId.GM] = fake;
        try
        {
            Assert.Throws<InvalidOperationException>(() => DingfengGMAccess.OpenWithPassword("01442283", DateTimeOffset.Parse("2025-01-01T00:00:00Z")));
            Assert.That(fake.WasAuthorized, Is.True);
            Assert.That(DingfengGMAccess.CanOpen, Is.False);
        }
        finally { if (existed) panels[PanelId.GM] = original; else panels.Remove(PanelId.GM); }
    }
}
