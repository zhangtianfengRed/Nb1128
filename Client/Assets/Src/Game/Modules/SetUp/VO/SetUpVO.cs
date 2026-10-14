/// <summary>
/// 
/// 长工
/// 2023-07-05 16:57
/// </summary>
public class SetUpVO : BaseVO
{
    //
    private int music;//音乐
    private int sound;//音效
    private int vibrate;//振动

    public int Music { get => music; set { music = value; this.saveData(); } }

    public int Sound { get => sound; set { sound = value; this.saveData(); } }
    public int Vibrate { get => vibrate; set { vibrate = value; this.saveData(); } }

    public SetUpVO(string nameId = "SetUpVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.sound = 0;
        this.music = 0;
        this.vibrate = 0;
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<SetUpVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<SetUpVO>(this, this.nameId);
    }

}