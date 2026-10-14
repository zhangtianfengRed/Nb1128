using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Com.Network;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace Game.Com.Network.Editor
{
    /// <summary>
    /// 基于 Odin 的网络消息查看器（Play 模式下捕获 WebSocket 层日志）。
    /// </summary>
    public class NetworkMessageViewerWindow : OdinEditorWindow
    {
        private const int CmdAll = int.MinValue;
        private const int RecordNone = int.MinValue;

        private int _lastRecordCount = -1;
        private string _lastFilterSignature = string.Empty;

        [MenuItem("Tools/NumberBattle/Network/Message Viewer")]
        public static void Open()
        {
            var w = GetWindow<NetworkMessageViewerWindow>();
            w.titleContent = new GUIContent("Network Messages");
            w.minSize = new Vector2(720, 480);
            w.Show();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EditorApplication.update += OnEditorUpdate;
            NetworkMessageLogger.OnRecordAdded += OnRecordAdded;
            RefreshFromLogger();
        }

        protected override void OnDisable()
        {
            NetworkMessageLogger.OnRecordAdded -= OnRecordAdded;
            EditorApplication.update -= OnEditorUpdate;
            base.OnDisable();
        }

        private void OnRecordAdded(NetworkMessageLogger.MessageRecord _)
        {
            _lastRecordCount = -1;
        }

        private void OnEditorUpdate()
        {
            int count = NetworkMessageLogger.RecordCount;
            var sig = ComputeFilterSignature();
            if (count != _lastRecordCount || sig != _lastFilterSignature)
            {
                _lastFilterSignature = sig;
                RefreshFromLogger();
                Repaint();
            }
        }

        [Title("Toolbar")]
        [HorizontalGroup("ToolbarRow")]
        [Button(ButtonSizes.Medium)]
        private void ClearLog()
        {
            NetworkMessageLogger.Clear();
            SelectedRecordId = RecordNone;
            DetailJson = string.Empty;
            RefreshFromLogger();
        }

        [HorizontalGroup("ToolbarRow")]
        [ShowInInspector]
        [LabelText("Pause capture")]
        private bool PauseCapture
        {
            get => NetworkMessageLogger.IsPaused;
            set => NetworkMessageLogger.IsPaused = value;
        }

        [HorizontalGroup("ToolbarRow")]
        [ShowInInspector]
        [LabelText("Auto-scroll latest")]
        private bool AutoScrollLatest = true;

        [HorizontalGroup("ToolbarRow")]
        [ShowInInspector]
        [LabelText("Max records")]
        [PropertyRange(50, 5000)]
        private int MaxRecordsSlider
        {
            get => NetworkMessageLogger.MaxRecords;
            set
            {
                NetworkMessageLogger.MaxRecords = value;
                RefreshFromLogger();
            }
        }

        [Title("Filters")]
        [EnumToggleButtons]
        [ShowInInspector]
        [LabelText("Direction")]
        [OnValueChanged(nameof(OnFilterChanged))]
        private DirectionFilter DirectionFilterValue = DirectionFilter.All;

        [ShowInInspector]
        [ValueDropdown(nameof(GetCmdFilterOptions))]
        [LabelText("CMD filter")]
        [OnValueChanged(nameof(OnFilterChanged))]
        private int CmdFilterValue = CmdAll;

        [ShowInInspector]
        [LabelText("Errors only")]
        [OnValueChanged(nameof(OnFilterChanged))]
        private bool ErrorsOnly;

        [ShowInInspector]
        [LabelText("Search in JSON")]
        [OnValueChanged(nameof(OnFilterChanged))]
        private string SearchKeyword = string.Empty;

        [Title("Messages")]
        [TableList(AlwaysExpanded = true, ShowIndexLabels = false, DrawScrollView = true, MaxScrollViewHeight = 280)]
        [ShowInInspector]
        private List<MessageViewerRow> FilteredRows = new List<MessageViewerRow>();

        [Title("Detail")]
        [ShowInInspector]
        [ValueDropdown(nameof(GetRecordDetailOptions))]
        [LabelText("Selected message")]
        [OnValueChanged(nameof(OnSelectedRecordChanged))]
        private int SelectedRecordId = RecordNone;

        [ShowInInspector]
        [HideLabel]
        [MultiLineProperty(16)]
        private string DetailJson = string.Empty;

        [HorizontalGroup("DetailActions")]
        [Button(ButtonSizes.Medium)]
        private void CopyDetailToClipboard()
        {
            if (string.IsNullOrEmpty(DetailJson)) return;
            EditorGUIUtility.systemCopyBuffer = DetailJson;
            Debug.Log("[NetworkMessageViewer] JSON copied to clipboard.");
        }

        [HorizontalGroup("DetailActions")]
        [Button(ButtonSizes.Medium)]
        private void RefreshNow()
        {
            _lastRecordCount = -1;
            _lastFilterSignature = string.Empty;
            RefreshFromLogger();
        }

        private void OnFilterChanged()
        {
            _lastFilterSignature = string.Empty;
        }

        private void OnSelectedRecordChanged()
        {
            ApplyDetailForSelectedRecord();
        }

        private string ComputeFilterSignature()
        {
            return $"{DirectionFilterValue}|{CmdFilterValue}|{ErrorsOnly}|{SearchKeyword}";
        }

        private IEnumerable<ValueDropdownItem<int>> GetCmdFilterOptions()
        {
            yield return new ValueDropdownItem<int>("All", CmdAll);
            foreach (var kv in _cmdOptions.OrderBy(x => x.Key))
            {
                yield return new ValueDropdownItem<int>($"{kv.Key}: {kv.Value}", kv.Key);
            }
        }

        private IEnumerable<ValueDropdownItem<int>> GetRecordDetailOptions()
        {
            yield return new ValueDropdownItem<int>("(none)", RecordNone);
            if (FilteredRows == null) yield break;
            foreach (var row in FilteredRows)
            {
                var label = $"{row.Id}  {row.Time}  [{row.Direction}]  CMD={row.Cmd}  err={row.ErrorCode}";
                yield return new ValueDropdownItem<int>(label, row.Id);
            }
        }

        private readonly Dictionary<int, string> _cmdOptions = new Dictionary<int, string>();

        private void RefreshFromLogger()
        {
            var snapshot = NetworkMessageLogger.GetRecordsSnapshot();
            _lastRecordCount = snapshot.Count;
            _lastFilterSignature = ComputeFilterSignature();

            _cmdOptions.Clear();
            foreach (var r in snapshot)
            {
                if (!_cmdOptions.ContainsKey(r.Cmd))
                    _cmdOptions[r.Cmd] = r.CmdName ?? r.Cmd.ToString();
            }

            string kw = SearchKeyword != null ? SearchKeyword.Trim() : string.Empty;

            var rows = new List<MessageViewerRow>();
            foreach (var r in snapshot)
            {
                if (!PassesFilters(r, CmdFilterValue, kw))
                    continue;
                rows.Add(ToRow(r));
            }

            FilteredRows = rows;

            if (rows.Count == 0)
            {
                SelectedRecordId = RecordNone;
                DetailJson = string.Empty;
                return;
            }

            if (AutoScrollLatest)
            {
                SelectedRecordId = rows[rows.Count - 1].Id;
            }
            else if (SelectedRecordId != RecordNone)
            {
                var exists = rows.Exists(r => r.Id == SelectedRecordId);
                if (!exists)
                {
                    SelectedRecordId = RecordNone;
                    DetailJson = string.Empty;
                }
            }

            ApplyDetailForSelectedRecord();
        }

        private void ApplyDetailForSelectedRecord()
        {
            if (FilteredRows == null || SelectedRecordId == RecordNone)
            {
                DetailJson = string.Empty;
                return;
            }

            MessageViewerRow found = null;
            foreach (var row in FilteredRows)
            {
                if (row.Id == SelectedRecordId)
                {
                    found = row;
                    break;
                }
            }

            if (found?.Source == null)
            {
                DetailJson = string.Empty;
                return;
            }

            DetailJson = PrettyPrintJson(found.Source.Json ?? string.Empty);
        }

        private bool PassesFilters(NetworkMessageLogger.MessageRecord r, int cmdFilter, string kw)
        {
            switch (DirectionFilterValue)
            {
                case DirectionFilter.Send:
                    if (r.Direction != NetworkMessageLogger.MessageDirection.Send) return false;
                    break;
                case DirectionFilter.Receive:
                    if (r.Direction != NetworkMessageLogger.MessageDirection.Receive) return false;
                    break;
                case DirectionFilter.Push:
                    if (r.Direction != NetworkMessageLogger.MessageDirection.Push) return false;
                    break;
            }

            if (cmdFilter != CmdAll && r.Cmd != cmdFilter)
                return false;

            if (ErrorsOnly && r.ErrorCode == 0)
                return false;

            if (!string.IsNullOrEmpty(kw))
            {
                var json = r.Json ?? string.Empty;
                if (json.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            return true;
        }

        private static MessageViewerRow ToRow(NetworkMessageLogger.MessageRecord r)
        {
            return new MessageViewerRow
            {
                Id = r.Id,
                Time = r.Timestamp.ToLocalTime().ToString("HH:mm:ss.fff"),
                Direction = r.Direction.ToString(),
                Cmd = r.Cmd,
                CmdName = r.CmdName ?? string.Empty,
                ErrorCode = r.ErrorCode,
                Size = r.JsonSize,
                IsError = r.ErrorCode != 0,
                IsPush = r.Direction == NetworkMessageLogger.MessageDirection.Push,
                Source = r
            };
        }

        [OnInspectorGUI]
        private void DrawPlayModeHint()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("进入 Play 模式后，WebSocket 收发包将显示在此窗口。", MessageType.Info);
            }
        }

        private enum DirectionFilter
        {
            All,
            Send,
            Receive,
            Push
        }

        [Serializable]
        public class MessageViewerRow
        {
            [HideInInspector]
            public NetworkMessageLogger.MessageRecord Source;

            [TableColumnWidth(48, Resizable = true)]
            [ReadOnly]
            public int Id;

            [TableColumnWidth(110, Resizable = true)]
            [ReadOnly]
            public string Time;

            [TableColumnWidth(72, Resizable = true)]
            [ReadOnly]
            [GUIColor("@IsError ? new Color(1f,0.45f,0.45f) : (IsPush ? new Color(0.45f,0.65f,1f) : Color.white)")]
            public string Direction;

            [TableColumnWidth(48, Resizable = true)]
            [ReadOnly]
            public int Cmd;

            [TableColumnWidth(140, Resizable = true)]
            [ReadOnly]
            public string CmdName;

            [TableColumnWidth(64, Resizable = true)]
            [ReadOnly]
            public int ErrorCode;

            [TableColumnWidth(56, Resizable = true)]
            [ReadOnly]
            public int Size;

            [HideInInspector]
            public bool IsError;

            [HideInInspector]
            public bool IsPush;
        }

        private static void AppendIndent(StringBuilder sb, int indent)
        {
            for (var i = 0; i < indent; i++)
                sb.Append("  ");
        }

        private static string PrettyPrintJson(string src)
        {
            if (string.IsNullOrEmpty(src))
                return src;

            var sb = new StringBuilder(Math.Min(src.Length * 2, 1024 * 1024));
            var indent = 0;
            var inString = false;
            var escape = false;

            for (var i = 0; i < src.Length; i++)
            {
                var c = src[i];

                if (escape)
                {
                    sb.Append(c);
                    escape = false;
                    continue;
                }

                if (inString)
                {
                    sb.Append(c);
                    if (c == '\\')
                        escape = true;
                    else if (c == '"')
                        inString = false;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    sb.Append(c);
                    continue;
                }

                if (char.IsWhiteSpace(c))
                    continue;

                switch (c)
                {
                    case '{':
                    case '[':
                        sb.Append(c);
                        sb.AppendLine();
                        indent++;
                        AppendIndent(sb, indent);
                        break;
                    case '}':
                    case ']':
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        AppendIndent(sb, indent);
                        sb.Append(c);
                        break;
                    case ',':
                        sb.Append(c);
                        sb.AppendLine();
                        AppendIndent(sb, indent);
                        break;
                    case ':':
                        sb.Append(": ");
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }

            return sb.ToString();
        }
    }
}
