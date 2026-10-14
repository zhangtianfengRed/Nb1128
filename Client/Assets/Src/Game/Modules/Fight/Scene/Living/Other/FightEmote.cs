using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-12-09 19:48
/// </summary>
public class FightEmote : BaseUI
{
    //
    private Transform emoteTF;

    // 表情对应音效（需求：开心=7001，伤心=7002，不耐烦=7003）
    private const int Sfx_Happy = 7001;
    private const int Sfx_Sad = 7002;
    private const int Sfx_Impatient = 7003;

    public override void Init()
    {
        base.Init();
        this.emoteTF = this.transform.Find("Box/EmoteBox");
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();
        this.emoteTF.DOKill();
        this.gameObject.SetActive(false);
        TimeManager.Instance.RemoveLoop(this.Hide);

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetType(EFightEmoteType type)
    {
        TimeManager.Instance.RemoveLoop(this.Hide);
        this.emoteTF.DOKill();
        this.gameObject.SetActive(true);

        // 播放表情音效
        switch (type)
        {
            case EFightEmoteType.Happy:
                SoundMgr.Instance.Play(Sfx_Happy);
                break;
            case EFightEmoteType.Sad:
                SoundMgr.Instance.Play(Sfx_Sad);
                break;
            case EFightEmoteType.Impatient:
                SoundMgr.Instance.Play(Sfx_Impatient);
                break;
        }

        int index = (int)type;
        int length = this.emoteTF.childCount;
        for (int i = 0; i < length; i++)
        {
            this.emoteTF.GetChild(i).gameObject.SetActive(i == index);
        }
        this.emoteTF.DOShakePosition(0.2f, strength: 0.1f, vibrato: 10, randomness: 90)
           .SetLoops(-1, LoopType.Yoyo)  // 无限循环，往返模式
            .SetEase(Ease.Linear);


        TimeManager.Instance.Once(3, this.Hide);
    }
}