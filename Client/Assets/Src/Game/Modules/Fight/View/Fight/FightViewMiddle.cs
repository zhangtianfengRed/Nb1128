using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-09-06 20:36
/// </summary>
public class FightViewMiddle : BaseFightView
{
    private Transform bg;
    private Joysticks joystick;

    public override void Init()
    {
        this.ui = this.transform.Find("middle").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.up * 300;

        this.bg = this.transform.Find("bg");
        this.joystick = this.ui.transform.Find("joystick").GetComponent<Joysticks>();

    }
    public override void Show()
    {
        base.Show();
        FightUIMgr.Instance.CloseJoyStick += this.OnCloseJoyStick;
        // SceneClick.Instance.MouseButtonDown += this.OnMouseButtonDown;
        // SceneClick.Instance.MouseButtonUp += this.OnMouseButtonUp;

    }
    public override void Hide()
    {
        base.Hide();
        FightUIMgr.Instance.CloseJoyStick -= this.OnCloseJoyStick;
        // SceneClick.Instance.MouseButtonDown -= this.OnMouseButtonDown;
        // SceneClick.Instance.MouseButtonUp -= this.OnMouseButtonUp;

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnMouseButtonDown()
    {
        // Debug.Log("点击场景" + this.mapData.isPause);
        if (this.mapData.isPause)
        {
            return;
        }
        Vector3 vector3 = Input.mousePosition;
        // vector3 = Vector3Utils.UIToScenesPoint(vector3);

        vector3.x -= GameConfig.Instance.halfUIWidth;
        vector3.y -= GameConfig.Instance.halfUIHeight;
        vector3 /= GameConfig.Instance.uiSizeY;
        // Debug.Log(GameConfig.Instance.halfUIHeight);
        Debug.Log(vector3);
        this.joystick.transform.localPosition = vector3;
        // this.joystick.transform.position = vector3;
        this.joystick.Show();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnMouseButtonUp()
    {
        this.joystick.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCloseJoyStick()
    {
        this.joystick.Hide();
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnChangePos(Vector2 vector2)
    {
        // this.ui.transform.localPosition = -vector2;
        // this.bg.transform.localPosition = -vector2;
    }

    public override void OnStartNextLevelStep()
    {
        base.OnStartNextLevelStep();
        // this.dragView.OnStartNextLevelStep();
        // this.operateView.OnStartNextLevelStep();
        // this.OnChangePos(Vector2.zero);
    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();
        // this.dragView.OnStartAttack();
        // this.operateView.OnStartAttack();

    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        // this.dragView.OnStopAttack();
        // this.operateView.OnStopAttack();

    }

    public override void OnStartFight()
    {
        base.OnStartFight();

        this.joystick.Hide();
        // this.OnChangeCarHp(CarMgr.Instance.data.hp, CarMgr.Instance.data.hp);
        // this.OnChangeCarShield(CarMgr.Instance.data.currShield, CarMgr.Instance.data.ShieldMax);

        // this.OnChangeTreasureBoxlv();
    }
    public override void OnEndFight()
    {
        base.OnEndFight();
        this.OnChangePos(Vector2.zero);

    }

}