using System.Collections.Generic;
using UnityEngine.UI;

/// <summary>
/// 页签控制器
/// 长工
/// 2023-11-03 09:58
/// </summary>
public class BaseTabControl : BaseUI
{
    //
    private List<Button> btns;
    protected Button selectBtn;
    private int selectIndex;
    private FunctionUtils.Handler<Button> handler;

    public override void Init()
    {
        base.Init();
        this.selectIndex = -1;
    }
    public override void Show()
    {
        // this.btns = t as List<Button>;
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();
        this.selectIndex = -1;
        if (this.selectBtn != null)
        {
            this.selectBtn.interactable = true;
            this.selectBtn = null;
        }

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetSelectHandler(FunctionUtils.Handler<Button> handler)
    {
        this.handler = handler;
    }
    public void SetTabBut(List<Button> btns, FunctionUtils.Handler<Button> handler)
    {
        this.btns = btns;
        this.handler = handler;
        this.AddListener();
    }
    /// <summary>
    /// 
    /// </summary>
    private void AddListener()
    {
        int length = this.btns.Count;

        for (int i = 0; i < length; i++)
        {
            Button tabBtn = this.btns[i];
            int index = i;
            tabBtn.onClick.AddListener(() => OnSelectTabBtn(tabBtn, index));
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnSelectTabBtn(Button button, int index)
    {
        this.SelectIndex = index;
    }
    /// <summary>
    /// 
    /// </summary>
    public void AddBtn(Button btn)
    {

    }
    public int SelectIndex
    {
        get => selectIndex;
        set
        {
            if (selectIndex == value)
            {
                return;
            }
            selectIndex = value;
            this.OnChangeBtn();
        }
    }
    public List<Button> TabBtn
    {
        get => btns;
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnChangeBtn()
    {
        Button newSelectBtn = this.btns[selectIndex];
        if (selectBtn == newSelectBtn)
        {
            return;
        }
        this.OnChangeBtnState(newSelectBtn, false);
        // newSelectBtn.interactable = false;
        if (selectBtn != null)
            // selectBtn.interactable = true;
            this.OnChangeBtnState(selectBtn, true);

        selectBtn = newSelectBtn;

        this.handler?.Invoke(selectBtn);
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnChangeBtnState(Button btn, bool flag)
    {
        btn.interactable = flag;
    }
}