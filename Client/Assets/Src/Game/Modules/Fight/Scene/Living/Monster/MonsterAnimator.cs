using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-11-19 12:10
/// </summary>
public class MonsterAnimator : BaseAnimator
{

    public override void Init()
    {
        base.Init();
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    public override void Play(string animName)
    {

        if (animName == this.animName)
        {
            // Debug.Log("重复播放：" + animName);
            // return;
        }
        // Debug.Log("播放：" + animName);
        base.Play(animName);

    }
    public override void Attack_Enter()
    {
        base.Attack_Enter();
        // 这里编写你想要执行的代码
        // Debug.Log("Attack_Enter!");
        this.animName = "Attack_Enter";
    }
}