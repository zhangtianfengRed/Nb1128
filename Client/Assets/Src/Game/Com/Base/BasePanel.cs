using System.Threading.Tasks;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2022-11-29 15:06
/// </summary>
public class BasePanel
{
    protected bool isShow;

    public bool IsShow { get => isShow; set => isShow = value; }
    public BaseView View { get => view; set => view = value; }

    // A managed panel can outlive its Unity objects across scene/Editor Play
    // lifetimes. An unassigned presentation (e.g. a scene-only panel) is valid.
    public bool HasDestroyedPresentation =>
        (!object.ReferenceEquals(this.view, null) && !this.view) ||
        (!object.ReferenceEquals(this.scene, null) && !this.scene);

    protected GameObject sceneObj;
    protected GameObject uiObj;
    // protected GameObject bgObj;

    public PanelId panelId;

    //
    protected BaseView view;
    protected BaseScene scene;

    /// <summary>
    /// 
    /// </summary>
    // public virtual BaseScene GetScene()
    // {
    //     return this.scene;
    // }
    // public virtual void Init<T>(T obj)
    // {
    // }
    // public virtual void Init<T, W>(T arg1, W arg2)
    // {
    // }
    // public virtual void Init<T, W, E>(T arg1, W arg2, E arg3)
    // {
    // }
    // public virtual void Init<T, W, E, R>(T arg1, W arg2, E arg3, R arg4)
    // {
    // }
    // public virtual void Init<T, W, E, R, Y>(T arg1, W arg2, E arg3, R arg4, Y arg5)
    // {
    // }
    public virtual void Init()
    {
    }

    /// <summary>
    /// 异步初始化（Addressables 面板走此路径）；默认回退为同步 <see cref="Init"/>。
    /// </summary>
    public virtual Task InitAsync()
    {
        this.Init();
        return Task.CompletedTask;
    }

    public virtual void Show()
    {
        if (this.view)
        {
            this.view.Show();
        }
        if (this.scene)
        {
            this.scene.Show();
        }
        this.ShowFun();
    }
    public virtual void Show<T>(T t)
    {
        this.ShowFun();
    }
    public virtual void Show<T, W>(T t, W w)
    {
        this.ShowFun();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void ShowFun()
    {
        if (this.isShow)
        {
            this.Hide();
        }
        this.isShow = true;
        this.AddEvent();
    }
    public virtual void Hide()
    {
        this.isShow = false;
        // this.gameObject.SetActive(false);
        this.RemoveEvent();
        if (this.View)
        {
            this.View.Hide();
        }
        if (this.scene)
        {
            this.scene.Hide();
        }
    }
    public virtual void Dispose()
    {
        // this.Hide();
        //移除组件，不会销毁物体
        // GameObject.Destroy(this);
        //销毁组件所在的物体
        // GameObject.Destroy(this.gameObject);
        if (this.View)
        {
            this.View.Dispose();
            this.View = null;
        }
        if (this.scene)
        {
            this.scene.Dispose();
            this.scene = null;
        }
    }
    protected virtual void AddEvent()
    {
    }

    protected virtual void RemoveEvent()
    {
    }


    /// <summary>
    /// 
    /// </summary>
    public void InitScenes<T>(string name) where T : BaseScene
    {
        this.sceneObj = new GameObject();
        this.sceneObj.name = name;
        this.scene = this.sceneObj.AddComponent<T>();
        this.scene.Init();
    }
    /// <summary>
    /// 
    /// </summary>
    public void InitScenes<T>(string url, string name) where T : BaseScene
    {
        this.sceneObj = UIMgr.Instance.AddPrefab(url);
        this.sceneObj.name = name;
        this.scene = this.sceneObj.AddComponent<T>();
        this.scene.Init();
    }
    /// <summary>
    /// 
    /// </summary>
    public T InitView<T>(string url, GameObject parent = null) where T : BaseView
    {
        if (parent == null)
        {
            parent = GameUI.Instance.ui;
        }
        // this.sceneObj = new GameObject();
        // this.sceneObj.name = name;
        this.uiObj = UIMgr.Instance.ShowItem(UIMgr.URL_UI + url, parent);

        // 重要：prefab 可能已经挂了 View 组件，不能重复 AddComponent，否则会出现多个同类型 View 导致逻辑异常
        T[] exist = this.uiObj.GetComponents<T>();
        T t = null;
        if (exist != null && exist.Length > 0)
        {
            t = exist[0];
            // 去重：若 prefab/历史逻辑导致重复挂载，保留第一个，销毁其余
            for (int i = 1; i < exist.Length; i++)
            {
                if (exist[i] != null)
                {
                    GameObject.Destroy(exist[i]);
                }
            }
        }
        if (t == null)
        {
            t = this.uiObj.AddComponent<T>();
        }

        t.Init();
        this.view = t;
        return t;
    }

    /// <summary>
    /// 使用 Addressables 预热后的 key 初始化 View：
    /// - 约定：外部在进入战斗前已通过 ResMgr.PrewarmAddressables / FightUnitAddressablesPreloader 将 key 写入缓存
    /// - 这里直接用 UIMgr.ShowItem(key) 从缓存同步取并 Instantiate
    /// </summary>
    public T InitViewAddressable<T>(string addressableKey, GameObject parent = null) where T : BaseView
    {
        if (parent == null)
        {
            parent = GameUI.Instance.ui;
        }
        this.uiObj = UIMgr.Instance.ShowItem(addressableKey, parent);

        // 重要：prefab 可能已经挂了 View 组件，不能重复 AddComponent
        T[] exist = this.uiObj.GetComponents<T>();
        T t = null;
        if (exist != null && exist.Length > 0)
        {
            t = exist[0];
            for (int i = 1; i < exist.Length; i++)
            {
                if (exist[i] != null)
                {
                    GameObject.Destroy(exist[i]);
                }
            }
        }
        if (t == null)
        {
            t = this.uiObj.AddComponent<T>();
        }
        t.Init();
        this.view = t;
        return t;
    }

    /// <summary>
    /// 先异步加载并写入 ResMgr 缓存，再同步调用 InitViewAddressable 实例化。
    /// </summary>
    public async Task<T> InitViewAddressableAsync<T>(string addressableKey, GameObject parent = null) where T : BaseView
    {
        await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(addressableKey);
        return this.InitViewAddressable<T>(addressableKey, parent);
    }
}
