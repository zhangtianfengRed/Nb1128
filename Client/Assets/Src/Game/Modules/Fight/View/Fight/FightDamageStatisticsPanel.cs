using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FightDamageStatisticsPanel : BaseUI
{
    private const string DefaultTitle = "伤害统计";
    private const string EmptyLabel = "暂无伤害";
    private const string TotalModeLabel = "总伤害";
    private const string SwitchToTotalModeLabel = "切到总伤害";
    private const string AverageModeLabel = "平均伤害";
    private const string SwitchToAverageModeLabel = "切到平均";
    private const string AverageUnitSuffix = "单位";

    private sealed class RuntimeRow
    {
        public GameObject root;
        public TextMeshProUGUI text;
    }

    [SerializeField] private RectTransform listRoot;
    [SerializeField] private RectTransform bodyRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI emptyText;
    [SerializeField] private Button foldButton;
    [SerializeField] private Button totalButton;
    [SerializeField] private Button averageButton;
    [SerializeField] private GameObject rowTemplate;

    private TextMeshProUGUI totalButtonText;
    private TextMeshProUGUI averageButtonText;
    private readonly List<RuntimeRow> runtimeRows = new List<RuntimeRow>();

    private EFightDamageStatisticsMode mode = EFightDamageStatisticsMode.Total;
    private bool initialized;
    private bool isExpanded = true;
    private bool hasManualOverride;
    private bool subscribed;

    public bool HasManualOverride => this.hasManualOverride;
    public bool IsExpanded => this.isExpanded;

    public override void Init()
    {
        if (this.initialized)
        {
            return;
        }

        base.Init();
        this.initialized = true;

        if (this.listRoot == null)
        {
            this.listRoot = this.GetComponent<RectTransform>();
        }
        this.totalButtonText = this.FindButtonText(this.totalButton);
        this.averageButtonText = this.FindButtonText(this.averageButton);

        if (this.titleText != null && string.IsNullOrEmpty(this.titleText.text))
        {
            this.titleText.text = DefaultTitle;
        }
        if (this.emptyText != null && string.IsNullOrEmpty(this.emptyText.text))
        {
            this.emptyText.text = EmptyLabel;
        }

        if (this.foldButton != null)
        {
            this.foldButton.onClick.RemoveAllListeners();
            this.foldButton.onClick.AddListener(this.OnClickFold);
        }
        if (this.totalButton != null)
        {
            this.totalButton.onClick.RemoveAllListeners();
            this.totalButton.onClick.AddListener(() => this.SetMode(EFightDamageStatisticsMode.Total));
        }
        if (this.averageButton != null)
        {
            this.averageButton.onClick.RemoveAllListeners();
            this.averageButton.onClick.AddListener(() => this.SetMode(EFightDamageStatisticsMode.AveragePerUnit));
        }

        if (this.rowTemplate != null)
        {
            this.rowTemplate.SetActive(false);
        }

        bool startExpanded = this.bodyRoot == null || this.bodyRoot.gameObject.activeSelf;
        this.SetExpandedInternal(startExpanded, false);
        this.UpdateModeVisual();
        this.Refresh();
    }

    public override void Show()
    {
        base.Show();
        this.gameObject.SetActive(true);
        this.SubscribeStatistics();
        this.Refresh();
    }

    public override void Hide()
    {
        this.UnsubscribeStatistics();
        base.Hide();
        this.gameObject.SetActive(false);
    }

    public void ResetBattleState(bool defaultExpanded)
    {
        this.hasManualOverride = false;
        this.SetExpandedInternal(defaultExpanded, false);
    }

    public void ApplyDefaultExpanded(bool expanded)
    {
        if (this.hasManualOverride)
        {
            return;
        }

        this.SetExpandedInternal(expanded, false);
    }

    public void SetMode(EFightDamageStatisticsMode mode)
    {
        if (this.mode == mode)
        {
            return;
        }

        this.mode = mode;
        this.UpdateModeVisual();
        this.Refresh();
    }

    public void Refresh()
    {
        if (!this.initialized)
        {
            return;
        }

        List<FightRoundDamageTypeStatistics> stats = FightStatisticsMgr.Instance.GetRoundDamageStatistics(this.mode);
        this.EnsureRowCount(stats.Count);

        for (int i = 0; i < this.runtimeRows.Count; i++)
        {
            RuntimeRow row = this.runtimeRows[i];
            bool active = i < stats.Count;
            if (row.root != null)
            {
                row.root.SetActive(active);
            }
            if (!active || row.text == null)
            {
                continue;
            }

            FightRoundDamageTypeStatistics stat = stats[i];
            float value = this.mode == EFightDamageStatisticsMode.AveragePerUnit ? stat.AverageDamage : stat.totalDamage;
            string suffix = this.mode == EFightDamageStatisticsMode.AveragePerUnit ? $" / {stat.UnitCount}{AverageUnitSuffix}" : string.Empty;
            row.text.text = $"{stat.displayName}  {value:F1}{suffix}";
        }

        if (this.emptyText != null)
        {
            this.emptyText.gameObject.SetActive(stats.Count == 0);
        }
    }

    private void OnClickFold()
    {
        this.hasManualOverride = true;
        this.SetExpandedInternal(!this.isExpanded, true);
    }

    private void SetExpandedInternal(bool expanded, bool updateVisualOnly)
    {
        this.isExpanded = expanded;
        if (this.bodyRoot != null)
        {
            this.bodyRoot.gameObject.SetActive(expanded);
        }

        if (this.foldButton != null)
        {
            RectTransform foldRect = this.foldButton.transform as RectTransform;
            if (foldRect != null)
            {
                Image foldImage = this.foldButton.image;
                Sprite foldSprite = foldImage != null ? foldImage.sprite : null;
                bool keepLabelUpright = foldSprite != null &&
                    (foldSprite.name == "img_icon_kj" || foldSprite.name == "img_shtj_icon");
                foldRect.localRotation = Quaternion.Euler(0f, 0f, expanded && !keepLabelUpright ? 180f : 0f);
            }
        }

        if (!updateVisualOnly)
        {
            this.Refresh();
        }
    }

    private void UpdateModeVisual()
    {
        if (this.totalButtonText != null)
        {
            this.totalButtonText.text = this.mode == EFightDamageStatisticsMode.Total ? TotalModeLabel : SwitchToTotalModeLabel;
        }
        if (this.averageButtonText != null)
        {
            this.averageButtonText.text = this.mode == EFightDamageStatisticsMode.AveragePerUnit ? AverageModeLabel : SwitchToAverageModeLabel;
        }
    }

    private void EnsureRowCount(int count)
    {
        while (this.runtimeRows.Count < count)
        {
            this.runtimeRows.Add(this.CreateRow());
        }
    }

    private RuntimeRow CreateRow()
    {
        GameObject rowObject;
        if (this.rowTemplate != null)
        {
            rowObject = Object.Instantiate(this.rowTemplate, this.listRoot);
            rowObject.name = "RuntimeRow";
            rowObject.SetActive(true);
        }
        else
        {
            rowObject = new GameObject("RuntimeRow", typeof(RectTransform), typeof(LayoutElement));
            rowObject.transform.SetParent(this.listRoot, false);
            LayoutElement layoutElement = rowObject.GetComponent<LayoutElement>();
            layoutElement.minHeight = 32f;
        }

        TextMeshProUGUI rowText = rowObject.GetComponentInChildren<TextMeshProUGUI>(true);
        if (rowText == null)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(rowObject.transform, false);
            rowText = textObject.AddComponent<TextMeshProUGUI>();
            rowText.fontSize = 24;
            rowText.alignment = TextAlignmentOptions.Left;
            rowText.color = Color.white;
            if (TMP_Settings.defaultFontAsset != null)
            {
                rowText.font = TMP_Settings.defaultFontAsset;
            }

            RectTransform textRect = rowText.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(0f, 0f);
            textRect.offsetMax = new Vector2(0f, 0f);
        }

        return new RuntimeRow
        {
            root = rowObject,
            text = rowText,
        };
    }

    private void SubscribeStatistics()
    {
        if (this.subscribed || FightStatisticsMgr.Instance == null)
        {
            return;
        }

        FightStatisticsMgr.Instance.ChangeRoundDamageStatistics += this.Refresh;
        this.subscribed = true;
    }

    private void UnsubscribeStatistics()
    {
        if (!this.subscribed || FightStatisticsMgr.Instance == null)
        {
            return;
        }

        FightStatisticsMgr.Instance.ChangeRoundDamageStatistics -= this.Refresh;
        this.subscribed = false;
    }

    private TextMeshProUGUI FindButtonText(Button button)
    {
        if (button == null)
        {
            return null;
        }

        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text == null)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(button.transform, false);
            text = textObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.Center;
            if (TMP_Settings.defaultFontAsset != null)
            {
                text.font = TMP_Settings.defaultFontAsset;
            }

            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }

        return text;
    }
}
