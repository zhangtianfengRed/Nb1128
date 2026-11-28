using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor GM 工具：
/// - 基础功能与游戏内 GM 一致（改金币/清档标记/跳过新手/FPS 开关）
/// - 按物品ID与数量发放（运行中走 PropMgr；未运行写 PlayerVO/PropVO 存档）
/// - 额外功能：解锁所有兵种
/// - 展示解锁状态（ID + 名称）
/// - 新手引导总开关（GuideDevSettings，仅 Editor/Development Build 生效）
/// </summary>
public class GMEditorWindow : EditorWindow
{
    private const string MenuPath = "Tools/GM工具";
    private const string ClearLocalDataMenuPath = "Tools/清理本地存档";

    // 与 GuideToggleMenu 保持一致，避免两个地方状态不同步
    private const string GuideEditorPrefsKey = "NumberBattle.__DEV_GUIDE_ENABLED__";

    private Vector2 scroll;
    private string filter = "";
    private int targetMoney = 0;
    private int gmGrantItemId = 1001;
    private int gmGrantItemCount = 1;

    // ===== 自动化回归（EditorOnly，PlayMode 下运行）=====
    private int autoLoops = 1;
    private float autoMaxTotalSeconds = 180f;
    private float autoBetweenDelaySeconds = 0.5f;
    private float autoBattleSpeed = 2f;
    private bool autoMoveToBuffTile = true;
    private bool autoPendingStart;
    private bool autoRunning;
    private MonoBehaviour autoHost;
    private Coroutine autoCoroutine;
    private string autoLog = "";

    private bool cachedSkipGuide;
    private bool cachedShowFps;
    private bool cachedGuideEnabled;

    private readonly List<SoldierRow> soldierRows = new List<SoldierRow>();
    private readonly List<FragmentRow> fragmentRows = new List<FragmentRow>();

    [MenuItem(MenuPath, priority = 2001)]
    public static void Open()
    {
        GMEditorWindow win = GetWindow<GMEditorWindow>("GM工具");
        win.minSize = new Vector2(680, 520);
        win.RefreshAll();
        win.Show();
    }

    [MenuItem(ClearLocalDataMenuPath, true)]
    private static bool CanClearLocalData()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(ClearLocalDataMenuPath, priority = 2002)]
    private static void ClearLocalData()
    {
        if (!CanClearLocalData() || !EditorUtility.DisplayDialog(
                "清理本地存档",
                "确定删除当前项目在 Unity 编辑器中的全部 PlayerPrefs？本地游戏进度和游戏设置将被清除，删除后无法撤销。",
                "清理",
                "取消"))
        {
            return;
        }

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("已清理当前项目在 Unity 编辑器中的 PlayerPrefs。");
    }

    private void OnEnable()
    {
        RefreshAll();
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }

    private void OnGUI()
    {
        DrawHeader();

        EditorGUILayout.Space(6);
        DrawBasicGmSection();

        EditorGUILayout.Space(10);
        DrawAutomationToolEntry();

        EditorGUILayout.Space(10);
        DrawGuideSection();

        EditorGUILayout.Space(10);
        DrawUnlockSection();

        EditorGUILayout.Space(10);
        DrawStatusSection();
    }

    private void DrawAutomationToolEntry()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("自动战斗回归", EditorStyles.boldLabel);
            if (GUILayout.Button("打开自动战斗回归工具", GUILayout.Width(220)))
            {
                GMAutoFightRegressionToolWindow.Open();
            }
        }
    }

    private void DrawAutomationSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("自动化回归（Editor 下 Tools 菜单，点击UI驱动）", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("流程：主界面 → 点击开战 → 进入战斗 → 点击开始 → 进入结算 → 点击返回 → 回主界面");

            using (new EditorGUILayout.HorizontalScope())
            {
                autoLoops = Mathf.Max(1, EditorGUILayout.IntField("循环次数", autoLoops, GUILayout.Width(220)));
                autoMaxTotalSeconds = Mathf.Max(30f, EditorGUILayout.FloatField("单局最大时长(s)", autoMaxTotalSeconds, GUILayout.Width(240)));
                autoBetweenDelaySeconds = Mathf.Max(0f, EditorGUILayout.FloatField("间隔(s)", autoBetweenDelaySeconds, GUILayout.Width(200)));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                autoBattleSpeed = Mathf.Clamp(EditorGUILayout.FloatField("自动战斗倍速(x)", autoBattleSpeed, GUILayout.Width(220)), 1f, 10f);
                autoMoveToBuffTile = EditorGUILayout.ToggleLeft("准备阶段挪卡到增益格", autoMoveToBuffTile, GUILayout.Width(220));
                GUILayout.FlexibleSpace();
            }
            if (autoBattleSpeed >= 3f)
            {
                EditorGUILayout.HelpBox("当前倍速>=3x：结果可能受时序影响而出现偏差，请谨慎用于难度定稿。", MessageType.Warning);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = !autoRunning;
                if (GUILayout.Button(Application.isPlaying ? "运行自动回归(PlayMode)" : "进入Play并运行", GUILayout.Width(220)))
                {
                    StartAutoRegression();
                }
                GUI.enabled = autoRunning;
                if (GUILayout.Button("停止", GUILayout.Width(120)))
                {
                    StopAutoRegression();
                }
                GUI.enabled = true;

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("清空日志", GUILayout.Width(120)))
                {
                    autoLog = "";
                }
            }

            // 状态
            string st = autoRunning ? "运行中" : (autoPendingStart ? "等待进入PlayMode..." : "未运行");
            EditorGUILayout.LabelField("状态: " + st);
            if (Application.isPlaying)
            {
                EditorGUILayout.LabelField("Host: " + (autoHost != null ? autoHost.GetType().Name : "<null>"));
            }

            // 日志展示
            using (var sv = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = sv.scrollPosition;
                EditorGUILayout.TextArea(autoLog ?? "", GUILayout.MinHeight(120));
            }

            EditorGUILayout.HelpBox(
                "提示：该自动化仅在 Editor 下运行，不会进包。若某一步卡住，会在日志里显示 TIMEOUT/CLICK EX，便于定位空指针阻塞点。",
                MessageType.Info);
        }
    }

    private void StartAutoRegression()
    {
        autoLog = (autoLog ?? "") + "\n[AutoFight] Start requested...";

        if (!Application.isPlaying)
        {
            autoPendingStart = true;
            EditorApplication.isPlaying = true;
            return;
        }

        StartAutoRegressionInPlayMode();
    }

    private void StartAutoRegressionInPlayMode()
    {
        StopAutoRegression();

        autoHost = ResolveAutoHost();
        if (autoHost == null)
        {
            AppendAutoLog("[AutoFight] FAIL: cannot resolve MonoBehaviour host in play mode (try PublicScript/TimeManager).");
            return;
        }

        autoRunning = true;
        AppendAutoLog($"[AutoFight] RUN host={autoHost.GetType().Name} loops={autoLoops} maxTotalSeconds={autoMaxTotalSeconds} interval={autoBetweenDelaySeconds}");

        autoCoroutine = autoHost.StartCoroutine(GMAutoFightRegression.RunLoop(
            autoHost,
            AppendAutoLog,
            autoLoops,
            autoMaxTotalSeconds,
            autoBetweenDelaySeconds,
            autoBattleSpeed,
            autoMoveToBuffTile));
    }

    private void StopAutoRegression()
    {
        autoPendingStart = false;
        if (autoHost != null && autoCoroutine != null)
        {
            try { autoHost.StopCoroutine(autoCoroutine); } catch { }
        }
        autoCoroutine = null;
        autoRunning = false;
        autoHost = null;
        AppendAutoLog("[AutoFight] STOP");
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (!autoPendingStart) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            autoPendingStart = false;
            // 下一帧再启动，确保单例/PanelMgr 完成初始化
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying)
                {
                    StartAutoRegressionInPlayMode();
                }
            };
        }
    }

    private void AppendAutoLog(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        autoLog = (autoLog ?? "") + "\n" + s;
        try { Repaint(); } catch { }
        try { Debug.Log(s); } catch { }
    }

    private static MonoBehaviour ResolveAutoHost()
    {
        // 优先选“常驻单例”做 coroutine host，避免切场景后被销毁
        try
        {
            if (PublicScript.Instance != null) return PublicScript.Instance;
        }
        catch { }
        try
        {
            if (TimeManager.Instance != null) return TimeManager.Instance;
        }
        catch { }
        try
        {
            // 兜底：随便找一个活着的 MonoBehaviour
            return UnityEngine.Object.FindObjectOfType<MonoBehaviour>();
        }
        catch
        {
            return null;
        }
    }

    private void DrawHeader()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Editor GM 工具", EditorStyles.boldLabel);

            string play = Application.isPlaying ? "PlayMode: 运行中" : "PlayMode: 未运行";
            EditorGUILayout.LabelField(play);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("刷新", GUILayout.Width(120)))
                {
                    RefreshAll();
                }

                GUILayout.FlexibleSpace();

                filter = EditorGUILayout.TextField("搜索(名称/ID)", filter);
            }
        }
    }

    private void DrawBasicGmSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("基础GM（与游戏内一致）", EditorStyles.boldLabel);

            // 金币
            using (new EditorGUILayout.HorizontalScope())
            {
                int currentMoney = GetCurrentMoney();
                EditorGUILayout.LabelField($"当前金币: {currentMoney}", GUILayout.Width(180));
                targetMoney = EditorGUILayout.IntField("目标金币", targetMoney);
                if (GUILayout.Button("设置金币", GUILayout.Width(120)))
                {
                    SetMoney(targetMoney);
                    RefreshAll();
                }
            }

            // 指定物品发放（与游戏内 PropMgr / GM additem 一致）
            using (new EditorGUILayout.HorizontalScope())
            {
                gmGrantItemId = EditorGUILayout.IntField("物品ID", gmGrantItemId);
                gmGrantItemCount = EditorGUILayout.IntField("数量", gmGrantItemCount);
                if (GUILayout.Button("发放物品", GUILayout.Width(100)))
                {
                    GrantItemByIdAndCount(gmGrantItemId, gmGrantItemCount);
                    RefreshAll();
                }
            }
            EditorGUILayout.HelpBox(
                "运行中：经 PropMgr 发放（金币/钻石/积分会同步到 PlayerVO，礼包类会按表解包）。未运行：直接写入本地存档（无解包流程）。数量可为负用于扣除。",
                MessageType.Info);

            // 跳过新手（GMVO）
            bool nextSkipGuide = EditorGUILayout.ToggleLeft("跳过新手（GMVO.SkipGuide）", cachedSkipGuide);
            if (nextSkipGuide != cachedSkipGuide)
            {
                SetSkipGuide(nextSkipGuide);
                cachedSkipGuide = nextSkipGuide;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("跳过当前关（PlayMode）", GUILayout.Width(220)))
                {
                    SkipCurrentLevelInPlayMode();
                    RefreshAll();
                }
                if (GUILayout.Button("立即胜利（PlayMode）", GUILayout.Width(220)))
                {
                    WinCurrentFightInPlayMode();
                    RefreshAll();
                }
                if (GUILayout.Button("立即失败（PlayMode）", GUILayout.Width(220)))
                {
                    FailCurrentFightInPlayMode();
                    RefreshAll();
                }
            }

            // FPS（GMVO.ShowFps）
            bool nextShowFps = EditorGUILayout.ToggleLeft("显示FPS（GMVO.ShowFps）", cachedShowFps);
            if (nextShowFps != cachedShowFps)
            {
                SetShowFps(nextShowFps);
                cachedShowFps = nextShowFps;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("标记清档（下次启动生效）", GUILayout.Width(220)))
                {
                    MarkClearData();
                }
                if (GUILayout.Button("打开游戏内GM面板(PlayMode)", GUILayout.Width(220)))
                {
                    OpenInGameGmPanel();
                }
            }

            EditorGUILayout.HelpBox(
                "说明：清档标记=GMVO.IsClearData=1，会在下次 GameData.Init 时触发全存档 OnReset。",
                MessageType.Info);
        }
    }

    private void DrawGuideSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("新手引导开关（开发期总开关）", EditorStyles.boldLabel);

            bool next = EditorGUILayout.ToggleLeft("启用引导（GuideDevSettings / Tools/新手引导/启用）", cachedGuideEnabled);
            if (next != cachedGuideEnabled)
            {
                SetGuideEnabled(next);
                cachedGuideEnabled = next;
            }

            EditorGUILayout.HelpBox(
                "该开关仅在 Editor/Development Build 生效（Release 永远视为启用）。\n" +
                "引导是否真正触发还会受 GMVO.SkipGuide 影响。",
                MessageType.Info);
        }
    }

    private void DrawUnlockSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("解锁工具", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("解锁所有兵种", GUILayout.Width(160)))
                {
                    UnlockAllSoldiers();
                    RefreshAll();
                }
                // GM工具：英雄碎片解锁（掉落池）相关功能临时隐藏
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("刷新每日商店（PlayMode）", GUILayout.Width(220)))
                {
                    RefreshDailyShop();
                }
            }

        }
    }

    private void DrawStatusSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("解锁状态展示", EditorStyles.boldLabel);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawSoldierList();
            EditorGUILayout.EndScrollView();
        }
    }

    private void DrawSoldierList()
    {
        EditorGUILayout.LabelField($"兵种（{soldierRows.Count}）", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label("解锁", GUILayout.Width(40));
            GUILayout.Label("兵种ID", GUILayout.Width(80));
            GUILayout.Label("名称", GUILayout.Width(220));
            GUILayout.Label("存档等级", GUILayout.Width(80));
            GUILayout.FlexibleSpace();
        }

        string f = (filter ?? "").Trim();
        for (int i = 0; i < soldierRows.Count; i++)
        {
            SoldierRow r = soldierRows[i];
            if (!PassFilter(f, r.soliderType.ToString(), r.name))
                continue;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(r.unlocked ? "√" : "×", GUILayout.Width(40));
                GUILayout.Label(r.soliderType.ToString(), GUILayout.Width(80));
                GUILayout.Label(r.name ?? "", GUILayout.Width(220));
                GUILayout.Label(r.level.ToString(), GUILayout.Width(80));
                GUILayout.FlexibleSpace();
            }
        }
    }

    private void DrawFragmentList()
    {
        EditorGUILayout.LabelField($"英雄碎片（{fragmentRows.Count}）", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label("解锁", GUILayout.Width(40));
            GUILayout.Label("碎片ID(ItemId)", GUILayout.Width(120));
            GUILayout.Label("名称", GUILayout.Width(260));
            GUILayout.FlexibleSpace();
        }

        string f = (filter ?? "").Trim();
        for (int i = 0; i < fragmentRows.Count; i++)
        {
            FragmentRow r = fragmentRows[i];
            if (!PassFilter(f, r.itemId.ToString(), r.name))
                continue;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(r.unlocked ? "√" : "×", GUILayout.Width(40));
                GUILayout.Label(r.itemId.ToString(), GUILayout.Width(120));
                GUILayout.Label(r.name ?? "", GUILayout.Width(260));
                GUILayout.FlexibleSpace();
            }
        }
    }

    private static bool PassFilter(string f, string idText, string name)
    {
        if (string.IsNullOrEmpty(f)) return true;
        if (!string.IsNullOrEmpty(idText) && idText.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(name) && name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    private void RefreshAll()
    {
        // 读取开关（不依赖 PlayMode）
        cachedGuideEnabled = GetGuideEnabled();
        cachedSkipGuide = GetSkipGuide();
        cachedShowFps = GetShowFps();
        targetMoney = GetCurrentMoney();

        // 构建列表（可能需要读 Resources/Ref JSON）
        soldierRows.Clear();
        fragmentRows.Clear();

        try
        {
            EnsureRefSystemReadyForEditor();
            BuildSoldierRows();
        }
        catch (Exception e)
        {
            Debug.LogError("GMEditorWindow.RefreshAll 失败: " + e);
        }
    }

    private static void EnsureRefSystemReadyForEditor()
    {
        // RefMgr -> JsonMgr -> ResMgr.GetAssetCache 依赖 ResMgr.Init() 初始化内部字典
        // PlayMode 下由 MgrCenter 负责初始化；EditMode 需要这里兜底一次
        if (!Application.isPlaying)
        {
            ResMgr.Instance.Init();
        }
    }

    #region 基础 GM（与游戏内一致）

    private static int GetCurrentMoney()
    {
        if (Application.isPlaying && PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            return PlayerMgr.Instance.vo.Money;
        }
        PlayerVO vo = new PlayerVO();
        vo.getData();
        return vo.Money;
    }

    private static void SetMoney(int money)
    {
        if (money < 0) money = 0;

        if (Application.isPlaying && PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
        {
            int curr = PlayerMgr.Instance.vo.Money;
            int delta = money - curr;
            PlayerMgr.Instance.UpdataMoney(delta);
            return;
        }

        PlayerVO vo = new PlayerVO();
        vo.getData();
        vo.Money = money;
    }

    /// <summary>
    /// 发放或扣除物品：PlayMode 走 PropMgr；否则改 PlayerVO/PropVO 存档。
    /// </summary>
    private static void GrantItemByIdAndCount(int itemId, int count)
    {
        if (count == 0)
        {
            Debug.LogWarning("GM工具：数量为 0，已忽略。");
            return;
        }

        if (Application.isPlaying)
        {
            if (PropMgr.Instance == null)
            {
                Debug.LogWarning("GM工具：运行中但 PropMgr 未初始化，无法发放物品。");
                return;
            }
            int before = PropMgr.Instance.GetItemNum(itemId);
            PropMgr.Instance.OnChangeItemNum(itemId, count);
            int after = PropMgr.Instance.GetItemNum(itemId);
            Debug.Log($"GM工具：物品 id={itemId} 数量 {before} -> {after}（变化 {count}）");
            return;
        }

        try
        {
            GrantItemOfflineWriteSave(itemId, count);
            Debug.Log($"GM工具（未运行）：已写入物品 id={itemId}，增量 {count}（已保存至本地存档）。");
        }
        catch (Exception e)
        {
            Debug.LogError("GM工具：离线写入物品失败: " + e);
        }
    }

    private static void GrantItemOfflineWriteSave(int itemId, int count)
    {
        int goldId = (int)EPlayerResourseType.Gold;
        int diamondId = (int)EPlayerResourseType.Dimond;
        int scoreId = (int)EPlayerResourseType.Score;

        if (itemId == goldId)
        {
            PlayerVO vo = new PlayerVO();
            vo.getData();
            if (vo.Money + count > 0)
            {
                vo.Money += count;
            }
            else
            {
                vo.Money = 0;
            }
            return;
        }

        if (itemId == diamondId)
        {
            PlayerVO vo = new PlayerVO();
            vo.getData();
            int next = vo.Diamond + count;
            vo.Diamond = next < 0 ? 0 : next;
            return;
        }

        if (itemId == scoreId)
        {
            PlayerVO vo = new PlayerVO();
            vo.getData();
            int next = vo.Score + count;
            vo.Score = next < 0 ? 0 : next;
            return;
        }

        PropVO pvo = new PropVO();
        pvo.getData();
        Dictionary<int, int> dict = ParseItemListStrToDict(pvo.ItemListStr);
        if (!dict.ContainsKey(itemId))
        {
            dict[itemId] = 0;
        }
        dict[itemId] += count;
        if (dict[itemId] <= 0)
        {
            dict.Remove(itemId);
        }
        pvo.ItemListStr = SerializeItemDictToListStr(dict);
    }

    private static Dictionary<int, int> ParseItemListStrToDict(string list)
    {
        var d = new Dictionary<int, int>();
        if (string.IsNullOrEmpty(list))
        {
            return d;
        }
        string[] disStrs = StringUtils.SpriteToString(list, ';');
        int length = disStrs.Length - 1;
        for (int i = 0; i < length; i++)
        {
            if (string.IsNullOrEmpty(disStrs[i]))
            {
                continue;
            }
            int[] diss = StringUtils.SpriteToInt(disStrs[i], ',');
            if (diss.Length >= 2)
            {
                d[diss[0]] = diss[1];
            }
        }
        return d;
    }

    private static string SerializeItemDictToListStr(Dictionary<int, int> dict)
    {
        string list = "";
        foreach (KeyValuePair<int, int> item in dict)
        {
            list += item.Key.ToString() + "," + item.Value.ToString() + ";";
        }
        return list;
    }

    private static bool GetSkipGuide()
    {
        if (Application.isPlaying && GMMgr.Instance != null && GMMgr.Instance.vo != null)
        {
            return GMMgr.Instance.vo.SkipGuide == 1;
        }
        GMVO vo = new GMVO();
        vo.getData();
        return vo.SkipGuide == 1;
    }

    private static void SetSkipGuide(bool skip)
    {
        if (Application.isPlaying && GMMgr.Instance != null)
        {
            GMMgr.Instance.OnChangeSkipGuide(skip);
            return;
        }
        GMVO vo = new GMVO();
        vo.getData();
        vo.SkipGuide = skip ? 1 : 0;
    }

    private static bool GetShowFps()
    {
        if (Application.isPlaying && GMMgr.Instance != null && GMMgr.Instance.vo != null)
        {
            return GMMgr.Instance.vo.ShowFps == 1;
        }
        GMVO vo = new GMVO();
        vo.getData();
        return vo.ShowFps == 1;
    }

    private static void SetShowFps(bool show)
    {
        if (Application.isPlaying && GMMgr.Instance != null)
        {
            GMMgr.Instance.OnChangeSkipFPS(show);
            return;
        }
        GMVO vo = new GMVO();
        vo.getData();
        vo.ShowFps = show ? 1 : 0;
    }

    private static void MarkClearData()
    {
        if (Application.isPlaying && GMMgr.Instance != null && GMMgr.Instance.vo != null)
        {
            GMMgr.Instance.OnClearData();
            return;
        }
        GMVO vo = new GMVO();
        vo.getData();
        vo.IsClearData = 1;
    }

    private static void OpenInGameGmPanel()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("打开游戏内GM面板需要在 PlayMode 运行中。");
            return;
        }
        try
        {
            PanelOpen.GM();
        }
        catch (Exception e)
        {
            Debug.LogError("打开 GM 面板失败: " + e);
        }
    }

    private static void SkipCurrentLevelInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("跳过当前关需要在 PlayMode 运行中。");
            return;
        }

        if (LevelMgr.Instance == null || LevelMgr.Instance.data == null || LevelMgr.Instance.data.levelRef == null)
        {
            Debug.LogWarning("LevelMgr 尚未准备好（levelRef 为空），无法跳过当前关。");
            return;
        }

        int currId = LevelMgr.Instance.data.levelRef.id;
        int currLv = LevelMgr.Instance.data.levelRef.level;
        int nextId = LevelMgr.Instance.data.levelRef.nextId;

        // 1) 推进关卡存档（标记通关 + 切到下一关）
        LevelMgr.Instance.OnNextLevel(currId);

        // 2) 若当前在战斗中，尽量结束战斗并回到主界面（避免残留 Panel/Addressables）
        try
        {
            if (FightMgr.Instance != null)
            {
                FightMgr.Instance.OnEndFight();
            }

            // 释放本次战斗预加载资源，并销毁 FightPanel/Scene（对齐结算面板的退出逻辑）
            FightUnitAddressablesPreloader.ReleaseFightPreloadedAssets(true);
            if (PanelMgr.Instance != null)
            {
                PanelMgr.Instance.DisposePanelIfExists(PanelId.Fight);
            }
            PanelOpen.Main();
        }
        catch (Exception e)
        {
            Debug.LogWarning("跳过当前关：战斗退出/回主界面过程出现异常（可忽略）：\n" + e);
        }

        Debug.Log($"已跳过当前关：id={currId} lv={currLv} -> nextId={nextId}");
    }

    private static void WinCurrentFightInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("立即胜利需要在 PlayMode 运行中。");
            return;
        }
        if (FightMgr.Instance == null || FightMgr.Instance.data == null)
        {
            Debug.LogWarning("FightMgr 尚未准备好，无法触发立即胜利。");
            return;
        }
        if (!FightMgr.Instance.data.isStart)
        {
            Debug.LogWarning("当前不在战斗中（isStart=false），无需立即胜利。");
            return;
        }

        try
        {
            // 对齐正常胜利链路：结束战斗 -> 记录关卡结果 -> 打开结算面板
            FightMgr.Instance.OnEndFight();
            FightMgr.Instance.OnEnterLevelResult(true);
            PanelOpen.FightBalance(EFightBalanceType.Win);
        }
        catch (Exception e)
        {
            Debug.LogError("立即胜利失败: " + e);
        }
    }

    private static void FailCurrentFightInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("立即失败需要在 PlayMode 运行中。");
            return;
        }
        if (FightMgr.Instance == null || FightMgr.Instance.data == null)
        {
            Debug.LogWarning("FightMgr 尚未准备好，无法触发立即失败。");
            return;
        }
        if (!FightMgr.Instance.data.isStart)
        {
            Debug.LogWarning("当前不在战斗中（isStart=false），无需立即失败。");
            return;
        }

        try
        {
            FightMgr.Instance.OnEndFight();
            FightMgr.Instance.OnEnterLevelResult(false);
            PanelOpen.FightBalance(EFightBalanceType.Fail);
        }
        catch (Exception e)
        {
            Debug.LogError("立即失败失败: " + e);
        }
    }

    #endregion

    #region GuideDevSettings 开关

    private static bool GetGuideEnabled()
    {
        // 以 EditorPrefs 为主（与菜单勾选保持一致），同时它会被同步到 PlayerPrefs 供运行态读取
        return EditorPrefs.GetBool(GuideEditorPrefsKey, true);
    }

    private static void SetGuideEnabled(bool enabled)
    {
        EditorPrefs.SetBool(GuideEditorPrefsKey, enabled);
        GuideDevSettings.SetGuideEnabled(enabled);
    }

    #endregion

    #region 解锁（兵种 / 英雄碎片）

    private static Dictionary<int, int> ParseSoldierLvList(string raw)
    {
        Dictionary<int, int> map = new Dictionary<int, int>();
        if (string.IsNullOrEmpty(raw)) return map;

        // 格式：type:lv,type:lv,
        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (string.IsNullOrEmpty(p)) continue;
            string[] kv = p.Split(':');
            if (kv == null || kv.Length < 2) continue;
            int type, lv;
            if (int.TryParse(kv[0], out type) && int.TryParse(kv[1], out lv))
            {
                map[type] = lv;
            }
        }
        return map;
    }

    private static HashSet<int> ParseFragmentList(string raw)
    {
        HashSet<int> set = new HashSet<int>();
        if (string.IsNullOrEmpty(raw)) return set;
        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (string.IsNullOrEmpty(p)) continue;
            int v;
            if (int.TryParse(p, out v) && v > 0) set.Add(v);
        }
        return set;
    }

    private static string BuildFragmentList(HashSet<int> set)
    {
        if (set == null || set.Count == 0) return "";
        List<int> list = new List<int>(set);
        list.Sort();
        string s = "";
        for (int i = 0; i < list.Count; i++)
        {
            s += list[i].ToString() + ",";
        }
        return s;
    }

    private void UnlockAllSoldiers()
    {
        EnsureRefSystemReadyForEditor();

        // PlayMode 优先走运行中 VO（同时刷新 SoliderMgr 缓存）
        SoliderVO vo = null;
        if (Application.isPlaying && SoliderMgr.Instance != null && SoliderMgr.Instance.vo != null)
        {
            vo = SoliderMgr.Instance.vo;
        }
        else
        {
            vo = new SoliderVO();
            vo.getData();
        }
        Dictionary<int, int> current = ParseSoldierLvList(vo.SoliderLvList);

        // 从配置表提取所有兵种类型，以及该类型“最小可解锁等级”
        Dictionary<int, int> minUnlockLevelByType = GetMinUnlockLevelByType();
        List<int> types = new List<int>(minUnlockLevelByType.Keys);
        types.Sort();

        string nextRaw = "";
        for (int i = 0; i < types.Count; i++)
        {
            int type = types[i];
            int minLv = minUnlockLevelByType[type];
            int currLv = 0;
            current.TryGetValue(type, out currLv);
            int nextLv = Mathf.Max(currLv, minLv);
            if (nextLv <= 0) nextLv = minLv > 0 ? minLv : 1;
            nextRaw += type.ToString() + ":" + nextLv.ToString() + ",";
        }

        vo.SoliderLvList = nextRaw;
        Debug.Log($"解锁所有兵种完成：共 {types.Count} 个兵种类型。");

        // 运行中：让兵种界面立刻刷新解锁状态
        if (Application.isPlaying && SoliderMgr.Instance != null)
        {
            SoliderMgr.Instance.ReloadFromVO();
        }
    }

    private static Dictionary<int, int> GetMinUnlockLevelByType()
    {
        Dictionary<int, int> map = new Dictionary<int, int>();
        Dictionary<int, SoliderRef> refs = RefMgr.Instance.GetSoliderRefs();
        foreach (var r in refs.Values)
        {
            if (r == null) continue;
            if (r.soliderType > 2000) continue; // 排除怪物
            if (r.quality != 1) continue;      // 以基础品质作为“兵种类型”的解锁口径

            int type = r.soliderType;
            if (r.level <= 0) continue;        // lv=0 视为未解锁占位

            if (!map.ContainsKey(type))
            {
                map[type] = r.level;
            }
            else
            {
                if (r.level < map[type]) map[type] = r.level;
            }
        }

        // 兜底：若出现没有 >0 等级的类型（理论上不应发生），默认 1
        List<int> keys = new List<int>(map.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            if (map[keys[i]] <= 0) map[keys[i]] = 1;
        }
        return map;
    }

    private void UnlockAllFragments()
    {
        Debug.LogWarning("GM工具：英雄碎片解锁（掉落池）相关功能已临时屏蔽。");
        return;
    }

    private static void RefreshDailyShop()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("刷新每日商店需要在 PlayMode 运行中。");
            return;
        }
        if (ShopMgr.Instance == null || ShopMgr.Instance.vo == null)
        {
            Debug.LogWarning("商城管理器尚未初始化，无法刷新每日商店。");
            return;
        }

        // 对齐“今日日期”，避免下一次 CheckDailyRefresh 再次触发一次跨天刷新
        string today = DateTime.Now.Date.ToString("yyyy-MM-dd");
        ShopMgr.Instance.vo.LastRefreshDate = today;
        ShopMgr.Instance.RefreshAllShopItems();

        // 同时刷新每日奖励（对齐日期 + 重置轮次 + 重新生成奖励）
        ShopMgr.Instance.vo.DailyRewardDate = today;
        ShopMgr.Instance.vo.DailyRewardCurrRound = 0;
        ShopMgr.Instance.RefreshAllDailyRewardItems();
    }

    #endregion

    #region 状态列表构建

    private void BuildSoldierRows()
    {
        SoliderVO vo = new SoliderVO();
        vo.getData();
        Dictionary<int, int> current = ParseSoldierLvList(vo.SoliderLvList);

        // 兵种类型 -> 名称：取基础品质(quality=1)下最小 level>0 的 ref.name
        Dictionary<int, string> nameByType = new Dictionary<int, string>();
        Dictionary<int, int> minLvByType = new Dictionary<int, int>();

        Dictionary<int, SoliderRef> refs = RefMgr.Instance.GetSoliderRefs();
        foreach (var r in refs.Values)
        {
            if (r == null) continue;
            if (r.soliderType > 2000) continue;
            if (r.quality != 1) continue;
            if (r.level <= 0) continue;

            int type = r.soliderType;
            int lv = r.level;
            if (!minLvByType.ContainsKey(type) || lv < minLvByType[type])
            {
                minLvByType[type] = lv;
                nameByType[type] = r.name;
            }
        }

        List<int> types = new List<int>(minLvByType.Keys);
        types.Sort();
        for (int i = 0; i < types.Count; i++)
        {
            int type = types[i];
            int lv = 0;
            current.TryGetValue(type, out lv);
            bool unlocked = lv > 0;
            soldierRows.Add(new SoldierRow
            {
                soliderType = type,
                name = nameByType.ContainsKey(type) ? nameByType[type] : "",
                level = lv,
                unlocked = unlocked
            });
        }
    }

    private void BuildFragmentRows()
    {
        // GM工具：英雄碎片解锁（掉落池）相关功能已临时屏蔽
        return;
    }

    private struct SoldierRow
    {
        public int soliderType;
        public string name;
        public int level;
        public bool unlocked;
    }

    private struct FragmentRow
    {
        public int itemId;
        public string name;
        public bool unlocked;
    }

    #endregion
}

