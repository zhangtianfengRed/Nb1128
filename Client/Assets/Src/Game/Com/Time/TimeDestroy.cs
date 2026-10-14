using UnityEngine;

/// <summary>
/// 定时销毁
/// 长工
/// 2023-10-18 10:51
/// </summary>
public class TimeDestroy : MonoBehaviour
{
    //
    public float time = 1;
    void Start()
    {
        TimeManager.Instance.Once(1, this.Hide);
    }
    /// <summary>
    /// 
    /// </summary>
    private void Hide()
    {
        Destroy(this.gameObject);
    }

    /// <summary>
    /// 
    /// </summary>
    public static void Add(GameObject gameObject, float time)
    {
        gameObject.AddComponent<TimeDestroy>().time = time;
    }
}