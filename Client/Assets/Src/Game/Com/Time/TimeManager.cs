using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 定时任务模块
/// </summary>
public class TimeManager : UnitySingleton<TimeManager>
{
    /// <summary>  
    /// 定时任务列表  
    /// </summary>  
    private List<TimeTask> taskTimeList = new List<TimeTask>();
    private List<TimeTask> taskFrameList = new List<TimeTask>();//帧事件

    /// <summary>  
    ///  定时重复执行(基于帧率)。
    /// </summary>  
    /// <param name="timeDelay">延时执行时间间隔--秒</param>  
    /// <param name="repeat">是否可以重复执行</param>  
    /// <param name="timeTaskCallback">执行回调</param>  
    public void FrameLoop(float timeDelay, int repeatCount, TimeTaskDelegate timeTaskCallback)
    {
        AddFrameTask(new TimeTask(timeDelay, repeatCount, timeTaskCallback));
    }
    public void FrameOnce(float timeDelay, TimeTaskDelegate timeTaskCallback)
    {
        AddFrameTask(new TimeTask(timeDelay, 1, timeTaskCallback));
    }
    private void AddFrameTask(TimeTask taskToAdd)
    {
        if (taskFrameList.Contains(taskToAdd) || taskToAdd == null) return;
        taskFrameList.Add(taskToAdd);
    }

    /// <summary>  
    /// 定时重复执行(基于时间)。
    /// <param name="timeDelay">延时执行时间间隔--秒</param>  
    /// <param name="repeatCount">是否可以重复执行</param>  int.MaxValue
    /// <param name="timeTaskCallback">执行回调</param>  
    /// </summary>  
    public void Loop(float timeDelay, int repeatCount, TimeTaskDelegate timeTaskCallback)
    {
        AddTask(new TimeTask(timeDelay, repeatCount, timeTaskCallback));
    }
    public void Loop(float timeDelay, TimeTaskDelegate timeTaskCallback)
    {
        AddTask(new TimeTask(timeDelay, int.MaxValue, timeTaskCallback));
    }
    public void Once(float timeDelay, TimeTaskDelegate timeTaskCallback)
    {
        AddTask(new TimeTask(timeDelay, 1, timeTaskCallback));
    }

    /// <summary>
    /// 一次执行（不受 Time.timeScale 影响，使用 Time.unscaledDeltaTime）
    /// 适用：死亡回收、UI提示等不应因暂停/倍速而“卡住”的逻辑。
    /// </summary>
    public void OnceUnscaled(float timeDelay, TimeTaskDelegate timeTaskCallback)
    {
        AddTask(new TimeTask(timeDelay, 1, timeTaskCallback, useUnscaledTime: true));
    }

    /// <summary>
    /// 循环执行（不受 Time.timeScale 影响，使用 Time.unscaledDeltaTime）
    /// </summary>
    public void LoopUnscaled(float timeDelay, int repeatCount, TimeTaskDelegate timeTaskCallback)
    {
        AddTask(new TimeTask(timeDelay, repeatCount, timeTaskCallback, useUnscaledTime: true));
    }

    public void LoopUnscaled(float timeDelay, TimeTaskDelegate timeTaskCallback)
    {
        AddTask(new TimeTask(timeDelay, int.MaxValue, timeTaskCallback, useUnscaledTime: true));
    }
    private void AddTask(TimeTask taskToAdd)
    {
        if (taskTimeList.Contains(taskToAdd) || taskToAdd == null) return;
        taskTimeList.Add(taskToAdd);
    }
    public bool hasTask(TimeTaskDelegate taskToRemove)
    {
        if (taskTimeList.Count == 0 || taskToRemove == null) return false;
        for (var i = 0; i < taskTimeList.Count; i++)
        {
            TimeTask item = taskTimeList[i];
            if (item.timeTaskCallBack == taskToRemove)
                return true;
        }
        return false;
    }
    /// <summary>  
    /// 移除定时任务  
    /// </summary>  
    /// <param name="taskToRemove"></param>  
    /// <returns></returns>  
    public bool RemoveLoop(TimeTaskDelegate taskToRemove)
    {
        if (taskTimeList.Count == 0 || taskToRemove == null) return false;
        for (var i = 0; i < taskTimeList.Count; i++)
        {
            TimeTask item = taskTimeList[i];
            if (item.timeTaskCallBack == taskToRemove)
                return taskTimeList.Remove(item);
        }
        return false;
    }
    /// <summary>  
    /// 移除帧任务  
    /// </summary>  
    /// <param name="taskToRemove"></param>  
    /// <returns></returns>  
    public bool RemoveFrameLoop(TimeTaskDelegate taskToRemove)
    {
        if (taskFrameList.Count == 0 || taskToRemove == null) return false;
        for (var i = 0; i < taskFrameList.Count; i++)
        {
            TimeTask item = taskFrameList[i];
            if (item.timeTaskCallBack == taskToRemove)
                return taskFrameList.Remove(item);
        }
        return false;
    }