public class GMAutoFightRegressionToolWindow : EditorWindow
{
    private const string MenuPath = "Tools/自动战斗回归工具";
    private const string PrefPrefix = "NB.AutoFightRegression.";
    private const string PrefLastReportPath = PrefPrefix + "lastReportPath";
    private const string PrefLastNurtureReportPath = PrefPrefix + "lastNurtureReportPath";

    private string maxSegmentIdInput = "";
    private float maxBattleSeconds = 360f;
    private float betweenBattleDelay = 2f;
    private float battleSpeed = 2f;
    private bool moveToBuffTile = true;
    private int adBudgetMaxPerSegment = 0;
    private int adBudgetMaxPerSimDay = 0;
    private int adBudgetMaxPerBattle = 0;
    private bool nurtureEnableAdGold = true;
    private bool nurtureEnableAdDailyReward = true;
    private bool nurtureEnableAdShopBuy = true;
    private bool nurtureForceRefreshShopPerLevel = false;
    private int nurtureMinGoldReserve = 300;
    private float nurtureMaxGoldSpendRatioPerBattle = 0.6f;
    private float nurtureReserveByNextUpgradeFactor = 1.2f;
    private float nurtureReserveByRecentBattleGainDays = 1.0f;
    private int nurtureRecentBattleGainWindow = 6;
    private float nurtureFragmentSpendRatio = 0.25f;
    private int nurtureStopLossWindow = 3;
    private float nurtureStopLossBudgetScale = 0.65f;
    private bool levelCurveEvalMode = true;
    private float levelCurveEvalNurtureAdProb = 0.1f;
    private bool levelCurveEvalDisableNurtureAds = false;
    private bool dynamicBehaviorEnable = true;
    private bool dynamicStrategyLearningEnable = true;
    private float dynamicSkillInitial = 0.2f;
    private float dynamicFightAdThresholdInitial = 0.9f;
    private float dynamicNurtureAdThresholdInitial = 0.9f;
    private float dynamicExploreRateStart = 0.35f;
    private float dynamicExploreRateEnd = 0.08f;
    private float dynamicSkillGainOnWin = 0.045f;
    private float dynamicSkillDecayOnFail = 0.015f;
    private float dynamicFrustrationGainOnFail = 0.2f;
    private float dynamicFrustrationDecayOnWin = 0.12f;
    private float dynamicFightFatigueGainPerAd = 0.1f;
    private float dynamicNurtureFatigueGainPerAd = 0.12f;
    private float dynamicFatigueDecayPerBattle = 0.06f;
    private int simDayBaseBattlesThreshold = 12;
    private int simDayBattleThresholdGrowthEveryTotalGames = 120;
    private int simDayMinBattlesBeforeProb = 2;
    private float simDayFatigueGainBase = 0.04f;
    private float simDayFatigueGainOnFail = 0.14f;
    private float simDayFatigueGainOnAd = 0.06f;
    private float simDayFatigueReliefOnWin = 0.08f;
    private float simDayDecisionBias = -1.25f;
    private float simDayDecisionWeightFatigue = 2.2f;
    private float simDayDecisionWeightFrustration = 0.9f;
    private float simDayDecisionWeightLossStreak = 0.8f;
    private float simDayDecisionWeightRecentWinRate = 0.75f;
    private int playerTotalGamesBase = 0;
    private bool simDayAdvanceRefreshShop = true;

    private readonly GMAutoFightRegression.RegressionSettings regressionSettings = new GMAutoFightRegression.RegressionSettings();
    private readonly GMAutoFightRegression.AllyArrangeSettings runBaselineAllyArrange = new GMAutoFightRegression.AllyArrangeSettings();
    private readonly GMAutoFightRegression.AdTilePolicySettings runBaselineAdPolicy = new GMAutoFightRegression.AdTilePolicySettings();
    private bool hasRunBaselineRegressionSettings;
    private bool hasRunBaselineRuntimeSwitches;
    private bool runBaselineDynamicBehaviorEnable;
    private bool runBaselineDynamicStrategyLearningEnable;
    private bool runBaselineNurtureEnableAdGold;
    private bool runBaselineNurtureEnableAdDailyReward;
    private bool runBaselineNurtureEnableAdShopBuy;
    private bool runCurveEvalMode;
    private float runCurveEvalNurtureAdProb = 0.1f;
    private bool runCurveEvalDisableNurtureAds;
    private string runModeLabel = "";

    private bool pendingStart;
    private bool running;
    private MonoBehaviour host;
    private Coroutine coroutine;
    private Vector2 logScroll;
    private string logText = "";

    private readonly Dictionary<int, LevelStats> levelStats = new Dictionary<int, LevelStats>();
    private int runStartLevel;
    private int? runMaxSegmentId;
    private string runStartedAt = "";
    private string lastReportPath = "";
    private string lastNurtureReportPath = "";
    private bool reportFlushedThisRun;
    private bool nurtureReportFlushedThisRun;
    private readonly List<NurtureOpRecord> nurtureOps = new List<NurtureOpRecord>(256);
    private int nurtureAdCount;
    private int fragmentGoldBuyCount;
    private int fragmentGoldBuyEffectiveCount;
    private int fragmentGoldBuyRedundantCount;
    private int fragmentGoldBuyWhenMoneyShortCount;
    private int nurtureMoneyShortageGoldResolvedCount;
    private int nurtureMoneyShortageBreakCount;
    private int nurtureShopLockedSkipCount;
    private int nurtureStopLossTriggeredCount;
    private int nurtureFragmentBuyBlockedByPolicyCount;
    private readonly Dictionary<string, int> nurtureAdContentCounts = new Dictionary<string, int>(8);
    private readonly Dictionary<int, int> adBudgetUsedBySegment = new Dictionary<int, int>(64);
    private readonly Dictionary<int, int> adBudgetUsedBySimDay = new Dictionary<int, int>(64);
    private readonly Dictionary<int, int> nurtureAdUsedBySimDay = new Dictionary<int, int>(64);
    private readonly HashSet<int> nurtureRefreshedLevels = new HashSet<int>();
    private readonly HashSet<int> nurtureShopLockedHintLevels = new HashSet<int>();
    private int currentSimDay = 1;
    private int simulatedBattleCount;
    private int playerTotalGamesRuntime;
    private int simDayBattleCount;
    private int simDayFailCount;
    private float simDayFatigue;
    private float simDayLastNextDayProb;
    private float simDayLastDecisionScore;
    private int simDayLossStreak;
    private readonly List<int> simDayRecentOutcomes = new List<int>(8);
    private readonly List<SimDayTransitionRecord> simDayTransitions = new List<SimDayTransitionRecord>(64);
    private readonly List<StrategyProfile> strategyProfiles = new List<StrategyProfile>(12);
    private readonly Dictionary<string, StrategyStat> strategyStats = new Dictionary<string, StrategyStat>(16);
    private readonly List<BattleBehaviorRecord> battleBehaviorRecords = new List<BattleBehaviorRecord>(512);
    private readonly Dictionary<int, int> lastEnemyTypeLevelSnapshot = new Dictionary<int, int>(64);
    private BehaviorRuntimeState behaviorState;
    private int strategyExploreCount;
    private int strategyExploitCount;
    private static bool s_shopReflectInitialized;
    private static MethodInfo s_shopGrantItemMethod;
    private static MethodInfo s_shopClaimRoundRewardsMethod;
    private static FieldInfo s_shopDailyRewardRefsByRoundField;
    private const int NurtureShopUnlockNeedLevel = 2;

    [MenuItem(MenuPath, priority = 2100)]
    public static void Open()
    {
        var win = GetWindow<GMAutoFightRegressionToolWindow>("自动战斗回归");
        win.minSize = new Vector2(760, 520);
        win.Show();
    }

    private void OnEnable()
    {
        if (regressionSettings.allyArrange == null) regressionSettings.allyArrange = new GMAutoFightRegression.AllyArrangeSettings();
        if (regressionSettings.adTilePolicy == null) regressionSettings.adTilePolicy = new GMAutoFightRegression.AdTilePolicySettings();
        LoadPrefs();
        InitializeBehaviorState();
        lastReportPath = EditorPrefs.GetString(PrefLastReportPath, "");
        lastNurtureReportPath = EditorPrefs.GetString(PrefLastNurtureReportPath, "");

        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        SavePrefs();
    }

    private void OnGUI()
    {
        DrawHeader();
        EditorGUILayout.Space(8);
        DrawBaseConfig();
        EditorGUILayout.Space(8);
        DrawAllyAiConfig();
        EditorGUILayout.Space(8);
        DrawAdPolicyConfig();
        EditorGUILayout.Space(8);
        DrawNurtureStrategyConfig();
        EditorGUILayout.Space(8);
        DrawRunButtons();
        EditorGUILayout.Space(8);
        DrawLog();
    }

