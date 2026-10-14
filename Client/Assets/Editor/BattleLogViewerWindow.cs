using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 战斗日志查看器（基于 Odin）
/// 菜单：Tools/NumberBattle/Fight/Battle Log Viewer
/// Play 模式下实时显示伤害、属性变化、死亡事件。
/// 点击行中的"查看"按钮可以在详情面板查看完整公式。
/// </summary>
public class BattleLogViewerWindow : OdinEditorWindow
{
    /// <summary>LogRow 通过此静态委托回调窗口的行选中逻辑，避免静态依赖 MonoBehaviour。</summary>
    internal static Action<int> s_OnSelectRow;

    private int _lastRecordCount = -1;
    private string _lastFilterSig = string.Empty;
    private int _selectedId = int.MinValue;

    private enum SortColumn { Id, Time, Type, Source, Target, Summary }
    private SortColumn _sortCol = SortColumn.Id;
    private bool _sortAsc = true;
    private Vector2 _tableScrollPos;

    [MenuItem("Tools/战斗日志")]
    public static void Open()
    {
        var w = GetWindow<BattleLogViewerWindow>();
        w.titleContent = new GUIContent("战斗日志");
        w.minSize = new Vector2(860, 560);
        w.Show();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        BattleLogger.IsEnabled = true;
        s_OnSelectRow = (id) =>
        {
            // 用户主动点击行时，关闭自动滚动，固定选中该条
            AutoScroll = false;
            SelectById(id);
            Repaint();
        };
        EditorApplication.update += OnEditorUpdate;
        BattleLogger.OnEntryAdded += OnEntryAdded;
        Refresh();
    }

    protected override void OnDisable()
    {
        BattleLogger.IsEnabled = false;
        BattleLogger.OnEntryAdded -= OnEntryAdded;
        EditorApplication.update -= OnEditorUpdate;
        s_OnSelectRow = null;
        base.OnDisable();
    }

    private void OnEntryAdded(BattleLogEntry _) => _lastRecordCount = -1;

    private void OnEditorUpdate()
    {
        int cnt = BattleLogger.RecordCount;
        string sig = BuildFilterSig();
        if (cnt != _lastRecordCount || sig != _lastFilterSig)
        {
            _lastFilterSig = sig;
            Refresh();
            Repaint();
        }
    }

    // ──────────────────────────────────────────
    //  工具栏
    // ──────────────────────────────────────────

    [Title("工具栏")]
    [HorizontalGroup("Toolbar")]
    [Button(ButtonSizes.Medium, Name = "清空日志")]
    private void ClearLog()
    {
        BattleLogger.Clear();
        _selectedId = int.MinValue;
        DetailText = string.Empty;
        Refresh();
    }

    [HorizontalGroup("Toolbar")]
    [ShowInInspector]
    [LabelText("暂停采集")]
    private bool PauseCapture
    {
        get => BattleLogger.IsPaused;
        set => BattleLogger.IsPaused = value;
    }

    [HorizontalGroup("Toolbar")]
    [ShowInInspector]
    [LabelText("自动滚至末尾")]
    public bool AutoScroll = true;

    [HorizontalGroup("Toolbar")]
    [ShowInInspector]
    [LabelText("最大条目")]
    [PropertyRange(100, 5000)]
    private int MaxRecordsSlider
    {
        get => BattleLogger.MaxRecords;
        set { BattleLogger.MaxRecords = value; Refresh(); }
    }

    [HorizontalGroup("Toolbar")]
    [Button(ButtonSizes.Medium, Name = "立即刷新")]
    private void ForceRefresh()
    {
        _lastRecordCount = -1;
        _lastFilterSig = string.Empty;
        Refresh();
    }

    // ──────────────────────────────────────────
    //  过滤器
    // ──────────────────────────────────────────

    [Title("过滤器")]
    [EnumToggleButtons]
    [ShowInInspector]
    [LabelText("类型")]
    [OnValueChanged(nameof(OnFilterChanged))]
    private LogTypeFilter TypeFilter = LogTypeFilter.All;

    [ShowInInspector]
    [LabelText("单位名关键字")]
    [OnValueChanged(nameof(OnFilterChanged))]
    private string UnitKeyword = string.Empty;

    [ShowInInspector]
    [LabelText("仅暴击")]
    [OnValueChanged(nameof(OnFilterChanged))]
    private bool CriticalOnly = false;

    [ShowInInspector]
    [LabelText("阵营")]
    [EnumToggleButtons]
    [OnValueChanged(nameof(OnFilterChanged))]
    private CampFilter Camp = CampFilter.All;

    private enum CampFilter { All, 我方, 敌方 }

