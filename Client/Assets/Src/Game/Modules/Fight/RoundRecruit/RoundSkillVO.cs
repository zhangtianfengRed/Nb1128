using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// RoundSkill：回合选择“技能”而非直接选择兵种。
/// 招募系统（刷兵）通过一个“召唤兵种”技能类型来驱动，方便后续扩展更多回合技能。
/// </summary>
public enum ERoundChoiceOptionType
{
    Skill = 1,
    Affix = 2,
}

public class RoundSkillOption
{
    public ERoundChoiceOptionType optionType = ERoundChoiceOptionType.Skill;

    public SkillRef skillRef;
    public int affixId;
    public string displayName;
    public string des;
    public string icon;
    /// <summary>
    /// UI 稀有度背景索引（0~3）。
    /// </summary>
    public int rarity;

    /// <summary>
    /// 若为召唤兵种技能，这里保存一个用于展示的 SoliderRef 行 id（包含 link/品质/等级）。
    /// </summary>
    public int previewUnitRefId;

    /// <summary>
    /// RoundSkill UI 上该选项的“起跳点”（战斗世界坐标）。仅用于表现，不参与配置/存档。
    /// </summary>
    public Vector3 flyFromWorldPos;
    public bool hasFlyFromWorldPos;
}

public class RoundSkillContext
{
    public static RoundSkillContext Current;

    public int round;
    public string title;
    public string ruleDesc;
    public int optionNum;
    public int pickNum;
    public float timeoutSeconds;

    public List<RoundSkillOption> options;
    public Action<List<RoundSkillOption>> onConfirm;
    public bool allowRefresh = true;
}

/// <summary>Only one refresh callback may commit; old callbacks cannot complete a newer request.</summary>
public sealed class RoundSkillRefreshOperation
{
    private int generation;
    public bool Pending { get; private set; }
    public int Begin() { Pending = true; return ++generation; }
    public void Cancel() { ++generation; Pending = false; }
    public bool TryComplete(int token)
    {
        if (!Pending || token != generation) return false;
        Pending = false;
        return true;
    }
}

/// <summary>Counts usable choice time, excluding advertisements/pause and the resume frame.</summary>
public sealed class RoundSkillSelectionClock
{
    public float Remaining { get; private set; }
    private float lastSample;
    private bool skipNextSample;
    public void Reset(float seconds, float now)
    {
        Remaining = Mathf.Max(0f, seconds);
        lastSample = now;
        skipNextSample = false;
    }
    public void Resume(float now)
    {
        lastSample = now;
        skipNextSample = true;
    }
    public bool Tick(float now, bool blocked)
    {
        float delta = Mathf.Max(0f, now - lastSample);
        lastSample = now;
        if (blocked) { skipNextSample = true; return false; }
        if (skipNextSample) { skipNextSample = false; return false; }
        Remaining = Mathf.Max(0f, Remaining - delta);
        return Remaining <= 0f;
    }
}
