#if UNITY_EDITOR

using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor.Animations;

/// <summary>
/// 动画事件修改工具
/// 用于批量修复战斗单位动画资源：
/// 1) 自动修复主对象名与资源文件名不一致（例如 main object name 'atk' vs asset filename 'attack'）
/// 2) idle/walk 设置为循环；attack/die/hit 设置为不循环
/// 3) 保持原“Attack 事件”修复/添加逻辑，但避免重复添加
/// 4) 将每个 AnimatorController 中的 State 绑定为同目录下同名 AnimationClip（state=idle -> idle.anim）
/// </summary>
public class AnimationEventModifier
{
    [MenuItem("Tools/动画工具/动画修复工具")]
    public static void ModifyAttackAnimationEvents()
    {
        // 默认从 AddressablesContent 下修复（项目资源已迁移到该目录）
        string rootRelativePath = "Assets/AddressablesContent/Prefab/Fight/Unit/dongzuo";
        string rootDiskPath = Path.Combine(Application.dataPath, "AddressablesContent", "Prefab", "Fight", "Unit", "dongzuo");

        if (!Directory.Exists(rootDiskPath))
        {
            EditorUtility.DisplayDialog("错误", $"路径不存在: {rootDiskPath}", "确定");
            return;
        }

        // 目标动画：idle/walk 循环；attack/die/hit 不循环
        var targets = new (string animName, bool loopTime, bool ensureAttackEvents)[]
        {
            ("idle",   true,  false),
            ("walk",   true,  false),
            ("attack", false, true),
            ("die",    false, false),
            ("hit",    false, false),
        };

        // 0) 全量清理：清空“无名 AnimationEvent”（functionName 为空/空白）。
        //    需求：所有动画都需要清理，而不仅是 idle/walk/attack/die/hit。
        int cleanedClipCount = 0;
        int cleanedEventCount = 0;
        try
        {
            string[] allClipGuids = AssetDatabase.FindAssets("t:AnimationClip", new[] { rootRelativePath });
            for (int i = 0; i < allClipGuids.Length; i++)
            {
                string clipPath = AssetDatabase.GUIDToAssetPath(allClipGuids[i]);
                EditorUtility.DisplayProgressBar("动画修复工具",
                    $"清理无名 AnimationEvent: {Path.GetFileName(clipPath)} ({i + 1}/{allClipGuids.Length})",
                    allClipGuids.Length == 0 ? 1f : (float)i / allClipGuids.Length);

                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null) continue;

                if (TryRemoveUnnamedAnimationEvents(clip, out int removed))
                {
                    EditorUtility.SetDirty(clip);
                    cleanedClipCount++;
                    cleanedEventCount += removed;
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        var allAnimDiskPaths = new List<string>();
        foreach (var t in targets)
        {
            SearchAnimationFiles(rootDiskPath, t.animName, allAnimDiskPaths);
        }

        if (allAnimDiskPaths.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", $"未在目录下找到目标动画(.anim)：{rootRelativePath}", "确定");
            return;
        }

        int processedCount = 0;
        int modifiedCount = 0;
        int failCount = 0;
        List<string> modifiedFiles = new List<string>();

        // 开始批量修改
        for (int i = 0; i < allAnimDiskPaths.Count; i++)
        {
            string diskPath = allAnimDiskPaths[i];
            string relativePath = diskPath.Replace(Application.dataPath, "Assets");
            string animName = Path.GetFileNameWithoutExtension(relativePath);

            var target = GetTargetForAnimName(targets, animName);
            if (target == null)
            {
                // 理论上不会发生：我们是按 targets 搜出来的
                continue;
            }

            EditorUtility.DisplayProgressBar("动画修复工具",
                $"正在处理: {Path.GetFileName(relativePath)} ({i + 1}/{allAnimDiskPaths.Count})",
                (float)i / allAnimDiskPaths.Count);

            try
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(relativePath);
                if (clip == null)
                {
                    Debug.LogWarning($"无法加载动画文件: {relativePath}");
                    failCount++;
                    continue;
                }

                bool modified = false;

                // 1) 修复主对象名与资源文件名不一致（例如 atk vs attack）
                if (TryFixMainObjectNameToMatchFilename(clip, relativePath))
                    modified = true;

                // 2) 设置循环/不循环
                if (TrySetLoopTime(clip, target.Value.loopTime))
                    modified = true;

                // 3) attack 动画：保证 Attack_Enter / Attack_End 存在且不重复
                if (target.Value.ensureAttackEvents)
                {
                    if (TryEnsureAttackEventsNoDuplicate(clip))
                        modified = true;
                }

                if (modified)
                {
                    EditorUtility.SetDirty(clip);
                    modifiedFiles.Add(relativePath);
                    modifiedCount++;
                }

                processedCount++;
            }
            catch (Exception e)
            {
                Debug.LogError($"处理失败: {relativePath}\n{e}");
                failCount++;
            }
        }

        EditorUtility.ClearProgressBar();

        // 4) 修复 AnimatorController 的 state.motion 绑定（同目录同名 clip）
        int controllerProcessed = 0;
        int controllerModified = 0;
        int controllerFailed = 0;
        List<string> modifiedControllers = new List<string>();

        string[] controllerGuids = AssetDatabase.FindAssets("t:AnimatorController", new[] { rootRelativePath });
        for (int i = 0; i < controllerGuids.Length; i++)
        {
            string controllerPath = AssetDatabase.GUIDToAssetPath(controllerGuids[i]);
            EditorUtility.DisplayProgressBar("动画修复工具",
                $"正在处理: {Path.GetFileName(controllerPath)} ({i + 1}/{controllerGuids.Length})",
                controllerGuids.Length == 0 ? 1f : (float)i / controllerGuids.Length);

            try
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                {
                    controllerFailed++;
                    continue;
                }

                bool modified = TryFixControllerStateMotions(controller, controllerPath);
                if (modified)
                {
                    EditorUtility.SetDirty(controller);
                    modifiedControllers.Add(controllerPath);
                    controllerModified++;
                }

                controllerProcessed++;
            }
            catch (Exception e)
            {
                Debug.LogError($"处理AnimatorController失败: {controllerPath}\n{e}");
                controllerFailed++;
            }
        }

        EditorUtility.ClearProgressBar();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string message =
            $"修复完成！\n" +
            $"无名 AnimationEvent 清理: {cleanedClipCount} 个Clip，移除 {cleanedEventCount} 个事件\n\n" +
            $"AnimationClip 处理: {processedCount} 个\n" +
            $"AnimationClip 修改: {modifiedCount} 个\n" +
            $"AnimationClip 失败: {failCount} 个\n\n" +
            $"AnimatorController 处理: {controllerProcessed} 个\n" +
            $"AnimatorController 修改: {controllerModified} 个\n" +
            $"AnimatorController 失败: {controllerFailed} 个";

        if (modifiedFiles.Count > 0)
        {
            message += "\n\n已修改的文件：\n";
            foreach (string file in modifiedFiles)
            {
                message += file + "\n";
            }
        }

        if (modifiedControllers.Count > 0)
        {
            message += "\n\n已修改的AnimatorController：\n";
            foreach (string c in modifiedControllers)
            {
                message += c + "\n";
            }
        }

        EditorUtility.DisplayDialog("动画修复工具", message, "确定");
        Debug.Log(
            $"动画工具执行完成 - " +
            $"AnimationClip(处理:{processedCount}, 修改:{modifiedCount}, 失败:{failCount}), " +
            $"AnimatorController(处理:{controllerProcessed}, 修改:{controllerModified}, 失败:{controllerFailed})"
        );
    }
    