    // void Update()
    // {
    //     Tick();
    //     FrameTick();
    // }
    void LateUpdate()
    {
        Tick();
        FrameTick();
    }

    private static string SafeToString(object obj)
    {
        if (obj == null) return "<null>";
        try { return obj.ToString(); }
        catch { return "<toString_error>"; }
    }

    private static string GetCallbackDebugInfo(TimeTaskDelegate cb)
    {
        if (cb == null) return "<null_callback>";
        try
        {
            var m = cb.Method;
            string methodSig = m != null
                ? $"{m.DeclaringType?.FullName ?? "<unknown_type>"}.{m.Name}"
                : "<unknown_method>";

            object target = cb.Target;
            if (target == null) return $"{methodSig} target=<null>";

            // BasePanel：补充逻辑显示状态，便于定位“面板已 Hide 但回调仍触发”的晚到问题
            if (target is BasePanel bp)
            {
                string pid = "unknown";
                try { pid = bp.panelId.ToString(); } catch { pid = "pid_err"; }
                return $"{methodSig} target=BasePanel({bp.GetType().FullName}) isShow={bp.IsShow} panelId={pid}";
            }

            // Unity “伪 null”：被 Destroy 的对象在 C# 层仍有引用，但 (uo == null) 会返回 true
            if (target is UnityEngine.Object uo)
            {
                bool destroyed = (uo == null);
                string name = destroyed ? "<destroyed>" : uo.name;
                int id = destroyed ? 0 : uo.GetInstanceID();
                return $"{methodSig} target=UnityObject({uo.GetType().FullName}) name={name} id={id} destroyed={destroyed}";
            }

            return $"{methodSig} target={target.GetType().FullName} value={SafeToString(target)}";
        }
        catch
        {
            return "<callback_debug_error>";
        }
    }

    private static string GetEnvDebugInfo()
    {
        try
        {
            string scene = "";
            try { scene = SceneManager.GetActiveScene().name; } catch { scene = "<scene_err>"; }
            return $"frame={Time.frameCount} timeScale={Time.timeScale} dt={Time.deltaTime} unscaledDt={Time.unscaledDeltaTime} scene={scene}";
        }
        catch
        {
            return "frame=<err>";
        }
    }

