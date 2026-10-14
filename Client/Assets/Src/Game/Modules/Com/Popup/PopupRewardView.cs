using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 旧调用入口的“胶水层”：保持外部仍可通过 PopupRewardView.ShowView(PopupData) 打开
/// 真实展示逻辑由 PopupRewardUI（拖引用式）负责。
/// </summary>
public class PopupRewardView : BaseView
{
    [SerializeField] private PopupRewardUI ui;

    public override void Init()
    {
        base.Init();

        if (this.ui == null)
        {
            this.ui = this.GetComponent<PopupRewardUI>();
        }
        if (this.ui == null)
        {
            this.ui = this.GetComponentInChildren<PopupRewardUI>(true);
        }

        if (this.ui == null)
        {
            Debug.LogWarning($"[PopupRewardView] 未找到 PopupRewardUI 组件，请在Prefab根节点或子节点上挂载并拖引用。view={this.name}");
        }
    }

    public override void Show<T>(T t)
    {
        base.Show(t);

        PopupData data = t as PopupData;
        if (data == null || this.ui == null)
        {
            return;
        }

        // 获得物品奖励：通用奖励弹窗展示时播放音效（仅当存在获得列表时触发）
        if (data.gainItems != null && data.gainItems.Count > 0)
        {
            SoundMgr.Instance.Play(SoundId.GainItem);
        }

        // Handler -> Action 适配（保持新 UI 使用标准 Action 风格）
        System.Action ok = data.okHandler != null ? (System.Action)(() => data.okHandler()) : null;
        System.Action all = data.allHandler != null ? (System.Action)(() => data.allHandler()) : null;
        System.Action cancel = data.cancelHandler != null ? (System.Action)(() => data.cancelHandler()) : null;

        // 将旧 PopupData 映射为新 UI 的 RewardItem 列表
        List<PopupRewardUI.RewardItem> gain = Convert(data.gainItems);
        List<PopupRewardUI.RewardItem> cost = Convert(data.costItems);

        bool hasCost = cost != null && cost.Count > 0;
        bool hasGain = gain != null && gain.Count > 0;

        if (hasCost && hasGain)
        {
            this.ui.SetupCostGain(
                data.tlile,
                data.doc,
                data.doc2,
                cost,
                gain,
                data.okStr,
                ok,
                data.allStr,
                all,
                cancel
            );
        }
        else
        {
            // 默认走 gain；若 gain 为空则展示 cost（兜底）
            IReadOnlyList<PopupRewardUI.RewardItem> items = hasGain ? gain : cost;
            this.ui.Setup(
                data.tlile,
                data.doc,
                items,
                data.okStr,
                ok,
                data.allStr,
                all,
                cancel
            );
        }
    }

    private static List<PopupRewardUI.RewardItem> Convert(List<PopupData.ItemStack> src)
    {
        if (src == null || src.Count == 0)
        {
            return null;
        }

        List<PopupRewardUI.RewardItem> list = new List<PopupRewardUI.RewardItem>(src.Count);
        for (int i = 0; i < src.Count; i++)
        {
            PopupData.ItemStack s = src[i];
            list.Add(new PopupRewardUI.RewardItem(s.itemId, s.num, -1));
        }
        return list;
    }

    public static PopupRewardView ins;

    public static void ShowView(PopupData data)
    {
        if (PopupRewardView.ins == null)
        {
            // 纠正为项目中实际存在的 Resources 路径
            string url = "Prefab/Com/Prompt/View/PopupRewardUI";
            PopupRewardView.ins = UIMgr.Instance.ShowItem<PopupRewardView>(url, GameUI.Instance.tip);
        }
        PopupRewardView.ins.Show(data);
    }
}