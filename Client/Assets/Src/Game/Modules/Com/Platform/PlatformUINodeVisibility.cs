using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 多平台 UI 节点显隐（统一规则：平台 + 可选 AppId）：
/// - 每个节点仅一条规则：平台 + AppId(可选)
/// - 命中顺序：单条规则命中 > defaultActive
/// - AppId 留空表示该规则匹配该平台下所有 AppId
/// - 兼容旧版多规则配置（仅在未启用单条规则时）
/// - 抖音：DOUYIN_MINIGAME
/// - 微信：WECHAT_MINIGAME
/// - 其他：未定义以上宏（含 Editor/Standalone/纯 WebGL 等）
/// </summary>
[ExecuteAlways]
public class PlatformUINodeVisibility : MonoBehaviour
{
    public enum EditorPreviewMode
    {
        /// <summary>Editor 下也跟随编译宏（默认）。</summary>
        FollowDefines = 0,
        /// <summary>Editor 下强制按“其他平台”预览（即使定义了 DOUYIN/WECHAT 宏）。</summary>
        ForceOther = 1,
        /// <summary>Editor 下强制全部显示（不改运行时判断，仅编辑预览）。</summary>
        ForceAllVisible = 2,
        /// <summary>Editor 下强制全部隐藏（不改运行时判断，仅编辑预览）。</summary>
        ForceAllHidden = 3,
    }

    public enum TargetPlatform
    {
        Douyin = 0,
        Wechat = 1,
        Other = 2,
    }

    [Serializable]
    public class AppIdRule
    {
        [Header("Rule (Platform + Optional AppId)")]
        public TargetPlatform platform = TargetPlatform.Other;

        [Tooltip("备注：仅用于识别该配置，不参与显隐判定。")]
        public string remark = string.Empty;

        [Tooltip("多个 AppId 可用逗号/分号/空格/换行分隔。")]
        [TextArea(1, 3)]
        public string appIds;

        [Tooltip("命中该 AppId 规则时的激活状态。")]
        public bool active = true;
    }

    [Serializable]
    public class Entry
    {
        public GameObject node;

        [Tooltip("备注：仅用于识别该配置，不参与显隐判定。")]
        public string remark = string.Empty;

        [Tooltip("当未命中任何规则时，使用该默认显隐。")]
        public bool defaultActive = true;

        [Header("Rule (Only One)")]
        [Tooltip("启用后仅使用这一条规则：平台 + 可选 AppId。")]
        public bool enableRule = false;
        public AppIdRule rule = new AppIdRule();

        // 当前项目仍使用该列表表达“平台默认规则 + AppId 例外规则”的组合；
        // 保持 Inspector 可见，便于直接在场景/Prefab 上维护具体 AppId 配置。
        [Header("Platform + AppId Rules")]
        [FormerlySerializedAs("rules")]
        [FormerlySerializedAs("appIdRules")]
        public List<AppIdRule> legacyRules = new List<AppIdRule>();

        // ===== Legacy fields (for one-time migration) =====
        [HideInInspector, FormerlySerializedAs("activeOnDouyin")]
        public bool legacyActiveOnDouyin = true;
        [HideInInspector, FormerlySerializedAs("activeOnWechat")]
        public bool legacyActiveOnWechat = true;
        [HideInInspector, FormerlySerializedAs("activeOnOther")]
        public bool legacyActiveOnOther = true;
        [HideInInspector]
        public bool legacyPlatformRulesMigrated = false;
    }

    [SerializeField] private EditorPreviewMode editorPreview = EditorPreviewMode.FollowDefines;
#if UNITY_EDITOR
    [SerializeField] private string editorPreviewAppId = string.Empty;
#endif
    [SerializeField] private bool applyOnEnable = true;
    [SerializeField] private List<Entry> entries = new List<Entry>();

    private static readonly char[] s_appIdSeparators = { ',', ';', '|', ' ', '\t', '\r', '\n' };
    private static string s_runtimeAppId = string.Empty;
    private static Func<string> s_runtimeAppIdProvider;

