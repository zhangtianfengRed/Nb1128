using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// changeSoliderUI 内置的兵种详情卡。
/// 长按卡片弹出：左侧卡面 + InfoBox 四条属性（沿用 MainSoliderInfoUI 的显示方式：
/// 当前值 + 升级差值 +N）+ 宝石槽位行 + 词缀解锁列表；
/// 点击面板外任意区域关闭（由 ChangeSoliderView 的关闭遮罩负责）。
/// </summary>
public class soliderInfo : MonoBehaviour
{
    private const string GemSlotItemUrl = "Prefab/Gem/GemSlotItemCompactUI";
    private const string AffixItemUrl = "Prefab/Main/Unit/SoliderAffixItemUI";

    private Transform infoBox;
    private Transform skillContent;
    private GameObject skillItemTemplate;

    private MainSoliderItem cardItem;
    private bool initialized;

    // 宝石槽 / 词缀行（挂到技能列表同容器内，随滚动）
    private readonly List<GemSlotItem> gemSlotItems = new List<GemSlotItem>(8);
    private readonly List<GameObject> affixRows = new List<GameObject>(16);
    private Transform gemRowRoot;
    private Transform affixRowRoot;
    private int currSkillRowCount;

    /// <summary>当前显示中的数据。</summary>
    public MainSoliderItemData CurrData { get; private set; }

    private bool sectionPrefabsReady;

    /// <summary>预热宝石槽/词缀行 prefab（Addressables 异步）。编辑界面打开时调用。</summary>
    public static void PreloadSectionPrefabs()
    {
        _ = ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(GemSlotItemUrl);
        _ = ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(AffixItemUrl);
    }

    private async Task EnsureSectionPrefabsAsync()
    {
        if (this.sectionPrefabsReady) return;
        await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(GemSlotItemUrl);
        await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(AffixItemUrl);
        this.sectionPrefabsReady = true;
    }

    private void EnsureInit()
    {
        if (this.initialized) return;
        this.initialized = true;

        // 本面板不受列表 spriteMask 影响：SoliderBox 的 SpriteMask 用 custom range
        // (sortingOrder -100~100) 全局裁剪立绘，面板弹到与其矩形重叠的位置（下半屏）
        // 时面板内 SpriteRenderer（普通兵卡面）会被它"放出/吃掉"。给面板挂 SortingGroup
        // 并把 order 顶到范围外(500)，面板内所有渲染器统一脱离该 mask 管辖。
        SortingGroup panelSorting = this.GetComponent<SortingGroup>();
        if (panelSorting == null) panelSorting = this.gameObject.AddComponent<SortingGroup>();
        panelSorting.sortingOrder = 500;

        this.infoBox = this.transform.Find("InfoBox");

        // 结构改版（用户要求）：去掉 Scroll View 滚动层，Content 直接挂面板根。
        // 技能+词缀全部直接展示，无 Viewport 遮罩 → 与列表 spriteMask 的
        // 一切干扰（下半屏"放出"问题）从结构上消除。
        Transform scrollT = this.transform.Find("Scroll View");
        this.skillContent = this.transform.Find("Scroll View/Viewport/Content");
        if (scrollT != null && this.skillContent != null)
        {
            // Content 提到面板根（保持世界位置，视觉上仍从原 Scroll View 顶部开始），
            // Scroll View 整树隐藏弃用。
            this.skillContent.SetParent(this.transform, true);
            scrollT.gameObject.SetActive(false);
        }
        else if (this.skillContent == null)
        {
            this.skillContent = this.transform.Find("Content");
        }

        // Content 直接挂面板：顶边锚定面板（原 Scroll View 区域顶部），向下自然生长
        RectTransform contentRect = this.skillContent as RectTransform;
        if (contentRect != null && contentRect.parent == this.transform)
        {
            contentRect.anchorMin = new Vector2(0.5f, 0.5f);
            contentRect.anchorMax = new Vector2(0.5f, 0.5f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            // 原 Scroll View 顶部 y≈-32.6，累计上移 50px；宽 464.6
            contentRect.anchoredPosition = new Vector2(0f, 17.4f);
            contentRect.sizeDelta = new Vector2(464.6f, 0f);
        }

        // 左侧卡面：内嵌 MainSoliderItemUI 实例（prefab 根无脚本，运行时补挂）
        foreach (Transform child in this.transform)
        {
            if (child == this.infoBox || child.name == "Scroll View") continue;
            MainSoliderItem item = child.GetComponent<MainSoliderItem>();
            if (item == null) item = child.gameObject.AddComponent<MainSoliderItem>();
            item.Init();
            this.cardItem = item;
            break;
        }

        // 技能项模板：Content 下第一个子节点
        if (this.skillContent != null && this.skillContent.childCount > 0)
        {
            this.skillItemTemplate = this.skillContent.GetChild(0).gameObject;
            this.skillItemTemplate.SetActive(false);
        }

        // 宝石槽：prefab 已有现成的 Gems 节点（243.6x49.8，美术摆好的容器），直接用
        Transform gemsT = this.transform.Find("Gems");
        this.gemRowRoot = gemsT != null ? gemsT : this.CreateSectionBelowScrollView("GemSlotRow", 0f, 60f);
        // 词缀区：回到 Scroll View 的 Content（随技能滚动，产品要求）。
        // 词缀行 IgnoreLayout 自管位置，排在技能块之后；Content 高度由
        // RefreshAffixList 在 fitter 计算的基础上追加词缀区高度。
        this.affixRowRoot = this.skillContent != null ? this.skillContent : this.transform;
    }

    /// <summary>在面板内、Scroll View 正下方创建横条区域（拉伸宽、锚定底边）。</summary>
    private Transform CreateSectionBelowScrollView(string name, float yOffset, float height)
    {
        GameObject row = new GameObject(name, typeof(RectTransform));
        row.layer = this.gameObject.layer;
        RectTransform rect = row.GetComponent<RectTransform>();
        rect.SetParent(this.transform, false);
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, yOffset);
        rect.sizeDelta = new Vector2(0f, height);
        return rect.transform;
    }