    /// <summary>  
    /// 执行定时任务  
    /// </summary>  
    private void Tick()
    {
        if (taskTimeList == null || taskTimeList.Count == 0) return;
        // 使用反向遍历，避免在回调中修改列表时导致索引越界
        for (var i = taskTimeList.Count - 1; i >= 0; i--)
        {
            // 检查索引是否仍然有效（防止回调中修改列表导致索引越界）
            if (i >= taskTimeList.Count) continue;
            
            TimeTask task = taskTimeList[i];
            float dt = task.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            task.timeDelay -= dt;
            if (task.timeDelay <= 0)
            {
                // if (task.repeat && task.repeatCount != -1)
                // {
                //     task.repeatCount--;
                //     if (task.repeatCount < 0)
                //     {
                //         taskList.Remove(task);
                //         continue;
                //     }
                // }
                task.repeatCount--;
                if (task.timeTaskCallBack != null)
                {
                    try
                    {
                        task.timeTaskCallBack();
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(
                            "[TimeManager.Tick] exception in callback\n" +
                            $"ex={e.GetType().Name}: {e.Message}\n" +
                            $"cb={GetCallbackDebugInfo(task.timeTaskCallBack)}\n" +
                            $"task={{delay={task.timeDelay}, delayOnly={task.timeDelayOnly}, repeatLeft={task.repeatCount}, useUnscaled={task.useUnscaledTime}}} " +
                            $"listCount={taskTimeList?.Count ?? -1} index={i}\n" +
                            $"{GetEnvDebugInfo()}\n" +
                            $"{e.StackTrace}"
                        );
                    }
                }
                if (task.repeatCount <= 0)
                {
                    // 回调中可能会调用 TimeManager.RemoveLoop(...) 修改 taskTimeList（例如死亡回收时 Hide 会移除任务）。
                    // 为避免“二次 RemoveAt(i) 误删了别的任务”，这里用引用校验/按对象删除。
                    if (i >= 0 && i < taskTimeList.Count && ReferenceEquals(taskTimeList[i], task))
                    {
                        taskTimeList.RemoveAt(i);
                    }
                    else
                    {
                        // 若任务已在回调中被移除，Remove 将返回 false，不影响逻辑。
                        taskTimeList.Remove(task);
                    }
                }
                else
                {
                    // if (!task.repeat)
                    // {
                    //     taskList.Remove(task);
                    //     continue;
                    // }
                    task.timeDelay = task.timeDelayOnly;
                }
            }
        }
    }

    /// <summary>  
    /// 执行定时任务  
    /// </summary>  
    private void FrameTick()
    {
        if (taskFrameList == null || taskFrameList.Count == 0) return;
        // 使用反向遍历，避免在回调中修改列表时导致索引越界
        for (var i = taskFrameList.Count - 1; i >= 0; i--)
        {
            // 检查索引是否仍然有效（防止回调中修改列表导致索引越界）
            if (i >= taskFrameList.Count) continue;
            
            TimeTask task = taskFrameList[i];
            task.timeDelay--;
            if (task.timeDelay <= 0)
            {
                task.repeatCount--;
                if (task.timeTaskCallBack != null)
                {
                    try
                    {
                        task.timeTaskCallBack();
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(
                            "[TimeManager.FrameTick] exception in callback\n" +
                            $"ex={e.GetType().Name}: {e.Message}\n" +
                            $"cb={GetCallbackDebugInfo(task.timeTaskCallBack)}\n" +
                            $"task={{delay={task.timeDelay}, delayOnly={task.timeDelayOnly}, repeatLeft={task.repeatCount}, useUnscaled={task.useUnscaledTime}}} " +
                            $"listCount={taskFrameList?.Count ?? -1} index={i}\n" +
                            $"{GetEnvDebugInfo()}\n" +
                            $"{e.StackTrace}"
                        );
                    }
                }
                if (task.repeatCount <= 0)
                {
                    // 同 Tick：避免回调中修改列表导致 RemoveAt(i) 误删
                    if (i >= 0 && i < taskFrameList.Count && ReferenceEquals(taskFrameList[i], task))
                    {
                        taskFrameList.RemoveAt(i);
                    }
                    else
                    {
                        taskFrameList.Remove(task);
                    }
                }
                else
                {
                    task.timeDelay = task.timeDelayOnly;
                }
            }
        }
    }