    /// <summary>
    /// 供构建期/工具链使用的只读访问（避免反射读取私有字段）。
    /// 注意：不要在运行时修改该列表引用；如需修改请通过 Inspector。
    /// </summary>
    public IReadOnlyList<Entry> Entries => entries;

    /// <summary>
    /// 判断某个 Entry 在指定平台下应当激活与否（纯数据判定，不读取/修改 GameObject.active）。
    /// </summary>
    public static bool IsActiveOnPlatform(Entry e, TargetPlatform platform)
    {
        return IsActiveOnPlatform(e, platform, string.Empty);
    }

    /// <summary>
    /// 判断某个 Entry 在指定平台 + AppId 下应当激活与否（纯数据判定，不读取/修改 GameObject.active）。
    /// 规则：仅支持一条「平台 + 可选 AppId」规则；命中失败则回退 defaultActive。
    /// 兼容：若未启用单条规则，则回退读取旧的多规则配置。
    /// </summary>
    public static bool IsActiveOnPlatform(Entry e, TargetPlatform platform, string appId)
    {
        if (e == null) return true;

        if (TryEvaluateRule(e, platform, appId, out _, out var activeByRule))
            return activeByRule;

        return e.defaultActive;
    }

    /// <summary>
    /// 外部可在拿到真实 AppId 后（例如登录回调）注入。
    /// </summary>
    public static void SetRuntimeAppId(string appId)
    {
        string normalizedAppId = NormalizeAppId(appId);
        if (string.Equals(s_runtimeAppId, normalizedAppId, StringComparison.OrdinalIgnoreCase))
            return;

        s_runtimeAppId = normalizedAppId;
        RefreshAllInstances();
    }

    /// <summary>
    /// 外部注入 AppId 获取委托；用于 AppId 在运行期异步可得的场景。
    /// </summary>
    public static void SetRuntimeAppIdProvider(Func<string> provider)
    {
        s_runtimeAppIdProvider = provider;
        RefreshAllInstances();
    }

    private static void RefreshAllInstances()
    {
        var instances = Resources.FindObjectsOfTypeAll<PlatformUINodeVisibility>();
        for (int i = 0; i < instances.Length; i++)
        {
            var instance = instances[i];
            if (instance == null) continue;

            var go = instance.gameObject;
            if (go == null) continue;

            var scene = go.scene;
            if (!scene.IsValid() || !scene.isLoaded) continue;
            if (!instance.isActiveAndEnabled) continue;

            instance.ApplyNow();
        }
    }

    private static bool TryEvaluateRule(Entry e, TargetPlatform platform, string appId, out bool hasPlatformRule, out bool active)
    {
        hasPlatformRule = false;
        active = false;
        if (e == null) return false;

        string normalizedAppId = NormalizeAppId(appId);

        bool singleMatched = TryEvaluateSingleRule(
            e, platform, normalizedAppId,
            out var hasSinglePlatformRule, out var activeBySingleRule);
        hasPlatformRule = hasSinglePlatformRule;
        if (singleMatched)
        {
            active = activeBySingleRule;
            return true;
        }

        // 显式启用单条规则后，不再回退旧版多规则列表。
        if (e.enableRule) return false;

        bool legacyMatched = TryEvaluateLegacyRules(
            e, platform, normalizedAppId,
            out var hasLegacyPlatformRule, out var activeByLegacyRule);
        hasPlatformRule = hasPlatformRule || hasLegacyPlatformRule;
        if (legacyMatched)
        {
            active = activeByLegacyRule;
            return true;
        }

        return false;
    }

