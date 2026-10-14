using Spine.Unity;
using UnityEngine;
/// <summary>
/// spine动画管理中心
/// 长工
/// 2022-08-17 14:19
/// </summary>
public class SpineUtils
{
    /// <summary>
    /// 通过代码动态加载Spine动画资源文件
    /// </summary>
    /// <param name="path">资源路径名</param>
    /// <param name="transform">通过transform，控制动画的位置</param>
    public static SkeletonGraphic LoadSpineAnimationFromResource(string path, Transform transform)
    {
        string meteoritePash = path + "/" + path + "_Material";
        string skPash = path + "/" + path + "_SkeletonData";
        //Spine默认材质球，使用Spine动画需要加载它
        Material material = Resources.Load<Material>("Effects/Spine/" + meteoritePash);
        // SkeletonDataAsset mySkeletonDataAsset = Resources.Load<SkeletonDataAsset>(path);
        SkeletonDataAsset mySkeletonDataAsset = ResMgr.Instance.GetAssetCache<SkeletonDataAsset>("Effects/Spine/" + skPash);

        if (mySkeletonDataAsset != null)
        {
            SkeletonGraphic myAnimation = SkeletonGraphic.NewSkeletonGraphicGameObject(mySkeletonDataAsset, transform, material);
            //设置锚点
            myAnimation.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            //设置名字
            myAnimation.name = myAnimation.skeletonDataAsset.name;
            //设置材质
            myAnimation.material = material;
            //设置层级
            myAnimation.transform.SetAsLastSibling();
            //将动画尺寸赋给myAnimation
            myAnimation.MatchRectTransformWithBounds();
            //通过射线控制是否可点击
            myAnimation.raycastTarget = false;
            //刷新
            myAnimation.Initialize(true);
            //
            return myAnimation;
        }
        return null;
    }

        /// <summary>
    /// 通过代码动态加载Spine动画资源文件
    /// </summary>
    /// <param name="path">资源路径名</param>
    /// <param name="transform">通过transform，控制动画的位置</param>
    public static SkeletonGraphic OnChangeSpint(string path, SkeletonGraphic myAnimation)
    {
        string meteoritePash = path + "_Material";
        string skPash =  path + "_SkeletonData";
        //Spine默认材质球，使用Spine动画需要加载它
        Material material = Resources.Load<Material>(meteoritePash);
        // SkeletonDataAsset mySkeletonDataAsset = Resources.Load<SkeletonDataAsset>(path);
        SkeletonDataAsset mySkeletonDataAsset = ResMgr.Instance.GetAssetCache<SkeletonDataAsset>(skPash);

        if (mySkeletonDataAsset != null)
        {
            // SkeletonGraphic myAnimation = SkeletonGraphic.NewSkeletonGraphicGameObject(mySkeletonDataAsset, transform, material);
            myAnimation.skeletonDataAsset = mySkeletonDataAsset;
            //设置锚点
            // myAnimation.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            //设置名字
            // myAnimation.name = myAnimation.skeletonDataAsset.name;
            //设置材质
            myAnimation.material = material;
            //设置层级
            // myAnimation.transform.SetAsLastSibling();
            //将动画尺寸赋给myAnimation
            // myAnimation.MatchRectTransformWithBounds();
            //通过射线控制是否可点击
            // myAnimation.raycastTarget = false;
            //刷新
            myAnimation.Initialize(true);
            //
            return myAnimation;
        }
        return null;
    }
}