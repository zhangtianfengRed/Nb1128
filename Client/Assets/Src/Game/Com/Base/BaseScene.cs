using UnityEngine;
/// <summary>
/// 场景基类
/// 长工
/// 2022-08-16 15:46
/// </summary>
public class BaseScene : BaseUI
{
    protected GameObject parent;
    protected GameObject bgObj;

    public PanelId panelId;

    /// <summary>
    /// 
    /// </summary>
    public void InitParent(string name)
    {
        this.parent = new GameObject();
        this.parent.name = name;
        this.parent.transform.SetParent(this.transform);
    }
    protected GameObject AddScene(string url)
    {
        GameObject prefab;
        GameObject obj;

        prefab = ResMgr.Instance.GetAssetCache<GameObject>(url);
        obj = GameObject.Instantiate(prefab);
        obj.transform.SetParent(this.parent.transform);

        obj.name = prefab.name;
        return obj;
    }
    // public override void Show<T>(T t)
    // {
    //     base.Show(t);
    //     if (this.parent)
    //     {
    //         this.parent.SetActive(true);
    //     }
    // }
    // public override void Show()
    // {
    //     base.Show();
    //     if (this.parent)
    //     {
    //         this.parent.SetActive(true);
    //     }
    // }
    protected override void ShowFun()
    {
        base.ShowFun();
        if (this.parent)
        {
            this.parent.SetActive(true);
        }
    }
    public override void Hide()
    {
        base.Hide();
        if (this.parent)
        {
            this.parent.SetActive(false);
        }
    }
}