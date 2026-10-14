/// <summary>
/// 
/// 长工
/// 2023-06-10 11:10
/// </summary>
public class GameSoundData : BaseData
{
    // public bool bgMusicClose;
    // public bool seaSoundClose;//场景音效
    // private int digNum = 1;    //是否播放挖掘

    // public bool IsDigClose
    // {
    //     get => (digNum != 0 || seaSoundClose); set
    //     {
    //         digNum += value ? 1 : -1;
    //         // if (digNum > 0) digNum = 0;
    //     }
    // }

    public override void Init()
    {
        base.Init();

    }
    public override void OnReset()
    {
        base.OnReset();
        // this.bgMusicClose = false;
        // this.seaSoundClose = false;
        // this.digNum = -1;
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnChangeSeaSoundClose(bool flag)
    // {
    //     this.seaSoundClose = flag;
    // }

}