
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
        // Transparent active underline no longer conceals the normal icon/label.
        // Keep the separate active artwork, red indicators and locks intact.
        Transform normalIcon = btn.transform.Find("Icon");
        if (normalIcon != null) normalIcon.gameObject.SetActive(flag);
        for (int i = 0; i < btn.transform.childCount; i++)
        {
            Transform child = btn.transform.GetChild(i);
            if (child.GetComponent<TMPro.TMP_Text>() != null)
                child.gameObject.SetActive(flag);
        }

    }

}