    /// <summary>显示指定兵种数据。anchor 为触发长按的卡（可选，详情就近显示）。</summary>
    public async void ShowInfo(MainSoliderItemData data, Transform anchor = null)
    {
        this.EnsureInit();
        if (data == null || data.currRef == null) return;
        this.CurrData = data;

        if (this.cardItem != null)
        {
            this.cardItem.Show(data);
        }

        this.RefreshAttributes(data);
        this.BuildSkillList(data);
        this.gameObject.SetActive(true);
        this.transform.SetAsLastSibling();

        if (anchor != null)
        {
            this.PositionNearAnchor(anchor);
        }

        // 宝石槽/词缀依赖 Addressables prefab，先确保缓存再渲染（首次可能有零点几秒延迟）
        await this.EnsureSectionPrefabsAsync();
        if (this.CurrData != data) return;   // 期间已切看别的卡
        this.RefreshGemSlots(data);
        this.RefreshAffixList(data);
    }

    /// <summary>
    /// 属性沿用 MainSoliderInfoView.InitData 的方式：
    /// 当前值 + nextRef 差值（+N，无下一级则空）。
    /// 行标签为 prefab 现成文案：Att1=攻击 Att2=生命 Att3=攻速 Att4=射程。
    /// </summary>
    private void RefreshAttributes(MainSoliderItemData data)
    {
        if (this.infoBox == null) return;
        SoliderRef curr = data.currRef;
        SoliderRef next = data.nextRef;

        string[] values =
        {
            FormatCurr(curr.att, next != null ? next.att : 0),
            FormatCurr(curr.hp, next != null ? next.hp : 0),
            curr.frequency > 0 ? (1000f / curr.frequency).ToString("F2") : "-",
            curr.attackRange > 0 ? (curr.attackRange / 1000f).ToString("F1") : "-",
        };
        // 无加成（无下一级、或差值为 0）的行不显示加成文字
        string[] nexts =
        {
            FormatNext(curr.att, next != null ? next.att : 0),
            FormatNext(curr.hp, next != null ? next.hp : 0),
            FormatNextAps(curr.frequency, next != null ? next.frequency : 0),
            FormatNextRange(curr.attackRange, next != null ? next.attackRange : 0),
        };

        for (int i = 0; i < 4; i++)
        {
            Transform att = this.infoBox.Find($"Att{i + 1}");
            if (att == null) continue;
            SetText(att.Find("txt"), values[i]);
            SetText(att.Find("nextTxt"), nexts[i]);
        }
    }

    private static string FormatCurr(int curr, int next)
    {
        return NumberUtils.FormatNumber(curr);
    }

    private static string FormatNext(int curr, int next)
    {
        if (next == 0 || next == curr) return "";
        return "+" + NumberUtils.FormatNumber(next - curr);
    }

    private static string FormatNextAps(int freqCurr, int freqNext)
    {
        if (freqNext <= 0 || freqCurr <= 0 || freqNext == freqCurr) return "";
        float diff = 1000f / freqNext - 1000f / freqCurr;
        if (Mathf.Abs(diff) < 0.005f) return "";
        return (diff > 0 ? "+" : "") + diff.ToString("F2");
    }

