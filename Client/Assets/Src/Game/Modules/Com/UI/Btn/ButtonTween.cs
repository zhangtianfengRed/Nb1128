using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// 按钮动效
/// 长工
/// 2023-06-29 20:42
/// </summary>
public class ButtonTween : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("按钮变化比例")]
    public float changeExtent = 0.95F;
    [Header("变小时间")]
    public float changeSmallerTime = 0.2F;
    [Header("变大时间")]
    public float changeBigTime = 0.2F;

    //
    private Vector3 btnScale;
    private Vector3 changeScale;
    //
    private Button btn;

    void Start()
    {

        this.btnScale = this.transform.localScale;
        Button btn = this.gameObject.GetComponent<Button>();
        // btn.onClick.AddListener(this.OnClick);
        this.btn = btn;
        this.changeScale = this.btnScale * this.changeExtent;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnClick()
    {
        this.transform.DOKill();

        this.transform.DOScale(this.changeScale, this.changeSmallerTime).SetEase(Ease.OutBack);
        this.transform.DOScale(this.btnScale, this.changeBigTime).SetEase(Ease.OutBack).SetDelay(this.changeSmallerTime);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (this.btn.interactable == false)
        {
            return;
        }
        this.transform.DOKill();

        this.transform.DOScale(this.changeScale, this.changeSmallerTime).SetEase(Ease.OutBack);
        // FunctionUtils.Vibrate();

    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (this.btn.interactable == false)
        {
            return;
        }
        this.transform.DOKill();

        this.transform.DOScale(this.btnScale, this.changeBigTime).SetEase(Ease.OutBack);

    }
}