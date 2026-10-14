using System.Collections.Generic;
using UnityEngine;

/// <summary>
///   角色动画
/// 长工
/// 2024-11-19 12:14
/// </summary>
public class HeroAnimator : BaseAnimator
{
    //
    private List<Transform> bodys;
    private List<Vector3> poss;
    private List<Vector3> rotations;

    public override void Init()
    {
        base.Init();
        this.bodys = new List<Transform>();
        this.poss = new List<Vector3>();
        this.rotations = new List<Vector3>();

        Transform body = this.transform.Find("body");
        int length = body.childCount;
        Transform child;
        for (int i = 0; i < length; i++)
        {
            child = body.GetChild(i);
            this.bodys.Add(child);
            this.poss.Add(child.localPosition);
            this.rotations.Add(child.localEulerAngles);
            for (int j = 0; j < child.childCount; j++)
            {
                this.bodys.Add(child.GetChild(j));
                this.poss.Add(child.GetChild(j).localPosition);
                this.rotations.Add(child.GetChild(j).localEulerAngles);
            }
        }

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    public void Attack_Exit()
    {
        // 这里编写你想要执行的代码
        // Debug.Log("Anim_DefaultAttack_Exit!");
    }
    public override void Attack_Enter()
    {
        // 这里编写你想要执行的代码
        // Debug.Log("Anim_DefaultAttack_Enter!");
        base.Attack_Enter();
    }

    /// <summary>
    /// 
    /// </summary>
    public override void Play(string animName)
    {
        // if (animName == this.animName)
        // {
        //     Debug.Log("重复播放：" + animName);
        // }
        // Debug.Log("播放：" + animName);
        base.Play(animName);
    }
    // public override void OnRevive()
    // {
    //     int length = this.bodys.Count;
    //     for (int i = 0; i < length; i++)
    //     {
    //         this.bodys[i].localPosition = this.poss[i];
    //         this.bodys[i].localEulerAngles = this.rotations[i];
    //     }
    //     base.OnRevive();
    // }
}