    /// <summary>
    /// 递归搜索指定名称的动画文件
    /// </summary>
    private static void SearchAnimationFiles(string directory, string animationName, List<string> result)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }
        
        // 在当前目录查找
        string[] files = Directory.GetFiles(directory, $"{animationName}.anim", SearchOption.TopDirectoryOnly);
        foreach (string file in files)
        {
            result.Add(file);
        }
        
        // 递归查找子目录
        string[] subDirectories = Directory.GetDirectories(directory);
        foreach (string subDir in subDirectories)
        {
            SearchAnimationFiles(subDir, animationName, result);
        }
    }

    /// <summary>
    /// 清理“无名 AnimationEvent”：
    /// - functionName 为空 / 只包含空白字符
    /// </summary>
    private static bool TryRemoveUnnamedAnimationEvents(AnimationClip clip, out int removedCount)
    {
        removedCount = 0;
        if (clip == null) return false;

        AnimationEvent[] existing = AnimationUtility.GetAnimationEvents(clip) ?? Array.Empty<AnimationEvent>();
        if (existing.Length == 0) return false;

        List<AnimationEvent> kept = new List<AnimationEvent>(existing.Length);
        for (int i = 0; i < existing.Length; i++)
        {
            AnimationEvent e = existing[i];
            string fn = e != null ? e.functionName : null;
            if (string.IsNullOrWhiteSpace(fn))
            {
                removedCount++;
                continue;
            }
            kept.Add(e);
        }

        if (removedCount <= 0) return false;

        AnimationUtility.SetAnimationEvents(clip, kept.ToArray());
        return true;
    }

    private static (string animName, bool loopTime, bool ensureAttackEvents)? GetTargetForAnimName(
        (string animName, bool loopTime, bool ensureAttackEvents)[] targets,
        string animName)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (string.Equals(targets[i].animName, animName, StringComparison.OrdinalIgnoreCase))
                return targets[i];
        }
        return null;
    }

    private static bool TryFixMainObjectNameToMatchFilename(AnimationClip clip, string assetPath)
    {
        // assetPath: Assets/.../attack.anim  =>  filename: "attack"
        string filename = Path.GetFileNameWithoutExtension(assetPath);
        if (string.IsNullOrEmpty(filename))
            return false;

        if (clip.name == filename)
            return false;

        // 通过 SerializedObject 修改 m_Name，避免 “main object name ... should match ...” 的错误/警告
        var so = new SerializedObject(clip);
        SerializedProperty nameProp = so.FindProperty("m_Name");
        if (nameProp == null)
            return false;

        nameProp.stringValue = filename;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool TrySetLoopTime(AnimationClip clip, bool loopTime)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        if (settings.loopTime == loopTime)
            return false;

        settings.loopTime = loopTime;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return true;
    }

    private static bool TryEnsureAttackEventsNoDuplicate(AnimationClip clip)
    {
        // 事件添加功能保持不变：缺少就补；但绝不重复补（同 functionName 多个只保留一个）
        var existing = AnimationUtility.GetAnimationEvents(clip) ?? Array.Empty<AnimationEvent>();
        var list = new List<AnimationEvent>(existing);
        bool modified = false;

        // 先按 functionName 去重：Attack_Enter 保留最早的一个，Attack_End 保留最晚的一个
        modified |= DedupEventByNameKeepEarliest(list, "Attack_Enter");
        modified |= DedupEventByNameKeepLatest(list, "Attack_End");

        // 若仍不存在，则补齐（时间点只在新增时写入，避免改动既有配置）
        if (!ContainsEventName(list, "Attack_Enter"))
        {
            list.Add(new AnimationEvent
            {
                functionName = "Attack_Enter",
                time = GetSafeTimeNearStart(clip.length),
            });
            modified = true;
        }

        if (!ContainsEventName(list, "Attack_End"))
        {
            list.Add(new AnimationEvent
            {
                functionName = "Attack_End",
                time = GetSafeTimeNearEnd(clip.length),
            });
            modified = true;
        }

        // 保持 Unity 的常见习惯：按时间排序
        list.Sort((a, b) => a.time.CompareTo(b.time));

        if (modified)
        {
            AnimationUtility.SetAnimationEvents(clip, list.ToArray());
        }

        return modified;
    }

    private static bool ContainsEventName(List<AnimationEvent> events, string functionName)
    {
        for (int i = 0; i < events.Count; i++)
        {
            if (events[i] != null && events[i].functionName == functionName)
                return true;
        }
        return false;
    }

    private static bool DedupEventByNameKeepEarliest(List<AnimationEvent> events, string functionName)
    {
        int keepIndex = -1;
        float keepTime = float.MaxValue;
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e == null || e.functionName != functionName)
                continue;
            if (e.time < keepTime)
            {
                keepTime = e.time;
                keepIndex = i;
            }
        }

        if (keepIndex < 0)
            return false;

        bool removed = false;
        for (int i = events.Count - 1; i >= 0; i--)
        {
            var e = events[i];
            if (e == null || e.functionName != functionName)
                continue;
            if (i != keepIndex)
            {
                events.RemoveAt(i);
                removed = true;
                if (i < keepIndex)
                    keepIndex--;
            }
        }
        return removed;
    }

    private static bool DedupEventByNameKeepLatest(List<AnimationEvent> events, string functionName)
    {
        int keepIndex = -1;
        float keepTime = float.MinValue;
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e == null || e.functionName != functionName)
                continue;
            if (e.time > keepTime)
            {
                keepTime = e.time;
                keepIndex = i;
            }
        }

        if (keepIndex < 0)
            return false;

        bool removed = false;
        for (int i = events.Count - 1; i >= 0; i--)
        {
            var e = events[i];
            if (e == null || e.functionName != functionName)
                continue;
            if (i != keepIndex)
            {
                events.RemoveAt(i);
                removed = true;
                if (i < keepIndex)
                    keepIndex--;
            }
        }
        return removed;
    }

    private static float GetSafeTimeNearStart(float length)
    {
        // AnimationEvent 触发要求：0 < time < length
        if (length <= 0f)
            return 0f;
        if (length <= 0.02f)
            return length * 0.5f;
        return 0.01f;
    }

    private static float GetSafeTimeNearEnd(float length)
    {
        if (length <= 0f)
            return 0f;
        if (length <= 0.02f)
            return length * 0.5f;
        return Mathf.Max(0.01f, length - 0.01f);
    }

    private static bool TryFixControllerStateMotions(AnimatorController controller, string controllerPath)
    {
        // “同节点”理解为：同一个 controller 所在目录下的动画资源
        string folder = Path.GetDirectoryName(controllerPath)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(folder))
            return false;

        var clipMap = BuildClipMapInFolder(folder);
        bool modified = false;

        for (int i = 0; i < controller.layers.Length; i++)
        {
            AnimatorControllerLayer layer = controller.layers[i];
            if (layer.stateMachine == null)
                continue;

            modified |= FixStateMachineRecursive(layer.stateMachine, clipMap);
        }

        return modified;
    }

    private static Dictionary<string, AnimationClip> BuildClipMapInFolder(string folder)
    {
        // 用不区分大小写的 key，避免 Idle/idle 这种差异
        var map = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        string[] clipGuids = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder });
        for (int i = 0; i < clipGuids.Length; i++)
        {
            string clipPath = AssetDatabase.GUIDToAssetPath(clipGuids[i]);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null || string.IsNullOrEmpty(clip.name))
                continue;

            // 同名只取第一个（通常同目录不会有重复命名的 clip）
            if (!map.ContainsKey(clip.name))
                map.Add(clip.name, clip);
        }
        return map;
    }

    private static bool FixStateMachineRecursive(AnimatorStateMachine stateMachine, Dictionary<string, AnimationClip> clipMap)
    {
        bool modified = false;

        // 修复 states 的 motion
        ChildAnimatorState[] states = stateMachine.states;
        AnimatorState idleState = null;

        for (int i = 0; i < states.Length; i++)
        {
            AnimatorState state = states[i].state;
            if (state == null || string.IsNullOrEmpty(state.name))
                continue;

            // 先修复命名：atk -> attack（之后再按同名规则匹配动画）
            if (string.Equals(state.name, "atk", StringComparison.OrdinalIgnoreCase))
            {
                state.name = "attack";
                modified = true;
            }

            if (string.Equals(state.name, "idle", StringComparison.OrdinalIgnoreCase))
                idleState = state;

            // 避免误改 BlendTree（用户如果有 BlendTree，就不要强行替换）
            if (state.motion != null && !(state.motion is AnimationClip))
                continue;

            if (clipMap.TryGetValue(state.name, out var desiredClip) && desiredClip != null)
            {
                if (state.motion != desiredClip)
                {
                    state.motion = desiredClip;
                    modified = true;
                }
            }
        }

        // 默认状态尽量设为 idle（如果存在）
        if (idleState != null && stateMachine.defaultState != idleState)
        {
            stateMachine.defaultState = idleState;
            modified = true;
        }

        // 递归子 StateMachine
        ChildAnimatorStateMachine[] sms = stateMachine.stateMachines;
        for (int i = 0; i < sms.Length; i++)
        {
            if (sms[i].stateMachine == null)
                continue;
            modified |= FixStateMachineRecursive(sms[i].stateMachine, clipMap);
        }

        return modified;
    }
}

#endif

