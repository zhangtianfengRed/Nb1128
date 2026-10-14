using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 宝石槽位：已镶嵌 / 空槽 / 锁定。单格展示用 <c>GemSlotItemCompactUI</c> prefab（Addressables：<c>GemSlotItemCompactUI</c>）。
/// </summary>
public class GemSlotItem : MonoBehaviour
{
    [SerializeField] private GameObject stateSocketed;
    [SerializeField] private GameObject stateEmpty;
    [SerializeField] private GameObject stateLocked;
    /// <summary>未解锁（Locked）时整格置灰；可为空，由预制体挂接。</summary>
    [SerializeField] private UIGrayGroup grayGroup;
    [SerializeField] private Image gemIcon;
    [SerializeField] private Button socketBtn;
    /// <summary>未解锁（Locked）时显示「{0}级解锁」；可为空。</summary>
    [SerializeField] private TMP_Text unlockTxt;

    private int slotIndex;
    private int currentGemId;
    private Action<int, int> onClickSlot;

    private void Awake()
    {
        if (this.socketBtn != null)
        {
            this.socketBtn.onClick.AddListener(this.OnClickSocketBtn);
        }
    }

    public void SetData(int index, int gemItemId, GemSlotDisplayMode mode, Action<int, int> clickHandler, int unlockAtLevel = 0, bool interactable = true)
    {
        this.slotIndex = index;
        this.currentGemId = gemItemId;
        this.onClickSlot = clickHandler;

        if (this.stateSocketed != null)
        {
            this.stateSocketed.SetActive(mode == GemSlotDisplayMode.Socketed);
        }

        if (this.stateEmpty != null)
        {
            this.stateEmpty.SetActive(mode == GemSlotDisplayMode.Empty);
        }

        if (this.stateLocked != null)
        {
            this.stateLocked.SetActive(mode == GemSlotDisplayMode.Locked);
        }

        if (this.grayGroup != null)
        {
            this.grayGroup.IsGray = mode == GemSlotDisplayMode.Locked;
        }

        if (this.unlockTxt != null)
        {
            bool showUnlock = mode == GemSlotDisplayMode.Locked && unlockAtLevel > 0;
            this.unlockTxt.gameObject.SetActive(showUnlock);
            if (showUnlock)
            {
                this.unlockTxt.text = string.Format("{0}级解锁", unlockAtLevel);
            }
            else
            {
                this.unlockTxt.text = string.Empty;
            }
        }

        if (mode == GemSlotDisplayMode.Socketed && gemItemId > 0 && PropMgr.Instance != null)
        {
            ItemRef ir = PropMgr.Instance.GetItemRef(gemItemId);
            if (this.gemIcon != null && ir != null && !string.IsNullOrEmpty(ir.icon))
            {
                SpriteLoader.SetSpriteAsync(this.gemIcon, ir.icon, toggleEnabled: true);
            }
        }

        if (this.socketBtn != null)
        {
            this.socketBtn.interactable = interactable && (mode == GemSlotDisplayMode.Socketed || mode == GemSlotDisplayMode.Empty);
        }
    }

    private void OnClickSocketBtn()
    {
        int gid = this.stateSocketed != null && this.stateSocketed.activeSelf ? this.currentGemId : 0;
        this.onClickSlot?.Invoke(this.slotIndex, gid);
    }
}

public enum GemSlotDisplayMode
{
    Socketed,
    Empty,
    Locked,
}