    private static string FormatNextRange(int rangeCurr, int rangeNext)
    {
        if (rangeNext <= 0 || rangeNext == rangeCurr) return "";
        float diff = (rangeNext - rangeCurr) / 1000f;
        if (Mathf.Abs(diff) < 0.05f) return "";
        return (diff > 0 ? "+" : "") + diff.ToString("F1");
    }

    /// <summary>宝石槽位：与英雄页 RefreshGemSlots 同数据源（GemMgr），只读展示。</summary>
    private void RefreshGemSlots(MainSoliderItemData data)
    {
        if (this.gemRowRoot == null || GemMgr.Instance == null || data == null) return;
        int st = data.type;
        int maxSlots = Mathf.Max(0, GemMgr.Instance.GetMaxGemSlot(st));
        int unlocked = Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlot(st), 0, maxSlots);

        this.EnsureGemSlotItems(maxSlots);
        for (int i = 0; i < this.gemSlotItems.Count; i++)
        {
            if (this.gemSlotItems[i] == null) continue;
            this.gemSlotItems[i].gameObject.SetActive(i < maxSlots);
            if (i >= maxSlots) continue;

            int gemId = i < unlocked ? Mathf.Max(0, GemMgr.Instance.GetSocketGemId(st, i)) : 0;
            GemSlotDisplayMode mode = i >= unlocked
                ? GemSlotDisplayMode.Locked
                : (gemId > 0 ? GemSlotDisplayMode.Socketed : GemSlotDisplayMode.Empty);
            this.gemSlotItems[i].SetData(i, gemId, mode, null,
                GemMgr.Instance.GetGemSlotUnlockLevel(st, i), interactable: false);
        }
    }

    private void EnsureGemSlotItems(int need)
    {
        RectTransform container = this.gemRowRoot as RectTransform;
        float containerW = container != null ? container.rect.width : 243f;
        // Gems 容器约 244x50：最多 4 槽，按容器宽均分排布
        float slotStep = Mathf.Min(60f, containerW / Mathf.Max(1, need));
        float startX = -slotStep * (need - 1) * 0.5f;

        while (this.gemSlotItems.Count < need)
        {
            GameObject go = UIMgr.Instance.AddPrefab(GemSlotItemUrl, this.gemRowRoot.gameObject);
            if (go == null) break;
            GemSlotItem item = go.GetComponent<GemSlotItem>();
            if (item == null) item = go.AddComponent<GemSlotItem>();
            RectTransform rt = go.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(startX + this.gemSlotItems.Count * slotStep, 0f);
                rt.localScale = Vector3.one * 0.5f;   // 压缩进 Gems 容器高度
            }
            this.gemSlotItems.Add(item);
        }
    }

    /// <summary>词缀解锁列表：与英雄页 RefreshAffixList 同数据源。</summary>
    private void RefreshAffixList(MainSoliderItemData data)
    {
        if (this.affixRowRoot == null || data == null || RefMgr.Instance == null) return;

        for (int i = 0; i < this.affixRows.Count; i++)
        {
            if (this.affixRows[i] != null) Destroy(this.affixRows[i]);
        }
        this.affixRows.Clear();

        Dictionary<int, SoliderRef> units = RefMgr.Instance.GetSoliderRefs();
        Dictionary<int, AffixRef> affixMap = RefMgr.Instance.GetAffixRefs();
        if (units == null) return;

        List<SoliderRef> list = new List<SoliderRef>();
        foreach (var kv in units)
        {
            SoliderRef r = kv.Value;
            if (r == null || r.soliderType != data.type || r.unlockAffixId <= 0) continue;
            list.Add(r);
        }
        list.Sort((a, b) =>
        {
            int c = a.level.CompareTo(b.level);
            return c != 0 ? c : a.unlockAffixId.CompareTo(b.unlockAffixId);
        });

        // 词缀行插入 Content（IgnoreLayout 自管位置），排在技能块之后，全部显示。
        RectTransform contentRect = this.affixRowRoot as RectTransform;
        GridLayoutGroup grid = this.affixRowRoot != null ? this.affixRowRoot.GetComponent<GridLayoutGroup>() : null;
        float gridTop = grid != null ? grid.padding.top : 0f;
        float skillBlockHeight = this.currSkillRowCount * (grid != null ? grid.cellSize.y + grid.spacing.y : 53f);
        int maxRows = list.Count;

        for (int i = 0; i < maxRows; i++)
        {
            SoliderRef u = list[i];
            AffixRef ar = null;
            affixMap?.TryGetValue(u.unlockAffixId, out ar);

            GameObject row = UIMgr.Instance.AddPrefab(AffixItemUrl, this.affixRowRoot.gameObject);
            if (row == null) continue;
            this.affixRows.Add(row);

            RectTransform rt = row.transform as RectTransform;
            if (rt != null)
            {
                LayoutElement le = row.GetComponent<LayoutElement>();
                if (le == null) le = row.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -(gridTop + skillBlockHeight + 4f + i * 34f));
                rt.localScale = Vector3.one * 0.5f;
            }
            SoliderAffixItem item = row.GetComponent<SoliderAffixItem>();
            if (item == null) item = row.AddComponent<SoliderAffixItem>();

            bool unlocked = data.currRef != null
                && data.currRef.level >= u.level
                && data.currRef.quality >= u.quality;
            item.SetData(u.level, ar, unlocked, data.currRef != null ? data.currRef.name : "");
        }

        // Content 高度：直接设为 技能块+词缀区 总高（无滚动，全部展示）。
        // fitter 已无意义（不滚动了），在下一帧 fitter 计算后覆盖为最终总高。
        if (contentRect != null)
        {
            RectTransform ct = contentRect;
            int affixCount = maxRows;
            this.StartCoroutine(this.AppendAffixHeightNextFrame(ct, affixCount));
        }
    }

    /// <summary>下一帧把 Content 设为 技能块+词缀区 总高（全展示，无滚动）。</summary>
    private System.Collections.IEnumerator AppendAffixHeightNextFrame(RectTransform contentRect, int affixCount)
    {
        yield return null;
        if (contentRect == null) yield break;
        float gridHeight = contentRect.rect.height > 0f ? contentRect.rect.height : 0f;
        float total = gridHeight + (affixCount > 0 ? 4f + affixCount * 34f + 6f : 0f);
        contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, total);
    }

    /// <summary>技能列表：SoliderRef.skill/skill2/skill3/skill4 四个技能位。</summary>
    private void BuildSkillList(MainSoliderItemData data)
    {
        if (this.skillContent == null) { this.currSkillRowCount = 0; return; }
        // 清理旧技能项（保留模板与词缀行——词缀行在 Content 内由 RefreshAffixList 管理）
        for (int i = this.skillContent.childCount - 1; i >= 0; i--)
        {
            GameObject go = this.skillContent.GetChild(i).gameObject;
            if (this.skillItemTemplate != null && go == this.skillItemTemplate) continue;
            if (this.affixRows.Contains(go)) continue;
            Destroy(go);
        }

        SoliderRef r = data.currRef;
        int[] skillIds = { r.skill, r.skill2, r.skill3, r.skill4 };
        Dictionary<int, SkillRef> all = RefMgr.Instance != null ? RefMgr.Instance.GetSkillRefs() : null;
        int index = 0;
        for (int i = 0; i < skillIds.Length; i++)
        {
            int id = skillIds[i];
            if (id <= 0) continue;
            SkillRef skill = all != null && all.TryGetValue(id, out SkillRef s) ? s : null;
            if (skill == null) continue;

            GameObject go = this.skillItemTemplate != null
                ? Instantiate(this.skillItemTemplate, this.skillContent)
                : new GameObject("SkillItem", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.SetActive(true);
            go.name = $"SkillItem ({++index})";
            TMP_Text txt = go.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                string title = string.IsNullOrEmpty(skill.chineseName) ? skill.name : skill.chineseName;
                txt.text = string.IsNullOrEmpty(skill.des) ? title : title + "\n" + skill.des;
            }
        }
        this.currSkillRowCount = index;
    }

    /// <summary>面板锚定到长按卡附近（父空间坐标），并整体夹回父矩形内。</summary>
    private void PositionNearAnchor(Transform anchor)
    {
        RectTransform panelRect = this.transform as RectTransform;
        RectTransform parentRect = this.transform.parent as RectTransform;
        if (panelRect == null || parentRect == null || anchor == null) return;

        Canvas.ForceUpdateCanvases();
        Vector2 cardCenter = parentRect.InverseTransformPoint(anchor.position);

        float halfW = panelRect.rect.width * 0.5f;
        float halfH = panelRect.rect.height * 0.5f;
        const float margin = 190f;

        float x = cardCenter.x >= 0f ? cardCenter.x + margin : cardCenter.x - margin;
        float y = Mathf.Clamp(cardCenter.y + 140f,
            parentRect.rect.yMin + halfH + 20f,
            parentRect.rect.yMax - halfH - 20f);
        x = Mathf.Clamp(x,
            parentRect.rect.xMin + halfW + 20f,
            parentRect.rect.xMax - halfW - 20f);

        panelRect.anchoredPosition = new Vector2(x, y);
    }

    private static void SetText(Transform t, string value)
    {
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = value;
    }

    public void HideInfo()
    {
        this.gameObject.SetActive(false);
    }
}
