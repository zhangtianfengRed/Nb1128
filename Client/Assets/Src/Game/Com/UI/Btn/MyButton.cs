using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-10-22 20:43
/// </summary>
// [RequireComponent(typeof(Button))]
// [System.Serializable] // 确保该类的实例可以被序列化
[AddComponentMenu("UI/MyButton")]

public class MyButton : Button
{


    [SerializeField] private int soundId = 1;
    // [SerializeField] private int _newNumber;

    public override void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
    {
        // 在这里写你自定义的按下逻辑
        GameLog.Log(this.name + "按钮按下 soundId=" + soundId);
        if (soundId != 0)
            SoundMgr.Instance.Play(soundId);
        // 如果需要继续原有的按下行为，可以调用基类的OnPointerDown
        base.OnPointerClick(eventData);
    }

}