    private void DrawHeader()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("自动战斗回归", EditorStyles.boldLabel);
            string st = running ? "运行中" : (pendingStart ? "等待进入 PlayMode..." : "未运行");
            EditorGUILayout.LabelField($"状态: {st}");
            EditorGUILayout.LabelField($"PlayMode: {(Application.isPlaying ? "运行中" : "未运行")}");
            string mode = string.IsNullOrEmpty(runModeLabel) ? (levelCurveEvalMode ? "关卡曲线评估模式" : "动态学习模式") : runModeLabel;
            EditorGUILayout.LabelField($"运行模式: {mode}");
        }
    }

    private void DrawBaseConfig()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("回归范围", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"当前起始关卡: {GetCurrentLevelText()}", GUILayout.Width(220));
                maxSegmentIdInput = EditorGUILayout.TextField("最大段位ID(可空)", maxSegmentIdInput, GUILayout.Width(280));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                maxBattleSeconds = Mathf.Max(30f, EditorGUILayout.FloatField("单局最大时长(s)", maxBattleSeconds, GUILayout.Width(240)));
                betweenBattleDelay = Mathf.Max(0f, EditorGUILayout.FloatField("局间隔(s)", betweenBattleDelay, GUILayout.Width(220)));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                battleSpeed = Mathf.Clamp(EditorGUILayout.FloatField("自动战斗倍速(x)", battleSpeed, GUILayout.Width(240)), 1f, 10f);
                moveToBuffTile = EditorGUILayout.ToggleLeft("准备阶段执行自动布阵", moveToBuffTile, GUILayout.Width(220));
            }
            if (battleSpeed >= 3f)
            {
                EditorGUILayout.HelpBox("当前倍速>=3x：可能出现流程时序偏差，建议仅用于冒烟验证。", MessageType.Warning);
            }
        }
    }

    private void DrawAllyAiConfig()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("我方自动布阵参数（与敌方算法一致）", EditorStyles.boldLabel);
            var ai = regressionSettings.allyArrange;
            ai.enable = EditorGUILayout.ToggleLeft("启用我方贪心布阵", ai.enable);
            using (new EditorGUILayout.HorizontalScope())
            {
                ai.weightCounter = EditorGUILayout.Slider("克制权重", ai.weightCounter, 0f, 1f);
                ai.weightStats = EditorGUILayout.Slider("属性权重", ai.weightStats, 0f, 1f);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                ai.formationFront = EditorGUILayout.FloatField("前排系数(近战)", ai.formationFront);
                ai.formationMiddle = EditorGUILayout.FloatField("中排系数(近战)", ai.formationMiddle);
                ai.formationBack = EditorGUILayout.FloatField("后排系数(近战)", ai.formationBack);
            }
            ai.heroValueMultiplier = EditorGUILayout.Slider("英雄单位价值倍率", ai.heroValueMultiplier, 0f, 5f);
            ai.tieJitterPermille = Mathf.Max(0, EditorGUILayout.IntField("并列抖动(千分比)", ai.tieJitterPermille));
        }
    }

    private void DrawAdPolicyConfig()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("广告格策略参数", EditorStyles.boldLabel);
            var ad = regressionSettings.adTilePolicy;
            ad.enable = EditorGUILayout.ToggleLeft("启用广告格决策", ad.enable);
            ad.hpThresholdPct = EditorGUILayout.Slider("基地血量阈值", ad.hpThresholdPct, 0f, 1f);
            ad.adUseProbWhenLowHp = EditorGUILayout.Slider("低血量时广告格概率", ad.adUseProbWhenLowHp, 0f, 1f);
            ad.adUseProbWhenHighHp = EditorGUILayout.Slider("高血量时广告格概率", ad.adUseProbWhenHighHp, 0f, 1f);
        }
    }

    private void DrawNurtureStrategyConfig()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("养成策略参数", EditorStyles.boldLabel);
            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("运行模式", EditorStyles.boldLabel);
            levelCurveEvalMode = EditorGUILayout.ToggleLeft("启用关卡曲线评估模式（固定行为，不做在线学习）", levelCurveEvalMode);
            if (levelCurveEvalMode)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    levelCurveEvalNurtureAdProb = EditorGUILayout.Slider("局外广告基础概率", levelCurveEvalNurtureAdProb, 0f, 1f, GUILayout.Width(360));
                    levelCurveEvalDisableNurtureAds = EditorGUILayout.ToggleLeft("评估时禁用局外广告", levelCurveEvalDisableNurtureAds, GUILayout.Width(220));
                }
                EditorGUILayout.LabelField("评估模式说明：固定行为，不做在线学习，重点观察关卡本体难度变化。");
                EditorGUILayout.LabelField("局内广告不做额外修正，直接使用血量相关参数（基地血量阈值/低血概率/高血概率）。");
                EditorGUILayout.LabelField($"资源紧缺时局外广告基础概率: {Mathf.Clamp01(levelCurveEvalNurtureAdProb):P0}");
            }
            else
            {
                EditorGUILayout.LabelField("当前为动态学习模式：行为会随胜负与资源状态持续变化。");
            }

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("公共参数", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("广告预算上限（0=无限制）");
            EditorGUILayout.LabelField("模拟日推进：疲劳概率决策（含最小/最大护栏）");
            using (new EditorGUILayout.HorizontalScope())
            {
                adBudgetMaxPerSegment = Mathf.Max(0, EditorGUILayout.IntField("每段位广告上限", adBudgetMaxPerSegment, GUILayout.Width(240)));
                adBudgetMaxPerSimDay = Mathf.Max(0, EditorGUILayout.IntField("每日广告上限(模拟日)", adBudgetMaxPerSimDay, GUILayout.Width(260)));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                adBudgetMaxPerBattle = Mathf.Max(0, EditorGUILayout.IntField("战斗内广告上限", adBudgetMaxPerBattle, GUILayout.Width(240)));
                nurtureForceRefreshShopPerLevel = EditorGUILayout.ToggleLeft("每关强制刷新商城(模拟次日)", nurtureForceRefreshShopPerLevel, GUILayout.Width(240));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                nurtureMinGoldReserve = Mathf.Max(0, EditorGUILayout.IntField("养成最低保底金币", nurtureMinGoldReserve, GUILayout.Width(240)));
                nurtureMaxGoldSpendRatioPerBattle = Mathf.Clamp01(EditorGUILayout.Slider("单次养成金币花费占比上限(0=不限制)", nurtureMaxGoldSpendRatioPerBattle, 0f, 1f, GUILayout.Width(420)));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                nurtureFragmentSpendRatio = Mathf.Clamp01(EditorGUILayout.Slider("碎片购买预算占总花费比例", nurtureFragmentSpendRatio, 0f, 1f, GUILayout.Width(420)));
                nurtureRecentBattleGainWindow = Mathf.Max(1, EditorGUILayout.IntField("近期收益窗口局数", nurtureRecentBattleGainWindow, GUILayout.Width(220)));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                nurtureReserveByNextUpgradeFactor = Mathf.Clamp(EditorGUILayout.Slider("保底-下一升级成本系数", nurtureReserveByNextUpgradeFactor, 0f, 3f, GUILayout.Width(420)), 0f, 3f);
                nurtureReserveByRecentBattleGainDays = Mathf.Clamp(EditorGUILayout.Slider("保底-近期收益天数系数", nurtureReserveByRecentBattleGainDays, 0f, 3f, GUILayout.Width(420)), 0f, 3f);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                nurtureStopLossWindow = Mathf.Max(1, EditorGUILayout.IntField("止损观察窗口(局)", nurtureStopLossWindow, GUILayout.Width(220)));
                nurtureStopLossBudgetScale = Mathf.Clamp01(EditorGUILayout.Slider("止损后预算缩放", nurtureStopLossBudgetScale, 0f, 1f, GUILayout.Width(420)));
            }
            string spendCapText = nurtureMaxGoldSpendRatioPerBattle <= 0f ? "不限制" : nurtureMaxGoldSpendRatioPerBattle.ToString("P0");
            EditorGUILayout.LabelField($"金币使用策略：保底金币={nurtureMinGoldReserve}，单次养成花费上限={spendCapText}，碎片预算占比={nurtureFragmentSpendRatio:P0}");
            EditorGUILayout.LabelField($"商城解锁门槛（固定）: 关卡等级 >= {NurtureShopUnlockNeedLevel}");

            using (new EditorGUILayout.HorizontalScope())
            {
                simDayMinBattlesBeforeProb = Mathf.Max(1, EditorGUILayout.IntField("最小对局后才允许跨天", simDayMinBattlesBeforeProb, GUILayout.Width(240)));
                simDayBaseBattlesThreshold = Mathf.Max(1, EditorGUILayout.IntField("模拟日基础最大对局(硬上限)", simDayBaseBattlesThreshold, GUILayout.Width(280)));
                simDayBattleThresholdGrowthEveryTotalGames = Mathf.Max(1, EditorGUILayout.IntField("总局数每增长N局+1最大对局", simDayBattleThresholdGrowthEveryTotalGames, GUILayout.Width(300)));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("失败次数不再设硬上限，仅作为疲劳与广告决策信号", GUILayout.Width(420));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                playerTotalGamesBase = Mathf.Max(0, EditorGUILayout.IntField("玩家总局数基线", playerTotalGamesBase, GUILayout.Width(240)));
                EditorGUILayout.LabelField("模拟跨天时固定刷新商城与每日奖励", GUILayout.Width(260));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                simDayFatigueGainBase = EditorGUILayout.Slider("模拟日疲劳基础增量", simDayFatigueGainBase, 0f, 0.3f);
                simDayFatigueGainOnFail = EditorGUILayout.Slider("失败额外疲劳增量", simDayFatigueGainOnFail, 0f, 0.5f);
                simDayFatigueReliefOnWin = EditorGUILayout.Slider("胜利疲劳恢复", simDayFatigueReliefOnWin, 0f, 0.5f);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                simDayFatigueGainOnAd = EditorGUILayout.Slider("广告引起疲劳增量", simDayFatigueGainOnAd, 0f, 0.5f);
                simDayDecisionBias = EditorGUILayout.Slider("跨天决策偏置", simDayDecisionBias, -3f, 1f);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                simDayDecisionWeightFatigue = EditorGUILayout.Slider("跨天权重-疲劳", simDayDecisionWeightFatigue, 0f, 4f);
                simDayDecisionWeightFrustration = EditorGUILayout.Slider("跨天权重-挫败感", simDayDecisionWeightFrustration, 0f, 3f);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                simDayDecisionWeightLossStreak = EditorGUILayout.Slider("跨天权重-连败", simDayDecisionWeightLossStreak, 0f, 3f);
                simDayDecisionWeightRecentWinRate = EditorGUILayout.Slider("跨天权重-近期胜率抑制", simDayDecisionWeightRecentWinRate, 0f, 3f);
            }

            EditorGUILayout.Space(4);
            if (levelCurveEvalMode)
            {
                EditorGUILayout.LabelField("评估模式参数", EditorStyles.boldLabel);
                if (levelCurveEvalDisableNurtureAds)
                {
                    EditorGUILayout.LabelField("局外广告已禁用，下面开关仅用于预设，不在本次运行中生效。");
                }
                bool oldEnabled = GUI.enabled;
                GUI.enabled = !levelCurveEvalDisableNurtureAds;
                using (new EditorGUILayout.HorizontalScope())
                {
                    nurtureEnableAdGold = EditorGUILayout.ToggleLeft("启用广告金币", nurtureEnableAdGold, GUILayout.Width(140));
                    nurtureEnableAdDailyReward = EditorGUILayout.ToggleLeft("启用商城广告奖励", nurtureEnableAdDailyReward, GUILayout.Width(160));
                    nurtureEnableAdShopBuy = EditorGUILayout.ToggleLeft("启用商城广告购买", nurtureEnableAdShopBuy, GUILayout.Width(160));
                }
                GUI.enabled = oldEnabled;
                EditorGUILayout.LabelField("提示：评估模式运行时会固定行为，本区用于定义固定局外广告策略。");
            }
            else
            {
                EditorGUILayout.LabelField("动态行为学习", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    nurtureEnableAdGold = EditorGUILayout.ToggleLeft("启用广告金币", nurtureEnableAdGold, GUILayout.Width(140));
                    nurtureEnableAdDailyReward = EditorGUILayout.ToggleLeft("启用商城广告奖励", nurtureEnableAdDailyReward, GUILayout.Width(160));
                    nurtureEnableAdShopBuy = EditorGUILayout.ToggleLeft("启用商城广告购买", nurtureEnableAdShopBuy, GUILayout.Width(160));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    dynamicBehaviorEnable = EditorGUILayout.ToggleLeft("启用动态学习曲线", dynamicBehaviorEnable, GUILayout.Width(180));
                    dynamicStrategyLearningEnable = EditorGUILayout.ToggleLeft("启用策略学习选型", dynamicStrategyLearningEnable, GUILayout.Width(180));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    dynamicSkillInitial = EditorGUILayout.Slider("初始熟练度", dynamicSkillInitial, 0f, 1f);
                    dynamicExploreRateStart = EditorGUILayout.Slider("探索率起始", dynamicExploreRateStart, 0f, 1f);
                    dynamicExploreRateEnd = EditorGUILayout.Slider("探索率终值", dynamicExploreRateEnd, 0f, 1f);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    dynamicFightAdThresholdInitial = EditorGUILayout.Slider("战斗内广告接受阈值初始", dynamicFightAdThresholdInitial, 0f, 1f);
                    dynamicNurtureAdThresholdInitial = EditorGUILayout.Slider("战斗外广告接受阈值初始", dynamicNurtureAdThresholdInitial, 0f, 1f);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    dynamicSkillGainOnWin = EditorGUILayout.Slider("胜利熟练度增量", dynamicSkillGainOnWin, 0f, 0.2f);
                    dynamicSkillDecayOnFail = EditorGUILayout.Slider("失败熟练度衰减", dynamicSkillDecayOnFail, 0f, 0.2f);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    dynamicFrustrationGainOnFail = EditorGUILayout.Slider("失败挫败感增量", dynamicFrustrationGainOnFail, 0f, 0.4f);
                    dynamicFrustrationDecayOnWin = EditorGUILayout.Slider("胜利挫败感衰减", dynamicFrustrationDecayOnWin, 0f, 0.4f);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    dynamicFightFatigueGainPerAd = EditorGUILayout.Slider("战斗内广告疲劳增量", dynamicFightFatigueGainPerAd, 0f, 0.5f);
                    dynamicNurtureFatigueGainPerAd = EditorGUILayout.Slider("战斗外广告疲劳增量", dynamicNurtureFatigueGainPerAd, 0f, 0.5f);
                    dynamicFatigueDecayPerBattle = EditorGUILayout.Slider("每局疲劳恢复", dynamicFatigueDecayPerBattle, 0f, 0.5f);
                }
            }

            if (running)
            {
                EditorGUILayout.LabelField($"当前模拟日: 第{currentSimDay}天，已完成对局数: {simulatedBattleCount}");
                if (runCurveEvalMode)
                {
                    EditorGUILayout.LabelField($"局外广告基础概率: {Mathf.Clamp01(runCurveEvalNurtureAdProb):P0}，局外广告: {(runCurveEvalDisableNurtureAds ? "禁用" : "启用")}");
                    EditorGUILayout.LabelField("评估状态: 固定行为运行中（不进行在线学习）。");
                }
                EditorGUILayout.LabelField(
                    $"模拟日进度: 当日对局={simDayBattleCount}/{ComputeSimDayBattleThreshold(playerTotalGamesRuntime)}(最小触发门槛={Mathf.Max(1, simDayMinBattlesBeforeProb)}), " +
                    $"当日失败={simDayFailCount}, 玩家总局数={playerTotalGamesRuntime}");
                EditorGUILayout.LabelField(
                    $"模拟日决策: 疲劳值={simDayFatigue:F3}, 连败数={simDayLossStreak}, 近期胜率={ComputeSimDayRecentWinRate():F3}, " +
                    $"决策分={simDayLastDecisionScore:F3}, 跨天概率={simDayLastNextDayProb:F3}");
                if (!runCurveEvalMode)
                {
                    EditorGUILayout.LabelField(
                        $"动态状态: 熟练度={behaviorState.skill:F3}, 挫败感={behaviorState.frustration:F3}, " +
                        $"战斗内阈值={behaviorState.fightAdThreshold:F3}, 战斗外阈值={behaviorState.nurtureAdThreshold:F3}");
                }
                DrawRuntimeTroopLevels();
            }
        }
    }

    private void DrawRuntimeTroopLevels()
    {
        Dictionary<int, int> ally = CollectAllyTypeLevels();
        bool enemyFromLive;
        Dictionary<int, int> enemy = CollectEnemyTypeLevels(out enemyFromLive);
        string enemySource = enemyFromLive ? "当前对局" : "最近一次对局快照";

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("双方兵种等级（运行态）", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"敌方数据来源: {enemySource}");
            EditorGUILayout.LabelField("我方: " + BuildTypeLevelLine(ally));
            EditorGUILayout.LabelField("敌方: " + BuildTypeLevelLine(enemy));
        }
    }

    private Dictionary<int, int> CollectAllyTypeLevels()
    {
        var result = new Dictionary<int, int>(64);
        try
        {
            if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null)
            {
                return result;
            }
            foreach (var item in SoliderMgr.Instance.data.itemDatas.Values)
            {
                if (item == null || item.currRef == null) continue;
                int type = item.currRef.soliderType;
                int lv = Mathf.Max(0, item.currRef.level);
                if (type <= 0 || lv <= 0) continue;
                result[type] = lv;
            }
        }
        catch { }
        return result;
    }

    private Dictionary<int, int> CollectEnemyTypeLevels(out bool fromLive)
    {
        fromLive = false;
        var result = new Dictionary<int, int>(64);
        try
        {
            var map = FightMgr.Instance != null ? FightMgr.Instance.data : null;
            var enemyData = map != null ? map.enemyData : null;
            var p = enemyData != null ? enemyData.playerDataB : null;
            var src = p != null ? p.typeAndLvDic : null;
            if (src != null && src.Count > 0)
            {
                foreach (var kv in src)
                {
                    int type = kv.Key;
                    int lv = Mathf.Max(0, kv.Value);
                    if (type <= 0 || lv <= 0) continue;
                    result[type] = lv;
                }
                if (result.Count > 0)
                {
                    fromLive = true;
                    lastEnemyTypeLevelSnapshot.Clear();
                    foreach (var kv in result) lastEnemyTypeLevelSnapshot[kv.Key] = kv.Value;
                    return result;
                }
            }
        }
        catch { }

        foreach (var kv in lastEnemyTypeLevelSnapshot) result[kv.Key] = kv.Value;
        return result;
    }

    private static string BuildTypeLevelLine(Dictionary<int, int> map)
    {
        if (map == null || map.Count <= 0) return "无数据";
        List<int> keys = new List<int>(map.Keys);
        keys.Sort();
        StringBuilder sb = new StringBuilder(256);
        for (int i = 0; i < keys.Count; i++)
        {
            int t = keys[i];
            if (i > 0) sb.Append(" | ");
            sb.Append(t);
            sb.Append(":");
            sb.Append(map[t]);
        }
        return sb.ToString();
    }

    private void DrawRunButtons()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            GUI.enabled = !running;
            if (GUILayout.Button(Application.isPlaying ? "开始回归" : "进入Play并开始", GUILayout.Width(180)))
            {
                StartRun();
            }
            GUI.enabled = running;
            if (GUILayout.Button("停止", GUILayout.Width(120)))
            {
                StopRun();
            }
            GUI.enabled = true;
            if (GUILayout.Button("清空日志", GUILayout.Width(120)))
            {
                ClearLog();
            }
            if (GUILayout.Button("打开报告目录", GUILayout.Width(140)))
            {
                var dir = GetReportDir();
                Directory.CreateDirectory(dir);
                EditorUtility.RevealInFinder(dir);
            }
            GUI.enabled = !string.IsNullOrEmpty(lastReportPath);
            if (GUILayout.Button("打开最新报告", GUILayout.Width(140)))
            {
                OpenLatestReport();
            }
            GUI.enabled = !string.IsNullOrEmpty(lastNurtureReportPath);
            if (GUILayout.Button("打开最新养成报告", GUILayout.Width(150)))
            {
                OpenLatestNurtureReport();
            }
            GUI.enabled = true;
        }
    }

    private void DrawLog()
    {
        using (var sv = new EditorGUILayout.ScrollViewScope(logScroll, GUILayout.ExpandHeight(true)))
        {
            logScroll = sv.scrollPosition;
            EditorGUILayout.TextArea(logText ?? "", GUILayout.ExpandHeight(true));
        }
    }

    private void StartRun()
    {
        SavePrefs();
        AppendLog("[Regression] Start requested.");
        levelStats.Clear();
        reportFlushedThisRun = false;
        nurtureReportFlushedThisRun = false;
        nurtureOps.Clear();
        nurtureAdCount = 0;
        fragmentGoldBuyCount = 0;
        fragmentGoldBuyEffectiveCount = 0;
        fragmentGoldBuyRedundantCount = 0;
        fragmentGoldBuyWhenMoneyShortCount = 0;
        nurtureMoneyShortageGoldResolvedCount = 0;
        nurtureMoneyShortageBreakCount = 0;
        nurtureShopLockedSkipCount = 0;
        nurtureStopLossTriggeredCount = 0;
        nurtureFragmentBuyBlockedByPolicyCount = 0;
        nurtureAdContentCounts.Clear();
        adBudgetUsedBySegment.Clear();
        adBudgetUsedBySimDay.Clear();
        nurtureAdUsedBySimDay.Clear();
        nurtureRefreshedLevels.Clear();
        nurtureShopLockedHintLevels.Clear();
        currentSimDay = 1;
        simulatedBattleCount = 0;
        playerTotalGamesRuntime = Mathf.Max(0, playerTotalGamesBase);
        simDayBattleCount = 0;
        simDayFailCount = 0;
        simDayFatigue = 0f;
        simDayLastNextDayProb = 0f;
        simDayLastDecisionScore = 0f;
        simDayLossStreak = 0;
        simDayRecentOutcomes.Clear();
        simDayTransitions.Clear();
        simDayAdvanceRefreshShop = true;
        strategyProfiles.Clear();
        strategyStats.Clear();
        battleBehaviorRecords.Clear();
        strategyExploreCount = 0;
        strategyExploitCount = 0;
        CaptureRunBaselineSettings();
        ApplyRunModeOverrides();
        InitializeBehaviorState();
        BuildStrategyProfilesFromCurrentSettings();
        AppendLog($"[Regression] 本次运行模式: {runModeLabel}");
        if (runCurveEvalMode && runCurveEvalDisableNurtureAds)
        {
            AppendLog("[Regression] 评估模式已禁用局外广告（金币/商城广告奖励/商城广告购买）。");
        }
        if (!Application.isPlaying)
        {
            pendingStart = true;
            EditorApplication.isPlaying = true;
            return;
        }
        StartRunInPlayMode();
    }

    private void StopRun()
    {
        pendingStart = false;
        // 只要回归协程仍在，就走平滑停止，确保会导出报告。
        if (coroutine != null)
        {
            running = false;
            GMAutoFightRegression.RequestStop();
            AppendLog("[Regression] STOP 请求已接收，将在当前对局结束后停止并导出报告。");
            return;
        }
        ForceStopCoroutine();
        AppendLog("[Regression] STOP");
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
        {
            pendingStart = false;
            if (running || coroutine != null)
            {
                AppendLog("[Regression] PlayMode 已结束，回归已终止。");
                FlushReportIfNeeded("PlayModeEnded");
                FlushNurtureReportIfNeeded("PlayModeEnded");
                RestoreRunBaselineSettings();
                ForceStopCoroutine();
                GMAutoFightRegression.ClearStopRequest();
            }
            return;
        }

        if (!pendingStart) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            pendingStart = false;
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying) StartRunInPlayMode();
            };
        }
    }

    private void StartRunInPlayMode()
    {
        ForceStopCoroutine();
        GMAutoFightRegression.ClearStopRequest();
        host = ResolveHost();
        if (host == null)
        {
            AppendLog("[Regression] FAIL: 无法找到协程宿主。");
            return;
        }
        running = true;
        coroutine = host.StartCoroutine(RunSuite());
    }

    private void ForceStopCoroutine()
    {
        if (host != null && coroutine != null)
        {
            try { host.StopCoroutine(coroutine); } catch { }
        }
        host = null;
        coroutine = null;
        running = false;
    }

    private IEnumerator RunSuite()
    {
        bool needRunLoop = true;
        int? maxSegmentId = null;
        int activeLevel = -1;
        try
        {
            maxSegmentId = ParseNullablePositiveInt(maxSegmentIdInput);
            if (!string.IsNullOrWhiteSpace(maxSegmentIdInput) && !maxSegmentId.HasValue)
            {
                AppendLog("[Regression] 最大段位ID格式错误，请输入正整数或留空。");
                needRunLoop = false;
            }

            if (needRunLoop)
            {
                AppendLog("[Regression] 正在等待游戏初始化...");
                yield return WaitForCurrentLevelReady(20f);
            }

            int currentLevel = 0;
            if (needRunLoop)
            {
                if (!running)
                {
                    needRunLoop = false;
                }
                currentLevel = GetCurrentLevel();
                if (currentLevel <= 0)
                {
                    AppendLog("[Regression] 无法读取当前关卡。请先手动进入主界面后再启动回归，或在 Play 中重试。");
                    needRunLoop = false;
                }
            }

            runStartLevel = currentLevel > 0 ? currentLevel : 0;
            runMaxSegmentId = maxSegmentId;
            runStartedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            if (needRunLoop)
            {
                AppendLog($"[Regression] Suite begin: 起始关卡={currentLevel}, 最大段位ID={(maxSegmentId.HasValue ? maxSegmentId.Value.ToString() : "none")}, 运行模式={runModeLabel}");
            }

            while (needRunLoop && running)
            {
                int level = GetCurrentLevel();
                if (level <= 0)
                {
                    AppendLog("[Regression] 无法读取当前关卡，停止。");
                    break;
                }

                if (activeLevel != level)
                {
                    if (activeLevel > 0 && levelStats.TryGetValue(activeLevel, out var prevLevelStats))
                    {
                        MarkLevelFinished(prevLevelStats, passed: true);
                    }
                    activeLevel = level;
                }

                int levelId = GetCurrentLevelId();
                if (maxSegmentId.HasValue && levelId > maxSegmentId.Value)
                {
                    AppendLog($"[Regression] 达到最大段位ID限制，停止。当前 level={level} id={levelId} > max={maxSegmentId.Value}");
                    break;
                }
                int segmentId = levelId > 0 ? levelId : Mathf.Max(1, level);
                BattleBehaviorRecord behaviorRecord = PrepareBattleBehaviorForBattle(level, segmentId);
                ApplyStrategyToRegressionSettings(behaviorRecord);
                regressionSettings.battleMaxAdCountPerRun = ResolveBattleAdCapForCurrentContext(segmentId);
                GMAutoFightRegression.SetRegressionSettings(regressionSettings);

                var stats = GetOrCreateStats(level);
                var battleResBefore = CaptureCoreResources();

                if (!running) break;
                GMAutoFightRegression.RunReport report = null;
                yield return host.StartCoroutine(GMAutoFightRegression.Run(
                    host,
                    AppendLog,
                    maxBattleSeconds,
                    20f,
                    battleSpeed,
                    moveToBuffTile,
                    r => report = r));

                if (report == null)
                {
                    report = new GMAutoFightRegression.RunReport
                    {
                        level = level,
                        outcome = GMAutoFightRegression.RunOutcome.Unknown,
                        roundCount = 0,
                        adTileUseCount = 0
                    };
                }
                var battleResAfter = CaptureCoreResources();
                Accumulate(stats, report);
                RegisterBattleAdBudgetUsage(segmentId, report.adTileUseCount);
                var nurtureResBefore = CaptureCoreResources();
                int nurtureAdUsedThisBattle = TryAutoNurtureAfterBattle(level, segmentId, behaviorRecord, report);
                var nurtureResAfter = CaptureCoreResources();
                if (behaviorRecord != null)
                {
                    behaviorRecord.battleMoneyDelta = battleResAfter.money - battleResBefore.money;
                    behaviorRecord.battleDiamondDelta = battleResAfter.diamond - battleResBefore.diamond;
                    behaviorRecord.battleScoreDelta = battleResAfter.score - battleResBefore.score;
                    behaviorRecord.nurtureMoneyDelta = nurtureResAfter.money - nurtureResBefore.money;
                    behaviorRecord.nurtureDiamondDelta = nurtureResAfter.diamond - nurtureResBefore.diamond;
                    behaviorRecord.nurtureScoreDelta = nurtureResAfter.score - nurtureResBefore.score;
                }
                FinalizeBehaviorAfterBattle(behaviorRecord, report, nurtureAdUsedThisBattle);
                OnBattleFinishedMaybeAdvanceSimDay(report, behaviorRecord, level, segmentId);

                float t0 = Time.realtimeSinceStartup;
                while (running && Time.realtimeSinceStartup - t0 < betweenBattleDelay) yield return null;
            }
        }
        finally
        {
            if (activeLevel > 0 && levelStats.TryGetValue(activeLevel, out var lastLevelStats))
            {
                // 回归结束时若当前关还未切走，按“未通关结束”收尾耗时。
                MarkLevelFinished(lastLevelStats, passed: false);
            }
            try
            {
                string path = FlushReportIfNeeded("SuiteDone");
                if (!string.IsNullOrEmpty(path))
                {
                    AppendLog($"[Regression] Suite done. CSV: {path}");
                    try { EditorUtility.RevealInFinder(path); } catch { }
                }
                string nurturePath = FlushNurtureReportIfNeeded("SuiteDone");
                if (!string.IsNullOrEmpty(nurturePath))
                {
                    AppendLog($"[Regression] 养成报告已导出: {nurturePath}");
                }
            }
            catch (Exception e)
            {
                AppendLog($"[Regression] 报告导出失败: {e.Message}");
            }
            RestoreRunBaselineSettings();
            ForceStopCoroutine();
            GMAutoFightRegression.ClearStopRequest();
        }
    }

    private static MonoBehaviour ResolveHost()
    {
        try { if (PublicScript.Instance != null) return PublicScript.Instance; } catch { }
        try { if (TimeManager.Instance != null) return TimeManager.Instance; } catch { }
        try { return UnityEngine.Object.FindObjectOfType<MonoBehaviour>(); } catch { }
        return null;
    }

    private static int GetCurrentLevel()
    {
        try
        {
            if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
            {
                return Mathf.Max(0, LevelMgr.Instance.data.levelRef.level);
            }
        }
        catch { }
        return 0;
    }

    private static int GetCurrentLevelId()
    {
        try
        {
            if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
            {
                return Mathf.Max(0, LevelMgr.Instance.data.levelRef.id);
            }
        }
        catch { }
        return 0;
    }

    private static string GetCurrentLevelText()
    {
        if (!Application.isPlaying) return "需在 PlayMode 读取";
        int lv = GetCurrentLevel();
        return lv > 0 ? lv.ToString() : "未知";
    }

    private static int? ParseNullablePositiveInt(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (!int.TryParse(text.Trim(), out var v)) return null;
        if (v <= 0) return null;
        return v;
    }

    private void InitializeBehaviorState()
    {
        behaviorState = new BehaviorRuntimeState
        {
            skill = Mathf.Clamp01(dynamicSkillInitial),
            frustration = 0f,
            fatigueFightAd = 0f,
            fatigueNurtureAd = 0f,
            fightAdThreshold = Mathf.Clamp01(dynamicFightAdThresholdInitial),
            nurtureAdThreshold = Mathf.Clamp01(dynamicNurtureAdThresholdInitial)
        };
    }

    private void ApplyRunModeOverrides()
    {
        runCurveEvalMode = levelCurveEvalMode;
        runCurveEvalNurtureAdProb = Mathf.Clamp01(levelCurveEvalNurtureAdProb);
        runCurveEvalDisableNurtureAds = levelCurveEvalDisableNurtureAds;

        if (!runCurveEvalMode)
        {
            runModeLabel = "动态学习模式";
            return;
        }

        dynamicBehaviorEnable = false;
        dynamicStrategyLearningEnable = false;
        if (runCurveEvalDisableNurtureAds)
        {
            nurtureEnableAdGold = false;
            nurtureEnableAdDailyReward = false;
            nurtureEnableAdShopBuy = false;
        }

        runModeLabel = $"关卡曲线评估模式(局外广告基础概率={runCurveEvalNurtureAdProb:P0})";
    }

    private static void CopyAllyArrangeSettings(GMAutoFightRegression.AllyArrangeSettings dst, GMAutoFightRegression.AllyArrangeSettings src)
    {
        if (dst == null || src == null) return;
        dst.enable = src.enable;
        dst.weightCounter = Mathf.Clamp01(src.weightCounter);
        dst.weightStats = Mathf.Clamp01(src.weightStats);
        dst.formationFront = src.formationFront;
        dst.formationMiddle = src.formationMiddle;
        dst.formationBack = src.formationBack;
        dst.heroValueMultiplier = Mathf.Clamp(src.heroValueMultiplier, 0f, 5f);
        dst.tieJitterPermille = Mathf.Max(0, src.tieJitterPermille);
    }

    private static void CopyAdPolicySettings(GMAutoFightRegression.AdTilePolicySettings dst, GMAutoFightRegression.AdTilePolicySettings src)
    {
        if (dst == null || src == null) return;
        dst.enable = src.enable;
        dst.hpThresholdPct = Mathf.Clamp01(src.hpThresholdPct);
        dst.adUseProbWhenLowHp = Mathf.Clamp01(src.adUseProbWhenLowHp);
        dst.adUseProbWhenHighHp = Mathf.Clamp01(src.adUseProbWhenHighHp);
    }

    private void CaptureRunBaselineSettings()
    {
        if (regressionSettings.allyArrange == null) regressionSettings.allyArrange = new GMAutoFightRegression.AllyArrangeSettings();
        if (regressionSettings.adTilePolicy == null) regressionSettings.adTilePolicy = new GMAutoFightRegression.AdTilePolicySettings();
        CopyAllyArrangeSettings(runBaselineAllyArrange, regressionSettings.allyArrange);
        CopyAdPolicySettings(runBaselineAdPolicy, regressionSettings.adTilePolicy);
        hasRunBaselineRegressionSettings = true;

        runBaselineDynamicBehaviorEnable = dynamicBehaviorEnable;
        runBaselineDynamicStrategyLearningEnable = dynamicStrategyLearningEnable;
        runBaselineNurtureEnableAdGold = nurtureEnableAdGold;
        runBaselineNurtureEnableAdDailyReward = nurtureEnableAdDailyReward;
        runBaselineNurtureEnableAdShopBuy = nurtureEnableAdShopBuy;
        hasRunBaselineRuntimeSwitches = true;
    }

    private void RestoreRunBaselineSettings()
    {
        if (!hasRunBaselineRegressionSettings) return;
        if (regressionSettings.allyArrange == null) regressionSettings.allyArrange = new GMAutoFightRegression.AllyArrangeSettings();
        if (regressionSettings.adTilePolicy == null) regressionSettings.adTilePolicy = new GMAutoFightRegression.AdTilePolicySettings();
        CopyAllyArrangeSettings(regressionSettings.allyArrange, runBaselineAllyArrange);
        CopyAdPolicySettings(regressionSettings.adTilePolicy, runBaselineAdPolicy);
        if (hasRunBaselineRuntimeSwitches)
        {
            dynamicBehaviorEnable = runBaselineDynamicBehaviorEnable;
            dynamicStrategyLearningEnable = runBaselineDynamicStrategyLearningEnable;
            nurtureEnableAdGold = runBaselineNurtureEnableAdGold;
            nurtureEnableAdDailyReward = runBaselineNurtureEnableAdDailyReward;
            nurtureEnableAdShopBuy = runBaselineNurtureEnableAdShopBuy;
        }
        runCurveEvalMode = false;
        runCurveEvalDisableNurtureAds = false;
        runModeLabel = "";
    }

    private void BuildStrategyProfilesFromCurrentSettings()
    {
        strategyProfiles.Clear();
        strategyStats.Clear();

        var ai = hasRunBaselineRegressionSettings ? runBaselineAllyArrange : (regressionSettings.allyArrange ?? new GMAutoFightRegression.AllyArrangeSettings());
        var ad = hasRunBaselineRegressionSettings ? runBaselineAdPolicy : (regressionSettings.adTilePolicy ?? new GMAutoFightRegression.AdTilePolicySettings());

        AddStrategyProfile(
            "balanced",
            "均衡",
            ai.enable,
            ai.weightCounter,
            ai.weightStats,
            ai.formationFront,
            ai.formationMiddle,
            ai.formationBack,
            ai.heroValueMultiplier,
            ai.tieJitterPermille,
            ad.enable,
            ad.hpThresholdPct,
            ad.adUseProbWhenLowHp,
            ad.adUseProbWhenHighHp,
            0f,
            0f);

        AddStrategyProfile(
            "counter_focus",
            "克制优先",
            ai.enable,
            ai.weightCounter + 0.2f,
            ai.weightStats - 0.2f,
            ai.formationFront + 0.05f,
            ai.formationMiddle,
            ai.formationBack - 0.05f,
            ai.heroValueMultiplier,
            ai.tieJitterPermille,
            true,
            ad.hpThresholdPct + 0.03f,
            ad.adUseProbWhenLowHp + 0.08f,
            ad.adUseProbWhenHighHp + 0.02f,
            0f,
            0f);

        AddStrategyProfile(
            "stats_focus",
            "属性优先",
            ai.enable,
            ai.weightCounter - 0.2f,
            ai.weightStats + 0.2f,
            ai.formationFront - 0.05f,
            ai.formationMiddle,
            ai.formationBack + 0.05f,
            ai.heroValueMultiplier,
            ai.tieJitterPermille,
            true,
            ad.hpThresholdPct,
            ad.adUseProbWhenLowHp - 0.04f,
            ad.adUseProbWhenHighHp - 0.03f,
            0f,
            0f);

        AddStrategyProfile(
            "frontline_push",
            "前排压制",
            ai.enable,
            ai.weightCounter + 0.08f,
            ai.weightStats - 0.08f,
            ai.formationFront + 0.2f,
            ai.formationMiddle,
            ai.formationBack - 0.2f,
            ai.heroValueMultiplier,
            ai.tieJitterPermille,
            true,
            ad.hpThresholdPct + 0.05f,
            ad.adUseProbWhenLowHp + 0.12f,
            ad.adUseProbWhenHighHp + 0.06f,
            0f,
            0f);

        AddStrategyProfile(
            "backline_safe",
            "后排保守",
            ai.enable,
            ai.weightCounter - 0.06f,
            ai.weightStats + 0.06f,
            ai.formationFront - 0.2f,
            ai.formationMiddle,
            ai.formationBack + 0.2f,
            ai.heroValueMultiplier,
            ai.tieJitterPermille,
            true,
            ad.hpThresholdPct - 0.06f,
            ad.adUseProbWhenLowHp - 0.15f,
            ad.adUseProbWhenHighHp - 0.12f,
            0f,
            0f);
    }

    private void AddStrategyProfile(
        string id,
        string name,
        bool allyAiEnable,
        float weightCounter,
        float weightStats,
        float formationFront,
        float formationMiddle,
        float formationBack,
        float heroValueMultiplier,
        int tieJitterPermille,
        bool adPolicyEnable,
        float adHpThresholdPct,
        float adLowHpProb,
        float adHighHpProb,
        float adIntentBiasFight,
        float adIntentBiasNurture)
    {
        NormalizeWeightPair(ref weightCounter, ref weightStats);
        strategyProfiles.Add(new StrategyProfile
        {
            id = id,
            name = name,
            allyAiEnable = allyAiEnable,
            weightCounter = Mathf.Clamp01(weightCounter),
            weightStats = Mathf.Clamp01(weightStats),
            formationFront = formationFront,
            formationMiddle = formationMiddle,
            formationBack = formationBack,
            heroValueMultiplier = Mathf.Clamp(heroValueMultiplier, 0f, 5f),
            tieJitterPermille = Mathf.Max(0, tieJitterPermille),
            adPolicyEnable = adPolicyEnable,
            adHpThresholdPct = Mathf.Clamp01(adHpThresholdPct),
            adLowHpProb = Mathf.Clamp01(adLowHpProb),
            adHighHpProb = Mathf.Clamp01(adHighHpProb),
            adIntentBiasFight = Mathf.Clamp(adIntentBiasFight, -0.5f, 0.5f),
            adIntentBiasNurture = Mathf.Clamp(adIntentBiasNurture, -0.5f, 0.5f)
        });
    }

    private static void NormalizeWeightPair(ref float a, ref float b)
    {
        a = Mathf.Clamp01(a);
        b = Mathf.Clamp01(b);
        float s = a + b;
        if (s <= 1e-6f)
        {
            a = 0.5f;
            b = 0.5f;
            return;
        }
        a /= s;
        b /= s;
    }

    private StrategyProfile FindStrategyProfile(string profileId)
    {
        if (string.IsNullOrEmpty(profileId) || strategyProfiles == null || strategyProfiles.Count <= 0) return null;
        for (int i = 0; i < strategyProfiles.Count; i++)
        {
            if (strategyProfiles[i] != null && strategyProfiles[i].id == profileId) return strategyProfiles[i];
        }
        return strategyProfiles[0];
    }

    private StrategyProfile SelectStrategyProfile(out bool isExplore, out float explorationRate)
    {
        isExplore = false;
        explorationRate = 0f;
        if (strategyProfiles == null || strategyProfiles.Count <= 0) return null;
        if (!dynamicBehaviorEnable || !dynamicStrategyLearningEnable) return strategyProfiles[0];

        float skill = Mathf.Clamp01(behaviorState.skill);
        float eStart = Mathf.Clamp01(dynamicExploreRateStart);
        float eEnd = Mathf.Clamp01(dynamicExploreRateEnd);
        explorationRate = Mathf.Lerp(eStart, eEnd, skill);

        List<StrategyProfile> untried = null;
        for (int i = 0; i < strategyProfiles.Count; i++)
        {
            var p = strategyProfiles[i];
            if (p == null) continue;
            if (!strategyStats.TryGetValue(p.id, out var st) || st.picks <= 0)
            {
                if (untried == null) untried = new List<StrategyProfile>(strategyProfiles.Count);
                untried.Add(p);
            }
        }

        if (untried != null && untried.Count > 0 && UnityEngine.Random.value < Mathf.Max(0.2f, explorationRate))
        {
            isExplore = true;
            return untried[UnityEngine.Random.Range(0, untried.Count)];
        }

        if (UnityEngine.Random.value < explorationRate)
        {
            isExplore = true;
            return strategyProfiles[UnityEngine.Random.Range(0, strategyProfiles.Count)];
        }

        float best = float.MinValue;
        StrategyProfile bestProfile = strategyProfiles[0];
        int totalPicks = Mathf.Max(1, battleBehaviorRecords.Count);
        for (int i = 0; i < strategyProfiles.Count; i++)
        {
            var p = strategyProfiles[i];
            if (p == null) continue;
            float score = EvaluateStrategyScore(p.id, totalPicks, skill);
            if (score > best)
            {
                best = score;
                bestProfile = p;
            }
        }
        return bestProfile;
    }

    private float EvaluateStrategyScore(string strategyId, int totalPicks, float skill)
    {
        if (!strategyStats.TryGetValue(strategyId, out var stat) || stat.picks <= 0)
        {
            return 9999f + UnityEngine.Random.value;
        }

        float mean = stat.avgReward;
        float ucbScale = Mathf.Lerp(1.1f, 0.4f, Mathf.Clamp01(skill));
        float bonus = Mathf.Sqrt(Mathf.Log(totalPicks + 1f) / (stat.picks + 0.25f));
        return mean + ucbScale * bonus;
    }

    private BattleBehaviorRecord PrepareBattleBehaviorForBattle(int level, int segmentId)
    {
        bool explore;
        float explorationRate;
        StrategyProfile profile = SelectStrategyProfile(out explore, out explorationRate);
        if (profile == null)
        {
            BuildStrategyProfilesFromCurrentSettings();
            profile = SelectStrategyProfile(out explore, out explorationRate);
        }
        if (profile == null) profile = new StrategyProfile { id = "fallback", name = "默认策略" };

        var rec = new BattleBehaviorRecord
        {
            battleIndex = battleBehaviorRecords.Count + 1,
            level = level,
            segmentId = segmentId,
            simDay = currentSimDay,
            strategyId = profile.id,
            strategyName = profile.name,
            strategyExplore = explore,
            explorationRate = explorationRate,
            skillBefore = behaviorState.skill,
            frustrationBefore = behaviorState.frustration,
            fightAdThresholdBefore = behaviorState.fightAdThreshold,
            nurtureAdThresholdBefore = behaviorState.nurtureAdThreshold,
            profileNurtureBias = 0f,
            profileFightBias = 0f,
        };

        if (explore) strategyExploreCount++;
        else strategyExploitCount++;

        var baseAdPolicy = hasRunBaselineRegressionSettings
            ? runBaselineAdPolicy
            : (regressionSettings.adTilePolicy ?? new GMAutoFightRegression.AdTilePolicySettings());
        rec.fightAdIntent = 0f;
        rec.fightAdAccepted = baseAdPolicy.enable;
        rec.appliedAdHpThreshold = Mathf.Clamp01(baseAdPolicy.hpThresholdPct);
        rec.appliedAdLowHpProb = Mathf.Clamp01(baseAdPolicy.adUseProbWhenLowHp);
        rec.appliedAdHighHpProb = Mathf.Clamp01(baseAdPolicy.adUseProbWhenHighHp);
        return rec;
    }

    private void ApplyStrategyToRegressionSettings(BattleBehaviorRecord rec)
    {
        if (rec == null) return;
        var profile = FindStrategyProfile(rec.strategyId);
        if (profile == null) return;

        if (regressionSettings.allyArrange == null) regressionSettings.allyArrange = new GMAutoFightRegression.AllyArrangeSettings();
        if (regressionSettings.adTilePolicy == null) regressionSettings.adTilePolicy = new GMAutoFightRegression.AdTilePolicySettings();

        var ai = regressionSettings.allyArrange;
        ai.enable = profile.allyAiEnable;
        ai.weightCounter = profile.weightCounter;
        ai.weightStats = profile.weightStats;
        ai.formationFront = profile.formationFront;
        ai.formationMiddle = profile.formationMiddle;
        ai.formationBack = profile.formationBack;
        ai.heroValueMultiplier = profile.heroValueMultiplier;
        ai.tieJitterPermille = profile.tieJitterPermille;

        var ad = regressionSettings.adTilePolicy;
        var baseAdPolicy = hasRunBaselineRegressionSettings
            ? runBaselineAdPolicy
            : (regressionSettings.adTilePolicy ?? new GMAutoFightRegression.AdTilePolicySettings());
        ad.enable = baseAdPolicy.enable;
        ad.hpThresholdPct = rec.appliedAdHpThreshold;
        ad.adUseProbWhenLowHp = rec.appliedAdLowHpProb;
        ad.adUseProbWhenHighHp = rec.appliedAdHighHpProb;
    }

    private float CalcFightAdIntentScore(StrategyProfile profile, int segmentId)
    {
        if (!dynamicBehaviorEnable) return 1f;
        float profileBias = profile != null ? profile.adIntentBiasFight : 0f;
        float budgetPressure = EstimateBudgetPressure(segmentId);
        float score =
            0.45f +
            profileBias +
            behaviorState.frustration * 0.35f +
            (1f - behaviorState.skill) * 0.16f -
            behaviorState.fatigueFightAd * 0.42f -
            budgetPressure * 0.2f;
        return Mathf.Clamp01(score);
    }

    private float EstimateBudgetPressure(int segmentId)
    {
        int remain = GetNurtureAdRemaining(segmentId);
        if (remain == int.MaxValue) return 0f;
        int refCap = 0;
        if (adBudgetMaxPerSegment > 0) refCap = adBudgetMaxPerSegment;
        if (adBudgetMaxPerSimDay > 0)
        {
            refCap = refCap <= 0 ? adBudgetMaxPerSimDay : Mathf.Min(refCap, adBudgetMaxPerSimDay);
        }
        if (refCap <= 0) return 0f;
        float leftRatio = Mathf.Clamp01((float)remain / refCap);
        return 1f - leftRatio;
    }

    private void FinalizeBehaviorAfterBattle(BattleBehaviorRecord rec, GMAutoFightRegression.RunReport report, int nurtureAdUsedThisBattle)
    {
        if (rec == null || report == null) return;
        rec.outcome = report.outcome;
        rec.roundCount = Mathf.Max(0, report.roundCount);
        rec.fightAdUsedCount = Mathf.Max(0, report.adTileUseCount);
        rec.nurtureAdUsedCount = Mathf.Max(0, nurtureAdUsedThisBattle);
        rec.reward = ComputeBattleReward(rec, report);

        if (!strategyStats.TryGetValue(rec.strategyId, out var stat))
        {
            stat = new StrategyStat();
            strategyStats[rec.strategyId] = stat;
        }
        stat.picks++;
        if (rec.strategyExplore) stat.explorePicks++;
        if (report.outcome == GMAutoFightRegression.RunOutcome.Win) stat.winCount++;
        if (report.outcome == GMAutoFightRegression.RunOutcome.Fail) stat.failCount++;
        stat.avgReward += (rec.reward - stat.avgReward) / Mathf.Max(1, stat.picks);

        if (dynamicBehaviorEnable)
        {
            if (report.outcome == GMAutoFightRegression.RunOutcome.Win)
            {
                behaviorState.skill = Mathf.Clamp01(behaviorState.skill + dynamicSkillGainOnWin * (1f - behaviorState.skill));
                behaviorState.frustration = Mathf.Clamp01(behaviorState.frustration - dynamicFrustrationDecayOnWin * behaviorState.frustration);
            }
            else if (report.outcome == GMAutoFightRegression.RunOutcome.Fail)
            {
                behaviorState.skill = Mathf.Clamp01(behaviorState.skill - dynamicSkillDecayOnFail * behaviorState.skill);
                behaviorState.frustration = Mathf.Clamp01(behaviorState.frustration + dynamicFrustrationGainOnFail * (1f - behaviorState.frustration));
            }
            else
            {
                behaviorState.skill = Mathf.Clamp01(behaviorState.skill - dynamicSkillDecayOnFail * 0.5f * behaviorState.skill);
                behaviorState.frustration = Mathf.Clamp01(behaviorState.frustration * 0.995f);
            }

            behaviorState.fatigueFightAd = Mathf.Clamp01(
                behaviorState.fatigueFightAd +
                dynamicFightFatigueGainPerAd * rec.fightAdUsedCount -
                dynamicFatigueDecayPerBattle);
            behaviorState.fatigueNurtureAd = Mathf.Clamp01(
                behaviorState.fatigueNurtureAd +
                dynamicNurtureFatigueGainPerAd * rec.nurtureAdUsedCount -
                dynamicFatigueDecayPerBattle);

            behaviorState.fightAdThreshold = Mathf.Clamp01(
                dynamicFightAdThresholdInitial +
                behaviorState.fatigueFightAd * 0.35f -
                behaviorState.frustration * 0.25f +
                behaviorState.skill * 0.1f);
            behaviorState.nurtureAdThreshold = Mathf.Clamp01(
                dynamicNurtureAdThresholdInitial +
                behaviorState.fatigueNurtureAd * 0.35f -
                behaviorState.frustration * 0.22f +
                behaviorState.skill * 0.08f);
        }

        rec.skillAfter = behaviorState.skill;
        rec.frustrationAfter = behaviorState.frustration;
        rec.fightAdThresholdAfter = behaviorState.fightAdThreshold;
        rec.nurtureAdThresholdAfter = behaviorState.nurtureAdThreshold;
        rec.fightAdFatigueAfter = behaviorState.fatigueFightAd;
        rec.nurtureAdFatigueAfter = behaviorState.fatigueNurtureAd;
        battleBehaviorRecords.Add(rec);

        AppendLog(
            $"[Behavior] B{rec.battleIndex} 策略={rec.strategyName} 探索={(rec.strategyExplore ? "是" : "否")} " +
            $"outcome={rec.outcome} reward={rec.reward:F2} adFight={rec.fightAdUsedCount} adNurture={rec.nurtureAdUsedCount} " +
            $"skill {rec.skillBefore:F2}->{rec.skillAfter:F2}");
    }

    private static float ComputeBattleReward(BattleBehaviorRecord rec, GMAutoFightRegression.RunReport report)
    {
        float reward = 0f;
        if (report.outcome == GMAutoFightRegression.RunOutcome.Win) reward += 100f;
        else if (report.outcome == GMAutoFightRegression.RunOutcome.Fail) reward -= 70f;
        else reward -= 25f;

        reward -= Mathf.Max(0, report.roundCount) * 0.35f;
        reward -= Mathf.Max(0, report.adTileUseCount) * 4.5f;
        reward -= Mathf.Max(0, rec.nurtureAdUsedCount) * 2.5f;

        if (report.allyBaseHpPct >= 0f) reward += report.allyBaseHpPct * 25f;
        if (report.enemyBaseHpPct >= 0f && report.outcome == GMAutoFightRegression.RunOutcome.Fail) reward -= report.enemyBaseHpPct * 20f;

        if (rec.fightAdAccepted && report.adTileUseCount == 0) reward -= 2f;
        return reward;
    }

    private bool ShouldAcceptNurtureAdAction(
        NurtureAdActionType actionType,
        int level,
        int segmentId,
        BattleBehaviorRecord rec,
        GMAutoFightRegression.RunReport report,
        out float score,
        out float threshold)
    {
        threshold = Mathf.Clamp01(behaviorState.nurtureAdThreshold);
        if (runCurveEvalMode)
        {
            if (runCurveEvalDisableNurtureAds)
            {
                score = 0f;
                threshold = 1f;
                return false;
            }

            int curveAdsUsedToday = GetCounter(nurtureAdUsedBySimDay, currentSimDay);
            bool curveBattleFailed = report != null && report.outcome == GMAutoFightRegression.RunOutcome.Fail;
            float baseProb = Mathf.Clamp01(runCurveEvalNurtureAdProb);
            float curveFailBoost = curveBattleFailed ? 0.08f : 0f;
            float curveBudgetPressure = EstimateBudgetPressure(segmentId);
            float curveUsagePenalty = curveAdsUsedToday * 0.06f;
            float levelPenalty = Mathf.Clamp01(level / 900f) * 0.06f;
            float finalProb = Mathf.Clamp01(baseProb + curveFailBoost - curveBudgetPressure * 0.18f - curveUsagePenalty - levelPenalty);

            score = finalProb;
            threshold = 0.5f;
            return UnityEngine.Random.value < finalProb;
        }

        if (!dynamicBehaviorEnable)
        {
            score = 1f;
            return true;
        }

        int adsUsedToday = GetCounter(nurtureAdUsedBySimDay, currentSimDay);
        bool thisBattleFailed = report != null && report.outcome == GMAutoFightRegression.RunOutcome.Fail;
        int effectiveFailCount = simDayFailCount + (thisBattleFailed ? 1 : 0);
        int softCap = Mathf.Max(1, 1 + effectiveFailCount);
        bool overSoftCap = adsUsedToday >= softCap;

        float urgency;
        float actionBias;
        bool criticalNeed = false;
        switch (actionType)
        {
            case NurtureAdActionType.Gold:
                criticalNeed = HasMoneyShortageForAnyUpgradeable();
                urgency = criticalNeed ? 0.82f : 0.24f;
                actionBias = 0.03f;
                break;
            case NurtureAdActionType.ShopAdBuy:
                urgency = 0.28f;
                actionBias = 0.01f;
                break;
            default:
                urgency = 0.26f;
                actionBias = 0f;
                break;
        }

        if (overSoftCap && !criticalNeed && !thisBattleFailed)
        {
            score = 0f;
            return false;
        }

        float profileBias = rec != null ? rec.profileNurtureBias : 0f;
        float budgetPressure = EstimateBudgetPressure(segmentId);
        float failBoost = Mathf.Clamp01(effectiveFailCount * 0.18f + (thisBattleFailed ? 0.22f : 0f));
        float usagePenalty = adsUsedToday * 0.14f;

        score = 0.03f
            + urgency * 0.14f
            + behaviorState.frustration * 0.18f
            + failBoost * 0.32f
            + (1f - behaviorState.skill) * 0.08f
            + (profileBias + actionBias) * 0.08f
            + (criticalNeed ? 0.08f : 0f)
            - behaviorState.fatigueNurtureAd * 0.5f
            - budgetPressure * 0.16f
            - usagePenalty;
        score = Mathf.Clamp01(score);
        return score >= threshold;
    }

    private static void RegisterNurtureDecision(BattleBehaviorRecord rec, bool accepted, float score, float threshold)
    {
        if (rec == null) return;
        rec.nurtureAdAttemptCount++;
        if (accepted) rec.nurtureAdAcceptedCount++;
        rec.nurtureAdDecisionScoreSum += score;
        rec.nurtureAdThresholdSampleSum += threshold;
        rec.nurtureAdDecisionSampleCount++;
    }

    private LevelStats GetOrCreateStats(int level)
    {
        if (!levelStats.TryGetValue(level, out var st))
        {
            st = new LevelStats
            {
                level = level,
                startAtRealtime = Time.realtimeSinceStartup,
                startAtText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            levelStats[level] = st;
        }
        return st;
    }

    private static void MarkLevelFinished(LevelStats st, bool passed)
    {
        if (st == null || st.finished) return;
        st.finished = true;
        st.passAtText = passed ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : "";
        st.totalDurationSec = Mathf.Max(0f, Time.realtimeSinceStartup - st.startAtRealtime);
    }

    private static void Accumulate(LevelStats st, GMAutoFightRegression.RunReport report)
    {
        st.battleCount++;
        if (report.outcome == GMAutoFightRegression.RunOutcome.Win)
        {
            st.winCount++;
            if (st.firstWinBattleIndex <= 0) st.firstWinBattleIndex = st.battleCount;
            st.currentFailStreak = 0;
            st.winRoundSum += Mathf.Max(0, report.roundCount);
            st.winAdTileUseTotal += Mathf.Max(0, report.adTileUseCount);
            if (report.adTileUseCount > 0) st.winAdTileUsedBattleCount++;
            if (report.allyBaseHpPct >= 0f)
            {
                st.winAllyBaseHpPctSum += report.allyBaseHpPct;
                st.winAllyBaseHpPctCount++;
            }
        }
        else if (report.outcome == GMAutoFightRegression.RunOutcome.Fail)
        {
            st.failCount++;
            st.currentFailStreak++;
            if (st.currentFailStreak > st.maxFailStreak) st.maxFailStreak = st.currentFailStreak;
            st.failRoundSum += Mathf.Max(0, report.roundCount);
            st.failAdTileUseTotal += Mathf.Max(0, report.adTileUseCount);
            if (report.adTileUseCount > 0) st.failAdTileUsedBattleCount++;
            if (report.enemyBaseHpPct >= 0f)
            {
                st.failEnemyBaseHpPctSum += report.enemyBaseHpPct;
                st.failEnemyBaseHpPctCount++;
            }
        }
        else
        {
            st.unknownCount++;
        }

        st.adTileUseTotal += Mathf.Max(0, report.adTileUseCount);
        if (report.adTileUseCount > 0) st.adTileUsedBattleCount++;
    }

    private static float ComputeLevelPassRate(LevelStats st)
    {
        if (st == null || st.battleCount <= 0) return 0f;
        return (float)st.winCount / st.battleCount;
    }

    private static float ComputeLevelFailRate(LevelStats st)
    {
        if (st == null || st.battleCount <= 0) return 0f;
        return (float)st.failCount / st.battleCount;
    }

    private static float ComputeLevelBottleneckScore(LevelStats st)
    {
        if (st == null) return 0f;
        float avgFailRound = st.failCount > 0 ? (float)st.failRoundSum / st.failCount : 0f;
        float notPassedPenalty = st.winCount > 0 ? 0f : 3f;
        return
            st.failCount * 1f +
            st.maxFailStreak * 0.65f +
            avgFailRound * 0.2f +
            notPassedPenalty;
    }

    private string WriteCsv()
    {
        var dir = GetReportDir();
        Directory.CreateDirectory(dir);
        var file = $"auto_fight_regression_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        var path = Path.Combine(dir, file);

        var sb = new StringBuilder();
        string maxSegmentText = runMaxSegmentId.HasValue ? runMaxSegmentId.Value.ToString() : "";

        // 0) 阅读指引：兼容“对游戏完全不了解”的分析者（人类或AI）。
        sb.AppendLine("报告阅读指引(面向不熟悉游戏的分析者)");
        sb.AppendLine("主题,说明");
        sb.AppendLine("回归目标,本报告用于评估自动战斗与自动养成在长线运行中的稳定性与收益效率");
        sb.AppendLine("关卡,关卡是线性推进的战斗节点，数值越大通常代表难度越高");
        sb.AppendLine("段位ID,段位ID是关卡配置主键，用于预算统计与上限控制");
        sb.AppendLine("战斗内广告,指战斗中可触发额外增益的广告格使用次数");
        sb.AppendLine("战斗外广告,指养成阶段的广告金币/商城广告奖励/商城广告购买");
        sb.AppendLine("动态学习,系统会在每局后根据胜负、回合、广告消耗更新策略偏好与广告接受阈值");
        sb.AppendLine("关卡曲线评估模式,固定玩家行为参数，降低学习漂移，便于定位关卡本体难度");
        sb.AppendLine("熟练度,越高代表策略更稳定，探索率更低");
        sb.AppendLine("挫败感,失败后上升、胜利后下降；越高通常越愿意接受广告帮助");
        sb.AppendLine("广告接受阈值,越高越保守；决策分低于阈值时会拒绝对应广告动作");
        sb.AppendLine("模拟日,不是自然日；达到最小对局后按疲劳概率推进，并由最大对局硬上限兜底");
        sb.AppendLine("模拟跨天,推进模拟日时会刷新商城与每日奖励，用于模拟玩家次日回流场景");
        sb.AppendLine("建议分析步骤1,先看关卡统计表识别卡点关与胜率拐点");
        sb.AppendLine("建议分析步骤2,再看策略统计表与行为明细，判断策略是否收敛和是否过拟合");
        sb.AppendLine("评估模式策略说明,关卡曲线评估模式下策略相关表会精简或隐藏，避免把固定采样误判为学习问题");
        sb.AppendLine("建议分析步骤3,最后看广告预算与阈值变化，确认广告消耗是否健康可持续");
        sb.AppendLine("评估模式建议,若启用关卡曲线评估模式，优先看卡关指数与疑似卡点关TOP10");
        sb.AppendLine();

        // 1) 文件开头：本次回归参数（仅一份）
        sb.AppendLine("本次回归参数");
        sb.AppendLine("参数,值");
        sb.AppendLine($"开始时间,{CsvEsc(runStartedAt)}");
        sb.AppendLine($"起始关卡,{runStartLevel}");
        sb.AppendLine($"最大段位ID,{maxSegmentText}");
        sb.AppendLine($"运行模式,{CsvEsc(string.IsNullOrEmpty(runModeLabel) ? (runCurveEvalMode ? "关卡曲线评估模式" : "动态学习模式") : runModeLabel)}");
        sb.AppendLine($"关卡曲线评估模式,{(runCurveEvalMode ? "是" : "否")}");
        if (runCurveEvalMode)
        {
            sb.AppendLine($"评估时禁用局外广告,{(runCurveEvalDisableNurtureAds ? "是" : "否")}");
            sb.AppendLine($"局外广告基础概率,{runCurveEvalNurtureAdProb:P0}");
        }
        sb.AppendLine($"单局最大时长秒,{maxBattleSeconds:F3}");
        sb.AppendLine($"局间隔秒,{betweenBattleDelay:F3}");
        sb.AppendLine($"自动战斗倍速,{battleSpeed:F2}");
        sb.AppendLine($"高倍速风险提示,{(battleSpeed >= 3f ? "是" : "否")}");
        sb.AppendLine($"准备阶段自动布阵,{(moveToBuffTile ? "是" : "否")}");
        sb.AppendLine($"我方AI启用,{(regressionSettings.allyArrange.enable ? "是" : "否")}");
        sb.AppendLine($"克制权重,{regressionSettings.allyArrange.weightCounter:F4}");
        sb.AppendLine($"属性权重,{regressionSettings.allyArrange.weightStats:F4}");
        sb.AppendLine($"前排系数近战,{regressionSettings.allyArrange.formationFront:F4}");
        sb.AppendLine($"中排系数近战,{regressionSettings.allyArrange.formationMiddle:F4}");
        sb.AppendLine($"后排系数近战,{regressionSettings.allyArrange.formationBack:F4}");
        sb.AppendLine($"英雄单位价值倍率,{regressionSettings.allyArrange.heroValueMultiplier:F4}");
        sb.AppendLine($"并列抖动千分比,{regressionSettings.allyArrange.tieJitterPermille}");
        sb.AppendLine($"广告策略启用,{(regressionSettings.adTilePolicy.enable ? "是" : "否")}");
        sb.AppendLine($"基地血量阈值,{regressionSettings.adTilePolicy.hpThresholdPct:F4}");
        sb.AppendLine($"低血量广告概率,{regressionSettings.adTilePolicy.adUseProbWhenLowHp:F4}");
        sb.AppendLine($"高血量广告概率,{regressionSettings.adTilePolicy.adUseProbWhenHighHp:F4}");
        sb.AppendLine($"广告预算每段位上限,{adBudgetMaxPerSegment}");
        sb.AppendLine($"广告预算每日上限(模拟日),{adBudgetMaxPerSimDay}");
        sb.AppendLine($"战斗内广告上限(单局),{adBudgetMaxPerBattle}");
        sb.AppendLine($"模拟日最小对局后允许概率跨天,{simDayMinBattlesBeforeProb}");
        sb.AppendLine($"模拟日基础最大对局硬上限,{simDayBaseBattlesThreshold}");
        sb.AppendLine($"总局数每增长N局+1最大对局硬上限,{simDayBattleThresholdGrowthEveryTotalGames}");
        sb.AppendLine($"玩家总局数基线,{playerTotalGamesBase}");
        sb.AppendLine($"模拟日疲劳基础增量,{simDayFatigueGainBase:F4}");
        sb.AppendLine($"模拟日失败额外疲劳增量,{simDayFatigueGainOnFail:F4}");
        sb.AppendLine($"模拟日广告疲劳增量,{simDayFatigueGainOnAd:F4}");
        sb.AppendLine($"模拟日胜利疲劳恢复,{simDayFatigueReliefOnWin:F4}");
        sb.AppendLine($"模拟日跨天决策偏置,{simDayDecisionBias:F4}");
        sb.AppendLine($"模拟日跨天权重-疲劳,{simDayDecisionWeightFatigue:F4}");
        sb.AppendLine($"模拟日跨天权重-挫败感,{simDayDecisionWeightFrustration:F4}");
        sb.AppendLine($"模拟日跨天权重-连败,{simDayDecisionWeightLossStreak:F4}");
        sb.AppendLine($"模拟日跨天权重-近期胜率抑制,{simDayDecisionWeightRecentWinRate:F4}");
        sb.AppendLine("跨天时刷新商城与每日奖励,是(固定)");
        sb.AppendLine("模拟日定义,达到最小对局后按疲劳概率触发跨天，并受最大对局硬上限护栏约束");
        sb.AppendLine($"启用动态学习曲线,{(dynamicBehaviorEnable ? "是" : "否")}");
        sb.AppendLine($"启用策略学习选型,{(dynamicStrategyLearningEnable ? "是" : "否")}");
        sb.AppendLine($"初始熟练度,{dynamicSkillInitial:F4}");
        sb.AppendLine($"战斗内广告接受阈值初始,{dynamicFightAdThresholdInitial:F4}");
        sb.AppendLine($"战斗外广告接受阈值初始,{dynamicNurtureAdThresholdInitial:F4}");
        sb.AppendLine($"探索率起始,{dynamicExploreRateStart:F4}");
        sb.AppendLine($"探索率终值,{dynamicExploreRateEnd:F4}");
        sb.AppendLine($"养成启用广告金币,{(nurtureEnableAdGold ? "是" : "否")}");
        sb.AppendLine($"养成启用商城广告奖励,{(nurtureEnableAdDailyReward ? "是" : "否")}");
        sb.AppendLine($"养成启用商城广告购买,{(nurtureEnableAdShopBuy ? "是" : "否")}");
        sb.AppendLine($"养成每关强制刷新商城,{(nurtureForceRefreshShopPerLevel ? "是" : "否")}");
        sb.AppendLine($"商城解锁关卡阈值(固定),{NurtureShopUnlockNeedLevel}");
        sb.AppendLine($"养成最低保底金币,{nurtureMinGoldReserve}");
        sb.AppendLine($"单次养成金币花费占比上限,{(nurtureMaxGoldSpendRatioPerBattle <= 0f ? "不限制" : nurtureMaxGoldSpendRatioPerBattle.ToString("P0"))}");
        sb.AppendLine($"保底-下一升级成本系数,{nurtureReserveByNextUpgradeFactor:F4}");
        sb.AppendLine($"保底-近期收益天数系数,{nurtureReserveByRecentBattleGainDays:F4}");
        sb.AppendLine($"近期收益窗口局数,{nurtureRecentBattleGainWindow}");
        sb.AppendLine($"碎片购买预算占比,{nurtureFragmentSpendRatio:P0}");
        sb.AppendLine($"止损观察窗口局数,{nurtureStopLossWindow}");
        sb.AppendLine($"止损预算缩放,{nurtureStopLossBudgetScale:F4}");
        sb.AppendLine();

        AppendAttributionHints(sb);

        // 2) 关卡统计明细
        sb.AppendLine("关卡,开始时间,通关时间,总耗时秒,战斗次数,胜利次数,失败次数,未知次数,通过率,失败率,首次通关尝试次数,首次通关前失败次数,最大连败,卡关指数,使用广告格次数,单局平均广告格使用次数,胜利使用广告格对局次数,失败使用广告格对局次数,胜利广告格总使用次数,失败广告格总使用次数,胜利单局平均广告格使用次数,失败单局平均广告格使用次数,胜利时平均轮次,失败时平均轮次,胜利时我方基地血量百分比均值,失败时敌方基地血量百分比均值");
        var keys = new List<int>(levelStats.Keys);
        keys.Sort();
        for (int i = 0; i < keys.Count; i++)
        {
            var st = levelStats[keys[i]];
            float avgAd = st.battleCount > 0 ? (float)st.adTileUseTotal / st.battleCount : 0f;
            float winAvgAd = st.winCount > 0 ? (float)st.winAdTileUseTotal / st.winCount : 0f;
            float failAvgAd = st.failCount > 0 ? (float)st.failAdTileUseTotal / st.failCount : 0f;
            float avgWinRound = st.winCount > 0 ? (float)st.winRoundSum / st.winCount : 0f;
            float avgFailRound = st.failCount > 0 ? (float)st.failRoundSum / st.failCount : 0f;
            float winAllyHpPct = st.winAllyBaseHpPctCount > 0 ? st.winAllyBaseHpPctSum / st.winAllyBaseHpPctCount : -1f;
            float failEnemyHpPct = st.failEnemyBaseHpPctCount > 0 ? st.failEnemyBaseHpPctSum / st.failEnemyBaseHpPctCount : -1f;
            float passRate = ComputeLevelPassRate(st);
            float failRate = ComputeLevelFailRate(st);
            int firstPassAttempts = st.firstWinBattleIndex > 0 ? st.firstWinBattleIndex : 0;
            int prePassFailCount = st.firstWinBattleIndex > 0 ? Mathf.Max(0, st.firstWinBattleIndex - 1) : st.failCount;
            float bottleneckScore = ComputeLevelBottleneckScore(st);
            string winAllyHpPctText = winAllyHpPct >= 0f ? $"{winAllyHpPct * 100f:F2}%" : "";
            string failEnemyHpPctText = failEnemyHpPct >= 0f ? $"{failEnemyHpPct * 100f:F2}%" : "";
            sb.AppendLine($"{st.level},{CsvEsc(st.startAtText)},{CsvEsc(st.passAtText)},{st.totalDurationSec:F3},{st.battleCount},{st.winCount},{st.failCount},{st.unknownCount},{passRate:P2},{failRate:P2},{(firstPassAttempts > 0 ? firstPassAttempts.ToString() : "")},{prePassFailCount},{st.maxFailStreak},{bottleneckScore:F3},{st.adTileUsedBattleCount},{avgAd:F3},{st.winAdTileUsedBattleCount},{st.failAdTileUsedBattleCount},{st.winAdTileUseTotal},{st.failAdTileUseTotal},{winAvgAd:F3},{failAvgAd:F3},{avgWinRound:F3},{avgFailRound:F3},{CsvEsc(winAllyHpPctText)},{CsvEsc(failEnemyHpPctText)}");
        }

        sb.AppendLine();
        sb.AppendLine("关卡曲线诊断摘要");
        sb.AppendLine("指标,值");
        int totalLevelCount = keys.Count;
        int passedLevelCount = 0;
        int hardLevelCount = 0;
        float hardThreshold = 3.5f;
        for (int i = 0; i < keys.Count; i++)
        {
            if (!levelStats.TryGetValue(keys[i], out var st) || st == null) continue;
            if (st.winCount > 0) passedLevelCount++;
            if (ComputeLevelBottleneckScore(st) >= hardThreshold) hardLevelCount++;
        }
        sb.AppendLine($"总关卡数,{totalLevelCount}");
        sb.AppendLine($"已通关关卡数,{passedLevelCount}");
        sb.AppendLine($"疑似卡点关数量(卡关指数>= {hardThreshold:F1}),{hardLevelCount}");
        sb.AppendLine();
        sb.AppendLine("疑似卡点关TOP10");
        sb.AppendLine("关卡,卡关指数,战斗次数,失败次数,最大连败,失败率,首次通关前失败次数");
        var hardLevels = new List<LevelStats>(keys.Count);
        for (int i = 0; i < keys.Count; i++)
        {
            if (!levelStats.TryGetValue(keys[i], out var st) || st == null) continue;
            hardLevels.Add(st);
        }
        hardLevels.Sort((a, b) =>
        {
            float sa = ComputeLevelBottleneckScore(a);
            float sb2 = ComputeLevelBottleneckScore(b);
            int cmp = sb2.CompareTo(sa);
            if (cmp != 0) return cmp;
            return b.level.CompareTo(a.level);
        });
        int topN = Mathf.Min(10, hardLevels.Count);
        for (int i = 0; i < topN; i++)
        {
            var st = hardLevels[i];
            int prePassFailCount = st.firstWinBattleIndex > 0 ? Mathf.Max(0, st.firstWinBattleIndex - 1) : st.failCount;
            sb.AppendLine($"{st.level},{ComputeLevelBottleneckScore(st):F3},{st.battleCount},{st.failCount},{st.maxFailStreak},{ComputeLevelFailRate(st):P2},{prePassFailCount}");
        }
        sb.AppendLine();

        sb.AppendLine();
        sb.AppendLine(runCurveEvalMode ? "运行行为摘要" : "动态学习摘要");
        sb.AppendLine("指标,值");
        sb.AppendLine($"运行模式,{CsvEsc(string.IsNullOrEmpty(runModeLabel) ? (runCurveEvalMode ? "关卡曲线评估模式" : "动态学习模式") : runModeLabel)}");
        sb.AppendLine($"总对局数,{battleBehaviorRecords.Count}");
        sb.AppendLine($"平均每局回报,{ComputeAverageBattleReward():F3}");
        if (!runCurveEvalMode)
        {
            sb.AppendLine($"探索对局数,{strategyExploreCount}");
            sb.AppendLine($"利用对局数,{strategyExploitCount}");
            sb.AppendLine($"策略模板数量,{strategyProfiles.Count}");
            sb.AppendLine($"最终熟练度,{behaviorState.skill:F4}");
            sb.AppendLine($"最终挫败感,{behaviorState.frustration:F4}");
            sb.AppendLine($"最终战斗内广告阈值,{behaviorState.fightAdThreshold:F4}");
            sb.AppendLine($"最终战斗外广告阈值,{behaviorState.nurtureAdThreshold:F4}");
            sb.AppendLine($"最终战斗内广告疲劳,{behaviorState.fatigueFightAd:F4}");
            sb.AppendLine($"最终战斗外广告疲劳,{behaviorState.fatigueNurtureAd:F4}");
        }
        else
        {
            sb.AppendLine("策略学习状态,评估模式固定行为（不启用在线学习）");
        }
        sb.AppendLine($"当前模拟日,{currentSimDay}");
        sb.AppendLine($"已完成对局数,{simulatedBattleCount}");
        sb.AppendLine($"玩家总局数(运行态),{playerTotalGamesRuntime}");
        sb.AppendLine($"当前模拟日当日对局数,{simDayBattleCount}");
        sb.AppendLine($"当前模拟日当日失败数,{simDayFailCount}");
        sb.AppendLine($"当前模拟日连败,{simDayLossStreak}");
        sb.AppendLine($"当前模拟日疲劳,{simDayFatigue:F4}");
        sb.AppendLine($"当前模拟日最近8局胜率,{ComputeSimDayRecentWinRate():F4}");
        sb.AppendLine($"当前模拟日跨天最小对局护栏,{Mathf.Max(1, simDayMinBattlesBeforeProb)}");
        sb.AppendLine($"当前模拟日跨天最大对局护栏,{ComputeSimDayBattleThreshold(playerTotalGamesRuntime)}");
        sb.AppendLine($"最新跨天决策分,{simDayLastDecisionScore:F4}");
        sb.AppendLine($"最新跨天概率,{simDayLastNextDayProb:F4}");
        sb.AppendLine($"当前模拟日局外广告次数,{GetCounter(nurtureAdUsedBySimDay, currentSimDay)}");
        sb.AppendLine($"本轮结论可解释性提示,{CsvEsc(BuildInterpretabilityHint())}");

        sb.AppendLine();
        if (!runCurveEvalMode)
        {
            sb.AppendLine("策略统计表");
            sb.AppendLine("策略ID,策略名,选择次数,探索选择次数,胜利次数,失败次数,胜率,平均回报");
            for (int i = 0; i < strategyProfiles.Count; i++)
            {
                var p = strategyProfiles[i];
                if (p == null) continue;
                strategyStats.TryGetValue(p.id, out var st);
                int picks = st != null ? st.picks : 0;
                int explorePicks = st != null ? st.explorePicks : 0;
                int wins = st != null ? st.winCount : 0;
                int fails = st != null ? st.failCount : 0;
                float winRate = picks > 0 ? (float)wins / picks : 0f;
                float avgReward = st != null ? st.avgReward : 0f;
                sb.AppendLine($"{CsvEsc(p.id)},{CsvEsc(p.name)},{picks},{explorePicks},{wins},{fails},{winRate:P2},{avgReward:F3}");
            }
        }
        else
        {
            sb.AppendLine("策略统计表");
            sb.AppendLine("说明,关卡曲线评估模式为固定行为采样，已隐藏策略统计明细以避免误读");
        }

        sb.AppendLine();
        AppendBattleBehaviorDetailTable(sb);

        sb.AppendLine();
        sb.AppendLine("广告预算使用汇总-段位");
        sb.AppendLine("段位ID,已使用广告次数");
        var segmentKeys = new List<int>(adBudgetUsedBySegment.Keys);
        segmentKeys.Sort();
        for (int i = 0; i < segmentKeys.Count; i++)
        {
            int k = segmentKeys[i];
            sb.AppendLine($"{k},{GetCounter(adBudgetUsedBySegment, k)}");
        }

        sb.AppendLine();
        sb.AppendLine("广告预算使用汇总-模拟日");
        sb.AppendLine("模拟日,已使用广告次数");
        var dayKeys = new List<int>(adBudgetUsedBySimDay.Keys);
        dayKeys.Sort();
        for (int i = 0; i < dayKeys.Count; i++)
        {
            int k = dayKeys[i];
            sb.AppendLine($"{k},{GetCounter(adBudgetUsedBySimDay, k)}");
        }

        sb.AppendLine();
        sb.AppendLine("局外广告使用汇总-模拟日");
        sb.AppendLine("模拟日,局外广告次数");
        var nurtureDayKeys = new List<int>(nurtureAdUsedBySimDay.Keys);
        nurtureDayKeys.Sort();
        for (int i = 0; i < nurtureDayKeys.Count; i++)
        {
            int k = nurtureDayKeys[i];
            sb.AppendLine($"{k},{GetCounter(nurtureAdUsedBySimDay, k)}");
        }

        sb.AppendLine();
        sb.AppendLine("模拟日切换记录");
        sb.AppendLine("时间,从模拟日,到模拟日,关卡,段位ID,触发类型,触发原因,触发时当日对局数,触发时当日失败数,触发时连败,触发时近期胜率,触发时疲劳,触发时决策分,触发时跨天概率,最小对局护栏,最大对局护栏,触发后玩家总局数");
        for (int i = 0; i < simDayTransitions.Count; i++)
        {
            var t = simDayTransitions[i];
            if (t == null) continue;
            sb.AppendLine(
                $"{CsvEsc(t.timeText)},{t.fromSimDay},{t.toSimDay},{t.level},{t.segmentId},{CsvEsc(t.triggerType)},{CsvEsc(t.reason)}," +
                $"{t.dayBattleCount},{t.dayFailCount},{t.lossStreak},{t.recentWinRate:F4},{t.fatigue:F4},{t.decisionScore:F4},{t.nextDayProbability:F4}," +
                $"{t.minBattleGuard},{t.maxBattleGuard},{t.totalGamesAfterBattle}");
        }

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        return path;
    }

    private float ComputeAverageBattleReward()
    {
        if (battleBehaviorRecords == null || battleBehaviorRecords.Count <= 0) return 0f;
        float sum = 0f;
        int cnt = 0;
        for (int i = 0; i < battleBehaviorRecords.Count; i++)
        {
            var r = battleBehaviorRecords[i];
            if (r == null) continue;
            sum += r.reward;
            cnt++;
        }
        return cnt > 0 ? sum / cnt : 0f;
    }

    private void AppendBattleBehaviorDetailTable(StringBuilder sb)
    {
        if (sb == null) return;
        if (runCurveEvalMode)
        {
            sb.AppendLine("对局行为明细表(评估模式精简)");
            sb.AppendLine("对局序号,模拟日,关卡,段位ID,战斗轮次,结果,回报,战斗内广告次数,局外广告次数,战斗内低血广告概率,战斗内高血广告概率,模拟日疲劳前,模拟日疲劳后,模拟日近期胜率,模拟日跨天概率,本局是否触发跨天,跨天原因");
            for (int i = 0; i < battleBehaviorRecords.Count; i++)
            {
                var r = battleBehaviorRecords[i];
                if (r == null) continue;
                sb.AppendLine(
                    $"{r.battleIndex},{r.simDay},{r.level},{r.segmentId},{r.roundCount},{CsvEsc(ToOutcomeText(r.outcome))},{r.reward:F3}," +
                    $"{r.fightAdUsedCount},{r.nurtureAdUsedCount},{r.appliedAdLowHpProb:F4},{r.appliedAdHighHpProb:F4}," +
                    $"{r.simDayFatigueBefore:F4},{r.simDayFatigueAfter:F4},{r.simDayRecentWinRate:F4},{r.simDayNextDayProb:F4},{(r.simDayTransitionTriggered ? "是" : "否")},{CsvEsc(r.simDayTransitionReason)}");
            }
            return;
        }

        sb.AppendLine("对局行为明细表(动态模式精简)");
        sb.AppendLine("对局序号,模拟日,关卡,段位ID,策略名,是否探索,战斗轮次,结果,回报,战斗内广告次数,局外广告次数,战斗内低血广告概率,战斗内高血广告概率,战斗外广告决策均值,战斗外广告阈值均值,模拟日疲劳前,模拟日疲劳后,模拟日近期胜率,模拟日跨天概率,本局是否触发跨天,跨天原因");
        for (int i = 0; i < battleBehaviorRecords.Count; i++)
        {
            var r = battleBehaviorRecords[i];
            if (r == null) continue;
            string nurtureDecisionAvg = "";
            string nurtureThresholdAvg = "";
            if (r.nurtureAdDecisionSampleCount > 0)
            {
                nurtureDecisionAvg = (r.nurtureAdDecisionScoreSum / r.nurtureAdDecisionSampleCount).ToString("F4");
                nurtureThresholdAvg = (r.nurtureAdThresholdSampleSum / r.nurtureAdDecisionSampleCount).ToString("F4");
            }

            sb.AppendLine(
                $"{r.battleIndex},{r.simDay},{r.level},{r.segmentId},{CsvEsc(r.strategyName)},{(r.strategyExplore ? "是" : "否")}," +
                $"{r.roundCount},{CsvEsc(ToOutcomeText(r.outcome))},{r.reward:F3}," +
                $"{r.fightAdUsedCount},{r.nurtureAdUsedCount},{r.appliedAdLowHpProb:F4},{r.appliedAdHighHpProb:F4}," +
                $"{nurtureDecisionAvg},{nurtureThresholdAvg},{r.simDayFatigueBefore:F4},{r.simDayFatigueAfter:F4},{r.simDayRecentWinRate:F4},{r.simDayNextDayProb:F4},{(r.simDayTransitionTriggered ? "是" : "否")},{CsvEsc(r.simDayTransitionReason)}");
        }
    }

    private static string GetReportDir()
    {
        var projectDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        return Path.Combine(projectDir, "RegressionReports");
    }

    private static string GetNurtureReportDir()
    {
        var projectDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        return Path.Combine(projectDir, "RegressionReports");
    }

    private void AppendLog(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        logText = (logText ?? "") + "\n" + s;
        try { Repaint(); } catch { }
        try { Debug.Log(s); } catch { }
    }

    private string FlushReportIfNeeded(string reason)
    {
        if (reportFlushedThisRun) return lastReportPath;
        try
        {
            string path = WriteCsv();
            reportFlushedThisRun = true;
            lastReportPath = path;
            try { EditorPrefs.SetString(PrefLastReportPath, lastReportPath ?? ""); } catch { }
            AppendLog($"[Regression] 报告已导出({reason}): {path}");
            return path;
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 报告导出失败({reason}): {e.Message}");
            return "";
        }
    }

    private string FlushNurtureReportIfNeeded(string reason)
    {
        if (nurtureReportFlushedThisRun) return lastNurtureReportPath;
        try
        {
            string path = WriteNurtureCsv();
            nurtureReportFlushedThisRun = true;
            lastNurtureReportPath = path;
            try { EditorPrefs.SetString(PrefLastNurtureReportPath, lastNurtureReportPath ?? ""); } catch { }
            AppendLog($"[Regression] 养成报告已导出({reason}): {path}");
            return path;
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 养成报告导出失败({reason}): {e.Message}");
            return "";
        }
    }

    private string WriteNurtureCsv()
    {
        var dir = GetNurtureReportDir();
        Directory.CreateDirectory(dir);
        var file = $"auto_nurture_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        var path = Path.Combine(dir, file);

        var sb = new StringBuilder();
        int totalBattleMoneyGain = 0;
        int totalBattleMoneyNet = 0;
        int totalNurtureMoneySpend = 0;
        int totalNurtureMoneyGain = 0;
        int totalNurtureMoneyNet = 0;
        int totalBattleDiamondNet = 0;
        int totalNurtureDiamondNet = 0;
        int totalBattleScoreNet = 0;
        int totalNurtureScoreNet = 0;
        for (int i = 0; i < battleBehaviorRecords.Count; i++)
        {
            var r = battleBehaviorRecords[i];
            if (r == null) continue;
            totalBattleMoneyGain += Mathf.Max(0, r.battleMoneyDelta);
            totalBattleMoneyNet += r.battleMoneyDelta;
            totalNurtureMoneySpend += Mathf.Max(0, -r.nurtureMoneyDelta);
            totalNurtureMoneyGain += Mathf.Max(0, r.nurtureMoneyDelta);
            totalNurtureMoneyNet += r.nurtureMoneyDelta;
            totalBattleDiamondNet += r.battleDiamondDelta;
            totalNurtureDiamondNet += r.nurtureDiamondDelta;
            totalBattleScoreNet += r.battleScoreDelta;
            totalNurtureScoreNet += r.nurtureScoreDelta;
        }
        sb.AppendLine("本次养成摘要");
        sb.AppendLine("指标,值");
        sb.AppendLine($"开始时间,{CsvEsc(runStartedAt)}");
        sb.AppendLine($"运行模式,{CsvEsc(string.IsNullOrEmpty(runModeLabel) ? (runCurveEvalMode ? "关卡曲线评估模式" : "动态学习模式") : runModeLabel)}");
        sb.AppendLine($"关卡曲线评估模式,{(runCurveEvalMode ? "是" : "否")}");
        if (runCurveEvalMode)
        {
            sb.AppendLine($"评估时禁用局外广告,{(runCurveEvalDisableNurtureAds ? "是" : "否")}");
            sb.AppendLine($"局外广告基础概率,{runCurveEvalNurtureAdProb:P0}");
        }
        sb.AppendLine($"广告预算每段位上限,{adBudgetMaxPerSegment}");
        sb.AppendLine($"广告预算每日上限(模拟日),{adBudgetMaxPerSimDay}");
        sb.AppendLine($"战斗内广告上限(单局),{adBudgetMaxPerBattle}");
        sb.AppendLine($"模拟日最小对局后允许概率跨天,{simDayMinBattlesBeforeProb}");
        sb.AppendLine($"模拟日基础最大对局硬上限,{simDayBaseBattlesThreshold}");
        sb.AppendLine($"总局数每增长N局+1最大对局硬上限,{simDayBattleThresholdGrowthEveryTotalGames}");
        sb.AppendLine($"玩家总局数基线,{playerTotalGamesBase}");
        sb.AppendLine($"模拟日疲劳基础增量,{simDayFatigueGainBase:F4}");
        sb.AppendLine($"模拟日失败额外疲劳增量,{simDayFatigueGainOnFail:F4}");
        sb.AppendLine($"模拟日广告疲劳增量,{simDayFatigueGainOnAd:F4}");
        sb.AppendLine($"模拟日胜利疲劳恢复,{simDayFatigueReliefOnWin:F4}");
        sb.AppendLine($"模拟日跨天决策偏置,{simDayDecisionBias:F4}");
        sb.AppendLine($"模拟日跨天权重-疲劳,{simDayDecisionWeightFatigue:F4}");
        sb.AppendLine($"模拟日跨天权重-挫败感,{simDayDecisionWeightFrustration:F4}");
        sb.AppendLine($"模拟日跨天权重-连败,{simDayDecisionWeightLossStreak:F4}");
        sb.AppendLine($"模拟日跨天权重-近期胜率抑制,{simDayDecisionWeightRecentWinRate:F4}");
        sb.AppendLine("跨天时刷新商城与每日奖励,是(固定)");
        sb.AppendLine("模拟日定义,达到最小对局后按疲劳概率触发跨天，并受最大对局硬上限护栏约束");
        sb.AppendLine($"启用动态学习曲线,{(dynamicBehaviorEnable ? "是" : "否")}");
        sb.AppendLine($"启用策略学习选型,{(dynamicStrategyLearningEnable ? "是" : "否")}");
        sb.AppendLine($"最终熟练度,{behaviorState.skill:F4}");
        sb.AppendLine($"最终挫败感,{behaviorState.frustration:F4}");
        sb.AppendLine($"最终战斗外广告阈值,{behaviorState.nurtureAdThreshold:F4}");
        sb.AppendLine($"最终战斗外广告疲劳,{behaviorState.fatigueNurtureAd:F4}");
        sb.AppendLine($"养成启用广告金币,{(nurtureEnableAdGold ? "是" : "否")}");
        sb.AppendLine($"养成启用商城广告奖励,{(nurtureEnableAdDailyReward ? "是" : "否")}");
        sb.AppendLine($"养成启用商城广告购买,{(nurtureEnableAdShopBuy ? "是" : "否")}");
        sb.AppendLine($"养成每关强制刷新商城,{(nurtureForceRefreshShopPerLevel ? "是" : "否")}");
        sb.AppendLine($"商城解锁关卡阈值(固定),{NurtureShopUnlockNeedLevel}");
        sb.AppendLine($"养成最低保底金币,{nurtureMinGoldReserve}");
        sb.AppendLine($"单次养成金币花费占比上限,{(nurtureMaxGoldSpendRatioPerBattle <= 0f ? "不限制" : nurtureMaxGoldSpendRatioPerBattle.ToString("P0"))}");
        sb.AppendLine($"保底-下一升级成本系数,{nurtureReserveByNextUpgradeFactor:F4}");
        sb.AppendLine($"保底-近期收益天数系数,{nurtureReserveByRecentBattleGainDays:F4}");
        sb.AppendLine($"近期收益窗口局数,{nurtureRecentBattleGainWindow}");
        sb.AppendLine($"碎片购买预算占比,{nurtureFragmentSpendRatio:P0}");
        sb.AppendLine($"止损观察窗口局数,{nurtureStopLossWindow}");
        sb.AppendLine($"止损预算缩放,{nurtureStopLossBudgetScale:F4}");
        sb.AppendLine($"本次回归已推进模拟日数,{Mathf.Max(0, currentSimDay - 1)}");
        sb.AppendLine($"玩家总局数(运行态),{playerTotalGamesRuntime}");
        sb.AppendLine($"模拟日切换次数,{simDayTransitions.Count}");
        sb.AppendLine($"养成操作次数,{nurtureOps.Count}");
        sb.AppendLine($"广告总次数,{nurtureAdCount}");
        sb.AppendLine($"商城未解锁导致商城行为跳过次数,{nurtureShopLockedSkipCount}");
        sb.AppendLine($"触发金币止损次数,{nurtureStopLossTriggeredCount}");
        sb.AppendLine($"碎片购买被策略拦截次数,{nurtureFragmentBuyBlockedByPolicyCount}");
        sb.AppendLine($"金币商城碎片购买次数,{fragmentGoldBuyCount}");
        sb.AppendLine($"金币商城碎片有效补缺次数,{fragmentGoldBuyEffectiveCount}");
        sb.AppendLine($"金币商城碎片疑似冗余购买次数,{fragmentGoldBuyRedundantCount}");
        sb.AppendLine($"金币短缺时触发碎片购买次数,{fragmentGoldBuyWhenMoneyShortCount}");
        sb.AppendLine($"金币短缺后成功补金币次数,{nurtureMoneyShortageGoldResolvedCount}");
        sb.AppendLine($"金币短缺导致养成中断次数,{nurtureMoneyShortageBreakCount}");
        sb.AppendLine($"金币商城碎片补缺有效率,{(fragmentGoldBuyCount > 0 ? ((float)fragmentGoldBuyEffectiveCount / fragmentGoldBuyCount).ToString("P2") : "0.00%")}");
        sb.AppendLine($"战斗金币总收益(正向),{totalBattleMoneyGain}");
        sb.AppendLine($"战斗金币总净变化,{totalBattleMoneyNet}");
        sb.AppendLine($"养成金币总花销,{totalNurtureMoneySpend}");
        sb.AppendLine($"养成金币总回补,{totalNurtureMoneyGain}");
        sb.AppendLine($"养成金币总净变化,{totalNurtureMoneyNet}");
        sb.AppendLine($"战养金币合并净变化,{totalBattleMoneyNet + totalNurtureMoneyNet}");
        sb.AppendLine($"战斗钻石总净变化,{totalBattleDiamondNet}");
        sb.AppendLine($"养成钻石总净变化,{totalNurtureDiamondNet}");
        sb.AppendLine($"战斗积分总净变化,{totalBattleScoreNet}");
        sb.AppendLine($"养成积分总净变化,{totalNurtureScoreNet}");
        sb.AppendLine($"本轮结论可解释性提示,{CsvEsc(BuildInterpretabilityHint())}");
        foreach (var kv in nurtureAdContentCounts)
        {
            sb.AppendLine($"{CsvEsc("广告内容-" + kv.Key)},{kv.Value}");
        }
        sb.AppendLine();

        sb.AppendLine("每局收益与养成花销对比");
        sb.AppendLine("对局序号,模拟日,关卡,结果,战斗金币净变化,战斗金币收益(正向),养成金币净变化,养成金币花销,养成金币回补,战养金币净变化,战斗钻石净变化,养成钻石净变化,战斗积分净变化,养成积分净变化,战斗内广告次数,局外广告次数");
        for (int i = 0; i < battleBehaviorRecords.Count; i++)
        {
            var r = battleBehaviorRecords[i];
            if (r == null) continue;
            int battleMoneyGain = Mathf.Max(0, r.battleMoneyDelta);
            int nurtureMoneySpend = Mathf.Max(0, -r.nurtureMoneyDelta);
            int nurtureMoneyGain = Mathf.Max(0, r.nurtureMoneyDelta);
            int netMoney = r.battleMoneyDelta + r.nurtureMoneyDelta;
            sb.AppendLine(
                $"{r.battleIndex},{r.simDay},{r.level},{CsvEsc(ToOutcomeText(r.outcome))}," +
                $"{r.battleMoneyDelta},{battleMoneyGain},{r.nurtureMoneyDelta},{nurtureMoneySpend},{nurtureMoneyGain},{netMoney}," +
                $"{r.battleDiamondDelta},{r.nurtureDiamondDelta},{r.battleScoreDelta},{r.nurtureScoreDelta}," +
                $"{r.fightAdUsedCount},{r.nurtureAdUsedCount}");
        }
        sb.AppendLine();

        AppendAttributionHints(sb);

        sb.AppendLine("模拟日切换记录");
        sb.AppendLine("时间,从模拟日,到模拟日,关卡,段位ID,触发类型,触发原因,触发时当日对局数,触发时当日失败数,触发时连败,触发时近期胜率,触发时疲劳,触发时决策分,触发时跨天概率,最小对局护栏,最大对局护栏,触发后玩家总局数");
        for (int i = 0; i < simDayTransitions.Count; i++)
        {
            var t = simDayTransitions[i];
            if (t == null) continue;
            sb.AppendLine(
                $"{CsvEsc(t.timeText)},{t.fromSimDay},{t.toSimDay},{t.level},{t.segmentId},{CsvEsc(t.triggerType)},{CsvEsc(t.reason)}," +
                $"{t.dayBattleCount},{t.dayFailCount},{t.lossStreak},{t.recentWinRate:F4},{t.fatigue:F4},{t.decisionScore:F4},{t.nextDayProbability:F4}," +
                $"{t.minBattleGuard},{t.maxBattleGuard},{t.totalGamesAfterBattle}");
        }
        sb.AppendLine();

        sb.AppendLine("时间,关卡,操作类型,兵种,兵种类型,金币变化,钻石变化,积分变化,碎片道具ID,碎片变化,广告次数,广告内容,备注");
        for (int i = 0; i < nurtureOps.Count; i++)
        {
            var op = nurtureOps[i];
            sb.AppendLine($"{CsvEsc(op.timeText)},{op.level},{CsvEsc(op.opType)},{CsvEsc(op.targetName)},{op.targetType},{op.deltaMoney},{op.deltaDiamond},{op.deltaScore},{op.fragmentItemId},{op.deltaFragment},{op.adCount},{CsvEsc(op.adContent)},{CsvEsc(op.note)}");
        }

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        return path;
    }

    private void OpenLatestNurtureReport()
    {
        if (string.IsNullOrEmpty(lastNurtureReportPath))
        {
            AppendLog("[Regression] 尚无最新养成报告路径。");
            return;
        }
        if (!File.Exists(lastNurtureReportPath))
        {
            AppendLog($"[Regression] 最新养成报告不存在：{lastNurtureReportPath}");
            return;
        }
        try
        {
            EditorUtility.RevealInFinder(lastNurtureReportPath);
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 打开最新养成报告失败: {e.Message}");
        }
    }

    private int TryAutoNurtureAfterBattle(int level, int segmentId, BattleBehaviorRecord behaviorRecord, GMAutoFightRegression.RunReport report)
    {
        if (!Application.isPlaying) return 0;
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return 0;
        int nurtureAdUsed = 0;
        bool shopUnlocked = IsShopUnlockedForNurture();
        if (!shopUnlocked)
        {
            nurtureShopLockedSkipCount++;
            if (nurtureShopLockedHintLevels.Add(level))
            {
                AppendLog($"[Nurture] 关卡{level}商城未解锁(需关卡等级>={NurtureShopUnlockNeedLevel})，跳过商城碎片/每日奖励相关养成。");
            }
        }

        int battleStartMoney = GetCurrentMoneySafe();
        int dynamicReserve = ResolveDynamicGoldReserve();
        float stopLossScale = ResolveStopLossBudgetScale();
        int battleSpendCap = ResolveNurtureMoneySpendCap(battleStartMoney, stopLossScale);
        int fragmentSpendCap = ResolveFragmentSpendCap(battleStartMoney, battleSpendCap, dynamicReserve);
        int fragmentSpent = 0;
        if (stopLossScale < 0.999f)
        {
            nurtureStopLossTriggeredCount++;
            AppendLog($"[Nurture] 关卡{level}触发金币止损：预算缩放={stopLossScale:F2}，动态保底={dynamicReserve}。");
        }

        if (shopUnlocked && nurtureForceRefreshShopPerLevel && !nurtureRefreshedLevels.Contains(level))
        {
            ForceRefreshShopForNurture(level);
            nurtureRefreshedLevels.Add(level);
        }

        // 优先免费资源 -> 再升级已解锁 -> 再解锁未解锁；资源不足时再按策略消耗广告预算。
        if (shopUnlocked) TryClaimFreeResources(level);

        int guard = 0;
        while (guard++ < 200)
        {
            bool progressed = false;
            progressed |= TryUpgradeUnlockedSoldiers(level, battleStartMoney, battleSpendCap, dynamicReserve);
            progressed |= TryUnlockLockedSoldiers(level, battleStartMoney, battleSpendCap, dynamicReserve);
            if (progressed) continue;

            bool gotFree = shopUnlocked && TryClaimFreeResources(level);
            if (gotFree) continue;

            bool moneyShort = HasMoneyShortageForAnyUpgradeable();
            bool resolvedMoneyShortByGold = false;
            if (moneyShort)
            {
                resolvedMoneyShortByGold = TryResolveMoneyShortageWithGoldAd(level, segmentId, behaviorRecord, report, ref nurtureAdUsed);
                if (resolvedMoneyShortByGold)
                {
                    nurtureMoneyShortageGoldResolvedCount++;
                    continue;
                }
            }

            bool boughtByGold = shopUnlocked && !moneyShort && TryBuyGoldShopFragments(level, battleStartMoney, battleSpendCap, dynamicReserve, fragmentSpendCap, ref fragmentSpent);
            if (boughtByGold) continue;

            int remainingAdBudget = GetNurtureAdRemaining(segmentId);
            if (remainingAdBudget <= 0) break;

            if (shopUnlocked && nurtureEnableAdDailyReward)
            {
                bool acceptDaily = ShouldAcceptNurtureAdAction(NurtureAdActionType.DailyReward, level, segmentId, behaviorRecord, report, out var scoreDaily, out var thresholdDaily);
                RegisterNurtureDecision(behaviorRecord, acceptDaily, scoreDaily, thresholdDaily);
                if (acceptDaily && TryClaimAdDailyReward(level, segmentId))
                {
                    nurtureAdUsed++;
                    behaviorRecord.nurtureAdSuccessCount++;
                    continue;
                }
            }

            if (GetNurtureAdRemaining(segmentId) <= 0) break;

            if (shopUnlocked && nurtureEnableAdShopBuy)
            {
                bool acceptShopAd = ShouldAcceptNurtureAdAction(NurtureAdActionType.ShopAdBuy, level, segmentId, behaviorRecord, report, out var scoreShop, out var thresholdShop);
                RegisterNurtureDecision(behaviorRecord, acceptShopAd, scoreShop, thresholdShop);
                if (acceptShopAd && TryBuyAdShopItem(level, segmentId))
                {
                    nurtureAdUsed++;
                    behaviorRecord.nurtureAdSuccessCount++;
                    continue;
                }
            }

            if (GetNurtureAdRemaining(segmentId) <= 0) break;

            if (moneyShort && HasMoneyShortageForAnyUpgradeable())
            {
                nurtureMoneyShortageBreakCount++;
                AppendLog($"[Nurture] 关卡{level}检测到可升级但金币不足，且未获得金币补给，本轮养成提前结束。");
                break;
            }
            break;
        }
        return nurtureAdUsed;
    }

    private bool TryResolveMoneyShortageWithGoldAd(int level, int segmentId, BattleBehaviorRecord behaviorRecord, GMAutoFightRegression.RunReport report, ref int nurtureAdUsed)
    {
        if (!nurtureEnableAdGold) return false;
        if (GetNurtureAdRemaining(segmentId) <= 0) return false;

        bool acceptGoldAd = ShouldAcceptNurtureAdAction(NurtureAdActionType.Gold, level, segmentId, behaviorRecord, report, out var scoreGold, out var thresholdGold);
        RegisterNurtureDecision(behaviorRecord, acceptGoldAd, scoreGold, thresholdGold);
        if (!acceptGoldAd) return false;
        if (!ConsumeNurtureAd(segmentId, 1)) return false;

        int gain = GrantAdGold();
        if (gain <= 0)
        {
            RefundNurtureAd(segmentId, 1);
            return false;
        }

        RecordNurtureOperation(new NurtureOpRecord
        {
            timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            level = level,
            opType = "领取广告金币",
            targetName = "",
            targetType = 0,
            deltaMoney = gain,
            deltaDiamond = 0,
            deltaScore = 0,
            fragmentItemId = 0,
            deltaFragment = 0,
            adCount = 1,
            adContent = GetAdContentName(AdMgr.AdBizSlot.MainGetGold),
            note = $"奖励金币={gain};用途=优先缓解金币短缺"
        });
        nurtureAdUsed++;
        if (behaviorRecord != null) behaviorRecord.nurtureAdSuccessCount++;
        return true;
    }

    private void ForceRefreshShopForNurture(int level)
    {
        if (!IsShopUnlockedForNurture()) return;
        if (ShopMgr.Instance == null || ShopMgr.Instance.data == null) return;
        try
        {
            ShopMgr.Instance.RefreshAllShopItems();
            if (ShopMgr.Instance.vo != null) ShopMgr.Instance.vo.DailyRewardCurrRound = 0;
            ShopMgr.Instance.RefreshAllDailyRewardItems();
            RecordNurtureOperation(new NurtureOpRecord
            {
                timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                level = level,
                opType = "强制刷新商城",
                targetName = "",
                targetType = 0,
                deltaMoney = 0,
                deltaDiamond = 0,
                deltaScore = 0,
                fragmentItemId = 0,
                deltaFragment = 0,
                adCount = 0,
                adContent = "",
                note = "模拟第二天后再执行养成"
            });
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 强制刷新商城失败: {e.Message}");
        }
    }

    private bool TryUpgradeUnlockedSoldiers(int level, int battleStartMoney, int battleSpendCap, int dynamicReserve)
    {
        bool changed = false;
        var items = new List<MainSoliderItemData>(SoliderMgr.Instance.data.itemDatas.Values);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null) continue;
            if (!item.IsUnlock()) continue;
            if (!item.IsCanUpgrade()) continue;
            if (item.nextRef == null) continue;

            int moneyCost = Mathf.Max(0, item.coinNum);
            int fragCost = Mathf.Max(0, item.fragmentNum);
            int fragItemId = item.itemId;
            string fromName = item.currRef != null ? item.currRef.name : $"type:{item.type}";
            int type = item.type;
            if (!CanSpendNurtureMoney(moneyCost, battleStartMoney, battleSpendCap, dynamicReserve)) continue;

            PlayerMgr.Instance.UpdataMoney(-moneyCost);
            if (fragItemId > 0 && fragCost > 0) PropMgr.Instance.OnChangeItemNum(fragItemId, -fragCost);
            SoliderMgr.Instance.OnUpSolider(item);

            string toName = item.currRef != null ? item.currRef.name : fromName;
            RecordNurtureOperation(new NurtureOpRecord
            {
                timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                level = level,
                opType = "升级兵种",
                targetName = $"{fromName}->{toName}",
                targetType = type,
                deltaMoney = -moneyCost,
                deltaDiamond = 0,
                deltaScore = 0,
                fragmentItemId = fragItemId,
                deltaFragment = -fragCost,
                adCount = 0,
                adContent = "",
                note = ""
            });
            changed = true;
        }
        return changed;
    }

    private bool TryUnlockLockedSoldiers(int level, int battleStartMoney, int battleSpendCap, int dynamicReserve)
    {
        bool changed = false;
        var items = new List<MainSoliderItemData>(SoliderMgr.Instance.data.itemDatas.Values);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null) continue;
            if (item.IsUnlock()) continue;
            if (!item.IsCanUpgrade()) continue;
            if (item.nextRef == null) continue;

            int moneyCost = Mathf.Max(0, item.coinNum);
            int fragCost = Mathf.Max(0, item.fragmentNum);
            int fragItemId = item.itemId;
            string fromName = item.currRef != null ? item.currRef.name : $"type:{item.type}";
            int type = item.type;
            if (!CanSpendNurtureMoney(moneyCost, battleStartMoney, battleSpendCap, dynamicReserve)) continue;

            PlayerMgr.Instance.UpdataMoney(-moneyCost);
            if (fragItemId > 0 && fragCost > 0) PropMgr.Instance.OnChangeItemNum(fragItemId, -fragCost);
            SoliderMgr.Instance.OnUpSolider(item);

            string toName = item.currRef != null ? item.currRef.name : fromName;
            RecordNurtureOperation(new NurtureOpRecord
            {
                timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                level = level,
                opType = "解锁兵种",
                targetName = $"{fromName}->{toName}",
                targetType = type,
                deltaMoney = -moneyCost,
                deltaDiamond = 0,
                deltaScore = 0,
                fragmentItemId = fragItemId,
                deltaFragment = -fragCost,
                adCount = 0,
                adContent = "",
                note = ""
            });
            changed = true;
        }
        return changed;
    }

    private bool TryClaimFreeResources(int level)
    {
        bool got = false;
        if (!IsShopUnlockedForNurture()) return false;
        if (ShopMgr.Instance == null || ShopMgr.Instance.data == null) return false;

        try
        {
            if (ShopMgr.Instance.HasFreeDailyReward())
            {
                var before = CaptureCoreResources();
                bool ok = ShopMgr.Instance.ClaimCurrentRoundReward();
                var after = CaptureCoreResources();
                if (ok)
                {
                    RecordNurtureOperation(new NurtureOpRecord
                    {
                        timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        level = level,
                        opType = "领取每日免费资源",
                        targetName = "",
                        targetType = 0,
                        deltaMoney = after.money - before.money,
                        deltaDiamond = after.diamond - before.diamond,
                        deltaScore = after.score - before.score,
                        fragmentItemId = 0,
                        deltaFragment = 0,
                        adCount = 0,
                        adContent = "",
                        note = "每日奖励(免费)"
                    });
                    got = true;
                }
            }
        }
        catch { }

        try
        {
            var all = ShopMgr.Instance.GetAllShopItems();
            if (all != null)
            {
                foreach (var kv in all)
                {
                    var data = kv.Value;
                    if (data == null || data.shopRef == null) continue;
                    if (data.shopRef.buyType != 0) continue; // 仅免费
                    if (data.shopRef.buyLimit > 0 && data.buyCount >= data.shopRef.buyLimit) continue;

                    var before = CaptureCoreResources();
                    bool ok = ShopMgr.Instance.BuyShopItem(data.shopId);
                    var after = CaptureCoreResources();
                    if (!ok) continue;
                    RecordNurtureOperation(new NurtureOpRecord
                    {
                        timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        level = level,
                        opType = "领取商城免费资源",
                        targetName = data.itemId.ToString(),
                        targetType = 0,
                        deltaMoney = after.money - before.money,
                        deltaDiamond = after.diamond - before.diamond,
                        deltaScore = after.score - before.score,
                        fragmentItemId = data.itemId,
                        deltaFragment = 0,
                        adCount = 0,
                        adContent = "",
                        note = $"商城条目编号={data.shopId}"
                    });
                    got = true;
                }
            }
        }
        catch { }

        return got;
    }

    private bool TryBuyGoldShopFragments(int level, int battleStartMoney, int battleSpendCap, int dynamicReserve, int fragmentSpendCap, ref int fragmentSpent)
    {
        if (!IsShopUnlockedForNurture()) return false;
        if (ShopMgr.Instance == null || ShopMgr.Instance.data == null) return false;
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return false;
        if (PlayerMgr.Instance == null) return false;
        if (HasMoneyShortageForAnyUpgradeable()) return false;

        try
        {
            var all = ShopMgr.Instance.GetAllShopItems();
            if (all == null) return false;
            foreach (var kv in all)
            {
                var data = kv.Value;
                if (data == null || data.shopRef == null) continue;
                if (data.shopRef.buyType != 1) continue;
                if (data.shopRef.buyTypePara1 != (int)EPlayerResourseType.Gold) continue;
                if (data.itemId <= 0) continue;
                if (data.shopRef.buyLimit > 0 && data.buyCount >= data.shopRef.buyLimit) continue;
                if (!TryGetFragmentDeficit(data.itemId, out var requiredBefore, out var ownedBefore, out var deficitBefore)) continue;

                int price = data.shopRef.buyTypePara2 > 0 ? data.shopRef.buyTypePara2 : 1;
                if (!PlayerMgr.Instance.HasMoney(price, false)) continue;
                if (!CanSpendNurtureMoney(price, battleStartMoney, battleSpendCap, dynamicReserve)) continue;
                if (fragmentSpendCap >= 0 && fragmentSpent + price > fragmentSpendCap)
                {
                    nurtureFragmentBuyBlockedByPolicyCount++;
                    continue;
                }
                if (!CanFragmentPurchaseLeadToImmediateProgress(data.itemId, data.num, battleStartMoney, battleSpendCap, dynamicReserve))
                {
                    nurtureFragmentBuyBlockedByPolicyCount++;
                    continue;
                }
                bool moneyShortBeforeBuy = HasMoneyShortageForAnyUpgradeable();

                var before = CaptureCoreResources();
                bool ok = ShopMgr.Instance.BuyShopItem(data.shopId);
                var after = CaptureCoreResources();
                if (!ok) continue;
                fragmentSpent += Mathf.Max(0, price);
                int ownedAfter = GetItemCountSafe(data.itemId);
                bool stillNeedAfter = TryGetFragmentDeficit(data.itemId, out _, out _, out var deficitAfter);
                if (!stillNeedAfter) deficitAfter = 0;
                bool effective = deficitAfter < deficitBefore || ownedAfter > ownedBefore;
                RegisterFragmentGoldBuyResult(effective, moneyShortBeforeBuy);
                string verdict = effective ? "有效补缺" : "疑似冗余";

                RecordNurtureOperation(new NurtureOpRecord
                {
                    timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    level = level,
                    opType = "商城金币购买碎片",
                    targetName = data.itemId.ToString(),
                    targetType = 0,
                    deltaMoney = after.money - before.money,
                    deltaDiamond = after.diamond - before.diamond,
                    deltaScore = after.score - before.score,
                    fragmentItemId = data.itemId,
                    deltaFragment = 0,
                    adCount = 0,
                    adContent = "",
                    note = $"商城条目编号={data.shopId};价格={price};单次需求={requiredBefore};购买前碎片={ownedBefore};购买前缺口={deficitBefore};购买后碎片={ownedAfter};购买后缺口={deficitAfter};判定={verdict}"
                });
                if (!effective)
                {
                    AppendLog($"[Nurture] 检测到疑似冗余碎片购买: item={data.itemId}, shopId={data.shopId}, 缺口 {deficitBefore}->{deficitAfter}");
                }
                return true;
            }
        }
        catch { }
        return false;
    }

    private bool TryClaimAdDailyReward(int level, int segmentId)
    {
        if (!IsShopUnlockedForNurture()) return false;
        if (ShopMgr.Instance == null || ShopMgr.Instance.data == null || ShopMgr.Instance.vo == null) return false;
        if (GetNurtureAdRemaining(segmentId) <= 0) return false;

        try
        {
            int round = ShopMgr.Instance.GetCurrentRound();
            if (round <= 0) return false;
            var rewards = ShopMgr.Instance.GetRoundRewards(round);
            if (rewards == null || rewards.Count <= 0) return false;
            bool gotAnyRewardDef = false;
            for (int i = 0; i < rewards.Count; i++)
            {
                var reward = rewards[i];
                if (reward != null && reward.num > 0)
                {
                    gotAnyRewardDef = true;
                    break;
                }
            }
            if (!gotAnyRewardDef) return false;
            if (!ConsumeNurtureAd(segmentId, 1)) return false;

            var before = CaptureCoreResources();
            bool gotAny;
            string mode;
            if (TryClaimAdDailyRewardViaShopMgr(round, out gotAny))
            {
                mode = "反射调用路径";
            }
            else
            {
                gotAny = TryClaimAdDailyRewardFallback(round, rewards);
                mode = "回退路径";
            }
            if (!gotAny)
            {
                RefundNurtureAd(segmentId, 1);
                return false;
            }
            var after = CaptureCoreResources();
            RecordNurtureOperation(new NurtureOpRecord
            {
                timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                level = level,
                opType = "领取商城广告奖励",
                targetName = "",
                targetType = 0,
                deltaMoney = after.money - before.money,
                deltaDiamond = after.diamond - before.diamond,
                deltaScore = after.score - before.score,
                fragmentItemId = 0,
                deltaFragment = 0,
                adCount = 1,
                adContent = GetAdContentName(AdMgr.AdBizSlot.DailyReward),
                note = $"轮次={round};路径={mode}"
            });
            return true;
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 商城广告奖励领取失败: {e.Message}");
            return false;
        }
    }

    private bool TryBuyAdShopItem(int level, int segmentId)
    {
        if (!IsShopUnlockedForNurture()) return false;
        if (ShopMgr.Instance == null || ShopMgr.Instance.data == null) return false;
        if (GetNurtureAdRemaining(segmentId) <= 0) return false;

        try
        {
            var all = ShopMgr.Instance.GetAllShopItems();
            if (all == null) return false;
            foreach (var kv in all)
            {
                var data = kv.Value;
                if (data == null || data.shopRef == null) continue;
                if (data.shopRef.buyType != 2) continue;
                if (data.shopRef.buyLimit > 0 && data.buyCount >= data.shopRef.buyLimit) continue;
                if (!ConsumeNurtureAd(segmentId, 1)) return false;

                var before = CaptureCoreResources();
                bool granted;
                string mode;
                if (TryGrantAdShopItemViaShopMgr(data, out granted))
                {
                    mode = "反射调用路径";
                }
                else
                {
                    granted = TryGrantAdShopItemFallback(data);
                    mode = "回退路径";
                }
                if (!granted)
                {
                    RefundNurtureAd(segmentId, 1);
                    continue;
                }

                var after = CaptureCoreResources();
                RecordNurtureOperation(new NurtureOpRecord
                {
                    timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    level = level,
                    opType = "商城广告购买",
                    targetName = data.itemId.ToString(),
                    targetType = 0,
                    deltaMoney = after.money - before.money,
                    deltaDiamond = after.diamond - before.diamond,
                    deltaScore = after.score - before.score,
                    fragmentItemId = data.itemId,
                    deltaFragment = 0,
                    adCount = 1,
                    adContent = GetAdContentName(AdMgr.AdBizSlot.BuyItem),
                    note = $"商城条目编号={data.shopId};路径={mode}"
                });
                return true;
            }
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 商城广告购买失败: {e.Message}");
        }
        return false;
    }

    private static int GetCounter(Dictionary<int, int> dict, int key)
    {
        if (dict == null) return 0;
        if (!dict.TryGetValue(key, out var val)) return 0;
        return Mathf.Max(0, val);
    }

    private static void AddCounter(Dictionary<int, int> dict, int key, int delta)
    {
        if (dict == null || delta <= 0) return;
        int val = GetCounter(dict, key);
        dict[key] = val + delta;
    }

    private static void SubCounter(Dictionary<int, int> dict, int key, int delta)
    {
        if (dict == null || delta <= 0) return;
        int val = GetCounter(dict, key) - delta;
        if (val <= 0) dict.Remove(key);
        else dict[key] = val;
    }

    private int GetAdBudgetUsedBySegment(int segmentId)
    {
        return GetCounter(adBudgetUsedBySegment, segmentId);
    }

    private int GetAdBudgetUsedBySimDay(int simDay)
    {
        return GetCounter(adBudgetUsedBySimDay, simDay);
    }

    private int GetNurtureAdRemaining(int segmentId)
    {
        int remainSegment = int.MaxValue;
        int remainSimDay = int.MaxValue;

        int segCap = Mathf.Max(0, adBudgetMaxPerSegment);
        if (segCap > 0)
        {
            remainSegment = Mathf.Max(0, segCap - GetAdBudgetUsedBySegment(segmentId));
        }

        int dayCap = Mathf.Max(0, adBudgetMaxPerSimDay);
        if (dayCap > 0)
        {
            remainSimDay = Mathf.Max(0, dayCap - GetAdBudgetUsedBySimDay(currentSimDay));
        }

        int remain = remainSegment < remainSimDay ? remainSegment : remainSimDay;
        return remain == int.MaxValue ? int.MaxValue : Mathf.Max(0, remain);
    }

    private int ResolveBattleAdCapForCurrentContext(int segmentId)
    {
        int capByBattle = Mathf.Max(0, adBudgetMaxPerBattle);
        int effective = capByBattle > 0 ? capByBattle : int.MaxValue;
        int remainBudget = GetNurtureAdRemaining(segmentId);
        if (remainBudget != int.MaxValue)
        {
            effective = effective < remainBudget ? effective : remainBudget;
        }
        return effective == int.MaxValue ? -1 : Mathf.Max(0, effective);
    }

    private bool ConsumeNurtureAd(int segmentId, int count)
    {
        if (count <= 0) return true;
        int remaining = GetNurtureAdRemaining(segmentId);
        if (remaining != int.MaxValue && remaining < count) return false;
        AddCounter(adBudgetUsedBySegment, segmentId, count);
        AddCounter(adBudgetUsedBySimDay, currentSimDay, count);
        return true;
    }

    private void RefundNurtureAd(int segmentId, int count)
    {
        if (count <= 0) return;
        SubCounter(adBudgetUsedBySegment, segmentId, count);
        SubCounter(adBudgetUsedBySimDay, currentSimDay, count);
    }

    private void RegisterBattleAdBudgetUsage(int segmentId, int adCount)
    {
        int c = Mathf.Max(0, adCount);
        if (c <= 0) return;
        AddCounter(adBudgetUsedBySegment, segmentId, c);
        AddCounter(adBudgetUsedBySimDay, currentSimDay, c);
    }

    private int ComputeSimDayBattleThreshold(int totalGames)
    {
        int baseVal = Mathf.Max(1, simDayBaseBattlesThreshold);
        int step = Mathf.Max(1, simDayBattleThresholdGrowthEveryTotalGames);
        return baseVal + Mathf.Max(0, totalGames / step);
    }

    private void PushSimDayOutcomeSample(GMAutoFightRegression.RunOutcome outcome)
    {
        if (simDayRecentOutcomes.Count >= 8)
        {
            simDayRecentOutcomes.RemoveAt(0);
        }
        simDayRecentOutcomes.Add(outcome == GMAutoFightRegression.RunOutcome.Win ? 1 : 0);
    }

    private float ComputeSimDayRecentWinRate()
    {
        if (simDayRecentOutcomes == null || simDayRecentOutcomes.Count <= 0) return 0.5f;
        int win = 0;
        for (int i = 0; i < simDayRecentOutcomes.Count; i++)
        {
            if (simDayRecentOutcomes[i] > 0) win++;
        }
        return (float)win / Mathf.Max(1, simDayRecentOutcomes.Count);
    }

    private static float Sigmoid(float x)
    {
        if (x >= 8f) return 0.9997f;
        if (x <= -8f) return 0.0003f;
        return 1f / (1f + Mathf.Exp(-x));
    }

    private void OnBattleFinishedMaybeAdvanceSimDay(GMAutoFightRegression.RunReport report, BattleBehaviorRecord behaviorRecord, int level, int segmentId)
    {
        simulatedBattleCount++;
        playerTotalGamesRuntime = Mathf.Max(0, playerTotalGamesRuntime + 1);
        simDayBattleCount++;
        var outcome = report != null ? report.outcome : GMAutoFightRegression.RunOutcome.Unknown;
        bool isFail = outcome == GMAutoFightRegression.RunOutcome.Fail;
        bool isWin = outcome == GMAutoFightRegression.RunOutcome.Win;
        if (isFail)
        {
            simDayFailCount++;
        }
        simDayLossStreak = isFail ? simDayLossStreak + 1 : 0;
        PushSimDayOutcomeSample(outcome);

        int roundCount = report != null ? Mathf.Max(0, report.roundCount) : 0;
        int fightAdCount = report != null ? Mathf.Max(0, report.adTileUseCount) : 0;
        int nurtureAdCount = behaviorRecord != null ? Mathf.Max(0, behaviorRecord.nurtureAdUsedCount) : 0;
        int totalAdCount = fightAdCount + nurtureAdCount;
        float roundNorm = Mathf.Clamp01(roundCount / 18f);
        float adNorm = Mathf.Clamp01(totalAdCount / 4f);
        float totalGamesNorm = Mathf.Clamp01(playerTotalGamesRuntime / 600f);
        float lossStreakNorm = Mathf.Clamp01(simDayLossStreak / 5f);
        float recentWinRate = ComputeSimDayRecentWinRate();
        if (behaviorRecord != null)
        {
            behaviorRecord.simDayFatigueBefore = simDayFatigue;
            behaviorRecord.simDayRecentWinRate = recentWinRate;
            behaviorRecord.simDayLossStreak = simDayLossStreak;
        }
        float fatigueDelta =
            Mathf.Max(0f, simDayFatigueGainBase) +
            roundNorm * 0.07f +
            adNorm * Mathf.Max(0f, simDayFatigueGainOnAd) +
            (isFail ? Mathf.Max(0f, simDayFatigueGainOnFail) : 0f) +
            lossStreakNorm * 0.05f +
            totalGamesNorm * 0.03f -
            (isWin ? Mathf.Max(0f, simDayFatigueReliefOnWin) : 0f);
        simDayFatigue = Mathf.Clamp01(simDayFatigue + fatigueDelta);

        int maxBattleThreshold = ComputeSimDayBattleThreshold(playerTotalGamesRuntime);
        int minBattleBeforeProb = Mathf.Max(1, simDayMinBattlesBeforeProb);
        bool forceByMaxBattle = simDayBattleCount >= maxBattleThreshold;
        bool passMinGuard = simDayBattleCount >= minBattleBeforeProb;

        float decisionScore = simDayDecisionBias
            + simDayDecisionWeightFatigue * simDayFatigue
            + simDayDecisionWeightFrustration * behaviorState.frustration
            + simDayDecisionWeightLossStreak * lossStreakNorm
            - simDayDecisionWeightRecentWinRate * recentWinRate
            + totalGamesNorm * 0.35f;
        float pNextDay = Sigmoid(decisionScore);
        simDayLastDecisionScore = decisionScore;
        simDayLastNextDayProb = pNextDay;
        if (behaviorRecord != null)
        {
            behaviorRecord.simDayFatigueAfter = simDayFatigue;
            behaviorRecord.simDayDecisionScore = decisionScore;
            behaviorRecord.simDayNextDayProb = pNextDay;
        }

        bool randomHit = passMinGuard && UnityEngine.Random.value < pNextDay;
        if (!forceByMaxBattle && !randomHit)
        {
            if (behaviorRecord != null)
            {
                behaviorRecord.simDayTransitionTriggered = false;
                behaviorRecord.simDayTransitionReason = "未触发跨天";
            }
            AppendLog(
                $"[模拟日评估] 模拟日=第{currentSimDay}天 当日对局={simDayBattleCount}/{maxBattleThreshold} " +
                $"当日失败={simDayFailCount} 连败数={simDayLossStreak} " +
                $"疲劳值={simDayFatigue:F3} 决策分={decisionScore:F3} 跨天概率={pNextDay:F3} " +
                $"近期胜率={recentWinRate:F3}");
            return;
        }

        string reason;
        string triggerType;
        if (forceByMaxBattle)
        {
            reason = "最大对局护栏";
            triggerType = "硬触发";
        }
        else
        {
            reason = "疲劳概率命中";
            triggerType = "概率触发";
        }

        int fromDay = currentSimDay;
        var transition = new SimDayTransitionRecord
        {
            fromSimDay = fromDay,
            toSimDay = fromDay + 1,
            level = level,
            segmentId = segmentId,
            reason = reason,
            triggerType = triggerType,
            dayBattleCount = simDayBattleCount,
            dayFailCount = simDayFailCount,
            totalGamesAfterBattle = playerTotalGamesRuntime,
            timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            fatigue = simDayFatigue,
            decisionScore = decisionScore,
            nextDayProbability = pNextDay,
            lossStreak = simDayLossStreak,
            recentWinRate = recentWinRate,
            minBattleGuard = minBattleBeforeProb,
            maxBattleGuard = maxBattleThreshold
        };
        simDayTransitions.Add(transition);
        if (behaviorRecord != null)
        {
            behaviorRecord.simDayTransitionTriggered = true;
            behaviorRecord.simDayTransitionReason = $"{transition.triggerType}:{transition.reason}";
        }

        currentSimDay = Mathf.Max(1, currentSimDay + 1);
        simDayBattleCount = 0;
        simDayFailCount = 0;
        simDayLossStreak = 0;
        simDayFatigue = Mathf.Clamp01(simDayFatigue * 0.25f);
        simDayLastDecisionScore = decisionScore;
        simDayLastNextDayProb = pNextDay;

        SimulateNextDayByRefreshingShop(transition);

        AppendLog(
            $"[模拟日] 第{transition.fromSimDay}天->第{transition.toSimDay}天 触发类型={transition.triggerType} 触发原因={transition.reason} " +
            $"当日对局={transition.dayBattleCount} 当日失败={transition.dayFailCount} 疲劳值={transition.fatigue:F3} " +
            $"决策分={transition.decisionScore:F3} 跨天概率={transition.nextDayProbability:F3} 总局数={transition.totalGamesAfterBattle}");
    }

    private void SimulateNextDayByRefreshingShop(SimDayTransitionRecord transition)
    {
        if (!IsShopUnlockedForNurture()) return;
        if (ShopMgr.Instance == null || ShopMgr.Instance.data == null || ShopMgr.Instance.vo == null) return;
        try
        {
            DateTime nextDate = DateTime.Now.Date;
            if (DateTime.TryParse(ShopMgr.Instance.vo.LastRefreshDate, out var lastDate))
            {
                nextDate = lastDate.Date.AddDays(1);
            }
            string ds = nextDate.ToString("yyyy-MM-dd");
            ShopMgr.Instance.vo.LastRefreshDate = ds;
            ShopMgr.Instance.vo.DailyRewardDate = ds;
            ShopMgr.Instance.vo.DailyRewardCurrRound = 0;
            ShopMgr.Instance.RefreshAllShopItems();
            ShopMgr.Instance.RefreshAllDailyRewardItems();

            RecordNurtureOperation(new NurtureOpRecord
            {
                timeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                level = transition.level,
                opType = "模拟进入下一天",
                targetName = "",
                targetType = 0,
                deltaMoney = 0,
                deltaDiamond = 0,
                deltaScore = 0,
                fragmentItemId = 0,
                deltaFragment = 0,
                adCount = 0,
                adContent = "",
                note = $"第{transition.fromSimDay}天->第{transition.toSimDay}天;触发类型={transition.triggerType};触发原因={transition.reason};疲劳值={transition.fatigue:F3};决策分={transition.decisionScore:F3};跨天概率={transition.nextDayProbability:F3}"
            });
        }
        catch (Exception e)
        {
            AppendLog($"[模拟日] 模拟跨天刷新商城失败: {e.Message}");
        }
    }

    private static string GetAdContentName(AdMgr.AdBizSlot slot)
    {
        try { return AdMgr.ToAdSlotString(slot); } catch { return slot.ToString(); }
    }

    private static bool EnsureShopReflectionMembers()
    {
        if (s_shopReflectInitialized)
        {
            return s_shopGrantItemMethod != null && s_shopClaimRoundRewardsMethod != null && s_shopDailyRewardRefsByRoundField != null;
        }

        s_shopReflectInitialized = true;
        var t = typeof(ShopMgr);
        s_shopGrantItemMethod = t.GetMethod("GrantShopItem", BindingFlags.Instance | BindingFlags.NonPublic);
        s_shopClaimRoundRewardsMethod = t.GetMethod("ClaimRoundRewards", BindingFlags.Instance | BindingFlags.NonPublic);
        s_shopDailyRewardRefsByRoundField = t.GetField("dailyRewardRefsByRound", BindingFlags.Instance | BindingFlags.NonPublic);
        return s_shopGrantItemMethod != null && s_shopClaimRoundRewardsMethod != null && s_shopDailyRewardRefsByRoundField != null;
    }

    private bool TryClaimAdDailyRewardViaShopMgr(int round, out bool claimed)
    {
        claimed = false;
        if (ShopMgr.Instance == null) return false;
        if (!EnsureShopReflectionMembers()) return false;
        try
        {
            var byRound = s_shopDailyRewardRefsByRoundField.GetValue(ShopMgr.Instance) as Dictionary<int, List<DailyRewardRef>>;
            if (byRound == null || !byRound.TryGetValue(round, out var roundRefs) || roundRefs == null || roundRefs.Count <= 0)
            {
                return false;
            }
            object ret = s_shopClaimRoundRewardsMethod.Invoke(ShopMgr.Instance, new object[] { round, roundRefs });
            claimed = ret is bool b && b;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryClaimAdDailyRewardFallback(int round, List<DailyRewardItemData> rewards)
    {
        if (ShopMgr.Instance == null || ShopMgr.Instance.vo == null || rewards == null) return false;
        bool gotAny = false;
        for (int i = 0; i < rewards.Count; i++)
        {
            var reward = rewards[i];
            if (reward == null || reward.num <= 0) continue;
            PropMgr.Instance.OnChangeItemNumCollectGains(reward.itemId, reward.num);
            gotAny = true;
        }
        if (!gotAny) return false;
        ShopMgr.Instance.vo.DailyRewardCurrRound = round + 1;
        return true;
    }

    private bool TryGrantAdShopItemViaShopMgr(ShopItemData data, out bool granted)
    {
        granted = false;
        if (ShopMgr.Instance == null || data == null) return false;
        if (!EnsureShopReflectionMembers()) return false;
        try
        {
            object ret = s_shopGrantItemMethod.Invoke(ShopMgr.Instance, new object[] { data });
            granted = ret is bool b && b;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryGrantAdShopItemFallback(ShopItemData data)
    {
        if (data == null) return false;
        if (data.itemId > 0 && data.num > 0)
        {
            PropMgr.Instance.OnChangeItemNumCollectGains(data.itemId, data.num);
        }
        data.buyCount++;
        return true;
    }

    private bool IsShopUnlockedForNurture()
    {
        return GetCurrentMaxLevelSafe() >= NurtureShopUnlockNeedLevel;
    }

    private static int GetCurrentMaxLevelSafe()
    {
        try
        {
            if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
            {
                return Mathf.Max(0, LevelMgr.Instance.data.levelRef.level);
            }
        }
        catch { }
        return 0;
    }

    private static int GetCurrentMoneySafe()
    {
        try
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
            {
                return Mathf.Max(0, PlayerMgr.Instance.vo.Money);
            }
        }
        catch { }
        return 0;
    }

    private int ResolveNurtureMoneySpendCap(int battleStartMoney, float budgetScale)
    {
        float ratio = Mathf.Clamp01(nurtureMaxGoldSpendRatioPerBattle);
        if (ratio <= 0f) return -1;
        float scale = Mathf.Clamp01(budgetScale);
        return Mathf.Max(0, Mathf.FloorToInt(Mathf.Max(0, battleStartMoney) * ratio * scale));
    }

    private bool CanSpendNurtureMoney(int cost, int battleStartMoney, int battleSpendCap, int dynamicReserve)
    {
        if (cost <= 0) return true;
        int currMoney = GetCurrentMoneySafe();
        if (currMoney < cost) return false;

        int reserve = Mathf.Max(0, dynamicReserve);
        int afterMoney = currMoney - cost;
        if (afterMoney < reserve) return false;

        if (battleSpendCap >= 0)
        {
            int spent = Mathf.Max(0, battleStartMoney - currMoney);
            if (spent + cost > battleSpendCap) return false;
        }
        return true;
    }

    private int ResolveFragmentSpendCap(int battleStartMoney, int battleSpendCap, int dynamicReserve)
    {
        float ratio = Mathf.Clamp01(nurtureFragmentSpendRatio);
        if (ratio <= 0f) return 0;
        int totalCap = battleSpendCap;
        if (totalCap < 0)
        {
            totalCap = Mathf.Max(0, battleStartMoney - Mathf.Max(0, dynamicReserve));
        }
        return Mathf.Max(0, Mathf.FloorToInt(totalCap * ratio));
    }

    private int ResolveDynamicGoldReserve()
    {
        int baseReserve = Mathf.Max(0, nurtureMinGoldReserve);
        int nextUpgradeCost = GetCheapestPendingUpgradeMoneyCost();
        int reserveByUpgrade = Mathf.CeilToInt(Mathf.Max(0, nextUpgradeCost) * Mathf.Max(0f, nurtureReserveByNextUpgradeFactor));
        int avgBattleGain = ComputeRecentAverageBattleMoneyGain(Mathf.Max(1, nurtureRecentBattleGainWindow));
        int reserveByIncome = Mathf.CeilToInt(Mathf.Max(0, avgBattleGain) * Mathf.Max(0f, nurtureReserveByRecentBattleGainDays));
        return Mathf.Max(baseReserve, Mathf.Max(reserveByUpgrade, reserveByIncome));
    }

    private float ResolveStopLossBudgetScale()
    {
        int window = Mathf.Max(1, nurtureStopLossWindow);
        if (battleBehaviorRecords == null || battleBehaviorRecords.Count <= 0) return 1f;
        int count = 0;
        int netSum = 0;
        int negativeCount = 0;
        for (int i = battleBehaviorRecords.Count - 1; i >= 0 && count < window; i--)
        {
            var r = battleBehaviorRecords[i];
            if (r == null) continue;
            int net = r.battleMoneyDelta + r.nurtureMoneyDelta;
            netSum += net;
            if (net < 0) negativeCount++;
            count++;
        }
        if (count <= 0) return 1f;
        if (netSum >= 0) return 1f;
        if (negativeCount < Mathf.Max(1, window - 1)) return 1f;
        return Mathf.Clamp(nurtureStopLossBudgetScale, 0.1f, 1f);
    }

    private int ComputeRecentAverageBattleMoneyGain(int window)
    {
        if (window <= 0 || battleBehaviorRecords == null || battleBehaviorRecords.Count <= 0) return 0;
        int count = 0;
        int sum = 0;
        for (int i = battleBehaviorRecords.Count - 1; i >= 0 && count < window; i--)
        {
            var r = battleBehaviorRecords[i];
            if (r == null) continue;
            sum += Mathf.Max(0, r.battleMoneyDelta);
            count++;
        }
        if (count <= 0) return 0;
        return Mathf.Max(0, Mathf.FloorToInt((float)sum / count));
    }

    private int GetCheapestPendingUpgradeMoneyCost()
    {
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return 0;
        int best = int.MaxValue;
        foreach (var item in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (item == null || item.nextRef == null) continue;
            if (!item.IsCanUpgradeByFragment()) continue;
            int cost = Mathf.Max(0, item.coinNum);
            if (cost <= 0) continue;
            if (cost < best) best = cost;
        }
        return best == int.MaxValue ? 0 : best;
    }

    private bool CanFragmentPurchaseLeadToImmediateProgress(int fragmentItemId, int gainNum, int battleStartMoney, int battleSpendCap, int dynamicReserve)
    {
        if (fragmentItemId <= 0 || gainNum <= 0) return false;
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return false;
        int owned = GetItemCountSafe(fragmentItemId);
        int afterOwned = owned + gainNum;
        foreach (var item in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (item == null || item.nextRef == null) continue;
            if (item.itemId != fragmentItemId) continue;
            int need = Mathf.Max(0, item.fragmentNum);
            if (need <= 0) continue;
            if (afterOwned < need) continue;
            int moneyCost = Mathf.Max(0, item.coinNum);
            if (CanSpendNurtureMoney(moneyCost, battleStartMoney, battleSpendCap, dynamicReserve))
            {
                return true;
            }
        }
        return false;
    }

    private bool HasMoneyShortageForAnyUpgradeable()
    {
        if (PlayerMgr.Instance == null) return false;
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return false;
        foreach (var item in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (item == null) continue;
            if (item.nextRef == null) continue;
            if (!item.IsCanUpgradeByFragment()) continue;
            if (!PlayerMgr.Instance.HasMoney(item.coinNum, false)) return true;
        }
        return false;
    }

    private bool TryGetFragmentDeficit(int fragmentItemId, out int required, out int owned, out int deficit)
    {
        required = 0;
        owned = GetItemCountSafe(fragmentItemId);
        deficit = 0;
        if (fragmentItemId <= 0) return false;
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return false;

        foreach (var item in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (item == null) continue;
            if (item.nextRef == null) continue;
            if (item.itemId != fragmentItemId) continue;
            int need = Mathf.Max(0, item.fragmentNum);
            if (need <= 0) continue;
            int gap = Mathf.Max(0, need - owned);
            if (gap <= 0) continue;
            if (gap > deficit)
            {
                deficit = gap;
                required = need;
            }
        }
        return deficit > 0;
    }

    private static int GetItemCountSafe(int itemId)
    {
        if (itemId <= 0) return 0;
        if (PropMgr.Instance == null) return 0;
        try
        {
            return Mathf.Max(0, PropMgr.Instance.GetItemNum(itemId));
        }
        catch
        {
            return 0;
        }
    }

    private void RegisterFragmentGoldBuyResult(bool effective, bool moneyShortBeforeBuy)
    {
        fragmentGoldBuyCount++;
        if (effective) fragmentGoldBuyEffectiveCount++;
        else fragmentGoldBuyRedundantCount++;
        if (moneyShortBeforeBuy) fragmentGoldBuyWhenMoneyShortCount++;
    }

    private static int GrantAdGold()
    {
        int gain = CalculateGoldAdRewardByMainRule();
        if (gain <= 0) return 0;
        try { PlayerMgr.Instance.UpdataMoney(gain); } catch { return 0; }
        return gain;
    }

    private static int CalculateGoldAdRewardByMainRule()
    {
        int param1 = 0;
        int param2 = 0;
        try
        {
            if (PlayerMgr.Instance != null)
            {
                param1 = PlayerMgr.Instance.GetGlobalVal(1000021);
                param2 = PlayerMgr.Instance.GetGlobalVal(1000022);
            }
        }
        catch
        {
            param1 = 0;
            param2 = 0;
        }

        int totalCardLevel = 0;
        try
        {
            if (SoliderMgr.Instance != null && SoliderMgr.Instance.data != null && SoliderMgr.Instance.data.itemDatas != null)
            {
                foreach (var itemData in SoliderMgr.Instance.data.itemDatas.Values)
                {
                    if (itemData != null && itemData.currRef != null) totalCardLevel += itemData.currRef.level;
                }
            }
        }
        catch
        {
            totalCardLevel = 0;
        }

        float multiplier = 1f + (param2 / 10000f) * totalCardLevel;
        int gain = Mathf.FloorToInt(param1 * multiplier);
        return Mathf.Max(1, gain);
    }

    private void RecordNurtureOperation(NurtureOpRecord op)
    {
        nurtureOps.Add(op);
        if (op.adCount > 0)
        {
            nurtureAdCount += op.adCount;
            AddCounter(nurtureAdUsedBySimDay, currentSimDay, op.adCount);
            string key = string.IsNullOrEmpty(op.adContent) ? "未知广告" : op.adContent;
            if (nurtureAdContentCounts.ContainsKey(key)) nurtureAdContentCounts[key] += op.adCount;
            else nurtureAdContentCounts[key] = op.adCount;
        }
    }

    private static CoreResSnapshot CaptureCoreResources()
    {
        CoreResSnapshot s = new CoreResSnapshot();
        try
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
            {
                s.money = PlayerMgr.Instance.vo.Money;
                s.score = PlayerMgr.Instance.vo.Score;
                s.diamond = PlayerMgr.Instance.vo.Diamond;
            }
        }
        catch { }
        return s;
    }

    private void OpenLatestReport()
    {
        if (string.IsNullOrEmpty(lastReportPath))
        {
            AppendLog("[Regression] 尚无最新报告路径。");
            return;
        }
        if (!File.Exists(lastReportPath))
        {
            AppendLog($"[Regression] 最新报告不存在：{lastReportPath}");
            return;
        }
        try
        {
            EditorUtility.RevealInFinder(lastReportPath);
        }
        catch (Exception e)
        {
            AppendLog($"[Regression] 打开最新报告失败: {e.Message}");
        }
    }

    private void ClearLog()
    {
        logText = "";
        logScroll = Vector2.zero;
        try { GUI.FocusControl(null); } catch { }
        try { Repaint(); } catch { }
    }

    private IEnumerator WaitForCurrentLevelReady(float timeoutSeconds)
    {
        float t0 = Time.realtimeSinceStartup;
        float nextLogAt = t0 + 1f;
        while (Time.realtimeSinceStartup - t0 < timeoutSeconds)
        {
            if (!running) yield break;
            if (GetCurrentLevel() > 0) yield break;

            if (Time.realtimeSinceStartup >= nextLogAt)
            {
                nextLogAt = Time.realtimeSinceStartup + 1f;
                AppendLog("[Regression] 等待关卡数据就绪...");
            }
            yield return null;
        }
    }

    private void LoadPrefs()
    {
        maxBattleSeconds = Mathf.Max(30f, EditorPrefs.GetFloat(PrefPrefix + "maxBattleSeconds", maxBattleSeconds));
        betweenBattleDelay = Mathf.Max(0f, EditorPrefs.GetFloat(PrefPrefix + "betweenBattleDelay", betweenBattleDelay));
        if (EditorPrefs.HasKey(PrefPrefix + "battleSpeed"))
        {
            battleSpeed = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "battleSpeed", battleSpeed), 1f, 10f);
        }
        else
        {
            // 兼容旧字段：自动2倍速(bool) -> 自动战斗倍速(float)
            bool oldForce2x = EditorPrefs.GetBool(PrefPrefix + "force2x", true);
            battleSpeed = oldForce2x ? 2f : 1f;
            battleSpeed = Mathf.Clamp(battleSpeed, 1f, 10f);
        }
        moveToBuffTile = EditorPrefs.GetBool(PrefPrefix + "moveToBuffTile", moveToBuffTile);
        maxSegmentIdInput = EditorPrefs.GetString(PrefPrefix + "maxSegmentIdInput", maxSegmentIdInput);
        if (EditorPrefs.HasKey(PrefPrefix + "adBudget.maxPerSegment"))
        {
            adBudgetMaxPerSegment = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "adBudget.maxPerSegment", adBudgetMaxPerSegment));
        }
        else
        {
            // 兼容旧字段：每关广告上限迁移为每段位广告上限。
            adBudgetMaxPerSegment = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "nurture.maxAdsPerLevel", adBudgetMaxPerSegment));
        }
        adBudgetMaxPerSimDay = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "adBudget.maxPerSimDay", adBudgetMaxPerSimDay));
        adBudgetMaxPerBattle = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "adBudget.maxPerBattle", adBudgetMaxPerBattle));
        nurtureEnableAdGold = EditorPrefs.GetBool(PrefPrefix + "nurture.enableAdGold", nurtureEnableAdGold);
        nurtureEnableAdDailyReward = EditorPrefs.GetBool(PrefPrefix + "nurture.enableAdDailyReward", nurtureEnableAdDailyReward);
        nurtureEnableAdShopBuy = EditorPrefs.GetBool(PrefPrefix + "nurture.enableAdShopBuy", nurtureEnableAdShopBuy);
        nurtureForceRefreshShopPerLevel = EditorPrefs.GetBool(PrefPrefix + "nurture.forceRefreshShopPerLevel", nurtureForceRefreshShopPerLevel);
        nurtureMinGoldReserve = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "nurture.minGoldReserve", nurtureMinGoldReserve));
        nurtureMaxGoldSpendRatioPerBattle = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "nurture.maxGoldSpendRatioPerBattle", nurtureMaxGoldSpendRatioPerBattle));
        nurtureReserveByNextUpgradeFactor = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "nurture.reserveByNextUpgradeFactor", nurtureReserveByNextUpgradeFactor), 0f, 3f);
        nurtureReserveByRecentBattleGainDays = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "nurture.reserveByRecentBattleGainDays", nurtureReserveByRecentBattleGainDays), 0f, 3f);
        nurtureRecentBattleGainWindow = Mathf.Max(1, EditorPrefs.GetInt(PrefPrefix + "nurture.recentBattleGainWindow", nurtureRecentBattleGainWindow));
        nurtureFragmentSpendRatio = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "nurture.fragmentSpendRatio", nurtureFragmentSpendRatio));
        nurtureStopLossWindow = Mathf.Max(1, EditorPrefs.GetInt(PrefPrefix + "nurture.stopLossWindow", nurtureStopLossWindow));
        nurtureStopLossBudgetScale = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "nurture.stopLossBudgetScale", nurtureStopLossBudgetScale));
        levelCurveEvalMode = EditorPrefs.GetBool(PrefPrefix + "curveEval.enable", levelCurveEvalMode);
        levelCurveEvalDisableNurtureAds = EditorPrefs.GetBool(PrefPrefix + "curveEval.disableNurtureAds", levelCurveEvalDisableNurtureAds);
        levelCurveEvalNurtureAdProb = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "curveEval.nurtureAdProb", levelCurveEvalNurtureAdProb));
        dynamicBehaviorEnable = EditorPrefs.GetBool(PrefPrefix + "dynamic.enable", dynamicBehaviorEnable);
        dynamicStrategyLearningEnable = EditorPrefs.GetBool(PrefPrefix + "dynamic.strategyLearning", dynamicStrategyLearningEnable);
        dynamicSkillInitial = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "dynamic.skillInitial", dynamicSkillInitial));
        dynamicFightAdThresholdInitial = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "dynamic.fightThresholdInitial", dynamicFightAdThresholdInitial));
        dynamicNurtureAdThresholdInitial = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "dynamic.nurtureThresholdInitial", dynamicNurtureAdThresholdInitial));
        dynamicExploreRateStart = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "dynamic.exploreRateStart", dynamicExploreRateStart));
        dynamicExploreRateEnd = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "dynamic.exploreRateEnd", dynamicExploreRateEnd));
        dynamicSkillGainOnWin = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.skillGainOnWin", dynamicSkillGainOnWin), 0f, 0.2f);
        dynamicSkillDecayOnFail = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.skillDecayOnFail", dynamicSkillDecayOnFail), 0f, 0.2f);
        dynamicFrustrationGainOnFail = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.frustrationGainOnFail", dynamicFrustrationGainOnFail), 0f, 0.4f);
        dynamicFrustrationDecayOnWin = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.frustrationDecayOnWin", dynamicFrustrationDecayOnWin), 0f, 0.4f);
        dynamicFightFatigueGainPerAd = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.fightFatigueGainPerAd", dynamicFightFatigueGainPerAd), 0f, 0.5f);
        dynamicNurtureFatigueGainPerAd = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.nurtureFatigueGainPerAd", dynamicNurtureFatigueGainPerAd), 0f, 0.5f);
        dynamicFatigueDecayPerBattle = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "dynamic.fatigueDecayPerBattle", dynamicFatigueDecayPerBattle), 0f, 0.5f);
        simDayMinBattlesBeforeProb = Mathf.Max(1, EditorPrefs.GetInt(PrefPrefix + "simDay.minBattlesBeforeProb", simDayMinBattlesBeforeProb));
        simDayBaseBattlesThreshold = Mathf.Max(1, EditorPrefs.GetInt(PrefPrefix + "simDay.baseBattlesThreshold", simDayBaseBattlesThreshold));
        simDayBattleThresholdGrowthEveryTotalGames = Mathf.Max(1, EditorPrefs.GetInt(PrefPrefix + "simDay.battlesGrowthEveryTotalGames", simDayBattleThresholdGrowthEveryTotalGames));
        simDayFatigueGainBase = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.fatigueGainBase", simDayFatigueGainBase), 0f, 0.3f);
        simDayFatigueGainOnFail = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.fatigueGainOnFail", simDayFatigueGainOnFail), 0f, 0.5f);
        simDayFatigueGainOnAd = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.fatigueGainOnAd", simDayFatigueGainOnAd), 0f, 0.5f);
        simDayFatigueReliefOnWin = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.fatigueReliefOnWin", simDayFatigueReliefOnWin), 0f, 0.5f);
        simDayDecisionBias = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.decisionBias", simDayDecisionBias), -3f, 1f);
        simDayDecisionWeightFatigue = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.decisionWeightFatigue", simDayDecisionWeightFatigue), 0f, 4f);
        simDayDecisionWeightFrustration = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.decisionWeightFrustration", simDayDecisionWeightFrustration), 0f, 3f);
        simDayDecisionWeightLossStreak = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.decisionWeightLossStreak", simDayDecisionWeightLossStreak), 0f, 3f);
        simDayDecisionWeightRecentWinRate = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "simDay.decisionWeightRecentWinRate", simDayDecisionWeightRecentWinRate), 0f, 3f);
        playerTotalGamesBase = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "simDay.playerTotalGamesBase", playerTotalGamesBase));
        simDayAdvanceRefreshShop = EditorPrefs.GetBool(PrefPrefix + "simDay.advanceRefreshShop", simDayAdvanceRefreshShop);

        var ai = regressionSettings.allyArrange;
        ai.enable = EditorPrefs.GetBool(PrefPrefix + "ally.enable", ai.enable);
        ai.weightCounter = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "ally.weightCounter", ai.weightCounter));
        ai.weightStats = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "ally.weightStats", ai.weightStats));
        ai.formationFront = EditorPrefs.GetFloat(PrefPrefix + "ally.formationFront", ai.formationFront);
        ai.formationMiddle = EditorPrefs.GetFloat(PrefPrefix + "ally.formationMiddle", ai.formationMiddle);
        ai.formationBack = EditorPrefs.GetFloat(PrefPrefix + "ally.formationBack", ai.formationBack);
        ai.heroValueMultiplier = Mathf.Clamp(EditorPrefs.GetFloat(PrefPrefix + "ally.heroValueMultiplier", ai.heroValueMultiplier), 0f, 5f);
        ai.tieJitterPermille = Mathf.Max(0, EditorPrefs.GetInt(PrefPrefix + "ally.tieJitterPermille", ai.tieJitterPermille));

        var ad = regressionSettings.adTilePolicy;
        ad.enable = EditorPrefs.GetBool(PrefPrefix + "ad.enable", ad.enable);
        ad.hpThresholdPct = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "ad.hpThresholdPct", ad.hpThresholdPct));
        ad.adUseProbWhenLowHp = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "ad.lowHpProb", ad.adUseProbWhenLowHp));
        ad.adUseProbWhenHighHp = Mathf.Clamp01(EditorPrefs.GetFloat(PrefPrefix + "ad.highHpProb", ad.adUseProbWhenHighHp));
    }

    private void SavePrefs()
    {
        bool persistNurtureEnableAdGold = nurtureEnableAdGold;
        bool persistNurtureEnableAdDailyReward = nurtureEnableAdDailyReward;
        bool persistNurtureEnableAdShopBuy = nurtureEnableAdShopBuy;
        bool persistDynamicBehaviorEnable = dynamicBehaviorEnable;
        bool persistDynamicStrategyLearningEnable = dynamicStrategyLearningEnable;
        if ((running || pendingStart) && hasRunBaselineRuntimeSwitches)
        {
            persistNurtureEnableAdGold = runBaselineNurtureEnableAdGold;
            persistNurtureEnableAdDailyReward = runBaselineNurtureEnableAdDailyReward;
            persistNurtureEnableAdShopBuy = runBaselineNurtureEnableAdShopBuy;
            persistDynamicBehaviorEnable = runBaselineDynamicBehaviorEnable;
            persistDynamicStrategyLearningEnable = runBaselineDynamicStrategyLearningEnable;
        }

        EditorPrefs.SetFloat(PrefPrefix + "maxBattleSeconds", Mathf.Max(30f, maxBattleSeconds));
        EditorPrefs.SetFloat(PrefPrefix + "betweenBattleDelay", Mathf.Max(0f, betweenBattleDelay));
        EditorPrefs.SetFloat(PrefPrefix + "battleSpeed", Mathf.Clamp(battleSpeed, 1f, 10f));
        EditorPrefs.SetBool(PrefPrefix + "moveToBuffTile", moveToBuffTile);
        EditorPrefs.SetString(PrefPrefix + "maxSegmentIdInput", maxSegmentIdInput ?? "");
        EditorPrefs.SetInt(PrefPrefix + "adBudget.maxPerSegment", Mathf.Max(0, adBudgetMaxPerSegment));
        EditorPrefs.SetInt(PrefPrefix + "adBudget.maxPerSimDay", Mathf.Max(0, adBudgetMaxPerSimDay));
        EditorPrefs.SetInt(PrefPrefix + "adBudget.maxPerBattle", Mathf.Max(0, adBudgetMaxPerBattle));
        EditorPrefs.SetBool(PrefPrefix + "nurture.enableAdGold", persistNurtureEnableAdGold);
        EditorPrefs.SetBool(PrefPrefix + "nurture.enableAdDailyReward", persistNurtureEnableAdDailyReward);
        EditorPrefs.SetBool(PrefPrefix + "nurture.enableAdShopBuy", persistNurtureEnableAdShopBuy);
        EditorPrefs.SetBool(PrefPrefix + "nurture.forceRefreshShopPerLevel", nurtureForceRefreshShopPerLevel);
        EditorPrefs.SetInt(PrefPrefix + "nurture.minGoldReserve", Mathf.Max(0, nurtureMinGoldReserve));
        EditorPrefs.SetFloat(PrefPrefix + "nurture.maxGoldSpendRatioPerBattle", Mathf.Clamp01(nurtureMaxGoldSpendRatioPerBattle));
        EditorPrefs.SetFloat(PrefPrefix + "nurture.reserveByNextUpgradeFactor", Mathf.Clamp(nurtureReserveByNextUpgradeFactor, 0f, 3f));
        EditorPrefs.SetFloat(PrefPrefix + "nurture.reserveByRecentBattleGainDays", Mathf.Clamp(nurtureReserveByRecentBattleGainDays, 0f, 3f));
        EditorPrefs.SetInt(PrefPrefix + "nurture.recentBattleGainWindow", Mathf.Max(1, nurtureRecentBattleGainWindow));
        EditorPrefs.SetFloat(PrefPrefix + "nurture.fragmentSpendRatio", Mathf.Clamp01(nurtureFragmentSpendRatio));
        EditorPrefs.SetInt(PrefPrefix + "nurture.stopLossWindow", Mathf.Max(1, nurtureStopLossWindow));
        EditorPrefs.SetFloat(PrefPrefix + "nurture.stopLossBudgetScale", Mathf.Clamp01(nurtureStopLossBudgetScale));
        EditorPrefs.SetBool(PrefPrefix + "curveEval.enable", levelCurveEvalMode);
        EditorPrefs.SetBool(PrefPrefix + "curveEval.disableNurtureAds", levelCurveEvalDisableNurtureAds);
        EditorPrefs.SetFloat(PrefPrefix + "curveEval.nurtureAdProb", Mathf.Clamp01(levelCurveEvalNurtureAdProb));
        EditorPrefs.SetBool(PrefPrefix + "dynamic.enable", persistDynamicBehaviorEnable);
        EditorPrefs.SetBool(PrefPrefix + "dynamic.strategyLearning", persistDynamicStrategyLearningEnable);
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.skillInitial", Mathf.Clamp01(dynamicSkillInitial));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.fightThresholdInitial", Mathf.Clamp01(dynamicFightAdThresholdInitial));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.nurtureThresholdInitial", Mathf.Clamp01(dynamicNurtureAdThresholdInitial));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.exploreRateStart", Mathf.Clamp01(dynamicExploreRateStart));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.exploreRateEnd", Mathf.Clamp01(dynamicExploreRateEnd));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.skillGainOnWin", Mathf.Clamp(dynamicSkillGainOnWin, 0f, 0.2f));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.skillDecayOnFail", Mathf.Clamp(dynamicSkillDecayOnFail, 0f, 0.2f));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.frustrationGainOnFail", Mathf.Clamp(dynamicFrustrationGainOnFail, 0f, 0.4f));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.frustrationDecayOnWin", Mathf.Clamp(dynamicFrustrationDecayOnWin, 0f, 0.4f));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.fightFatigueGainPerAd", Mathf.Clamp(dynamicFightFatigueGainPerAd, 0f, 0.5f));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.nurtureFatigueGainPerAd", Mathf.Clamp(dynamicNurtureFatigueGainPerAd, 0f, 0.5f));
        EditorPrefs.SetFloat(PrefPrefix + "dynamic.fatigueDecayPerBattle", Mathf.Clamp(dynamicFatigueDecayPerBattle, 0f, 0.5f));
        EditorPrefs.SetInt(PrefPrefix + "simDay.minBattlesBeforeProb", Mathf.Max(1, simDayMinBattlesBeforeProb));
        EditorPrefs.SetInt(PrefPrefix + "simDay.baseBattlesThreshold", Mathf.Max(1, simDayBaseBattlesThreshold));
        EditorPrefs.SetInt(PrefPrefix + "simDay.battlesGrowthEveryTotalGames", Mathf.Max(1, simDayBattleThresholdGrowthEveryTotalGames));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.fatigueGainBase", Mathf.Clamp(simDayFatigueGainBase, 0f, 0.3f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.fatigueGainOnFail", Mathf.Clamp(simDayFatigueGainOnFail, 0f, 0.5f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.fatigueGainOnAd", Mathf.Clamp(simDayFatigueGainOnAd, 0f, 0.5f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.fatigueReliefOnWin", Mathf.Clamp(simDayFatigueReliefOnWin, 0f, 0.5f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.decisionBias", Mathf.Clamp(simDayDecisionBias, -3f, 1f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.decisionWeightFatigue", Mathf.Clamp(simDayDecisionWeightFatigue, 0f, 4f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.decisionWeightFrustration", Mathf.Clamp(simDayDecisionWeightFrustration, 0f, 3f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.decisionWeightLossStreak", Mathf.Clamp(simDayDecisionWeightLossStreak, 0f, 3f));
        EditorPrefs.SetFloat(PrefPrefix + "simDay.decisionWeightRecentWinRate", Mathf.Clamp(simDayDecisionWeightRecentWinRate, 0f, 3f));
        EditorPrefs.SetInt(PrefPrefix + "simDay.playerTotalGamesBase", Mathf.Max(0, playerTotalGamesBase));
        EditorPrefs.SetBool(PrefPrefix + "simDay.advanceRefreshShop", simDayAdvanceRefreshShop);

        var ai = regressionSettings.allyArrange;
        EditorPrefs.SetBool(PrefPrefix + "ally.enable", ai.enable);
        EditorPrefs.SetFloat(PrefPrefix + "ally.weightCounter", ai.weightCounter);
        EditorPrefs.SetFloat(PrefPrefix + "ally.weightStats", ai.weightStats);
        EditorPrefs.SetFloat(PrefPrefix + "ally.formationFront", ai.formationFront);
        EditorPrefs.SetFloat(PrefPrefix + "ally.formationMiddle", ai.formationMiddle);
        EditorPrefs.SetFloat(PrefPrefix + "ally.formationBack", ai.formationBack);
        EditorPrefs.SetFloat(PrefPrefix + "ally.heroValueMultiplier", Mathf.Clamp(ai.heroValueMultiplier, 0f, 5f));
        EditorPrefs.SetInt(PrefPrefix + "ally.tieJitterPermille", ai.tieJitterPermille);

        var ad = regressionSettings.adTilePolicy;
        EditorPrefs.SetBool(PrefPrefix + "ad.enable", ad.enable);
        EditorPrefs.SetFloat(PrefPrefix + "ad.hpThresholdPct", ad.hpThresholdPct);
        EditorPrefs.SetFloat(PrefPrefix + "ad.lowHpProb", ad.adUseProbWhenLowHp);
        EditorPrefs.SetFloat(PrefPrefix + "ad.highHpProb", ad.adUseProbWhenHighHp);
    }

    private static string CsvEsc(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.IndexOf('"') >= 0) s = s.Replace("\"", "\"\"");
        if (s.IndexOf(',') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
        {
            return "\"" + s + "\"";
        }
        return s;
    }

    private void AppendAttributionHints(StringBuilder sb)
    {
        if (sb == null) return;
        sb.AppendLine("归因提示");
        sb.AppendLine("主题,说明");
        sb.AppendLine($"运行模式语义,{CsvEsc(runCurveEvalMode ? "关卡曲线评估模式（固定行为，不做在线学习）" : "动态学习模式（行为会随胜负与资源状态变化）")}");
        sb.AppendLine($"策略是否固定,{(runCurveEvalMode ? "是" : "否")}");

        string convergenceHint;
        if (runCurveEvalMode)
            convergenceHint = "否；评估模式的策略分布用于稳定采样，不用于学习收敛判断";
        else if (!dynamicStrategyLearningEnable)
            convergenceHint = "否；策略学习已关闭，策略占比仅反映采样频次";
        else
            convergenceHint = "是；可结合探索率、胜率和阈值变化评估学习收敛";
        sb.AppendLine($"策略统计可用于学习收敛判断,{CsvEsc(convergenceHint)}");
        sb.AppendLine("疲劳公式说明,疲劳后=Clamp01(疲劳前 + 基础增量 + 失败增量 + 广告增量 - 胜利恢复)");
        sb.AppendLine($"胜利疲劳恢复方向,{CsvEsc($"减法项（当前参数={simDayFatigueReliefOnWin:F4}）")}");
        sb.AppendLine($"本轮结论可解释性提示,{CsvEsc(BuildInterpretabilityHint())}");
        sb.AppendLine();
    }

    private string BuildInterpretabilityHint()
    {
        if (runCurveEvalMode)
        {
            return "当前为关卡曲线评估模式：策略分布是固定行为采样结果，不代表学习失败；优先关注通过率、卡关指数与资源消耗。";
        }
        if (!dynamicBehaviorEnable)
        {
            return "动态学习已关闭：阈值与行为不会在线调整，结论应聚焦关卡结果与资源路径。";
        }
        if (!dynamicStrategyLearningEnable)
        {
            return "动态行为开启但策略学习关闭：阈值会变化，策略占比不用于收敛结论。";
        }
        return "动态学习已开启：可联动策略统计、探索率和阈值变化判断是否收敛。";
    }

    private static string ToOutcomeText(GMAutoFightRegression.RunOutcome outcome)
    {
        switch (outcome)
        {
            case GMAutoFightRegression.RunOutcome.Win: return "胜利";
            case GMAutoFightRegression.RunOutcome.Fail: return "失败";
            default: return "未知";
        }
    }

    private enum NurtureAdActionType
    {
        DailyReward = 0,
        ShopAdBuy = 1,
        Gold = 2,
    }

    private class StrategyProfile
    {
        public string id;
        public string name;
        public bool allyAiEnable;
        public float weightCounter;
        public float weightStats;
        public float formationFront;
        public float formationMiddle;
        public float formationBack;
        public float heroValueMultiplier;
        public int tieJitterPermille;
        public bool adPolicyEnable;
        public float adHpThresholdPct;
        public float adLowHpProb;
        public float adHighHpProb;
        public float adIntentBiasFight;
        public float adIntentBiasNurture;
    }

    private class StrategyStat
    {
        public int picks;
        public int explorePicks;
        public int winCount;
        public int failCount;
        public float avgReward;
    }

    private struct BehaviorRuntimeState
    {
        public float skill;
        public float frustration;
        public float fatigueFightAd;
        public float fatigueNurtureAd;
        public float fightAdThreshold;
        public float nurtureAdThreshold;
    }

    private class BattleBehaviorRecord
    {
        public int battleIndex;
        public int level;
        public int segmentId;
        public int simDay;
        public string strategyId;
        public string strategyName;
        public bool strategyExplore;
        public float explorationRate;

        public float skillBefore;
        public float frustrationBefore;
        public float fightAdThresholdBefore;
        public float nurtureAdThresholdBefore;
        public float profileNurtureBias;
        public float profileFightBias;

        public float fightAdIntent;
        public bool fightAdAccepted;
        public float appliedAdHpThreshold;
        public float appliedAdLowHpProb;
        public float appliedAdHighHpProb;

        public int fightAdUsedCount;
        public int nurtureAdUsedCount;
        public int nurtureAdAttemptCount;
        public int nurtureAdAcceptedCount;
        public int nurtureAdSuccessCount;
        public float nurtureAdDecisionScoreSum;
        public float nurtureAdThresholdSampleSum;
        public int nurtureAdDecisionSampleCount;

        public GMAutoFightRegression.RunOutcome outcome;
        public int roundCount;
        public float reward;
        public int battleMoneyDelta;
        public int battleDiamondDelta;
        public int battleScoreDelta;
        public int nurtureMoneyDelta;
        public int nurtureDiamondDelta;
        public int nurtureScoreDelta;

        public float skillAfter;
        public float frustrationAfter;
        public float fightAdThresholdAfter;
        public float nurtureAdThresholdAfter;
        public float fightAdFatigueAfter;
        public float nurtureAdFatigueAfter;
        public float simDayFatigueBefore;
        public float simDayFatigueAfter;
        public float simDayDecisionScore;
        public float simDayNextDayProb;
        public float simDayRecentWinRate;
        public int simDayLossStreak;
        public bool simDayTransitionTriggered;
        public string simDayTransitionReason;
    }

    private class SimDayTransitionRecord
    {
        public string timeText;
        public int fromSimDay;
        public int toSimDay;
        public int level;
        public int segmentId;
        public string reason;
        public string triggerType;
        public int dayBattleCount;
        public int dayFailCount;
        public int totalGamesAfterBattle;
        public float fatigue;
        public float decisionScore;
        public float nextDayProbability;
        public int lossStreak;
        public float recentWinRate;
        public int minBattleGuard;
        public int maxBattleGuard;
    }

    private class LevelStats
    {
        public int level;
        public float startAtRealtime;
        public string startAtText;
        public string passAtText;
        public float totalDurationSec;
        public bool finished;
        public int battleCount;
        public int winCount;
        public int failCount;
        public int unknownCount;
        public int firstWinBattleIndex;
        public int currentFailStreak;
        public int maxFailStreak;
        public int adTileUsedBattleCount;
        public int adTileUseTotal;
        public int winAdTileUsedBattleCount;
        public int failAdTileUsedBattleCount;
        public int winAdTileUseTotal;
        public int failAdTileUseTotal;
        public int winRoundSum;
        public int failRoundSum;
        public float winAllyBaseHpPctSum;
        public int winAllyBaseHpPctCount;
        public float failEnemyBaseHpPctSum;
        public int failEnemyBaseHpPctCount;
    }

    private struct NurtureOpRecord
    {
        public string timeText;
        public int level;
        public string opType;
        public string targetName;
        public int targetType;
        public int deltaMoney;
        public int deltaDiamond;
        public int deltaScore;
        public int fragmentItemId;
        public int deltaFragment;
        public int adCount;
        public string adContent;
        public string note;
    }

    private struct CoreResSnapshot
    {
        public int money;
        public int score;
        public int diamond;
    }
}
