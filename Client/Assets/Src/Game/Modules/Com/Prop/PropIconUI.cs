using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-03-16 10:31
/// </summary>
public class PropIconUI : BasePropUI
{
    /// <summary>
    /// 
    /// </summary>
    public static GameObject GetPropIcon(GameObject parent, string iconUrl)
    {
        string url = "Prefab/Com/Prop/PropIconUI";
        GameObject obj = UIMgr.Instance.ShowItem(url, parent);
        PropIconUI propIconUI = obj.AddComponent<PropIconUI>();
        propIconUI.ShowIcon(iconUrl);
        // obj.transform.position = this.cellObj.transform.position;
        // Image icon = obj.GetComponentInChildren<Image>();
        // icon.sprite = ResMgr.Instance.GetAssetCache<Sprite>(iconUrl);
        return obj;
    }
    /// <summary>
    /// 
    /// </summary>
    public static GameObject MovePropIcon(GameObject parent, string iconUrl, Vector3 from, Vector3 to, FunctionUtils.Handler callBack = null)
    {
        GameObject obj = PropIconUI.GetPropIcon(parent, iconUrl);
        obj.transform.position = from;

        TweenMgr.DOMove(obj.transform, obj.transform.position, to, 8f)
       .OnComplete(() =>
       {
           Destroy(obj);
           if (callBack != null)
               callBack();
       });

        return obj;
    }
}