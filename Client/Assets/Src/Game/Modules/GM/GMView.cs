using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.UI.Dropdown;
using UnityEngine.EventSystems;
/// <summary>
/// GM
/// 长工
/// 2022-08-21 20:09
/// </summary>
public class GMView : BaseMaskView
{
    //
    private Transform box;
    //
    private TextMeshProUGUI logTxt;
    private Dropdown propDropdown;

    private TMP_InputField cmdInput;
    private Button cmdOkBtn;
    private Button clearAllBtn;

    private string baseInfoLog = "";
    private bool quickUiBuilt = false;


    public override void Init()
    {
        base.Init();

        this.panelId = PanelId.GM;
        // 统一走 BaseView 的关闭绑定，避免节点缺失时报错
        this.InitClose("closeBtn");

        // 兼容旧逻辑：box 节点在当前 prefab 中不存在，先保留字段以免外部引用
        this.box = this.transform.Find("box");

        // 旧的清档按钮仍保留（也可以通过 cleardata 命令执行）
        this.clearAllBtn = this.transform.Find("clearAllBtn")?.GetComponent<Button>();
        if (this.clearAllBtn != null)
        {
            this.clearAllBtn.onClick.RemoveAllListeners();
            this.clearAllBtn.onClick.AddListener(() =>
            {
                this.ExecuteCommand("cleardata", "");
            });
        }

        logTxt = this.transform.Find("logTxt")?.GetComponent<TextMeshProUGUI>();

        // 把 MoneyBox 输入框升级为“命令行”，避免以后新增功能还要改 prefab
        this.cmdInput = this.transform.Find("MoneyBox/InputField")?.GetComponent<TMP_InputField>();
        this.cmdOkBtn = this.transform.Find("MoneyBox/OkBtn")?.GetComponent<Button>();

        // 运行时改文案，避免不改 prefab 的前提下造成误解
        if (this.cmdInput != null)
        {
            // 兼容：部分 prefab 的 InputField 节点 Layer 不是 UI（会导致某些工程的点击/输入被过滤，手机上无法唤起键盘）
            EnsureLayerRecursive(this.cmdInput.gameObject, 5);

            if (this.cmdInput.placeholder is TextMeshProUGUI ph)
            {
                // 抖音小游戏/WebGL 等环境可能无法弹出系统键盘：提示用下方按钮输入
                bool noSystemKeyboard = IsNoSystemKeyboardEnv();
                ph.text = noSystemKeyboard
                    ? "小游戏环境无系统键盘：用下方按钮选择命令/输入数字后执行"
                    : "输入 GM 命令，例如：help / setmoney 1000 / addmoney 100";
            }

            // 选中时强制激活输入框（移动端更稳，避免选中了但未弹键盘的情况）
            this.cmdInput.onSelect.RemoveAllListeners();
            this.cmdInput.onSelect.AddListener(_ =>
            {
                try
                {
                    // 小游戏平台：优先走平台键盘（抖音 TT / 微信 WX）
                    if (PlatformKeyboard.IsSupported)
                    {
                        PlatformKeyboard.TryShow(
                            this.cmdInput.text ?? "",
                            onInput: (v) => { if (this.cmdInput != null) this.cmdInput.text = v ?? ""; },
                            onConfirm: (v) => { if (this.cmdInput != null) this.cmdInput.text = v ?? ""; },
                            onComplete: (v) => { if (this.cmdInput != null) this.cmdInput.text = v ?? ""; },
                            out _
                        );
                    }

                    this.cmdInput.ActivateInputField();
                    this.cmdInput.MoveTextEnd(false);
                }
                catch { }
            });
        }
        if (this.cmdOkBtn != null)
        {
            var label = this.cmdOkBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "执行";
        }
        if (this.cmdOkBtn != null)
        {
            this.cmdOkBtn.onClick.RemoveAllListeners();
            this.cmdOkBtn.onClick.AddListener(this.OnExecuteInput);
        }
        // Transform box1;
        // string[] resKeys = { EPlayerResourseType.Gold.ToString() };
        // for (int i = 0; i < resKeys.Length; i++)
        // {
        //     string key = resKeys[i];
        //     box1 = box.Find(key);
        //     btn = box1.Find("add").GetComponent<Button>();
        //     btn.onClick.AddListener(() =>
        //     {
        //         this.UpdateRes(key, true);
        //     });
        //     btn = box1.Find("reduce").GetComponent<Button>();
        //     btn.onClick.AddListener(() =>
        //     {
        //         this.UpdateRes(key, false);
        //     });
        // }

        // this.InitGiantlv();

        this.BuildQuickUI();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeMoney()
    {
        int currMoney = PlayerMgr.Instance.vo.Money;
        int textMoney = int.Parse(this.transform.Find("MoneyBox/InputField").GetComponent<TMP_InputField>().text);
        int val = textMoney - currMoney;
        PlayerMgr.Instance.UpdataMoney(val);
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitGiantlv()
    {
        // Dropdown dropdown = box.transform.Find("Prop/Dropdown").GetComponent<Dropdown>();
        // List<OptionData> options = new List<OptionData>();
        // Dictionary<int, ItemRef> Refs = PropMgr.Instance.itemRefs;
        // this.propDropdown = dropdown;

        // OptionData option;
        // foreach (var item in Refs.Values)
        // {
        //     option = new OptionData();
        //     option.text = item.id.ToString();
        //     options.Add(option);
        // }
        // dropdown.options = options;
        // dropdown.onValueChanged.AddListener(OnChangeGiantLv);
        // this.OnChangeGiantLv(dropdown.value);
        // Button btn;
        // btn = this.box.Find("Prop/Btn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnChangeProp);
    }
    public override void Show()
    {
        base.Show();
        this.InitTxt();
    }
    public override void Hide()
    {
        base.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeGiantLv(int index)
    {
        Text txt = this.box.transform.Find("Prop/txt").GetComponent<Text>();
        Dropdown dropdown = this.propDropdown;
        OptionData option = dropdown.options[index];


        // ItemRef Ref = PropMgr.Instance.itemRefs[(int.Parse(option.text))];
        // FishLevelRef Ref = GiantFightMgr.Instance.firstFishLevelRef[(int.Parse(option.text))];
        // txt.text = "" + Ref.name;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnClear()
    {
        // GameData.Instance.OnReset();
        // GameData.Instance.OnSaveAllData();
        GMMgr.Instance.OnClearData();
    }
    /// <summary>
    /// 修改金币
    /// </summary>
    private void UpdataMoney(bool flag)
    {
        Transform box1 = this.box.Find("money");
        Text txt = box1.Find("txt").GetComponent<Text>();
        int money = int.Parse(txt.text);
        if (flag == false)
        {
            money = -money;
        }
        PlayerMgr.Instance.UpdataMoney(money);
    }
    /// <summary>
    /// 
    /// </summary>
    // private void UpdateRes(string key, bool flag)
    // {
    //     Transform box1 = this.box.Find(key);
    //     Text txt = box1.Find("txt").GetComponent<Text>();
    //     int money = int.Parse(txt.text);
    //     if (flag == false)
    //     {
    //         money = -money;
    //     }
    //     PlayerMgr.Instance.OnChangeMoneyByType(key, money);
    // }
    /// <summary>
    /// 
    /// </summary>
    public void SetFPS(bool flag)
    {
        // Debug.Log("fps=" + flag);
        // Toggle fps = this.transform.Find("fpsToggle").GetComponent<Toggle>();
        // GameConfig.Instance.config.fps.isOpen = fps.isOn;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetProfile(bool flag)
    {
        // Debug.Log("fps=" + flag);
        Toggle fps = this.transform.Find("profileToggle").GetComponent<Toggle>();
        // GameConfig.Instance.config.fps = fps.isOn;

        // PostProcessingBehaviour post = GameApp.Instance.mainCamera.GetComponent<PostProcessingBehaviour>();
        //     PostProcessLayer post = GameApp.Instance.mainCamera.GetComponent<PostProcessLayer>();
        //      post.enabled = fps.isOn;
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt()
    {
        string str = "";
        // RectTransform rect = this.GetComponent<RectTransform>();
        GameConfig config = GameConfig.Instance;
        str += "gameUIWidth=" + config.gameUIWidth + "gameUIHeight=" + config.gameUIHeight +
         "WHProportion=" + config.YZProportion + "yToXcoefficient=" + config.yToXcoefficient
         + "uiBL=" + config.uiBL + "uiSize=" + config.uiSize + " uiSizeY=" + config.uiSizeY
        // + "  width=" + rect.sizeDelta.x
        // + "Height=" + rect.sizeDelta.y
        + "safeAreaX=" + Screen.safeArea.x
        + "safeAreaY=" + Screen.safeArea.y
        + "safeAreaW=" + Screen.safeArea.width
        + "safeAreaH=" + Screen.safeArea.height
        ;

        str += "\nSDK =" + SDKMgr.Instance.sdk.name + "\n";

        this.baseInfoLog = str;
        if (this.logTxt != null)
        {
            // 默认展示基础信息 + 命令帮助（方便不改 prefab 也能发现新功能）
            this.logTxt.text = this.baseInfoLog + "\n\n" + GMCommandRegistry.GetHelpText();
        }
        Text txt;
        txt = this.transform.Find("versionTxt").GetComponent<Text>();
        txt.text = "版本号:" + GameConfig.Instance.config.version;

        this.transform.Find("gameTimeTxt").GetComponent<TextMeshProUGUI>().text = "gameTime:" + DateUtils.GetTimeStrByNum(PlayerMgr.Instance.vo.GameTime, 3);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeProp()
    {

        Dropdown dropdown = this.propDropdown;
        int index = dropdown.value;
        OptionData option = dropdown.options[index];

        Text txt = this.box.transform.Find("Prop/txt").GetComponent<Text>();
        int num = int.Parse(txt.text);

        // ItemRef Ref = PropMgr.Instance.itemRefs[(int.Parse(option.text))];
        // PropMgr.Instance.OnChangeItemNum(Ref.id, num);
    }

    private void OnExecuteInput()
    {
        var input = this.cmdInput != null ? (this.cmdInput.text ?? string.Empty).Trim() : string.Empty;
        if (string.IsNullOrEmpty(input))
        {
            this.AppendLog("请输入命令，例如：help / setmoney 1000 / addmoney 100");
            return;
        }

        // 兼容历史：纯数字输入仍视为“设置金币到该值”（原逻辑：输入 - 当前 => delta）
        if (IsPureInt(input))
        {
            if (int.TryParse(input, out var money))
            {
                this.ExecuteCommand("setmoney", money.ToString());
                return;
            }
        }

        var parts = input.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
        var cmd = parts.Length > 0 ? parts[0] : "";
        var arg = parts.Length > 1 ? parts[1] : "";
        this.ExecuteCommand(cmd, arg);
    }

    private void ExecuteCommand(string cmd, string arg)
    {
        if (GMCommandRegistry.TryInvoke(cmd, arg, out var msg))
        {
            this.AppendLog($"[{cmd}] {msg}");
        }
        else
        {
            this.AppendLog($"[{cmd}] 失败: {msg}");
        }
    }

    /// <summary>
    /// 图形化“常用功能”区：不改 Prefab，在运行时创建按钮。
    /// 依赖：prefab 中存在 clearAllBtn 作为按钮样式模板。
    /// </summary>
    private void BuildQuickUI()
    {
        if (this.quickUiBuilt) return;
        this.quickUiBuilt = true;

        var templateBtn = this.transform.Find("clearAllBtn")?.GetComponent<Button>();
        if (templateBtn == null)
        {
            // 没有模板就不构建（避免空引用导致 GM 面板打不开）
            this.AppendLog("[GM] 未找到 clearAllBtn 模板，已跳过图形化按钮区构建。");
            return;
        }

        // 创建容器
        var panelGo = new GameObject("GMQuickPanel");
        var panelRect = panelGo.AddComponent<RectTransform>();
        panelRect.SetParent(this.transform, false);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        // 放在标题下面一点，尽量避开已有控件
        panelRect.anchoredPosition = new Vector2(0, 430);
        panelRect.sizeDelta = new Vector2(760, 260);

        var vlg = panelGo.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 12;
        vlg.padding = new RectOffset(10, 10, 10, 10);
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;

        var fitter = panelGo.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 行1：三个常用按钮
        var row1 = CreateRow(panelRect, "Row1");
        CreateQuickButton(templateBtn, row1, "跳过新手", () => this.ExecuteCommand("skipguide", "true"));
        CreateQuickButton(templateBtn, row1, "解锁所有英雄", () => this.ExecuteCommand("unlockallheroes", ""));
        CreateQuickButton(templateBtn, row1, "清除碎片解锁", () => this.ExecuteCommand("clearfragments", ""));

        var row2 = CreateRow(panelRect, "Row2");
        // 一键常用：固定值（不依赖输入框）
        CreateQuickButton(templateBtn, row2, "+10000金币", () => this.ExecuteCommand("addmoney", "10000"));
        CreateQuickButton(templateBtn, row2, "下一关", () =>
        {
            // 复用 skiplevel：当前 level + 1
            int currLv = 1;
            try
            {
                if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
                {
                    currLv = LevelMgr.Instance.data.levelRef.level;
                }
            }
            catch { }
            this.ExecuteCommand("skiplevel", (currLv + 1).ToString());
        });
        CreateQuickButton(templateBtn, row2, "+20广告券", () => this.ExecuteCommand("addticket", "20"));

        CreateQuickButton(templateBtn, row2, "获得金币(+)", () =>
        {
            var raw = this.cmdInput != null ? (this.cmdInput.text ?? "").Trim() : "";
            if (!int.TryParse(raw, out var v))
            {
                this.AppendLog("请输入金币数量（纯数字），然后点“获得金币(+)”");
                return;
            }
            this.ExecuteCommand("addmoney", v.ToString());
        });
        CreateQuickButton(templateBtn, row2, "设金币(=)", () =>
        {
            var raw = this.cmdInput != null ? (this.cmdInput.text ?? "").Trim() : "";
            if (!int.TryParse(raw, out var v))
            {
                this.AppendLog("请输入金币数量（纯数字），然后点“设金币(=)”");
                return;
            }
            this.ExecuteCommand("setmoney", v.ToString());
        });
        CreateQuickButton(templateBtn, row2, "跳到关卡", () =>
        {
            var raw = this.cmdInput != null ? (this.cmdInput.text ?? "").Trim() : "";
            if (!int.TryParse(raw, out var v) || v <= 0)
            {
                this.AppendLog("请输入目标关卡序号（纯数字，例如 10），然后点“跳到关卡”");
                return;
            }
            this.ExecuteCommand("skiplevel", v.ToString());
        });

        CreateQuickButton(templateBtn, row2, "领广告券", () =>
        {
            var raw = this.cmdInput != null ? (this.cmdInput.text ?? "").Trim() : "";
            if (!int.TryParse(raw, out var v) || v <= 0)
            {
                this.AppendLog("请输入广告券数量（纯数字，例如 5），然后点“领广告券”");
                return;
            }
            this.ExecuteCommand("addticket", v.ToString());
        });

        // 抖音小游戏等“无系统键盘”环境：提供命令模板 + 数字键盘，避免输入框点了不弹键盘
        if (IsNoSystemKeyboardEnv())
        {
            var row3 = CreateRow(panelRect, "Row3_CmdTemplates");
            CreateQuickButton(templateBtn, row3, "help", () => SetCmdText("help"));
            CreateQuickButton(templateBtn, row3, "setmoney", () => SetCmdText("setmoney "));
            CreateQuickButton(templateBtn, row3, "addmoney", () => SetCmdText("addmoney "));
            CreateQuickButton(templateBtn, row3, "addticket", () => SetCmdText("addticket "));
            CreateQuickButton(templateBtn, row3, "skiplevel", () => SetCmdText("skiplevel "));

            var grid = CreateGrid(panelRect, "Row4_Keypad", 4);
            // 1-9
            for (int i = 1; i <= 9; i++)
            {
                int d = i;
                CreateQuickButton(templateBtn, grid, d.ToString(), () => AppendCmdText(d.ToString()));
            }
            CreateQuickButton(templateBtn, grid, "0", () => AppendCmdText("0"));
            CreateQuickButton(templateBtn, grid, "-", () => AppendCmdText("-"));
            CreateQuickButton(templateBtn, grid, "空格", () => AppendCmdText(" "));
            CreateQuickButton(templateBtn, grid, "退格", BackspaceCmdText);
            CreateQuickButton(templateBtn, grid, "清空", () => SetCmdText(""));
        }
    }

    private static RectTransform CreateRow(RectTransform parent, string name)
    {
        var go = new GameObject(name);
        var rect = go.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.sizeDelta = new Vector2(0, 110);

        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 12;
        hlg.padding = new RectOffset(0, 0, 0, 0);
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;

        return rect;
    }

    private static RectTransform CreateGrid(RectTransform parent, string name, int columns)
    {
        var go = new GameObject(name);
        var rect = go.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.sizeDelta = new Vector2(0, 260);

        var grid = go.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, columns);
        grid.spacing = new Vector2(12, 12);
        grid.padding = new RectOffset(0, 0, 0, 0);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.cellSize = new Vector2(170, 90);

        var fitter = go.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return rect;
    }

    private static void CreateQuickButton(Button template, RectTransform parent, string text, Action onClick)
    {
        var go = GameObject.Instantiate(template.gameObject, parent);
        go.name = "Btn_" + text;
        var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        if (onClick != null) btn.onClick.AddListener(() => onClick());

        // 兼容两种文本：Text 或 TMP
        var t = go.GetComponentInChildren<Text>(true);
        if (t != null) t.text = text;
        var tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) tmp.text = text;

        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 90;
    }

    private void AppendLog(string line)
    {
        if (this.logTxt == null) return;
        this.logTxt.text = (this.logTxt.text ?? string.Empty) + "\n" + line;
    }


    private static bool IsPureInt(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        for (int i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (i == 0 && c == '-') continue;
            if (c < '0' || c > '9') return false;
        }
        return true;
    }

    private static void EnsureLayerRecursive(GameObject go, int layer)
    {
        if (go == null) return;
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
        {
            var child = go.transform.GetChild(i);
            if (child != null)
            {
                EnsureLayerRecursive(child.gameObject, layer);
            }
        }
    }

    private static bool IsNoSystemKeyboardEnv()
    {
        // 抖音小游戏（以及部分 WebGL/容器环境）无法弹出系统软键盘：提供自定义输入按钮
        // 若已接入平台键盘（TT/WX），则不认为“无键盘”（走平台键盘即可）。
        if (PlatformKeyboard.IsSupported) return false;
        try
        {
            if (DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.IsInContainerEnv())
            {
                return true;
            }
        }
        catch { }
        return false;
    }

    private void SetCmdText(string s)
    {
        if (this.cmdInput == null) return;
        this.cmdInput.text = s ?? "";
        try
        {
            this.cmdInput.ActivateInputField();
            this.cmdInput.MoveTextEnd(false);
        }
        catch { }
    }

    private void AppendCmdText(string s)
    {
        if (this.cmdInput == null) return;
        this.cmdInput.text = (this.cmdInput.text ?? "") + (s ?? "");
        try { this.cmdInput.MoveTextEnd(false); } catch { }
    }

    private void BackspaceCmdText()
    {
        if (this.cmdInput == null) return;
        var t = this.cmdInput.text ?? "";
        if (t.Length <= 0) return;
        this.cmdInput.text = t.Substring(0, t.Length - 1);
        try { this.cmdInput.MoveTextEnd(false); } catch { }
    }

}
