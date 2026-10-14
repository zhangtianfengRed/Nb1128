using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Deployment now belongs to the explicit Edit Team screen, never the detail overlay.
public class CardDetailReplacementTests
{
    private sealed class MemorySoliderVO : SoliderVO
    {
        public int saves;
        public override void saveData() { saves++; }
    }

    private static SoliderMgr Manager()
    {
        var manager = new SoliderMgr { vo = new MemorySoliderVO(), data = new SoliderCenterData() };
        manager.data.Init();
        for (int i = 1; i <= 10; i++) manager.data.itemDatas[i] = new MainSoliderItemData
        {
            type = i, currRef = new SoliderRef { level = i == 10 ? 0 : 1 }, level = i == 10 ? 0 : 1
        };
        manager.vo.CandidateSoliderTypeList = "1,2,3,4,5,6,7,8";
        return manager;
    }

    [Test]
    public void EditTeamDraftChangesOnlyClickedSlotUntilConfirmed()
    {
        var manager = Manager();
        manager.BeginCandidateSoliderEdit();
        int savesBeforeEdit = ((MemorySoliderVO)manager.vo).saves;
        Assert.IsTrue(manager.TryReplaceCandidateSoliderDraft(3, 9));
        CollectionAssert.AreEqual(new[] {1,2,3,9,5,6,7,8}, manager.GetCandidateSoliderTypesForDisplay());
        Assert.AreEqual("1,2,3,4,5,6,7,8", manager.vo.CandidateSoliderTypeList);
        Assert.AreEqual(savesBeforeEdit, ((MemorySoliderVO)manager.vo).saves);
        manager.EndCandidateSoliderEdit(true);
        Assert.IsFalse(manager.IsCandidateSoliderEditing);
        Assert.AreEqual("1,2,3,9,5,6,7,8", manager.vo.CandidateSoliderTypeList);
        Assert.Greater(((MemorySoliderVO)manager.vo).saves, savesBeforeEdit);
    }

    [Test]
    public void EditTeamCancelDiscardsDraftWithoutSaving()
    {
        var manager = Manager();
        manager.BeginCandidateSoliderEdit();
        int savesBeforeEdit = ((MemorySoliderVO)manager.vo).saves;
        Assert.IsTrue(manager.TryReplaceCandidateSoliderDraft(3, 9));
        manager.EndCandidateSoliderEdit(false);
        Assert.IsFalse(manager.IsCandidateSoliderEditing);
        Assert.AreEqual("1,2,3,4,5,6,7,8", manager.vo.CandidateSoliderTypeList);
        Assert.AreEqual(savesBeforeEdit, ((MemorySoliderVO)manager.vo).saves);
        CollectionAssert.AreEqual(new[] {1,2,3,4,5,6,7,8}, manager.GetCandidateSoliderTypesForDisplay());
    }

    [Test]
    public void EditTeamRejectsLockedDuplicateInvalidAndOutOfSessionChanges()
    {
        var manager = Manager();
        Assert.IsFalse(manager.TryReplaceCandidateSoliderDraft(0, 9));
        manager.BeginCandidateSoliderEdit();
        Assert.IsFalse(manager.TryReplaceCandidateSoliderDraft(0, 10));
        Assert.IsFalse(manager.TryReplaceCandidateSoliderDraft(0, 2));
        Assert.IsFalse(manager.TryReplaceCandidateSoliderDraft(8, 9));
        Assert.IsFalse(manager.TryReplaceCandidateSoliderDraft(-1, 9));
        Assert.IsFalse(manager.TryReplaceCandidateSoliderDraft(0, 999));
        CollectionAssert.AreEqual(new[] {1,2,3,4,5,6,7,8}, manager.GetCandidateSoliderTypesForDisplay());
        manager.EndCandidateSoliderEdit(false);
    }

    [Test]
    public void HeroPageHasExplicitEditTeamButtonAndNoLegacyDetailDeployment()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/AddressablesContent/Prefab/Main/Unit/MainSoliderUI.prefab");
        Assert.NotNull(prefab);
        Assert.NotNull(prefab.transform.Find("Bg/SelectedDeckFrame/SelectedDeckContent"));
        Assert.NotNull(prefab.transform.Find("Bg/SelectedDeckFrame/xiny_btn2")?.GetComponent<Button>());
        var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        Assert.NotNull(typeof(MainSoliderView).GetMethod("BindEditDeckButton", flags));
        Assert.IsNull(typeof(MainSoliderView).GetMethod("BeginReplacementFromDetail", flags));
        Assert.IsNull(typeof(MainSoliderInfoView).GetMethod("EnsureReplaceButton", flags));
        Assert.IsNull(typeof(SoliderInfoOpenArgs).GetField("requestReplacement", flags));
        Assert.NotNull(typeof(PanelOpen).GetMethod("ChangeSolider"));
        Assert.IsTrue(System.Enum.IsDefined(typeof(PanelId), "ChangeSolider"));
    }

    [Test]
    public void EditTeamPrefabContainsDeckPoolAndExplicitConfirmCancelControls()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/AddressablesContent/Prefab/Main/Unit/changeSoliderUI.prefab");
        Assert.NotNull(prefab);
        Assert.NotNull(prefab.transform.Find("Bg/SelectedDeckFrame/SelectedDeckContent"));
        Assert.NotNull(prefab.transform.Find("SoliderBox/Viewport/Content"));
        GameObject instance = Object.Instantiate(prefab);
        try
        {
            // The shipped back control is an Image; BindButtons adds its Button at runtime.
            var view = instance.GetComponent<ChangeSoliderView>() ?? instance.AddComponent<ChangeSoliderView>();
            var bind = typeof(ChangeSoliderView).GetMethod("BindButtons", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(bind);
            bind.Invoke(view, null);
            foreach (string name in new[] { "btn_sure", "btn_back" })
            {
                var node = instance.transform.Find("bottom/" + name);
                Assert.NotNull(node, name);
                var button = node.GetComponent<Button>();
                Assert.NotNull(button, name + " must be interactive after binding");
                Assert.IsTrue(button.enabled && button.interactable, name);
                Assert.NotNull(button.targetGraphic, name);
                Assert.IsTrue(button.targetGraphic.raycastTarget, name);
            }
            // Rebinding must not accumulate extra components.
            bind.Invoke(view, null);
            Assert.AreEqual(1, instance.transform.Find("bottom/btn_back").GetComponents<Button>().Length);
        }
        finally { Object.DestroyImmediate(instance); }
    }
}
