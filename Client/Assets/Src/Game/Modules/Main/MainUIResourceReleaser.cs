using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 主界面 UI 资源释放（战斗内省内存）。
/// 注意：主界面混合了 Resources/Addressables，这里只释放明确属于主界面的 prefab key。
/// </summary>
public static class MainUIResourceReleaser
{
    private static bool s_unloaded;
    private static AsyncOperation s_unloadOperation;

    // 主界面相关 prefab keys（与 UIMgr.URL_UI 约定一致）
    private static readonly List<string> s_mainUiKeys = new List<string>
    {
        // 主界面根
        "Prefab/Main/MainUI",

        // Tab 页面
        "Prefab/Main/MainLevelUI",
        "Prefab/Main/MainShopUI",
        "Prefab/Main/Unit/MainSoliderUI",
        "Prefab/Main/Unit/MainSoliderItemUI",
        "Prefab/Main/Unit/MainUnlockSoliderUI",
        "Prefab/Main/Unit/changeSoliderUI",

        // MainSoliderInfoUI 由跨场景 SoliderInfoOverlay 持有，战斗内也会使用。
        // 若在此释放，Overlay 实例/加载任务仍存活，但其 Sprite 依赖已被卸载。

        // 其它主界面相关
        "Prefab/Main/MainRewardEffectUI",
        // "Prefab/UI/Main/MoneyHeadUI", // 资源不存在，已移除
    };

    public static AsyncOperation UnloadForFight(bool unloadUnusedAssets = true)
    {
        if (s_unloaded) return s_unloadOperation;
        s_unloaded = true;

        // 先销毁主界面面板实例，避免还有对象在用资源
        try { PanelMgr.Instance.DisposePanelIfExists(PanelId.Main); } catch { }

        // 释放主界面资源缓存（按来源分别释放）
        // 由调用方持有并等待统一的卸载操作，避免 ReleaseAssetCaches 内部 fire-and-forget。
        try { ResMgr.Instance.ReleaseAssetCaches(s_mainUiKeys, false); } catch { }
        s_unloadOperation = unloadUnusedAssets ? Resources.UnloadUnusedAssets() : null;
        return s_unloadOperation;
    }

    public static void OnMainShown()
    {
        s_unloaded = false;
        if (s_unloadOperation == null || s_unloadOperation.isDone)
            s_unloadOperation = null;
    }
}

