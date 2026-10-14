using System;

/// <summary>
/// 默认 GM 命令集合：只要新增一个带 <see cref="GMCommandAttribute"/> 的静态方法，
/// GM 面板即可通过命令行调用，不需要修改 Prefab。
/// </summary>
public static class GMCommands
{
    [GMCommand("help", Category = "系统", Description = "打印所有 GM 命令", Usage = "help")]
    private static string Help()
    {
        return GMCommandRegistry.GetHelpText();
    }

    [GMCommand("cleardata", Category = "存档", Description = "标记清档（下次启动生效）", Usage = "cleardata")]
    private static string ClearData()
    {
        GMMgr.Instance.OnClearData();
        return "已标记清档";
    }

    [GMCommand("setmoney", Category = "资源", Description = "设置金币为指定值", Usage = "setmoney 1000")]
    private static string SetMoney(int value)
    {
        var curr = PlayerMgr.Instance.vo.Money;
        PlayerMgr.Instance.UpdataMoney(value - curr);
        return $"Money: {curr} -> {PlayerMgr.Instance.vo.Money}";
    }

    [GMCommand("addmoney", Category = "资源", Description = "增加金币（可为负）", Usage = "addmoney 100")]
    private static string AddMoney(int delta)
    {
        var curr = PlayerMgr.Instance.vo.Money;
        PlayerMgr.Instance.UpdataMoney(delta);
        return $"Money: {curr} -> {PlayerMgr.Instance.vo.Money}";
    }

    [GMCommand("skipguide", Category = "功能", Description = "跳过新手（部分逻辑可能需要重登/重启）", Usage = "skipguide true")]
    private static string SkipGuide(bool val)
    {
        GMMgr.Instance.OnChangeSkipGuide(val);
        return $"SkipGuide = {val}";
    }

    [GMCommand("showfps", Category = "显示", Description = "开关 FPS 显示", Usage = "showfps true")]
    private static string ShowFps(bool val)
    {
        if (!PlatformFeatureGate.IsFPSEnabled())
        {
            // 统一平台规则：仅 Editor 可显示 FPS
            GMMgr.Instance.OnChangeSkipFPS(false);
            return "FPS 显示仅在 Editor 下生效（已强制关闭）";
        }
        GMMgr.Instance.OnChangeSkipFPS(val);
        return $"ShowFps = {val}";
    }

    [GMCommand("unlockallheroes", Category = "英雄", Description = "解锁所有英雄（将所有英雄等级至少置为 1，并热刷新）", Usage = "unlockallheroes")]
    private static string UnlockAllHeroes()
    {
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.vo == null || SoliderMgr.Instance.soliderRefsByTypeQualityLv == null)
        {
            return "SoliderMgr 未初始化";
        }

        int changed = 0;
        int total = 0;

        // SoliderVO.SoliderLvList 格式：type:lv,
        // 约定：lv == 0 表示未解锁；将其置为 1 即可解锁（若该英雄不存在 lv1，则保持当前）
        var parts = "";
        foreach (var type in SoliderMgr.Instance.soliderRefsByTypeQualityLv.Keys)
        {
            // 安全过滤：怪物（soliderType>2000）在 SoliderMgr.Init 已过滤，这里再兜底一次
            if (type > 2000) continue;
            total++;

            int currLv = SoliderMgr.Instance.GetSoliderLvByType(type);
            int nextLv = currLv;

            if (currLv == 0)
            {
                // 优先置为 1；若不存在 lv1，则尝试使用当前配置的默认 ref 的 level（InitSoliderLvs 对 coinNum==-1 的也会走 lv1）
                if (SoliderMgr.Instance.soliderRefsByTypeQualityLv.TryGetValue(type, out var byQuality) &&
                    byQuality != null &&
                    byQuality.TryGetValue(1, out var byLv) &&
                    byLv != null &&
                    byLv.ContainsKey(1))
                {
                    nextLv = 1;
                }
                else
                {
                    var r = SoliderMgr.Instance.GetCurrSoliderRefByType(type);
                    nextLv = r != null ? r.level : 0;
                }
            }

            if (nextLv != currLv && currLv == 0 && nextLv > 0)
            {
                changed++;
            }

            parts += type.ToString() + ":" + nextLv.ToString() + ",";
        }

        SoliderMgr.Instance.vo.SoliderLvList = parts;
        SoliderMgr.Instance.ReloadFromVO();

