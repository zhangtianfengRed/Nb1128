using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战斗日志收集器（静态 ring buffer）
/// 仿照 NetworkMessageLogger 实现，供 Editor 窗口实时订阅。
///
/// 性能说明：
///   IsEnabled 默认为 false，所有 LogXxx 方法在入口处直接返回，
///   出包后几乎零开销（一次 bool 读取）。
///   仅在编辑器窗口打开时（BattleLogViewerWindow.OnEnable）才会置为 true。
/// </summary>
public static class BattleLogger
{
    private static readonly object _lock = new object();
    private static readonly List<BattleLogEntry> _records = new List<BattleLogEntry>();
    private static int _nextId = 1;

    /// <summary>
    /// 总开关。默认 false，出包后日志系统完全静默（仅一次 bool 判断开销）。
    /// 由 BattleLogViewerWindow 在 OnEnable/OnDisable 时管理。
    /// </summary>
    public static bool IsEnabled = false;

    /// <summary>暂停采集（不影响已有记录，仅在 IsEnabled=true 时有意义）</summary>
    public static bool IsPaused = false;

    /// <summary>最大保留条目数（超出后删除最旧的）</summary>
    public static int MaxRecords = 2000;

    /// <summary>新条目加入时触发（Editor 窗口订阅刷新）</summary>
    public static event Action<BattleLogEntry> OnEntryAdded;

    // ──────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────

    /// <summary>记录一条伤害日志</summary>
    public static void LogDamage(DamageLogEntry entry)
    {
        if (!IsEnabled || entry == null) return;
        entry.type = EBattleLogType.Damage;
        AddEntry(entry);
    }

    /// <summary>记录一条属性变化日志</summary>
    public static void LogAttributeChange(string unitName, string attrName, float oldVal, float newVal, string changedBy = "")
    {
        if (!IsEnabled) return;
        // 值未变时不记录，避免刷屏
        if (Mathf.Approximately(oldVal, newVal)) return;

        var entry = new AttributeChangeLogEntry
        {
            type = EBattleLogType.AttributeChange,
            unitName = unitName ?? string.Empty,
            attrName = attrName ?? string.Empty,
            oldValue = oldVal,
            newValue = newVal,
            changedBy = changedBy ?? string.Empty,
        };
        AddEntry(entry);
    }

    /// <summary>记录单位死亡</summary>
    public static void LogDeath(string unitName, string killerName)
    {
        if (!IsEnabled) return;
        var entry = new DeathLogEntry
        {
            type = EBattleLogType.Death,
            unitName = unitName ?? string.Empty,
            killerName = killerName ?? string.Empty,
        };
        AddEntry(entry);
    }

    /// <summary>Buff 施加（首次挂载组件时由 BuffCenter 调用）</summary>
    public static void LogBuffApply(string targetName, string buffName, string sourceName = "")
    {
        if (!IsEnabled) return;
        var entry = new BuffLogEntry
        {
            type = EBattleLogType.Buff,
            buffKind = EBuffLogKind.Apply,
            unitName = targetName ?? string.Empty,
            targetName = targetName ?? string.Empty,
            buffName = buffName ?? string.Empty,
            sourceName = sourceName ?? string.Empty,
        };
        AddEntry(entry);
    }

    /// <summary>Buff 导致的 HP 结算（DOT 等），单独归类，不写入属性变化行</summary>
    public static void LogBuffHpTick(string targetName, string buffName, float hpBefore, float hpAfter, string sourceName = "")
    {
        if (!IsEnabled) return;
        if (Mathf.Approximately(hpBefore, hpAfter)) return;
        var entry = new BuffLogEntry
        {
            type = EBattleLogType.Buff,
            buffKind = EBuffLogKind.HpTick,
            unitName = targetName ?? string.Empty,
            targetName = targetName ?? string.Empty,
            buffName = buffName ?? string.Empty,
            sourceName = sourceName ?? string.Empty,
            hpBefore = hpBefore,
            hpAfter = hpAfter,
        };
        AddEntry(entry);
    }

    /// <summary>Buff 移除</summary>
    public static void LogBuffRemove(string targetName, string buffName)
    {
        if (!IsEnabled) return;
        var entry = new BuffLogEntry
        {
            type = EBattleLogType.Buff,
            buffKind = EBuffLogKind.Remove,
            unitName = targetName ?? string.Empty,
            targetName = targetName ?? string.Empty,
            buffName = buffName ?? string.Empty,
        };
        AddEntry(entry);
    }

    /// <summary>清空所有记录（战斗开始时调用）</summary>
    public static void Clear()
    {
        lock (_lock)
        {
            _records.Clear();
            _nextId = 1;
        }
    }

    /// <summary>返回当前全部记录的副本快照</summary>
    public static List<BattleLogEntry> GetSnapshot()
    {
        lock (_lock)
        {
            return new List<BattleLogEntry>(_records);
        }
    }

    /// <summary>当前记录条数</summary>
    public static int RecordCount
    {
        get { lock (_lock) { return _records.Count; } }
    }

    // ──────────────────────────────────────────
    //  Internal
    // ──────────────────────────────────────────

    private static void AddEntry(BattleLogEntry entry)
    {
        if (IsPaused) return;

        entry.timestamp = Time.time;

        lock (_lock)
        {
            entry.id = _nextId++;
            _records.Add(entry);

            // ring buffer：超出上限删除最旧
            while (_records.Count > MaxRecords)
                _records.RemoveAt(0);
        }

        // 编辑器事件在 lock 外触发，避免死锁
        try { OnEntryAdded?.Invoke(entry); }
        catch (Exception e) { Debug.LogException(e); }
    }
}
