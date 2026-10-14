using UnityEngine;
using UnityEngine.EventSystems;

public class Joysticks : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Canvas cs;
    public Transform stick;
    public float max_R = 80;
    public float min_R = 25;
    //
    private bool isStart = true;

    private Vector2 touch_dir = Vector2.zero;
    public Vector2 dir
    {
        get
        {
            return this.touch_dir;
        }
    }

    // Use this for initialization
    void Start()
    {
        this.cs = GameObject.Find("SceneCanvas").GetComponent<Canvas>();
        // this.isStart = true;
        // this.stick.localPosition = Vector2.zero;
        // this.touch_dir = Vector2.zero;

        // this.on_stick_end_drag();
    }

    // Update is called once per frame
    // void Update()
    void LateUpdate()
    {
        if (!this.isStart)
        {
            return;
        }
        // EventMgr.Instance.Emit("JoyStick", this.touch_dir);
        this.on_stick_drag();
        FightUIMgr.Instance.OnChangeJoyStick(this.touch_dir);
    }

    public void on_stick_drag()
    {
        Vector2 pos = Vector2.zero;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(this.transform as RectTransform, Input.mousePosition, this.cs.worldCamera, out pos);

        float len = pos.magnitude;
        if (len <= this.min_R)
        {
            this.touch_dir = Vector2.zero;
        }
        else
        {
            this.touch_dir.x = pos.x / len; // cos(r)
            this.touch_dir.y = pos.y / len; // (sinr) cos^2 + sin ^ 2 = 1;
        }

        // 归一化, 

        if (len >= this.max_R)
        { // this.max_R / len = x` / x = y` / y;
            pos.x = pos.x * this.max_R / len;
            pos.y = pos.y * this.max_R / len;
        }

        this.stick.localPosition = pos;
    }

    public void on_stick_end_drag()
    {
        this.stick.localPosition = Vector2.zero;
        this.touch_dir = Vector2.zero;
        // this.Hide();
        this.gameObject.SetActive(false);

        Debug.Log("Joysticks隐藏");

    }

    /// <summary>
    /// 
    /// </summary>
    public void Show()
    {
        if (this.isStart)
        {
            return;
        }
        this.gameObject.SetActive(true);
        // this.on_stick_drag();
        Debug.Log("Joysticks显示");
        FightUIMgr.Instance.OnStartJoyStick();
        this.isStart = true;
    }
    public void Hide()
    {
        if (!this.isStart)
        {
            return;
        }
        // this.gameObject.SetActive(false);
        this.on_stick_end_drag();
        FightUIMgr.Instance.OnEndJoyStick();
        this.isStart = false;

    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();
        // this.Hide();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();

    }
}
