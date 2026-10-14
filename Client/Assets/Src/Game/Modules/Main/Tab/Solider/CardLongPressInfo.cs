using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 编辑队伍界面的长按详情触发器。
/// 按下超过 LongPressSeconds 判定为长按：弹出卡牌详情（SoliderInfoOverlay），
/// 并通过 onLongPress 通知宿主取消本次"点按选中/交换"。
/// 短按（抬起早于阈值）不拦截，正常走点击链路。
/// </summary>
public sealed class CardLongPressInfo : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float LongPressSeconds = 0.45f;

    private float pressTime;
    private bool pressing;
    private bool longPressFired;

    public void OnPointerDown(PointerEventData eventData)
    {
        this.pressing = true;
        this.longPressFired = false;
        this.pressTime = Time.unscaledTime;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        this.pressing = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 手指滑出卡面：本次按压作废，不触发长按也不影响后续
        this.pressing = false;
    }

    private void Update()
    {
        if (!this.pressing || this.longPressFired) return;
        if (Time.unscaledTime - this.pressTime < LongPressSeconds) return;

        this.longPressFired = true;
        this.pressing = false;

        // 弹出本界面内置的 soliderInfo 详情卡（就近显示在被长按的卡旁）
        var item = this.GetComponent<MainSoliderItem>();
        if (item != null && item.itemData != null)
        {
            ChangeSoliderView view = this.GetComponentInParent<ChangeSoliderView>();
            if (view != null)
            {
                view.ShowSoliderInfoCard(item.itemData, this.transform);
            }
        }
    }

    /// <summary>本次按压是否已触发长按（宿主在点击回调里查询，触发过则忽略点击）。</summary>
    public bool WasLongPress => this.longPressFired;

    /// <summary>点击链路开始时调用：若刚长按过则返回 true，并复位标记。</summary>
    public bool ConsumeLongPress()
    {
        if (!this.longPressFired) return false;
        this.longPressFired = false;
        return true;
    }
}