    [OnInspectorGUI]
    private void DrawLogTable()
    {
        EditorGUILayout.LabelField("日志列表（点击列头排序，行内「查看」展示详情）", EditorStyles.boldLabel);

        const float W_ID = 36f, W_TIME = 64f, W_TYPE = 68f, W_SRC = 90f, W_TGT = 90f, W_BTN = 48f;

        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            DrawSortHeader("ID", SortColumn.Id, W_ID, false);
            DrawSortHeader("时间", SortColumn.Time, W_TIME, false);
            DrawSortHeader("类型", SortColumn.Type, W_TYPE, false);
            DrawSortHeader("来源", SortColumn.Source, W_SRC, false);
            DrawSortHeader("目标/属性", SortColumn.Target, W_TGT, false);
            DrawSortHeader("摘要", SortColumn.Summary, 0f, true);
            GUILayout.Space(W_BTN);
        }

        _tableScrollPos = EditorGUILayout.BeginScrollView(_tableScrollPos, GUILayout.MaxHeight(320f));
        var rowBg1 = new Color(0.22f, 0.22f, 0.22f);
        var rowBg2 = new Color(0.26f, 0.26f, 0.26f);
        if (Rows != null)
        {
            for (int i = 0; i < Rows.Count; i++)
                DrawTableRow(Rows[i], i % 2 == 0 ? rowBg1 : rowBg2, W_ID, W_TIME, W_TYPE, W_SRC, W_TGT, W_BTN);
        }
        EditorGUILayout.EndScrollView();
    }

    /// <summary>日志行数据（由 IMGUI 表格绘制，不再使用 Odin TableList）</summary>
    [HideInInspector]
    private List<LogRow> Rows = new List<LogRow>();

    // ──────────────────────────────────────────
    //  详情面板
    // ──────────────────────────────────────────

    [Title("详情")]
    [ShowInInspector]
    [HideLabel]
    [MultiLineProperty(20)]
    private string DetailText = string.Empty;

    [HorizontalGroup("DetailActions")]
    [Button(ButtonSizes.Medium, Name = "复制详情")]
    private void CopyDetail()
    {
        if (!string.IsNullOrEmpty(DetailText))
            EditorGUIUtility.systemCopyBuffer = DetailText;
    }

    // ──────────────────────────────────────────
    //  Play 模式提示
    // ──────────────────────────────────────────

    [OnInspectorGUI]
    private void DrawHint()
    {
        if (!EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("进入 Play 模式开始战斗后，日志将实时显示在此窗口。点击每行的「查看」按钮可在下方详情面板查看完整公式。", MessageType.Info);
    }

    // ──────────────────────────────────────────
    //  内部逻辑
    // ──────────────────────────────────────────

    private void OnFilterChanged() => _lastFilterSig = string.Empty;

    private string BuildFilterSig()
        => $"{TypeFilter}|{UnitKeyword}|{CriticalOnly}|{Camp}";

    private void Refresh()
    {
        var snapshot = BattleLogger.GetSnapshot();
        _lastRecordCount = snapshot.Count;
        _lastFilterSig = BuildFilterSig();

        string kw = UnitKeyword?.Trim() ?? string.Empty;

        var rows = new List<LogRow>();
        foreach (var e in snapshot)
        {
            if (!PassesFilter(e, kw)) continue;
            rows.Add(BuildRow(e));
        }
        Rows = rows;

        if (rows.Count == 0)
        {
            _selectedId = int.MinValue;
            DetailText = string.Empty;
            return;
        }

        // 快照顺序末尾 = 最新追加的一条（排序后会变，先记下）
        int newestId = rows[rows.Count - 1].Id;

        ApplySort(Rows);

        if (AutoScroll)
            SelectById(newestId);
        else if (_selectedId != int.MinValue)
        {
            bool exists = Rows.Exists(r => r.Id == _selectedId);
            if (!exists)
            {
                _selectedId = int.MinValue;
                DetailText = string.Empty;
            }
            else
                ApplyDetail();
        }
    }

    private void DrawSortHeader(string label, SortColumn col, float width, bool flexible)
    {
        string arrow = (_sortCol == col) ? (_sortAsc ? " ▲" : " ▼") : "";
        if (flexible)
        {
            if (GUILayout.Button(label + arrow, EditorStyles.toolbarButton, GUILayout.ExpandWidth(true)))
            {
                if (_sortCol == col) _sortAsc = !_sortAsc;
                else { _sortCol = col; _sortAsc = true; }
                ApplySort(Rows);
                Repaint();
            }
        }
        else
        {
            if (GUILayout.Button(label + arrow, EditorStyles.toolbarButton, GUILayout.Width(width)))
            {
                if (_sortCol == col) _sortAsc = !_sortAsc;
                else { _sortCol = col; _sortAsc = true; }
                ApplySort(Rows);
                Repaint();
            }
        }
    }

    private void DrawTableRow(LogRow r, Color rowBg, float wId, float wTime, float wType, float wSrc, float wTgt, float wBtn)
    {
        Color bg = rowBg;
        if (_selectedId == r.Id)
            bg = new Color(Mathf.Min(1f, rowBg.r + 0.18f), Mathf.Min(1f, rowBg.g + 0.22f), Mathf.Min(1f, rowBg.b + 0.12f));

        var oldBg = GUI.backgroundColor;
        GUI.backgroundColor = bg;
        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
        {
            GUILayout.Label(r.Id.ToString(), GUILayout.Width(wId));
            GUILayout.Label(r.Time, GUILayout.Width(wTime));

            var oldContent = GUI.contentColor;
            if (r.IsDeath) GUI.contentColor = new Color(1f, 0.4f, 0.4f);
            else if (r.IsCrit) GUI.contentColor = new Color(1f, 0.85f, 0.2f);
            else GUI.contentColor = Color.white;
            GUILayout.Label(r.Type, GUILayout.Width(wType));
            GUI.contentColor = oldContent;

            GUILayout.Label(r.Source, GUILayout.Width(wSrc));
            GUILayout.Label(r.Target, GUILayout.Width(wTgt));
            GUILayout.Label(r.Summary ?? string.Empty, GUILayout.MinWidth(80f), GUILayout.ExpandWidth(true));
            if (GUILayout.Button("查看", GUILayout.Width(wBtn)))
                s_OnSelectRow?.Invoke(r.Id);
        }
        GUI.backgroundColor = oldBg;
    }

    private void ApplySort(List<LogRow> rows)
    {
        if (rows == null || rows.Count == 0) return;

        if (_sortCol == SortColumn.Id)
        {
            rows.Sort((a, b) => _sortAsc ? a.Id.CompareTo(b.Id) : b.Id.CompareTo(a.Id));
            return;
        }

        if (_sortCol == SortColumn.Time)
        {
            rows.Sort((a, b) =>
            {
                float ta = a._entry != null ? a._entry.timestamp : 0f;
                float tb = b._entry != null ? b._entry.timestamp : 0f;
                int cmp = ta.CompareTo(tb);
                return _sortAsc ? cmp : -cmp;
            });
            return;
        }

        rows.Sort((a, b) =>
        {
            string va = GetSortKey(a);
            string vb = GetSortKey(b);
            int cmp = string.Compare(va, vb, StringComparison.OrdinalIgnoreCase);
            return _sortAsc ? cmp : -cmp;
        });
    }

    private string GetSortKey(LogRow r)
    {
        switch (_sortCol)
        {
            case SortColumn.Type: return r.Type ?? string.Empty;
            case SortColumn.Source: return r.Source ?? string.Empty;
            case SortColumn.Target: return r.Target ?? string.Empty;
            case SortColumn.Summary: return r.Summary ?? string.Empty;
            default: return r.Id.ToString();
        }
    }

    private void SelectById(int id)
    {
        _selectedId = id;
        ApplyDetail();
    }

    private bool PassesFilter(BattleLogEntry e, string kw)
    {
        switch (TypeFilter)
        {
            case LogTypeFilter.Damage when e.type != EBattleLogType.Damage: return false;
            case LogTypeFilter.AttrChange when e.type != EBattleLogType.AttributeChange: return false;
            case LogTypeFilter.Death when e.type != EBattleLogType.Death: return false;
            case LogTypeFilter.Buff when e.type != EBattleLogType.Buff: return false;
        }

        if (!string.IsNullOrEmpty(kw))
        {
            bool hit = (e.unitName != null && e.unitName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
            if (!hit && e is DamageLogEntry de)
                hit = (de.sourceName != null && de.sourceName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
            if (!hit && e is BuffLogEntry be)
                hit = (be.buffName != null && be.buffName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                      || (be.targetName != null && be.targetName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                      || (be.sourceName != null && be.sourceName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
            if (!hit) return false;
        }

        if (CriticalOnly && e is DamageLogEntry dmg && !dmg.isCritical)
            return false;

        if (Camp != CampFilter.All && e is DamageLogEntry campDmg)
        {
            if (Camp == CampFilter.我方 && campDmg.sourceCamp != "我方") return false;
            if (Camp == CampFilter.敌方 && campDmg.sourceCamp != "敌方") return false;
        }

        return true;
    }

    private static LogRow BuildRow(BattleLogEntry e)
    {
        string time = $"{e.timestamp:F2}s";
        string typeStr = e.type.ToString();
        string src = string.Empty;
        string tgt = string.Empty;
        string summary = string.Empty;

        switch (e)
        {
            case DamageLogEntry de:
                src = string.IsNullOrEmpty(de.sourceCamp)
                    ? de.sourceName
                    : $"[{de.sourceCamp}]{de.sourceName}";
                tgt = string.IsNullOrEmpty(de.targetCamp)
                    ? de.targetName
                    : $"[{de.targetCamp}]{de.targetName}";
                summary = de.GetSummary();
                if (de.isCritical)
                {
                    typeStr = "暴击";
                }
                else if (de.isSecondary)
                {
                    typeStr = "附伤";
                }
                else
                {
                    typeStr = "伤害";
                }
                break;
            case AttributeChangeLogEntry ae:
                src = ae.unitName;
                tgt = ae.attrName;
                summary = ae.GetSummary();
                typeStr = "属性变化";
                break;
            case BuffLogEntry be:
                src = string.IsNullOrEmpty(be.sourceName) ? "—" : be.sourceName;
                tgt = be.targetName;
                summary = be.GetSummary();
                typeStr = be.buffKind switch
                {
                    EBuffLogKind.Apply => "Buff·施加",
                    EBuffLogKind.HpTick => "Buff·结算",
                    EBuffLogKind.Remove => "Buff·移除",
                    _ => "Buff",
                };
                break;
            case DeathLogEntry dth:
                src = dth.killerName;
                tgt = dth.unitName;
                summary = $"{dth.unitName} 死亡，击杀者：{dth.killerName}";
                typeStr = "死亡";
                break;
        }

        return new LogRow
        {
            Id = e.id,
            Time = time,
            Type = typeStr,
            Source = src,
            Target = tgt,
            Summary = summary,
            _entry = e,
            IsCrit = e is DamageLogEntry d2 && d2.isCritical,
            IsDeath = e.type == EBattleLogType.Death,
        };
    }

    private void ApplyDetail()
    {
        if (Rows == null || _selectedId == int.MinValue)
        {
            DetailText = string.Empty;
            return;
        }

        LogRow found = null;
        foreach (var r in Rows)
        {
            if (r.Id == _selectedId) { found = r; break; }
        }

        DetailText = found?._entry != null ? BuildDetail(found._entry) : string.Empty;
    }

    private static string BuildDetail(BattleLogEntry e)
    {
        switch (e)
        {
            case DamageLogEntry de:
                string dmgTag = de.isSecondary ? "附伤" : "伤害";
                return $"[{dmgTag}] 时间={e.timestamp:F3}s\n" +
                       $"  来源：[{de.sourceCamp}]{de.sourceName}\n" +
                       $"  目标：[{de.targetCamp}]{de.targetName}\n" +
                       de.GetFormulaDetail();

            case AttributeChangeLogEntry ae:
                float delta = ae.newValue - ae.oldValue;
                return $"[属性变化] 时间={e.timestamp:F3}s\n" +
                       $"  单位：{ae.unitName}\n" +
                       $"  属性：{ae.attrName}\n" +
                       $"  旧值：{ae.oldValue:F4}  →  新值：{ae.newValue:F4}  （变化：{delta:+0.####;-0.####}）\n" +
                       $"  来源：{(string.IsNullOrEmpty(ae.changedBy) ? "(未知)" : ae.changedBy)}";

            case BuffLogEntry be:
                return $"[Buff] 时间={e.timestamp:F3}s\n" +
                       $"  类型：{be.buffKind}\n" +
                       $"  Buff：{be.buffName}\n" +
                       $"  目标：{be.targetName}\n" +
                       (string.IsNullOrEmpty(be.sourceName) ? string.Empty : $"  来源：{be.sourceName}\n") +
                       (be.buffKind == EBuffLogKind.HpTick
                           ? $"  HP：{be.hpBefore:F2} → {be.hpAfter:F2}\n"
                           : string.Empty) +
                       $"  摘要：{be.GetSummary()}";

            case DeathLogEntry dth:
                return $"[死亡] 时间={e.timestamp:F3}s\n" +
                       $"  死亡单位：{dth.unitName}\n" +
                       $"  击杀者：{(string.IsNullOrEmpty(dth.killerName) ? "(未知)" : dth.killerName)}";

            default:
                return e.ToString();
        }
    }

    // ──────────────────────────────────────────
    //  过滤枚举 & 行数据
    // ──────────────────────────────────────────

    private enum LogTypeFilter
    {
        All,
        Damage,
        AttrChange,
        Buff,
        Death,
    }

    [Serializable]
    public class LogRow
    {
        public BattleLogEntry _entry;
        public bool IsCrit;
        public bool IsDeath;
        public int Id;
        public string Time;
        public string Type;
        public string Source;
        public string Target;
        public string Summary;
    }
}
