using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 详情卡的关闭遮罩：铺满编辑界面、挡住下层交互，被点击时关闭 soliderInfo。
/// 保持在详情面板之下（兄弟序 = 详情 index - 1），点击详情本身不会关闭。
/// </summary>
public sealed class InfoCloseBlockerInput : MonoBehaviour, IPointerClickHandler
{
    private ChangeSoliderView view;

    public void Bind(ChangeSoliderView value)
    {
        this.view = value;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (this.view == null) return;
        this.view.HideSoliderInfoCard();
    }
}
