using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System;
using System.Threading.Tasks;

public class UI_ctrl : MonoBehaviour
{
    public Dictionary<string, GameObject> view = new Dictionary<string, GameObject>();

    private void load_all_object(GameObject root, string path)
    {
        foreach (Transform tf in root.transform)
        {
            if (this.view.ContainsKey(path + tf.gameObject.name))
            {
                // Debugger.LogWarning("Warning object is exist:" + path + tf.gameObject.name + "!");
                continue;
            }
            this.view.Add(path + tf.gameObject.name, tf.gameObject);
            load_all_object(tf.gameObject, path + tf.gameObject.name + "/");
        }

    }

    public virtual void Awake()
    {
        this.load_all_object(this.gameObject, "");
    }


    public void add_button_listener(string view_name, UnityAction onclick)
    {
        Button bt = this.view[view_name].GetComponent<Button>();
        if (bt == null)
        {
            Debug.LogWarning("UI_manager add_button_listener: not Button Component!");
            return;
        }

        bt.onClick.AddListener(onclick);
    }

    public void add_slider_listener(string view_name, UnityAction<float> on_value_changle)
    {
        Slider s = this.view[view_name].GetComponent<Slider>();
        if (s == null)
        {
            Debug.LogWarning("UI_manager add_slider_listener: not Slider Component!");
            return;
        }

        s.onValueChanged.AddListener(on_value_changle);
    }
}

public class UIMgr : UnitySingleton<UIMgr>
{
    public static string URL_UI = "Prefab/";
    public Canvas canvas;
    // public Camera UICamera;
    // public Canvas UICanvas;

    public override void Awake()
    {
        base.Awake();
        // this.canvas = GameObject.Find("Canvas");
        // if (this.canvas == null)
        // {
        //     // Debug.LogError("UI manager load  Canvas failed!!!!!");
        //     return;
        // }
        // this.UICanvas = this.canvas.GetComponent<Canvas>();
        // this.UICamera = this.UICanvas.worldCamera;

    }
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    // public T ShowUIView<T>(UIPara para) where T : BaseView
    // {
    //     string path = "Prefab/UI/" + para.uiName;
    //     GameObject ui_prefab = (GameObject)ResMgr.Instance.GetAssetCache<GameObject>(path, ".prefab");
    //     GameObject ui_view = GameObject.Instantiate(ui_prefab);
    //     ui_view.name = ui_prefab.name;

    //     // MonoBehaviour mono = para.mono;
    //     T t = ui_view.GetComponent<T>();
    //     if (t == null)
    //     {
    //         t = ui_view.AddComponent<T>();
    //     }
    //     para.parent = t.GetParent();
    //     if (para.parent)
    //     {
    //         ui_view.transform.SetParent(para.parent.transform, false);

    //     }
    //     else
    //     {
    //         ui_view.transform.SetParent(this.canvas.transform, false);
    //     }
    //     t.Init();

    //     return t;
    // }

    public GameObject ShowItem(string name, GameObject parent = null)
    {
        string path = name;
        if (path == "")
        {
            Debug.LogError("找不到" + path);
            return null;
        }

        if (path.Contains("FightBalanceViewUI"))
        {
            string msg = $"[UIMgr] ShowItem create request: path={path}, parent={(parent != null ? parent.name : "<null>")}";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            msg += "\nstack:\n" + System.Environment.StackTrace;
#endif
            Debug.LogWarning(msg);
        }

        GameObject ui_prefab = (GameObject)ResMgr.Instance.GetAssetCache<GameObject>(path);
        if (ui_prefab == null)
        {
            Debug.LogError("找不到" + path);
            return null;
        }
        GameObject obj = GameObject.Instantiate(ui_prefab);
        obj.name = ui_prefab.name;
        if (parent == null)
        {
            parent = this.canvas.gameObject;
        }
        obj.transform.SetParent(parent.transform, false);
        return obj;
    }
    public T ShowItem<T>(string name, GameObject parent = null) where T : BaseUI
    {
        GameObject ui_view = this.ShowItem(name, parent);
        T t = ui_view.GetComponent<T>();
        if (t == null)
        {
            t = ui_view.AddComponent<T>();
        }
        t.Init();
        return t;
    }
    public GameObject AddImage(string url, GameObject parent = null)
    {
        string path = url;

        Texture ui_prefab = ResMgr.Instance.GetAssetCache<Texture>(path);
        GameObject ui_view = new GameObject();

        RawImage img = ui_view.AddComponent<RawImage>();
        img.texture = ui_prefab;
        RectTransform rect = ui_view.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(ui_prefab.width, ui_prefab.height);

        // img。
        // h = tex.height;
        // // h = 300;
        // w = tex.width;
        ui_view.name = path;
        if (parent == null)
        {
            parent = this.canvas.gameObject;
        }
        ui_view.transform.SetParent(parent.transform, false);
        return ui_view;
    }

