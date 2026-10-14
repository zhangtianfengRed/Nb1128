using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

/// <summary>
/// Addressables 拆分工具：按 tb_unit_ref 的规则，把战斗单位 Prefab 拆成 6 组（红/蓝 × 默认解锁/英雄/其他）。
/// 规则：
/// 1) 默认解锁：该 soliderType 的“最低 level 行”满足 coinNum=-1 且 fragmentNum=-1 且 isHero=0
/// 2) 英雄：该 soliderType 任一行 isHero==1
/// 3) 其他：剩余非英雄且非默认解锁
/// 4) 红蓝拆分：link(Blue) 与 link01(Red) 分别进入对应阵营分组
///
/// 同时会给条目打 label：
/// - cdn_all（保留原有）
/// - fight_units_blue_default / fight_units_red_default / fight_units_blue_hero / fight_units_red_hero / fight_units_blue_other / fight_units_red_other
/// </summary>
public static class FightUnitAddressablesSplitTool
{
    private const string UnitTableJsonPath = "Assets/Resources/Ref/tb_unit_ref.json";
    private const string AddressablesContentRoot = "Assets/AddressablesContent/";

    private const string LabelBlueDefault = "fight_units_blue_default";
    private const string LabelRedDefault = "fight_units_red_default";
    private const string LabelBlueHero = "fight_units_blue_hero";
    private const string LabelRedHero = "fight_units_red_hero";
    private const string LabelBlueOther = "fight_units_blue_other";
    private const string LabelRedOther = "fight_units_red_other";

    private const string LabelCdnAll = "cdn_all";

    private const string GroupBlueDefault = "FightUnits_Blue_Default";
    private const string GroupRedDefault = "FightUnits_Red_Default";
    private const string GroupBlueHero = "FightUnits_Blue_Hero";
    private const string GroupRedHero = "FightUnits_Red_Hero";
    private const string GroupBlueOther = "FightUnits_Blue_Other";
    private const string GroupRedOther = "FightUnits_Red_Other";

    [Serializable]
    private class UnitTable
    {
        public UnitRow[] datas;
    }

    [Serializable]
    private class UnitRow
    {
        public int soliderType;
        public int level;
        public int coinNum;
        public int fragmentNum;
        public int isHero;
        public string link;   // Blue
        public string link01; // Red
    }

    private enum UnitCategory
    {
        DefaultUnlocked,
        Hero,
        Other
    }

    [MenuItem("Tools/Addressables/拆分战斗单位分组（红蓝×默认/英雄/其他）")]
    public static void SplitFightUnits()
    {
        var settings = AddressableAssetSettingsDefaultObject.GetSettings(false);
        if (settings == null)
        {
            Debug.LogError("[FightUnitSplit] 未找到 AddressableAssetSettings，请先创建/启用 Addressables。");
            return;
        }

        // 确保 labels 存在
        EnsureLabel(settings, LabelCdnAll);
        EnsureLabel(settings, LabelBlueDefault);
        EnsureLabel(settings, LabelRedDefault);
        EnsureLabel(settings, LabelBlueHero);
        EnsureLabel(settings, LabelRedHero);
        EnsureLabel(settings, LabelBlueOther);
        EnsureLabel(settings, LabelRedOther);

        // 读取 unit 表
        var unitTable = LoadUnitTable();
        if (unitTable == null || unitTable.datas == null || unitTable.datas.Length == 0)
        {
            Debug.LogError($"[FightUnitSplit] 读取 unit 表失败或为空：{UnitTableJsonPath}");
            return;
        }

        // 计算每个 soliderType 的分类（默认/英雄/其他）
        var perTypeRows = new Dictionary<int, List<UnitRow>>();
        foreach (var r in unitTable.datas)
        {
            if (r == null) continue;
            if (!perTypeRows.TryGetValue(r.soliderType, out var list))
            {
                list = new List<UnitRow>();
                perTypeRows[r.soliderType] = list;
            }
            list.Add(r);
        }

        var typeCategory = new Dictionary<int, UnitCategory>();
        foreach (var kv in perTypeRows)
        {
            int type = kv.Key;
            var rows = kv.Value;
            if (rows == null || rows.Count == 0) continue;

            bool isHero = rows.Any(x => x != null && x.isHero == 1);
            if (isHero)
            {
                typeCategory[type] = UnitCategory.Hero;
                continue;
            }

            var min = rows.Where(x => x != null).OrderBy(x => x.level).FirstOrDefault();
            if (min != null && min.level == 0 && min.coinNum == -1 && min.fragmentNum == -1 && min.isHero == 0)
            {
                typeCategory[type] = UnitCategory.DefaultUnlocked;
            }
            else
            {
                typeCategory[type] = UnitCategory.Other;
            }
        }

        // 收集 6 组的 address（按 soliderType 分类，再按 link/link01 分红蓝）
        var blueDefault = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var redDefault = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var blueHero = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var redHero = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var blueOther = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var redOther = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var r in unitTable.datas)
        {
            if (r == null) continue;
            if (!typeCategory.TryGetValue(r.soliderType, out var cat))
                continue;

            void AddIfValid(HashSet<string> set, string addr)
            {
                if (string.IsNullOrEmpty(addr)) return;
                set.Add(addr);
            }

            switch (cat)
            {
                case UnitCategory.DefaultUnlocked:
                    AddIfValid(blueDefault, r.link);
                    AddIfValid(redDefault, r.link01);
                    break;
                case UnitCategory.Hero:
                    AddIfValid(blueHero, r.link);
                    AddIfValid(redHero, r.link01);
                    break;
                case UnitCategory.Other:
                    AddIfValid(blueOther, r.link);
                    AddIfValid(redOther, r.link01);
                    break;
            }
        }

