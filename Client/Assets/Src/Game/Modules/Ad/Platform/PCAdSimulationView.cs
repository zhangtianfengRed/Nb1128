using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// PC平台广告模拟UI
/// 显示全屏遮罩，点击任意处跳过
/// 长工
/// 2025-01-XX
/// </summary>
public class PCAdSimulationView : BaseUI
{
    private GameObject maskObject;
    private Action onSkipCallback;

    public override void Init()
    {
        base.Init();
        CreateFullScreenMask();
    }

    /// <summary>
    /// 初始化并设置跳过回调
    /// </summary>
    public void Init(Action onSkip)
    {
        base.Init();
        this.onSkipCallback = onSkip;
        CreateFullScreenMask();
    }

    /// <summary>
    /// 创建全屏遮罩
    /// </summary>
    private void CreateFullScreenMask()
    {
        // 获取Canvas的RectTransform
        Canvas canvas = UIMgr.Instance.canvas;
        if (canvas == null)
        {
            Debug.LogError("[PCAdSimulationView] 找不到Canvas");
            return;
        }

        // 确保当前对象有RectTransform
        RectTransform selfRect = this.GetComponent<RectTransform>();
        if (selfRect == null)
        {
            selfRect = this.gameObject.AddComponent<RectTransform>();
            selfRect.localScale = Vector3.one;
            selfRect.localPosition = Vector3.zero;
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;
        }

        // 创建遮罩背景，作为当前对象的子对象
        maskObject = new GameObject("AdMask");
        maskObject.transform.SetParent(this.transform, false);
        
        RectTransform maskRect = maskObject.AddComponent<RectTransform>();
        maskRect.localScale = Vector3.one;
        maskRect.localPosition = Vector3.zero;
        maskRect.anchorMin = Vector2.zero;
        maskRect.anchorMax = Vector2.one;
        maskRect.offsetMin = Vector2.zero;
        maskRect.offsetMax = Vector2.zero;

        // 添加Image组件作为背景
        Image bgImage = maskObject.AddComponent<Image>();
        bgImage.color = new Color(0, 0, 0, 0.8f); // 黑色半透明背景

        // 添加Button组件用于点击
        Button clickButton = maskObject.AddComponent<Button>();
        clickButton.onClick.AddListener(OnClickMask);

        // 设置层级，确保显示在最上层
        this.transform.SetAsLastSibling();
    }

    /// <summary>
    /// 点击遮罩时调用
    /// </summary>
    private void OnClickMask()
    {
        Debug.Log("[PCAdSimulationView] 点击跳过广告");
        Action callback = onSkipCallback;
        onSkipCallback = null; // 防止重复调用
        this.Dispose(); // 清理资源
        callback?.Invoke(); // 调用回调
    }

    public override void Show()
    {
        base.Show();
        if (maskObject != null)
        {
            maskObject.SetActive(true);
        }
    }

    public override void Hide()
    {
        base.Hide();
        if (maskObject != null)
        {
            maskObject.SetActive(false);
        }
    }

    public override void Dispose()
    {
        if (maskObject != null)
        {
            Destroy(maskObject);
            maskObject = null;
        }
        base.Dispose();
    }
}