    /// <summary>
    /// 获取标准时间戳（Unix时间戳，单位：秒）
    /// 如果是抖音或微信小游戏平台，则通过SDK获取服务器时间，否则使用本地时间
    /// </summary>
    /// <returns>Unix时间戳（秒）</returns>
    public long GetStandardTimestamp()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // WebGL平台下判断是否为抖音或微信小游戏
#if DOUYIN_MINIGAME
        // 抖音小游戏平台 - 通过抖音SDK获取服务器时间
        return GetDouyinServerTimestamp();
#else
        // 其他WebGL平台（包括微信小游戏）
        // 注意：如果需要支持微信小游戏，请添加 WECHAT_MINIGAME 宏定义
        // 并在下面的 GetWeChatServerTimestamp 方法中实现微信SDK调用
        if (IsWeChatMiniGame())
        {
            return GetWeChatServerTimestamp();
        }
        // 使用本地时间
        return GetLocalTimestamp();
#endif
#else
        // 非WebGL平台，使用本地时间
        return GetLocalTimestamp();
#endif
    }

    /// <summary>
    /// 判断当前是否运行在微信小游戏平台（运行时判断）
    /// </summary>
    /// <returns>是否为微信小游戏平台</returns>
    private bool IsWeChatMiniGame()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // 通过检查全局对象来判断是否为微信小游戏环境
        // 微信小游戏环境中存在 wx 全局对象
        try
        {
            // 这里可以通过检查 JavaScript 环境来判断
            // 由于不能使用JS代码，这里暂时返回false，需要根据实际情况调整
            // 如果需要运行时判断，可以通过SDK提供的C#接口来判断
            return false;
        }
        catch
        {
            return false;
        }
#else
        return false;
#endif
    }

    /// <summary>
    /// 获取本地时间戳（Unix时间戳，单位：秒）
    /// </summary>
    /// <returns>Unix时间戳（秒）</returns>
    private long GetLocalTimestamp()
    {
        TimeSpan ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
        return Convert.ToInt64(ts.TotalSeconds);
    }

#if DOUYIN_MINIGAME
    /// <summary>
    /// 通过抖音SDK获取服务器时间戳（Unix时间戳，单位：秒）
    /// 注意：此方法需要使用抖音SDK的C#接口，请根据SDK文档实现
    /// </summary>
    /// <returns>Unix时间戳（秒）</returns>
    private long GetDouyinServerTimestamp()
    {
        try
        {
            // TODO: 根据抖音SDK文档，使用C#接口获取服务器时间
            // 例如：
            // if (TTSDK.TTPlatform.IsWebGL())
            // {
            //     // 使用抖音SDK的C#接口获取服务器时间
            //     // var serverTime = TTSDK.TTAPI.GetServerTime();
            //     // return serverTime / 1000; // 转换为秒
            // }
            
            // 暂时使用本地时间作为fallback
            Debug.LogWarning("[TimeManager] 抖音SDK获取服务器时间未实现，使用本地时间");
            return GetLocalTimestamp();
        }
        catch (Exception e)
        {
            Debug.LogError($"[TimeManager] 获取抖音服务器时间失败: {e.Message}");
            return GetLocalTimestamp();
        }
    }
#endif

    /// <summary>
    /// 通过微信小游戏SDK获取服务器时间戳（Unix时间戳，单位：秒）
    /// 注意：此方法需要使用微信SDK的C#接口，请根据SDK文档实现
    /// 如果需要编译时条件判断，请在项目设置中添加 WECHAT_MINIGAME 宏定义
    /// </summary>
    /// <returns>Unix时间戳（秒）</returns>
    private long GetWeChatServerTimestamp()
    {
        try
        {
            // TODO: 根据微信小游戏SDK文档，使用C#接口获取服务器时间
            // 例如：
            // 如果使用微信小游戏SDK的C#封装：
            // var systemInfo = WX.GetSystemInfoSync();
            // if (systemInfo != null && systemInfo.serverTime != null)
            // {
            //     return systemInfo.serverTime / 1000; // 转换为秒
            // }
            //
            // 或者如果有专门的获取服务器时间接口：
            // long serverTimestamp = WX.GetServerTime();
            // return serverTimestamp / 1000; // 转换为秒
            
            // 暂时使用本地时间作为fallback
            Debug.LogWarning("[TimeManager] 微信SDK获取服务器时间未实现，使用本地时间");
            return GetLocalTimestamp();
        }
        catch (Exception e)
        {
            Debug.LogError($"[TimeManager] 获取微信服务器时间失败: {e.Message}");
            return GetLocalTimestamp();
        }
    }

}
