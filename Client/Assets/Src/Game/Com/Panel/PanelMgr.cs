using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class PanelMgr : Singleton<PanelMgr>
{
    //
    // private GameObject uiParent;

    private Dictionary<PanelId, BasePanel> panelViewDic = new Dictionary<PanelId, BasePanel>();

    public PanelMgr()
    {
        // this.uiParent = GameUI.Instance.ui;
        // this.sceneParent = GameApp.Instance.gameObject;

    }
    public BasePanel ShowPanel<T>(PanelId id, object obj = null, object obj2 = null) where T : new()
    {
        if ((id == PanelId.GM || typeof(T) == typeof(GMPanel)) && !DingfengGMAccess.CanOpen) return null;

        BasePanel panel;

        if (this.TryGetUsablePanel(id, out panel))
        {
            // 无参重复打开：保持幂等。带参打开必须继续走 Show，否则界面逻辑状态仍 IsShow=true 但内容未刷新（如 GemSelect 列表为空）。
            if (panel.IsShow && obj == null && obj2 == null)
            {
                return panel;
            }
            // view.gameObject.SetActive(true);
            // view.gameObject.transform.SetSiblingIndex(this.uiParent.transform.childCount);
        }
        else
        {
            panel = new T() as BasePanel;
            panel.Init();
            panel.panelId = id;
            panelViewDic[id] = panel;
        }
        if (obj2 != null)
        {
            panel.Show(obj, obj2);
        }
        else if (obj != null)
        {
            panel.Show(obj);
        }
        else
        {
            panel.Show();
        }

        ValidatePanelState(id, "ShowPanel");
        return panel;
    }

    /// <summary>
    /// 异步打开面板：新建实例时走 <see cref="BasePanel.InitAsync"/>，避免 Addressables 首次未命中导致同步路径失败。
    /// </summary>
    public async Task<BasePanel> ShowPanelAsync<T>(PanelId id, object obj = null, object obj2 = null) where T : new()
    {
        if ((id == PanelId.GM || typeof(T) == typeof(GMPanel)) && !DingfengGMAccess.CanOpen) return null;
        BasePanel panel;

        if (this.TryGetUsablePanel(id, out panel))
        {
            if (panel.IsShow && obj == null && obj2 == null)
            {
                return panel;
            }
        }
        else
        {
            panel = new T() as BasePanel;
            await panel.InitAsync();
            panel.panelId = id;
            panelViewDic[id] = panel;
        }
        if (obj2 != null)
        {
            panel.Show(obj, obj2);
        }
        else if (obj != null)
        {
            panel.Show(obj);
        }
        else
        {
            panel.Show();
        }

        ValidatePanelState(id, "ShowPanelAsync");
        return panel;
    }

    /// <summary>
    /// 
    /// </summary>
    public Dictionary<PanelId, BasePanel> GetPanelList()
    {
        return panelViewDic;
    }
    public void HidePanel(PanelId id)
    {
        // 注意：HasPanel() 语义是“面板是否处于显示状态(IsShow=true)”。
        // 但在某些异常/时序问题下，可能出现 IsShow=false 但 View 仍然 active 的状态失配；
        // 这会导致关闭按钮/OnClose 调用 HidePanel 失效，表现为“界面不隐藏/卡死”。
        // 所以这里改为：只要字典里存在该面板，就强制执行 Hide() 做收敛。
        if (!panelViewDic.ContainsKey(id))
        {
            return;
        }
        BasePanel t = panelViewDic[id];
        t.Hide();
        ValidatePanelState(id, "HidePanel");
    }
    public bool HasPanel(PanelId id)
    {
        if (this.TryGetUsablePanel(id, out BasePanel panel))
        {
            return panel.IsShow;
        }
        return false;
    }

    private bool TryGetUsablePanel(PanelId id, out BasePanel panel)
    {
        if (!this.panelViewDic.TryGetValue(id, out panel)) return false;
        if (panel != null && !panel.HasDestroyedPresentation) return true;

        // Do not call Hide: a destroyed fight presentation must not report a
        // fresh battle result or run other gameplay/visibility side effects.
        this.panelViewDic.Remove(id);
        if (panel != null)
        {
            panel.IsShow = false;
            panel.Dispose();
        }
        panel = null;
        return false;
    }
    public void DesposePanel(PanelId id)
    {
        BasePanel t = panelViewDic[id];
        // t.gameObject.SetActive(false);
        t.Hide();
        t.Dispose();
        // GameObject.Destroy(t);
        // GameObject.Destroy(t.gameObject);

        panelViewDic.Remove(id);
    }

    public void DisposePanelIfExists(PanelId id)
    {
        if (!panelViewDic.ContainsKey(id))
        {
            return;
        }
        BasePanel t = panelViewDic[id];
        t.Hide();
        t.Dispose();
        panelViewDic.Remove(id);
    }

    /// <summary>
    /// 面板状态一致性校验：
    /// - BasePanel.IsShow 是“逻辑状态”
    /// - View.gameObject.activeInHierarchy 是“渲染/层级实际状态”
    /// 两者不一致时，通常意味着有异常/时序问题/绕过 PanelMgr 的 Show/Hide 直接 SetActive。
    /// 仅在开发包/编辑器输出日志，避免正式包刷屏。
    /// </summary>
    private void ValidatePanelState(PanelId id, string from)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        try
        {
            if (!panelViewDic.TryGetValue(id, out BasePanel p) || p == null)
            {
                return;
            }
            BaseView v = p.View;
            if (v == null || v.gameObject == null)
            {
                return;
            }
            bool active = v.gameObject.activeInHierarchy;
            bool isShow = p.IsShow;
            if (active != isShow)
            {
                // 重要：打印调用栈帮助定位“谁把状态搞乱了”
                Debug.LogWarning(
                    $"[PanelMgr] Panel state mismatch from={from}, id={id}, panel.IsShow={isShow}, view.activeInHierarchy={active}, view={v.name}, viewId={v.GetInstanceID()}\n" +
                    $"stack:\n{System.Environment.StackTrace}"
                );
            }
        }
        catch
        {
            // ignore
        }
#endif
    }
}
public enum PanelId
{
    Loading, //加载
    GM, //GM
    Main, //主界面UI
    // BlackCurtain, //黑幕
    AgeTips, //适龄

    Fight, //战斗UI
    FightFail, //战斗失败
    FightWin, //战斗成功
    FightBalance, //战斗结算
    Equip, //装备
    EquipInfo, //装备详情
    Hero, //英雄
    MainCopy, //主界面副本入口
    MainIntegralCopy, //积分副本
    FightReword, //战斗奖励
    ThreeChoice, //三选一
    ThreeChoiceHero, //三选一 牌
    RoundRecruit, //回合招募选择（战斗内）
    FightSeting, //暂停
    SetUp, //设置
    PropList, //道具列表
    CreateName, //创角
    CreateEgg, //创建蛋
    CreateGogga, //创建虫子
    FightPVPEffect, //pvp动画
    GoggaBag, //虫子背包
    FightMall, //战斗商城
    FightPVPLoading, //
    MainRewardEffect, //
    UnlockSolider, //
    DouyinSidebarTask, //抖音侧边栏任务
    DesktopShortcutTask, //抖音添加到桌面任务

    GemSelect,
    Bag,
    GemWash,
    GemSynth,
    ChangeSolider, //编辑队伍
}

