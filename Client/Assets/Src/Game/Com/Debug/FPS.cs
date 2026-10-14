using UnityEngine;

public class FPS : MonoBehaviour
{
    //
    // public bool isOpen;

    /// <summary>
    /// 上一次更新帧率的时间
    /// </summary>
    private float m_lastUpdateShowTime = 0f;
    /// <summary>
    /// 更新显示帧率的时间间隔
    /// </summary>
    private readonly float m_updateTime = 0.5f;
    /// <summary>
    /// 帧数
    /// </summary>
    private int m_frames = 0;
    /// <summary>
    /// 帧间间隔
    /// </summary>
    private float m_frameDeltaTime = 0;
    private float m_FPS = 0;
    private Rect m_fps, m_dtime;
    private GUIStyle m_style = new GUIStyle();

    private void OnEnable()
    {
#if !UNITY_EDITOR
        // 即便外部脚本尝试重新打开，也强制关闭
        this.enabled = false;
#endif
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
#if !UNITY_EDITOR
        // 统一平台规则：FPS 显示仅在 Editor 下生效
        this.enabled = false;
#endif
    }

    void Start()
    {
        m_lastUpdateShowTime = Time.realtimeSinceStartup;

        m_fps = new Rect(Screen.width - 180, 20, 100, 100);
        m_dtime = new Rect(0, 100, 100, 100);
        m_style.fontSize = 40;
        m_style.normal.textColor = Color.red;
    }

    void Update()
    {
        // if (!isOpen)
        // {
        //     return;
        // }
        m_frames++;
        if (Time.realtimeSinceStartup - m_lastUpdateShowTime >= m_updateTime)
        {
            m_FPS = m_frames / (Time.realtimeSinceStartup - m_lastUpdateShowTime);
            m_frameDeltaTime = (Time.realtimeSinceStartup - m_lastUpdateShowTime) / m_frames;
            m_frames = 0;
            m_lastUpdateShowTime = Time.realtimeSinceStartup;
            //Debug.Log("FPS: " + m_FPS + "，间隔: " + m_FrameDeltaTime);
        }
    }

    void OnGUI()
    {
        // if (isOpen)
        GUI.Label(m_fps, "FPS: " + (int)m_FPS, m_style);
        // GUI.Label(m_dtime, "间隔: " + m_frameDeltaTime, m_style);
    }
    /// <summary>
    /// 
    /// </summary>
    public void Clear()
    {
        // GUI
    }
}
