using DG.Tweening;
using Lofelt.NiceVibrations;
using UnityEngine;
using UnityEngine.UI;

public class FunctionUtils
{
    public delegate void Handler();
    public delegate void Handler<T>(T arg1);
    public delegate void Handler<T, W>(T arg1, W arg2);
    public delegate void Handler<T, W, E>(T arg1, W arg2, E arg3);
    public delegate void Handler<T, W, E, R>(T arg1, W arg2, E arg3, R arg4);
    public delegate void Handler<T, W, E, R, Y>(T arg1, W arg2, E arg3, R arg4, Y arg5);


    /** 世界坐标转成UI坐标*/
    // public static void World2ToUI(Vector3 wpos, RectTransform uiTarget, Camera sceneCamera, Camera uiCamera, Canvas uiParent)
    // {
    //     //初始化一个屏幕坐标
    //     Vector2 m_tempV2 = Vector2.zero;
    //     //使用场景相机将世界坐标转换为屏幕坐标
    //     Vector3 spos = sceneCamera.WorldToScreenPoint(wpos);
    //     m_tempV2.Set(spos.x, spos.y);
    //     Vector2 retPos;
    //     RectTransformUtility.ScreenPointToLocalPointInRectangle(uiParent.GetComponent<RectTransform>(),
    //         m_tempV2, uiCamera, out retPos);
    //     //将欲显示的东西显示在父物体画布上
    //     uiTarget.SetParent(uiParent.GetComponent<RectTransform>());
    //     //比例保持原比例
    //     uiTarget.localScale = Vector3.one;
    //     //对应的锚点坐标
    //     uiTarget.anchoredPosition3D = retPos;
    // }

    // public static Vector3 GetScreenPos(Camera camera, Vector3 worldPos)
    // {
    //     var tmpScreenPos = RectTransformUtility.WorldToScreenPoint(camera, worldPos);
    //     return new Vector3(tmpScreenPos.x, tmpScreenPos.y, 0);
    // }

    public static void DestroyChild(GameObject objParent)
    {
        GameObject obj;
        for (int i = 0; i < objParent.transform.childCount; i++)
        {
            obj = objParent.transform.GetChild(i).gameObject;
            obj.transform.DOKill();
            GameObject.Destroy(obj);
        }
    }
    public static void SetLayerContainsChildren(Transform transform, int layer)
    {
        transform.gameObject.layer = layer;
        Transform[] transforms = transform.GetComponentsInChildren<Transform>();
        foreach (var item in transforms)
        {
            item.gameObject.layer = layer;
        }
    }
    //LayerMask.NameToLayer("Water")
    public static void SetLayer(GameObject gameObject, string layerStr)
    {
        gameObject.layer = LayerMask.NameToLayer(layerStr);
    }
    public static void SetLayer(GameObject gameObject, int layer)
    {
        gameObject.layer = layer;
    }
    public static bool IsUILayer(GameObject gameObject)
    {
        return gameObject.layer == LayerMask.NameToLayer("UI");
    }
    /// <summary>
    /// 
    /// </summary>
    public static Transform Find(Transform child, string name)//child 是要查询的物体的transfrom，name是要查询的子物体的名字
    {
        //假设在当前层级查找子对象
        Transform it = child.Find(name);//定义一个  Transform 变量 it  用来接收查询到子物体
        if (it != null)
        {
            return it;
        }
        for (int i = 0; i < child.childCount; i++)//假设查找子对象的子对象
        {
            Transform its = Find(child.GetChild(i), name);//调用方法名进行递归  its含义也是定义一个  Transform 变量 it s 用来接收查询到子物体
            if (its != null)//如果不为空，就是存在次物体返回 该物体
            {
                return its;
            }
        }
        return null;//如果不存在返回空
    }
    /// <summary>
    /// 
    /// </summary>
    public static void SetButInteractable(Transform btn, bool flag)
    {
        Color color;
        if (flag)
        {
            color = Color.white;
        }
        else
        {
            color = Color.gray;
        }
        // btn.GetComponent<Image>().color = color;
        btn.GetComponentInChildren<Text>().color = color;
        btn.GetComponent<Button>().interactable = flag;
        // btn.GetComponent<Button>().enabled = flag;
    }
    /// <summary>
    /// 功能：设置按钮是否能点击
    /// </summary>
    /// <param name="_btn">按钮对象</param>
    /// <param name="_bIsCanClick">是否能点击</param>
    // void Set_btn_startStopBle(Button _btn, bool _bIsCanClick)
    // {
    //     if (_bIsCanClick)
    //     {
    //         _btn.GetComponent<Button>().enabled = true;
    //         _btn.GetComponent<Button>().interactable = true;
    //     }
    //     else
    //     {
    //         _btn.GetComponent<Button>().enabled = false;
    //         _btn.GetComponent<Button>().interactable = false;
    //     }
    // }
    //
    private static HapticClip clip = null;

    /// <summary>
    /// 手机振动
    /// </summary>
    public static void Vibrate()
    {
        if (SetUpMgr.Instance.data.isVibrateClose) return;
        // HapticPatterns.PlayPreset(HapticPatterns.PresetType.Failure);
#if (UNITY_IOS)
        // if (FunctionUtils.clip == null)
        // {
        //     FunctionUtils.clip = ResMgr.Instance.GetAssetCache<HapticClip>("Vibrations/NEW_NVTeleport");
        //     // Debug.Log("加载Vibrations");
        // }
        // // Debug.Log(FunctionUtils.clip);
        // HapticController.fallbackPreset = HapticPatterns.PresetType.HeavyImpact;
        // HapticController.Play(FunctionUtils.clip);
                // HapticPatterns.PlayPreset(HapticPatterns.PresetType.HeavyImpact);
           HapticPatterns.PlayPreset(HapticPatterns.PresetType.SoftImpact);


#elif  (UNITY_ANDROID)
        HapticPatterns.PlayPreset(HapticPatterns.PresetType.RigidImpact);
#endif
        // #if !UNITY_EDITOR && !UNITY_ANDROID


        // HapticController.fallbackPreset = HapticPatterns.PresetType.Selection;
        // HapticPatterns.PlayEmphasis(0.85f, 0.05f);

        // #if !UNITY_EDITOR
        //         Handheld.Vibrate();
        // #endif

        // VibrateHelper.vibrateLarge();
    }
}
