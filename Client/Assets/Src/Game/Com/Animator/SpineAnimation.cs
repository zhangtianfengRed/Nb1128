using Spine;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-28 10:52
/// </summary>
public class SpineAnimation : BaseUI
{
    // private SkeletonAnimation skeletonAnimation;
    //
    private FunctionUtils.Handler completeCallback;
    private string completeCallbackName;

    public override void Init()
    {
        base.Init();
        // this.skeletonAnimation = this.GetComponent<SkeletonAnimation>();

    }
    public override void Show()
    {
        base.Show();
        // this.skeletonAnimation.state.Complete += OnSpineAnimationComplete;//动作完成后的回调

    }
    public override void Hide()
    {
        base.Hide();
        // this.skeletonAnimation.state.Complete -= OnSpineAnimationComplete;//动作完成后的回调
        this.Clear();
    }

    /// <summary>
    /// 
    /// </summary>

    private void OnSpineAnimationComplete(TrackEntry trackEntry)
    {
        if (trackEntry.Animation.Name == this.completeCallbackName)//break事件名
        {
            // if (completeCallback != null)
            {
                // Debug.Log("事件名" + this.completeCallbackName);
                completeCallback();
                this.Clear();
            }
        }
    }

    public void PlayAnim(ERoleStateType animName, bool loop)
    {
        this.Clear();
        // this.skeletonAnimation.state.SetAnimation(0, animName.ToString(), loop);
    }
    public void PlayAnim(ERoleStateType animName, FunctionUtils.Handler completeCallback)
    {
        this.completeCallback = completeCallback;
        this.completeCallbackName = animName.ToString();
        // this.skeletonAnimation.state.SetAnimation(0, animName.ToString(), false);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSpeed(float val)
    {
        // this.skeletonAnimation.timeScale = val;
    }
    /// <summary>
    /// 
    /// </summary>
    private void Clear()
    {
        this.completeCallback = null;
        this.completeCallbackName = "";
    }
}