        // 创建/获取目标分组（用 FightUnits 作为模板，保持 Build/Load Path 等一致）
        var template = settings.FindGroup("FightUnits") ?? settings.DefaultGroup;
        var gBlueDefault = GetOrCreateGroup(settings, template, GroupBlueDefault);
        var gRedDefault = GetOrCreateGroup(settings, template, GroupRedDefault);
        var gBlueHero = GetOrCreateGroup(settings, template, GroupBlueHero);
        var gRedHero = GetOrCreateGroup(settings, template, GroupRedHero);
        var gBlueOther = GetOrCreateGroup(settings, template, GroupBlueOther);
        var gRedOther = GetOrCreateGroup(settings, template, GroupRedOther);

        // 移动 entries（按 address -> Assets/AddressablesContent/<address>.prefab）
        int moved = 0, missing = 0;
        moved += MoveAddresses(settings, gBlueDefault, blueDefault, LabelBlueDefault, ref missing);
        moved += MoveAddresses(settings, gRedDefault, redDefault, LabelRedDefault, ref missing);
        moved += MoveAddresses(settings, gBlueHero, blueHero, LabelBlueHero, ref missing);
        moved += MoveAddresses(settings, gRedHero, redHero, LabelRedHero, ref missing);
        moved += MoveAddresses(settings, gBlueOther, blueOther, LabelBlueOther, ref missing);
        moved += MoveAddresses(settings, gRedOther, redOther, LabelRedOther, ref missing);

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[FightUnitSplit] 完成：移动/创建条目 {moved} 个；未找到 Prefab {missing} 个。\n" +
                  $"蓝默认={blueDefault.Count}, 红默认={redDefault.Count}, 蓝英雄={blueHero.Count}, 红英雄={redHero.Count}, 蓝其他={blueOther.Count}, 红其他={redOther.Count}");
    }

    private static void EnsureLabel(AddressableAssetSettings settings, string label)
    {
        if (settings == null || string.IsNullOrEmpty(label)) return;
        try
        {
            if (!settings.GetLabels().Contains(label))
            {
                settings.AddLabel(label);
            }
        }
        catch { }
    }

    private static UnitTable LoadUnitTable()
    {
        try
        {
            if (!File.Exists(UnitTableJsonPath))
            {
                Debug.LogError($"[FightUnitSplit] 未找到 unit 表：{UnitTableJsonPath}");
                return null;
            }
            string json = File.ReadAllText(UnitTableJsonPath);
            return JsonUtility.FromJson<UnitTable>(json);
        }
        catch (Exception e)
        {
            Debug.LogError("[FightUnitSplit] 解析 unit 表失败：\n" + e);
            return null;
        }
    }

    private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, AddressableAssetGroup template, string groupName)
    {
        var g = settings.FindGroup(groupName);
        if (g != null) return g;

        g = settings.CreateGroup(groupName, false, false, false, null,
            typeof(BundledAssetGroupSchema),
            typeof(ContentUpdateGroupSchema));

        // 拷贝 template 的 Bundled schema 关键设置（Build/Load Path、压缩、BundleMode 等）
        var from = template != null ? template.GetSchema<BundledAssetGroupSchema>() : null;
        var to = g.GetSchema<BundledAssetGroupSchema>();
        if (from != null && to != null)
        {
            to.BuildPath.SetVariableById(settings, from.BuildPath.Id);
            to.LoadPath.SetVariableById(settings, from.LoadPath.Id);
            to.Compression = from.Compression;
            to.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether; // 拆包核心：每组打成独立 bundle
            to.BundleNaming = from.BundleNaming;
            to.UseAssetBundleCrc = from.UseAssetBundleCrc;
            to.UseAssetBundleCache = from.UseAssetBundleCache;
            // Addressables 不同版本字段名不一致：用反射“有就拷贝、没有就跳过”
            TryCopyBoolProperty(from, to, "UseUWRForLocalBundles");
            TryCopyBoolProperty(from, to, "UseUnityWebRequestForLocalBundles");
            to.ChunkedTransfer = from.ChunkedTransfer;
            to.RedirectLimit = from.RedirectLimit;
            to.Timeout = from.Timeout;
        }

        return g;
    }

    private static void TryCopyBoolProperty(object from, object to, string propertyName)
    {
        if (from == null || to == null || string.IsNullOrEmpty(propertyName)) return;
        try
        {
            var pFrom = from.GetType().GetProperty(propertyName);
            var pTo = to.GetType().GetProperty(propertyName);
            if (pFrom == null || pTo == null) return;
            if (pFrom.PropertyType != typeof(bool) || pTo.PropertyType != typeof(bool)) return;
            if (!pTo.CanWrite) return;
            bool v = (bool)pFrom.GetValue(from);
            pTo.SetValue(to, v);
        }
        catch
        {
            // ignore
        }
    }

    private static int MoveAddresses(AddressableAssetSettings settings, AddressableAssetGroup group, HashSet<string> addresses, string groupLabel, ref int missingCount)
    {
        if (settings == null || group == null || addresses == null) return 0;
        int moved = 0;
        foreach (var addr in addresses)
        {
            string assetPath = AddressablesContentRoot + addr + ".prefab";
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
            {
                missingCount++;
                continue;
            }

            var entry = settings.CreateOrMoveEntry(guid, group, false, false);
            if (entry == null) continue;
            entry.address = addr;

            // 保留 cdn_all；并打上本组 label（供 Loading/下载用）
            entry.SetLabel(LabelCdnAll, true, true);
            entry.SetLabel(groupLabel, true, true);

            moved++;
        }
        return moved;
    }
}

