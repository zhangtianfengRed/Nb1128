using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class UnlockCelebrationPresentationTests
{
    [TestCase("celebration_unlock_burst.png", 240, 239)]
    [TestCase("celebration_unlock_banner.png", 240, 91)]
    public void CelebrationSprite_IsRgbaPngWithTransparencyAndSpriteImport(
        string fileName, int width, int height)
    {
        string path = Path.Combine(Application.dataPath, "AddressablesContent", "GUI", "Icon", "Profile", fileName);
        byte[] bytes = File.ReadAllBytes(path);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.That(texture.LoadImage(bytes), Is.True);
        Assert.That(texture.width, Is.EqualTo(width));
        Assert.That(texture.height, Is.EqualTo(height));
        Color32[] pixels = texture.GetPixels32();
        byte minAlpha = 255;
        byte maxAlpha = 0;
        foreach (Color32 pixel in pixels)
        {
            if (pixel.a < minAlpha) minAlpha = pixel.a;
            if (pixel.a > maxAlpha) maxAlpha = pixel.a;
        }
        Object.DestroyImmediate(texture);
        Assert.That(minAlpha, Is.EqualTo(0));
        Assert.That(maxAlpha, Is.EqualTo(255));

        string meta = File.ReadAllText(path + ".meta");
        Assert.That(meta, Does.Contain("enableMipMap: 0")
            .And.Contain("spriteMode: 1")
            .And.Contain("alphaIsTransparency: 1")
            .And.Contain("textureType: 8"));
    }

    [Test]
    public void Prefab_ReusesExistingCelebrationNodesAndNewSprites()
    {
        string prefab = File.ReadAllText(Path.Combine(Application.dataPath,
            "AddressablesContent", "Prefab", "Main", "Unit", "MainUnlockSoliderUI.prefab"))
            .Replace("\r\n", "\n");
        Assert.That(prefab, Does.Contain("m_Name: Image_Title")
            .And.Contain("guid: 69f4f8d7d9704b5ead79a9a65b2563b3")
            .And.Contain("m_Name: Image_Rotate")
            .And.Contain("guid: db637070ae6644c6b712314de0c406fe")
            .And.Contain("m_Name: RoleBox")
            .And.Contain("m_Name: ConfirmBtn")
            .And.Contain("m_Color: {r: 0.18, g: 0.2, b: 0.25, a: 1}"));
        Assert.That(prefab, Does.Not.Contain("m_Color: {r: 0.18, g: 0.2, b: 0.25, a: 0.94}"),
            "The root celebration background must be opaque so the main UI cannot show through.");
        int boxName = prefab.IndexOf("m_Name: Box", System.StringComparison.Ordinal);
        int boxChildren = prefab.IndexOf("m_Children:", boxName, System.StringComparison.Ordinal);
        int effectOrder = prefab.IndexOf("{fileID: 5978315070016600413}", boxChildren, System.StringComparison.Ordinal);
        int roleOrder = prefab.IndexOf("{fileID: 4277327577613356355}", boxChildren, System.StringComparison.Ordinal);
        int descriptionOrder = prefab.IndexOf("{fileID: 5978315070720026945}", boxChildren, System.StringComparison.Ordinal);
        Assert.That(effectOrder, Is.GreaterThan(boxChildren).And.LessThan(roleOrder));
        Assert.That(roleOrder, Is.LessThan(descriptionOrder));

        int rootName = prefab.IndexOf("m_Name: MainUnlockSoliderUI", System.StringComparison.Ordinal);
        int rootChildren = prefab.IndexOf("m_Children:", rootName, System.StringComparison.Ordinal);
        int rootBackground = prefab.IndexOf("{fileID: 5978315069831543040}", rootChildren, System.StringComparison.Ordinal);
        int rootBox = prefab.IndexOf("{fileID: 2628155446005150359}", rootChildren, System.StringComparison.Ordinal);
        int rootConfirm = prefab.IndexOf("{fileID: 2318463757256544078}", rootChildren, System.StringComparison.Ordinal);
        Assert.That(rootBackground, Is.GreaterThan(rootChildren).And.LessThan(rootBox),
            "The opaque background must remain below celebration content.");
        Assert.That(rootConfirm, Is.GreaterThan(rootBox),
            "Root order must remain opaque background -> content -> transparent full-screen confirmation target.");
        Assert.That(prefab, Does.Contain("m_AnchorMin: {x: 0, y: 0}\n  m_AnchorMax: {x: 1, y: 1}\n  m_AnchoredPosition: {x: 0, y: 0}\n  m_SizeDelta: {x: 0, y: 0}")
            .And.Contain("m_Color: {r: 1, g: 1, b: 1, a: 0}\n  m_RaycastTarget: 1")
            .And.Contain("m_Name: Image_Title")
            .And.Contain("m_AnchoredPosition: {x: 0, y: 525.12}")
            .And.Contain("m_AnchoredPosition: {x: 0, y: -304.88}")
            .And.Contain("m_AnchoredPosition: {x: 0, y: 70}")
            .And.Contain("m_AnchoredPosition: {x: 0, y: -380}"));

        // 1080x2336, CanvasScaler matches width against a 1080x1920 reference, so vertical UI units equal pixels.
        // Box top is +374.88: title center=900, burst visual center~=59.79, role center=70, text center=-380.
        const float titleBottom = 900f - 243f * 0.5f;
        const float burstTop = 70f - 10.20993f + 275f * 2.35f * 0.5f;
        const float burstBottom = 70f - 10.20993f - 275f * 2.35f * 0.5f;
        const float descriptionTop = -380f + 154.6f * 0.5f;
        Assert.That(titleBottom - burstTop, Is.GreaterThanOrEqualTo(390f),
            "Banner must have a clear gap above the gold burst at 1080x2336.");
        Assert.That(burstBottom - descriptionTop, Is.GreaterThanOrEqualTo(38f),
            "Name/prompt must stay below the gold burst at 1080x2336.");

        // Long-weapon representative: soliderType 1012 Blue_guanyu01 -> SpineAnima scale 1.5,
        // body y=-0.22, SkeletonData scale .01, setup bounds y=-33.23 height=169.4, RoleBox scale 300.
        const float guanyuSetupTop = 70f + ((-33.23f + 169.4f) * 0.01f * 1.5f - 0.22f) * 300f;
        Assert.That(titleBottom - guanyuSetupTop, Is.GreaterThanOrEqualTo(160f),
            "Banner must clear a tall long-weapon role independently of the smaller burst bounds.");

        int areaName = prefab.IndexOf("m_Name: Area", System.StringComparison.Ordinal);
        int whiteBackgroundName = prefab.IndexOf("m_Name: Bg", boxName, System.StringComparison.Ordinal);
        Assert.That(prefab.IndexOf("m_IsActive: 0", areaName, System.StringComparison.Ordinal),
            Is.InRange(areaName, areaName + 250), "The old visible confirmation-button content must stay hidden.");
        Assert.That(prefab.IndexOf("m_IsActive: 0", whiteBackgroundName, System.StringComparison.Ordinal),
            Is.InRange(whiteBackgroundName, whiteBackgroundName + 250), "The old bottom white popup frame must stay hidden.");
    }

    [Test]
    public void UnlockSequenceAndSettlementQueue_RemainIntact()
    {
        string sourceRoot = Path.Combine(Application.dataPath, "Src", "Game", "Modules");
        string view = File.ReadAllText(Path.Combine(sourceRoot, "Main", "Tab", "Solider",
            "UnlockSolider", "MainUnlockSoliderView.cs"));
        string solider = File.ReadAllText(Path.Combine(sourceRoot, "Fight", "Scene", "Living",
            "Solider", "SoliderMgr.cs"));
        string panel = File.ReadAllText(Path.Combine(sourceRoot, "Main", "Tab", "Solider",
            "UnlockSolider", "MainUnlockSoliderPanel.cs"));
        Assert.That(view, Does.Contain("if (this.list.Count > 0)")
            .And.Contain("new List<SoliderRef>(input)")
            .And.Contain("if (this.isAdvancing || this.finalCloseSent) return;")
            .And.Contain("token != this.roleLoadToken")
            .And.Contain("this.InitData();")
            .And.Contain("AllClosed?.Invoke()")
            .And.Contain("FightSettlementPopupQueue.NotifyUnlockSoliderClosed()")
            .And.Contain("this.PlayCelebrationEnter(obj.transform, token)")
            .And.Contain("this.transform.Find(\"ConfirmBtn\")")
            .And.Contain("this.upBtn.interactable = false")
            .And.Contain("GetComponentsInChildren<SkeletonAnimation>(true)")
            .And.Contain("GetComponentsInChildren<SkeletonGraphic>(true)")
            .And.Contain("SetAnimation(0, \"idle\", true)")
            .And.Contain("rect.anchorMin = Vector2.zero;")
            .And.Contain("rect.anchorMax = Vector2.one;")
            .And.Contain("rect.anchoredPosition = new Vector2(0f, -10f);")
            .And.Contain("titleTxt.text = \"恭喜解锁\""));
        Assert.That(view, Does.Not.Contain("this.box.Find(\"ConfirmBtn\")"));
        Assert.That(solider, Does.Contain("PanelOpen.MainUnlockSolider(newRefs)"));
        Assert.That(panel, Does.Contain("generation != this._showGeneration || !this.isShow")
            .And.Contain("this.FailPendingShow(generation)")
            .And.Contain("canceledWhileLoading")
            .And.Contain("FightSettlementPopupQueue.NotifyUnlockSoliderClosed()"));
        int handoffBranch = panel.IndexOf("if (this.view != null && showParam != null)", System.StringComparison.Ordinal);
        int pendingClear = panel.IndexOf("this._pendingShowParam = null;", handoffBranch, System.StringComparison.Ordinal);
        int viewShow = panel.IndexOf("this.view.Show(showParam);", handoffBranch, System.StringComparison.Ordinal);
        Assert.That(handoffBranch, Is.GreaterThanOrEqualTo(0));
        Assert.That(pendingClear, Is.GreaterThan(handoffBranch).And.LessThan(viewShow),
            "Pending load state must be cleared before synchronous View.Show; an empty list closes immediately.");
        Assert.That(view, Does.Contain("if (this.list.Count > 0)")
            .And.Contain("this.CloseSequenceOnce();"),
            "Empty input must use the same guarded final-close sequence without a second panel cancellation notify.");
    }
}