    private static bool TryEvaluateSingleRule(
        Entry e,
        TargetPlatform platform,
        string normalizedAppId,
        out bool hasPlatformRule,
        out bool active)
    {
        hasPlatformRule = false;
        active = false;
        if (e == null || !e.enableRule || e.rule == null) return false;

        var rule = e.rule;
        if (rule.platform != platform) return false;

        hasPlatformRule = true;
        string ruleAppIds = NormalizeAppId(rule.appIds);
        if (string.IsNullOrEmpty(ruleAppIds))
        {
            active = rule.active;
            return true;
        }

        if (string.IsNullOrEmpty(normalizedAppId)) return false;
        if (!ContainsAppId(ruleAppIds, normalizedAppId)) return false;

        active = rule.active;
        return true;
    }

    private static bool TryEvaluateLegacyRules(
        Entry e,
        TargetPlatform platform,
        string normalizedAppId,
        out bool hasPlatformRule,
        out bool active)
    {
        hasPlatformRule = false;
        active = false;
        if (e == null || e.legacyRules == null || e.legacyRules.Count == 0) return false;

        bool hasAppId = !string.IsNullOrEmpty(normalizedAppId);
        bool hasPlatformOnlyRule = false;
        bool platformOnlyActive = false;

        for (int i = 0; i < e.legacyRules.Count; i++)
        {
            var rule = e.legacyRules[i];
            if (rule == null) continue;
            if (rule.platform != platform) continue;
            hasPlatformRule = true;

            string ruleAppIds = NormalizeAppId(rule.appIds);
            if (string.IsNullOrEmpty(ruleAppIds))
            {
                if (!hasPlatformOnlyRule)
                {
                    hasPlatformOnlyRule = true;
                    platformOnlyActive = rule.active;
                }
                continue;
            }

            if (!hasAppId) continue;
            if (!ContainsAppId(ruleAppIds, normalizedAppId)) continue;

            active = rule.active;
            return true;
        }

        if (hasPlatformOnlyRule)
        {
            active = platformOnlyActive;
            return true;
        }

        return false;
    }