        return $"已解锁英雄: {changed}/{total}";
    }

    [GMCommand("skiplevel", Category = "关卡", Description = "跳到指定关卡（按关卡序号level，不是id）。会把当前关卡切到目标关卡并重置进度条。", Usage = "skiplevel 10")]
    private static string SkipLevel(int targetLevel)
    {
        if (LevelMgr.Instance == null || LevelMgr.Instance.vo == null || LevelMgr.Instance.data == null)
        {
            return "LevelMgr 未初始化";
        }

        if (!LevelMgr.Instance.TryGetLevelRefByLevel(targetLevel, out var target) || target == null)
        {
            return $"找不到关卡 level={targetLevel}";
        }

        // PassLevelId 表示“已通关到哪一关”（用于 UI 展示/掉落逻辑等）
        // 跳关通常希望：目标关卡本身是当前关卡（未通关），因此 PassLevelId 设为上一关
        var last = LevelMgr.Instance.GetLastLevelRef(target.id);
        LevelMgr.Instance.vo.PassLevelId = last != null ? last.id : 0;

        LevelMgr.Instance.vo.LevelId = target.id;
        LevelMgr.Instance.vo.LevelStep = 0;
        LevelMgr.Instance.data.isFirstLevel = false;
        LevelMgr.Instance.data.isFirstLevelId = 0;

        LevelMgr.Instance.ReloadFromVO();
        TryRefreshMainShopEntry();

        return $"已跳到关卡 level={targetLevel} (id={target.id})，Pass={(last != null ? last.level.ToString() : "0")}";
    }

    [GMCommand("addticket", Category = "广告", Description = "领取免广告券（道具ID=FightAdHelper.AdFreeTicketItemId）", Usage = "addticket 5")]
    private static string AddAdFreeTicket(int count)
    {
        if (count <= 0) return "数量需 > 0";
        if (PropMgr.Instance == null) return "PropMgr 未初始化";

        int before = FightAdHelper.GetAdFreeTicketCount();
        PropMgr.Instance.OnChangeItemNum(FightAdHelper.AdFreeTicketItemId, count);
        int after = FightAdHelper.GetAdFreeTicketCount();

        return $"免广告券: {before} -> {after}";
    }

    [GMCommand("additem", Category = "资源", Description = "按物品ID增减数量（与背包/货币规则一致；礼包类会解包）", Usage = "additem 1001 10")]
    private static string AddItem(string arg)
    {
        if (!TryParseItemIdCountArg(arg, out int itemId, out int count))
        {
            return "用法: additem 物品ID 数量（空格或逗号分隔，数量可为负）";
        }
        if (count == 0)
        {
            return "数量不能为 0";
        }
        if (PropMgr.Instance == null)
        {
            return "PropMgr 未初始化";
        }

        int before = PropMgr.Instance.GetItemNum(itemId);
        PropMgr.Instance.OnChangeItemNum(itemId, count);
        int after = PropMgr.Instance.GetItemNum(itemId);
        return $"物品 {itemId}: {before} -> {after}（Δ{count}）";
    }

    [GMCommand("clearfragments", Category = "碎片", Description = "清除所有碎片解锁状态（用于测试脏存档）", Usage = "clearfragments")]
    private static string ClearAllFragments()
    {
        if (PlayerMgr.Instance == null || PlayerMgr.Instance.vo == null)
        {
            return "PlayerMgr 未初始化";
        }

        // 获取清除前的数量
        int beforeCount = 0;
        try
        {
            var beforeSet = PlayerMgr.Instance.GetUnlockedFragmentIds();
            beforeCount = beforeSet != null ? beforeSet.Count : 0;
        }
        catch { }

        // 清除所有碎片解锁
        PlayerMgr.Instance.vo.UnlockedFragmentList = "";
        
        // 清除缓存
        try
        {
            var cacheField = typeof(PlayerMgr).GetField("unlockedFragmentCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var cacheRawField = typeof(PlayerMgr).GetField("unlockedFragmentCacheRaw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (cacheField != null)
            {
                cacheField.SetValue(PlayerMgr.Instance, null);
            }
            if (cacheRawField != null)
            {
                cacheRawField.SetValue(PlayerMgr.Instance, "");
            }
        }
        catch { }

        // 保存数据
        if (GameData.Instance != null)
        {
            GameData.Instance.OnSaveAllData();
        }

        return $"已清除所有碎片解锁状态（之前: {beforeCount} 个）。重启游戏后生效，或使用 skiplevel 触发检查。";
    }

    private static bool TryParseItemIdCountArg(string arg, out int itemId, out int count)
    {
        itemId = 0;
        count = 0;
        string s = (arg ?? "").Trim();
        if (string.IsNullOrEmpty(s))
        {
            return false;
        }
        s = s.Replace(',', ' ');
        string[] parts = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            return false;
        }
        return int.TryParse(parts[0], out itemId) && int.TryParse(parts[1], out count);
    }

    /// <summary>
    /// 关卡变化后：若主界面已打开，立即刷新商城入口锁/红点状态。
    /// </summary>
    private static void TryRefreshMainShopEntry()
    {
        try
        {
            var panels = PanelMgr.Instance != null ? PanelMgr.Instance.GetPanelList() : null;
            if (panels != null && panels.TryGetValue(PanelId.Main, out BasePanel panel) && panel != null)
            {
                MainView mv = panel.View as MainView;
                if (mv != null)
                {
                    mv.RefreshShopEntryState();
                }
            }
        }
        catch
        {
            // ignore
        }
    }
}
