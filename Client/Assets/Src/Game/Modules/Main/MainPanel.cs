using System;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-26 15:44
/// </summary>
public class MainPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<MainView>("Main/MainUI", GameUI.Instance.sceneUI);

        // this.InitScenes<MainScene>("Prefab/Main/Main", "Main");

    }
    public override void Show()
    {
        base.Show();
        MainUIResourceReleaser.OnMainShown();
        SoundMgr.Instance.OnChangeBgMusic(true);

        // 主界面展示后兜底清理全屏加载遮罩，避免残留挡住主界面
        FullScreenLoadingOverlay.ForceHideAll();

        // MainUI 加载/展示完毕后：隐藏 SceneCanvas 下的 tempBg
        this.HideSceneCanvasTempBg();
    }
    public override void Hide()
    {
        base.Hide();

    }

    private void HideSceneCanvasTempBg()
    {
        Transform root = null;
        if (GameUI.Instance != null && GameUI.Instance.sceneCanvas != null)
        {
            root = GameUI.Instance.sceneCanvas.transform;
        }
        else
        {
            var go = GameObject.Find("SceneCanvas");
            root = go != null ? go.transform : null;
        }

        if (root == null)
        {
            Debug.LogWarning("[MainPanel] HideSceneCanvasTempBg: 未找到 SceneCanvas");
            return;
        }

        Transform tempBg = FindChildByNameIgnoreCase(root, "tempBg");
        if (tempBg == null)
        {
            Debug.LogWarning("[MainPanel] HideSceneCanvasTempBg: 未找到 tempBg 节点（请确认在 SceneCanvas 下存在名为 tempBg 的节点）");
            return;
        }
        tempBg.gameObject.SetActive(false);
    }

    private static Transform FindChildByNameIgnoreCase(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name))
        {
            return null;
        }

        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }
        return null;
    }
}