    private static bool ContainsAppId(string ruleAppIds, string appId)
    {
        if (string.IsNullOrEmpty(ruleAppIds) || string.IsNullOrEmpty(appId)) return false;

        var tokens = ruleAppIds.Split(s_appIdSeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            if (string.Equals(NormalizeAppId(tokens[i]), appId, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static string NormalizeAppId(string appId)
    {
        if (string.IsNullOrEmpty(appId)) return string.Empty;
        return appId.Trim().Trim('"', '\'');
    }

    private static bool TryMigrateLegacyPlatformRules(Entry e)
    {
        if (e == null || e.legacyPlatformRulesMigrated) return false;
        if (e.enableRule)
        {
            e.legacyPlatformRulesMigrated = true;
            return false;
        }

        bool changed = false;
        if (!e.legacyActiveOnDouyin || !e.legacyActiveOnWechat || !e.legacyActiveOnOther)
        {
            if (e.legacyRules == null)
                e.legacyRules = new List<AppIdRule>();

            changed |= EnsurePlatformOnlyRule(e.legacyRules, TargetPlatform.Douyin, e.legacyActiveOnDouyin);
            changed |= EnsurePlatformOnlyRule(e.legacyRules, TargetPlatform.Wechat, e.legacyActiveOnWechat);
            changed |= EnsurePlatformOnlyRule(e.legacyRules, TargetPlatform.Other, e.legacyActiveOnOther);
        }

        e.legacyPlatformRulesMigrated = true;
        return changed;
    }

    private static bool EnsurePlatformOnlyRule(List<AppIdRule> rules, TargetPlatform platform, bool active)
    {
        if (rules == null) return false;
        for (int i = 0; i < rules.Count; i++)
        {
            var r = rules[i];
            if (r == null) continue;
            if (r.platform != platform) continue;
            if (!string.IsNullOrEmpty(NormalizeAppId(r.appIds))) continue;
            return false; // 已有该平台的“仅平台”规则，不重复加
        }

        rules.Add(new AppIdRule
        {
            platform = platform,
            appIds = string.Empty,
            active = active,
            remark = "legacy migrate"
        });
        return true;
    }

    public void ApplyNow()
    {
        ApplyInternal();
    }

    private void OnEnable()
    {
        if (!applyOnEnable) return;
        ApplyInternal();
    }

    private void Start()
    {
        // 运行时再兜底一次（部分情况下 OnEnable 早于宏相关初始化无所谓，但保持一致性）
        if (!applyOnEnable) return;
        ApplyInternal();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!applyOnEnable) return;
        ApplyInternal();
    }
#endif

    [ContextMenu("Apply Platform Node Visibility")]
    private void ApplyInternal()
    {
        if (entries == null) return;

        bool migratedAny = false;
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry == null) continue;
            if (TryMigrateLegacyPlatformRules(entry))
                migratedAny = true;
        }

#if UNITY_EDITOR
        if (migratedAny)
            UnityEditor.EditorUtility.SetDirty(this);
#endif

        // Editor 预览覆盖
#if UNITY_EDITOR
        if (editorPreview == EditorPreviewMode.ForceAllVisible)
        {
            SetAll(true);
            return;
        }
        if (editorPreview == EditorPreviewMode.ForceAllHidden)
        {
            SetAll(false);
            return;
        }
#endif

        TargetPlatform p = GetTargetPlatform();
        string currentAppId = GetCurrentAppId(p);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.node == null) continue;

            bool active = IsActiveOnPlatform(e, p, currentAppId);

            if (e.node.activeSelf != active)
                e.node.SetActive(active);
        }
    }

    private void SetAll(bool active)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.node == null) continue;
            if (e.node.activeSelf != active)
                e.node.SetActive(active);
        }
    }

    private TargetPlatform GetTargetPlatform()
    {
#if UNITY_EDITOR
        if (editorPreview == EditorPreviewMode.ForceOther)
            return TargetPlatform.Other;
#endif

#if DOUYIN_MINIGAME
        return TargetPlatform.Douyin;
#elif WECHAT_MINIGAME
        return TargetPlatform.Wechat;
#else
        return TargetPlatform.Other;
#endif
    }

    private string GetCurrentAppId(TargetPlatform platform)
    {
#if UNITY_EDITOR
        var previewAppId = NormalizeAppId(editorPreviewAppId);
        if (!string.IsNullOrEmpty(previewAppId))
            return previewAppId;
#endif

        if (!string.IsNullOrEmpty(s_runtimeAppId))
            return s_runtimeAppId;

        if (s_runtimeAppIdProvider != null)
        {
            try
            {
                var providedAppId = NormalizeAppId(s_runtimeAppIdProvider.Invoke());
                if (!string.IsNullOrEmpty(providedAppId))
                    return providedAppId;
            }
            catch
            {
                // Ignore provider errors to avoid breaking UI node visibility.
            }
        }

        var buildRuntimeAppId = GetBuildRuntimeAppId(platform);
        if (!string.IsNullOrEmpty(buildRuntimeAppId))
            return buildRuntimeAppId;

#if WECHAT_MINIGAME
        if (platform == TargetPlatform.Wechat)
        {
            try
            {
                var accountInfo = WeChatWASM.WX.GetAccountInfoSync();
                var wechatAppId = NormalizeAppId(accountInfo.miniProgram.appId);
                if (!string.IsNullOrEmpty(wechatAppId))
                    return wechatAppId;
            }
            catch
            {
                // Ignore SDK query errors; fallback to platform default.
            }
        }
#endif

        return string.Empty;
    }

    private static string GetBuildRuntimeAppId(TargetPlatform platform)
    {
        try
        {
            if (platform == TargetPlatform.Wechat)
            {
                var wechatAppId = NormalizeAppId(AdBuildRuntimeConfig.GetWeChatAppId());
                if (!string.IsNullOrEmpty(wechatAppId))
                    return wechatAppId;
            }

            return NormalizeAppId(AdBuildRuntimeConfig.GetAppId());
        }
        catch
        {
            return string.Empty;
        }
    }
}
