using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-01-22 16:59
/// </summary>
public class TimeHide : MonoBehaviour
{
    private float time = 1;
    private float currtime = 0;
    void Start()
    {
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetTime(float val)
    {
        this.time = val;
        this.currtime = 0;
    }
    void Update()
    {
        this.currtime += Time.deltaTime;
        if (this.currtime >= time)
        {
            this.Hide();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void Hide()
    {
        this.gameObject.SetActive(false);
        Destroy(this);
    }

    /// <summary>
    /// 
    /// </summary>
    public static void Add(GameObject gameObject, float time)
    {
        if (gameObject.GetComponent<TimeHide>())
        {
            gameObject.GetComponent<TimeHide>().SetTime(time);
        }
        else
        {
            gameObject.AddComponent<TimeHide>().SetTime(time);
        }
    }
}