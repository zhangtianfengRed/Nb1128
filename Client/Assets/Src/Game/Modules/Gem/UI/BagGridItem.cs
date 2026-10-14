using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BagGridItem : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countTxt;
    [SerializeField] private GameObject selectedBorder;
    [SerializeField] private Button clickBtn;

    private int itemId;
    private Action<int> onClick;

    private void Awake()
    {
        if (this.clickBtn == null)
        {
            this.clickBtn = this.GetComponent<Button>();
        }

        if (this.clickBtn != null)
        {
            this.clickBtn.onClick.AddListener(() => this.onClick?.Invoke(this.itemId));
        }
    }

    public void SetData(int id, int count, Action<int> onClickHandler, bool showSelected = false)
    {
        this.itemId = id;
        this.onClick = onClickHandler;
        if (this.countTxt != null)
        {
            this.countTxt.text = count > 1 ? count.ToString() : string.Empty;
        }

        if (this.selectedBorder != null)
        {
            this.selectedBorder.SetActive(showSelected);
        }

        if (PropMgr.Instance == null)
        {
            return;
        }

        ItemRef ir = PropMgr.Instance.GetItemRef(id);
        if (this.icon != null && ir != null && !string.IsNullOrEmpty(ir.icon))
        {
            SpriteLoader.SetSpriteAsync(this.icon, ir.icon, toggleEnabled: true);
        }
    }

    public void SetSelected(bool v)
    {
        if (this.selectedBorder != null)
        {
            this.selectedBorder.SetActive(v);
        }
    }
}
