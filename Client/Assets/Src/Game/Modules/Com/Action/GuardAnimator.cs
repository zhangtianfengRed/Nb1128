using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 
/// 长工
/// 2025-03-12 22:45
/// </summary>
public class GuardAnimator : BaseAnimator
{
    private UnityAction AttackExit;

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
    public void SetAttackExit(UnityAction attackEnd)
    {
        this.AttackExit = attackEnd;
    }

    public virtual void Attack_Exit()
    {
        // 这里编写你想要执行的代码
        // Debug.Log("Attack_Exit!");
        this.AttackExit?.Invoke();
        // this.attackBack = null;
    }

}