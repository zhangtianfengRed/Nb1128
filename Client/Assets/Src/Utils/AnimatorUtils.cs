using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2022-10-28 11:22
/// </summary>
public class AnimatorUtils
{
    public static void AddClipEvent(AnimationClip clip, string eventFunctionName, float time)
    {
        AnimationEvent _event = new AnimationEvent();
        _event.functionName = eventFunctionName;
        _event.time = time;
        clip.AddEvent(_event);
    }
    /** 当前动作片段时长-秒 */
    public static AnimationClip GetClipByName(Animator animator, string name)
    {
        if (animator == null) return null;
        if (animator.runtimeAnimatorController == null) return null;
        if (string.IsNullOrEmpty(name)) return null;
        AnimationClip currClip = null;
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        if (clips == null) return null;
        foreach (AnimationClip clip in clips)
        {
            if (clip.name.Equals(name))
            {
                currClip = clip;
                break;
            }
        }
        return currClip;
    }

    /** 当前动作片段时长-秒 */
    public static float GetLengthByName(Animator animator, string name)
    {
        if (animator == null) return 0;
        if (animator.runtimeAnimatorController == null) return 0;
        if (string.IsNullOrEmpty(name)) return 0;
        float length = 0;
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        if (clips == null) return 0;
        foreach (AnimationClip clip in clips)
        {
            if (clip.name.Equals(name))
            {
                length = clip.length;
                break;
            }
        }
        // Debug.Log(length);
        return length;
    }
    /** 当前动作片段时长-秒 */
    public static float GetLengthByIndex(Animator animator, int index)
    {
        if (animator == null) return 0;
        if (animator.runtimeAnimatorController == null) return 0;
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        if (clips == null) return 0;
        if (index < 0 || index >= clips.Length) return 0;
        // foreach (AnimationClip clip in clips)
        // {
        //     if (clip.name.Equals(name))
        //     {
        //         length = clip.length;
        //         break;
        //     }
        // }
        // Debug.Log(length);
        return clips[index].length;
    }
    /// <summary>
    /// 设置单个动作的速度 _speed=最终动作时间
    /// </summary>
    // public static void SetAnimatorSpeed(Animator animator, string _stateName, float _speed, int _layer = 0)
    // {
    //     AnimatorController animController = animator.runtimeAnimatorController as AnimatorController;
    //     for (int i = 0; i < animController.layers[_layer].stateMachine.states.Length; i++)
    //     {
    //         if (animController.layers[_layer].stateMachine.states[i].state.name == _stateName)
    //         {

    //             animController.layers[_layer].stateMachine.states[i].state.speed = animController.layers[_layer].stateMachine.states[i].state.motion.averageDuration / _speed;
    //         }
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // public static float GetAnimatorController(Animator animator, string name)
    // {
    //     string assetPath = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
    //     AnimatorController animatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath);
    //     float length = 0;
    //     foreach (var layer in animatorController.layers)
    //     {
    //         foreach (var state in layer.stateMachine.states)

    //         {
    //             if (state.state.name.Equals(name))
    //             {
    //                 length = state.state.motion.averageDuration;
    //                 break;
    //             }
    //         }
    //     }
    //     return length;
    // }
}