    public void RemoveUIView(string name)
    {
        int lastIndex = name.LastIndexOf("/");
        if (lastIndex > 0)
        {
            name = name.Substring(lastIndex + 1);
        }

        Transform view = this.canvas.transform.Find(name);
        if (view)
        {
            GameObject.DestroyImmediate(view.gameObject);
        }
    }

    public void RemoveAllViews()
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform t in this.canvas.transform)
        {
            children.Add(t);
        }

        for (int i = 0; i < children.Count; i++)
        {
            GameObject.DestroyImmediate(children[i].gameObject);
        }
    }
    public GameObject AddPrefab(string name, GameObject parent = null, bool worldPositionStays = false)
    {
        string path = name;

        GameObject ui_prefab = (GameObject)ResMgr.Instance.GetAssetCache<GameObject>(path);
        if (ui_prefab == null)
        {
            Debug.LogError("找不到" + path);
            return null;
        }
        GameObject ui_view = GameObject.Instantiate(ui_prefab);
        ui_view.name = ui_prefab.name;
        if (parent != null)
        {
            ui_view.transform.SetParent(parent.transform, worldPositionStays);
        }
        return ui_view;
    }

    /// <summary>
    /// 异步创建 Prefab（Addressables/Resources 兼容）：
    /// - 适用于 Effect 等已迁移出 Resources 的资源
    /// - 不使用 WaitForCompletion
    /// </summary>
    public async Task<GameObject> AddPrefabAsync(string name, GameObject parent = null, bool worldPositionStays = false)
    {
        string path = name;
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError("找不到" + path);
            return null;
        }

        GameObject ui_prefab = await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(path);
        if (ui_prefab == null)
        {
            Debug.LogError("找不到" + path);
            return null;
        }

        // parent 可能在 await 后被销毁
        if (parent == null)
        {
            parent = this.canvas != null ? this.canvas.gameObject : null;
        }
        if (parent == null)
        {
            Debug.LogError($"AddPrefabAsync: parent 为空，无法挂载实例。path={path}");
            return null;
        }

        GameObject ui_view = GameObject.Instantiate(ui_prefab);
        ui_view.name = ui_prefab.name;
        ui_view.transform.SetParent(parent.transform, worldPositionStays);
        return ui_view;
    }

    public T AddPrefab<T>(string name, GameObject parent = null) where T : BaseUI
    {
        GameObject ui_view = AddPrefab(name, parent);
        T t = ui_view.GetComponent<T>();
        if (t == null)
        {
            t = ui_view.AddComponent<T>();
        }
        t.Init();
        return t;
    }

    public async Task<T> AddPrefabAsync<T>(string name, GameObject parent = null, bool worldPositionStays = false) where T : BaseUI
    {
        GameObject ui_view = await AddPrefabAsync(name, parent, worldPositionStays);
        if (ui_view == null) return null;
        T t = ui_view.GetComponent<T>();
        if (t == null)
        {
            t = ui_view.AddComponent<T>();
        }
        t.Init();
        return t;
    }
}
public struct UIPara
{
    public string uiName;
    public GameObject parent;
    // public T t;
}