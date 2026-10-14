
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 页签控制器
/// 长工
/// 2023-11-03 09:58
/// </summary>
public class TabControl : BaseTabControl
{
    protected Button oldSelectBtn;

    protected override void OnChangeBtnState(Button btn, bool flag)
    {
        base.OnChangeBtnState(btn, flag);

        Transform bg = btn.transform.Find("bg");
        bg.gameObject.SetActive(!flag);
        if (!flag)
        {
            btn.GetComponent<RectTransform>().sizeDelta = new Vector2(256, 180);
        }
        else
        {
            btn.GetComponent<RectTransform>().sizeDelta = new Vector2(216, 180);
        }

    }

}