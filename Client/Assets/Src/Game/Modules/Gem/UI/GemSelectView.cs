using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 背包宝石列表选择；预制体：Prefab/Gem/GemSelectUI。
/// </summary>
public class GemSelectView : BaseMaskView
{
    [SerializeField] private Transform gemListRoot;
    [SerializeField] private GameObject gemListItemPrefab;
    [SerializeField] private Button closeBtn;
    [SerializeField] private TMP_Text titleTxt;

    [Header("卸下")]
    [SerializeField] private Button unequipBtn;
    [SerializeField] private UIGrayGroup unequipGrayGroup;

    [Header("空列表")]
    [Tooltip("背包中无可选宝石时显示；有列表项时隐藏。空文案由代码写入 gemListEmptyTxt。")]
    [SerializeField] private GameObject gemListEmptyHint;
    [SerializeField] private TMP_Text gemListEmptyTxt;

    private const string EmptyGemListHintText = "暂无可镶嵌宝石";

    private GemSelectOpenArgs args;
    private readonly List<GameObject> spawnedRows = new List<GameObject>(32);
    private Coroutine buildListRoutine;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.GemSelect;
        if (this.closeBtn != null)
        {
            this.closeBtn.onClick.AddListener(this.OnClose);
        }
        else
        {
            this.InitClose("Panel/CloseBtn");
        }

        if (this.unequipBtn != null)
        {
            this.unequipBtn.onClick.AddListener(this.OnClickUnequip);
        }
    }

    public override void Show<T>(T t)
    {
        this.args = t as GemSelectOpenArgs;
        base.Show(t);

        if (this.buildListRoutine != null)
        {
            this.StopCoroutine(this.buildListRoutine);
            this.buildListRoutine = null;
        }

        if (this.gemListItemPrefab == null && ResMgr.Instance != null)
        {
            this.buildListRoutine = this.StartCoroutine(this.BuildListAfterEnsurePrefabCo());
        }
        else
        {
            this.BuildList();
        }
    }

    private IEnumerator BuildListAfterEnsurePrefabCo()
    {
        Task<GameObject> loadTask = ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(GemAddressables.GemSelectItemUI);
        while (!loadTask.IsCompleted)
        {
            yield return null;
        }

        if (this.gemListItemPrefab == null && loadTask.Status == TaskStatus.RanToCompletion && loadTask.Result != null)
        {
            this.gemListItemPrefab = loadTask.Result;
        }

        this.BuildList();
        this.buildListRoutine = null;
    }

    private void EnsureGemListRoot()
    {
        if (this.gemListRoot != null)
        {
            return;
        }

        Transform t = this.transform.Find("Panel/GemList/Viewport/Content");
        if (t != null)
        {
            this.gemListRoot = t;
        }
    }

    private void BuildList()
    {
        this.EnsureGemListRoot();

        foreach (GameObject go in this.spawnedRows)
        {
            if (go != null)
            {
                Object.Destroy(go);
            }
        }

        this.spawnedRows.Clear();

        if (this.gemListRoot == null || this.gemListItemPrefab == null || this.args == null || this.args.SoliderData == null)
        {
            this.ApplyGemSelectTitleDefault();
            this.SetGemListEmptyVisible(false);
            this.RefreshUnequipUi();
            return;
        }

        this.RefreshUnequipUi();

        bool isReplace = this.args.CurrentSocketGemId > 0;
        if (PropMgr.Instance == null || GemMgr.Instance == null || PropMgr.Instance.data == null || PropMgr.Instance.data.itemDic == null)
        {
            this.ApplyGemSelectTitleDefault();
            this.SetGemListEmptyVisible(false);
            return;
        }

        List<int> gemIds = GemMgr.Instance.BuildSortedLooseGemInstanceIds();

        this.ApplyGemSelectTitleDefault();
        bool empty = gemIds.Count == 0;
        this.SetGemListEmptyVisible(empty);
        if (empty && this.gemListEmptyTxt != null)
        {
            this.gemListEmptyTxt.text = EmptyGemListHintText;
        }

        for (int i = 0; i < gemIds.Count; i++)
        {
            int uid = gemIds[i]; // uid（非 typeId）
            ItemRef gr = GemMgr.Instance.GetGemRefByUid(uid);
            if (gr == null)
            {
                continue;
            }

            GameObject row = Object.Instantiate(this.gemListItemPrefab, this.gemListRoot);
            this.spawnedRows.Add(row);
            GemSelectItem item = row.GetComponent<GemSelectItem>();
            if (item == null)
            {
                item = row.AddComponent<GemSelectItem>();
            }

            string equipStatus = GemMgr.Instance.BuildGemSocketedStatusText(uid);
            item.SetData(uid, gr, isReplace, equipStatus, this.OnPickGem);
        }
    }

    private void RefreshUnequipUi()
    {
        bool canUnequip = false;
        if (this.args?.SoliderData != null && GemMgr.Instance != null)
        {
            int gid = GemMgr.Instance.GetSocketGemId(this.args.SoliderData.type, this.args.SlotIndex);
            canUnequip = gid > 0;
            this.args.CurrentSocketGemId = gid;
        }

        if (this.unequipGrayGroup != null)
        {
            this.unequipGrayGroup.IsGray = !canUnequip;
        }

        if (this.unequipBtn != null)
        {
            this.unequipBtn.interactable = canUnequip;
        }
    }

    private void OnClickUnequip()
    {
        if (this.args?.SoliderData == null || GemMgr.Instance == null)
        {
            return;
        }

        int st = this.args.SoliderData.type;
        int slot = this.args.SlotIndex;
        if (GemMgr.Instance.GetSocketGemId(st, slot) <= 0)
        {
            return;
        }

        GemMgr.Instance.Unsocket(st, slot);
        this.args.CurrentSocketGemId = 0;
        this.RefreshUnequipUi();
        this.BuildList();
    }

    private void ApplyGemSelectTitleDefault()
    {
        if (this.titleTxt != null)
        {
            this.titleTxt.text = "选择宝石";
        }
    }

    private void SetGemListEmptyVisible(bool visible)
    {
        if (this.gemListEmptyHint != null)
        {
            this.gemListEmptyHint.SetActive(visible);
        }
        else if (this.gemListEmptyTxt != null)
        {
            this.gemListEmptyTxt.gameObject.SetActive(visible);
        }
    }

    private void OnPickGem(int gemUid)
    {
        if (this.args == null || this.args.SoliderData == null || GemMgr.Instance == null || PropMgr.Instance == null)
        {
            return;
        }

        int st = this.args.SoliderData.type;
        int slot = this.args.SlotIndex;
        if (this.args.CurrentSocketGemId > 0)
        {
            GemMgr.Instance.Unsocket(st, slot);
        }

        if (GemMgr.Instance.CanSocket(st, slot, gemUid))
        {
            GemMgr.Instance.Socket(st, slot, gemUid);
        }

        this.OnClose();
    }

    protected override void OnClose()
    {
        this.args?.OnClosedRefresh?.Invoke();
        base.OnClose();
    }
}
