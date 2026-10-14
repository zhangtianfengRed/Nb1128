using DG.Tweening;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2022-09-07 19:59
/// </summary>
public class Vector3Utils
{
    // public static Vector3 ScenesToUIPoint(Vector3 point)        //将世界坐标转为屏幕坐标
    // {

    //     // if (camera == null)
    //     // {
    //     //     camera = Camera.main;
    //     // }
    //     // Vector3 pos = camera.WorldToScreenPoint(point);
    //     // pos = Vector3Utils.UIToUIScenesPoint2(pos);
    //     point.z = GameUI.Instance.sceneUI.transform.position.z;
    //     return point;
    // }
    public static Vector3 ScenesToUIPoint(Vector3 point, Camera camera = null, Canvas canvas = null)        //将世界坐标转为屏幕坐标
    {

        if (camera == null)
        {
            camera = GameUI.Instance.mainCamera;
        }
        if (canvas == null)
        {
            canvas = GameUI.Instance.canvas;
        }
        // Debug.Log(canvas.worldCamera.transform.position);
        // Debug.Log(camera.transform.position);
        // point.z = canvas.planeDistance;
        // point.x -= camera.transform.position.x - canvas.worldCamera.transform.position.x;
        // point = camera.WorldToScreenPoint(point);
        // Debug.Log(point);
        Vector3 screenPosition = camera.WorldToScreenPoint(point);
        // Debug.Log("Screen Position: " + screenPosition);

        // 屏幕坐标转场景坐标
        Vector3 worldPosition = GameUI.Instance.UIcamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 11));
        // Debug.Log("World Position: " + worldPosition);
        // worldPosition.z = 1;
        // pos = Vector3Utils.UIToUIScenesPoint2(pos);
        return worldPosition;
    }
    /// <summary>
    /// UI转成场景
    /// </summary>
    public static Vector3 UIToScenesPoint(Vector3 mousePosOnScreen, Camera camera = null)
    {
        // mousePosOnScreen.z = 10;
        if (camera == null)
        {
            camera = GameUI.Instance.mainCamera;
        }
        // 将屏幕坐标转换为视口坐标
        // Vector3 viewportPosition = camera.ScreenToViewportPoint(mousePosOnScreen);

        // 将视口坐标转换为世界坐标
        // Vector3 mousePosInWorld = camera.ViewportToWorldPoint(viewportPosition);

        mousePosOnScreen.z = -camera.transform.position.z;
        Vector3 mousePosInWorld = camera.ScreenToWorldPoint(mousePosOnScreen);
        return mousePosInWorld;
    }
    /// <summary>
    /// UI摄像机转成UI像素坐标
    /// </summary>
    // public static Vector3 UIToPixelPoint(Vector3 mousePosOnScreen, Camera camera = null)
    // {
    //     if (camera == null)
    //     {
    //         camera = GameUI.Instance.UIcamera;
    //     }
    //     mousePosOnScreen = camera.WorldToScreenPoint(mousePosOnScreen);
    //     return mousePosOnScreen;
    // }
    // public static Vector3 UIScreenToWorldPoint(Vector3 uiPostion)
    // {
    //     uiPostion = UICamera.mainCamera.WorldToScreenPoint(uiPostion);
    //     uiPostion.z = 1f;
    //     uiPostion = Camera.main.ScreenToWorldPoint(uiPostion);
    //     return uiPostion;
    // }

    /// <summary>
    /// UI转成场景
    /// </summary>
    public static Vector3 UIToUIScenesPoint(Vector3 mousePosOnScreen, Camera camera = null)
    {
        RectTransformUtility.ScreenPointToWorldPointInRectangle(GameUI.Instance.rectTransform, mousePosOnScreen, GameUI.Instance.UIcamera, out Vector3 actualPos);
        // if (camera == null)
        // {
        //     camera = GameUI.Instance.mainCamera;
        // }
        // mousePosOnScreen.z = -camera.transform.position.z;
        // mousePosOnScreen = camera.ScreenToWorldPoint(mousePosOnScreen);
        return actualPos;
        // Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);
        // // Vector3 mousePosOnScreen = Input.mousePosition;
        // mousePosOnScreen.z = screenPos.z;
        // Vector3 mousePosInWorld = Camera.main.ScreenToWorldPoint(mousePosOnScreen);
        // return mousePosInWorld;
    }
    /// <summary>
    /// UI物体坐标转场景坐标
    /// </summary>
    /// <param name="targetPos"></param>
    /// <param name="uiCamera"></param>
    /// <param name="canvas"></param>
    /// <returns></returns>
    // public static Vector3 ConverScreenPos(Vector3 targetPos, Canvas canvas = null)
    // {
    //     if (canvas == null)
    //     {
    //         canvas = GameUI.Instance.canvas.GetComponent<Canvas>();
    //     }
    //     Vector3 UIWorldPos = UIToUIScenesPoint2(targetPos);
    //     Vector3 m_ProjPoint = canvas.transform.localToWorldMatrix.MultiplyPoint(UIWorldPos);
    //     return m_ProjPoint;
    // }
    /// <summary>
    /// 
    /// </summary>
    // public static Vector3 UIToScenesPoint2(Vector3 mousePosOnScreen)
    // {
    //     RectTransformUtility.ScreenPointToWorldPointInRectangle(GameUI.Instance.rectTransform, mousePosOnScreen, Camera.main, out Vector3 actualPos);
    //     return actualPos;

    // }
    // public static Vector3 ScenesToScenesPoint(Vector3 point, float toPointZ, Camera camera = null)        //将世界坐标转为屏幕坐标
    // {

    //     if (camera == null)
    //     {
    //         camera = Camera.main;
    //     }
    //     Vector3 screenPoint = camera.WorldToScreenPoint(point);
    //     screenPoint.z = toPointZ;
    //     screenPoint = Vector3Utils.UIToScenesPoint(screenPoint);

    //     return screenPoint;
    // }
    /// <summary>
    /// 返回两个坐标点连线上的随机一点
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    /// <returns></returns>
    public static Vector3 GetTagetDirPos(Vector3 worldPosition, float toY)
    {
        Vector3 fome = GameApp.Instance.mainCamera.transform.localPosition;
        Vector3 vector = (fome - worldPosition).normalized;
        Vector3 tagetVew = worldPosition - vector * (toY - worldPosition.y);
        worldPosition = tagetVew;
        return worldPosition;
    }

    /// <summary>
    /// 
    /// </summary>
    public static Vector3 GetCameraPosByOtherCamera(Vector3 point, Camera formCamera = null, Camera toCamera = null)
    {
        point = point - formCamera.transform.position;
        point += toCamera.transform.position;
        return point;
    }

    /// <summary>
    /// 3D物品,是否在屏幕上
    /// </summary>
    public static bool OrInScreen(Vector3 vector3)
    {
        vector3 = Vector3Utils.ScenesToUIPoint(vector3);
        // Debug.Log(vector3);
        if (vector3.x < 0 || vector3.x >= Screen.width)
        {
            return true;
        }
        if (vector3.y < 0 || vector3.y >= Screen.height)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// UI相对坐标
    /// </summary>
    public static void UILocalPosition(GameObject obj, Vector2 vector2)
    {
        obj.GetComponent<RectTransform>().anchoredPosition = vector2;
    }
    //假是重叠，真是不重叠,起点在左下角
    public static bool IsOverlap(RoomInfo a, RoomInfo b) //是否重叠
    {
        //分别判断是a在b左边， a在b右边，a在b上面 ，a在b下面，任意条件成立，证明不重叠
        return a.x + a.width < b.x || a.x > b.x + b.width
            || a.y > b.y + b.height || a.y + a.height < b.y;

    }
    //   方型是否重叠,起点在左下角
    public static bool IsOverlapBySquare(Vector3 formVec, Vector3 toVec, int toW, int toH) //是否重叠
    {
        // if (formVec.x < toVec.x + toW && formVec.x > toVec.x - toW && formVec.y < toVec.y + toH && formVec.y > toVec.y - toH)
        if (formVec.x <= toVec.x && formVec.x + toW > toVec.x && formVec.y <= toVec.y && formVec.y + toH > toVec.y)
        {
            return true;
        }
        return false;
    }
    public static bool IsOverlapBySquare2(Vector3 formVec, Vector3 toVec, int toW, int toH) //是否重叠
    {
        if (formVec.x < toVec.x + toW && formVec.x > toVec.x - toW && formVec.y < toVec.y + toH && formVec.y > toVec.y - toH)
        // if (formVec.x <= toVec.x && formVec.x + toW > toVec.x && formVec.y <= toVec.y && formVec.y + toH > toVec.y)
        {
            return true;
        }
        return false;
    }
    //假是重叠，真是不重叠,起点在左下角
    public static bool IsOverlapByPosAndRoom(Vector3 formVec, Vector3 toVec, int range) //是否重叠
    {
        float dic = Vector3.Distance(formVec, toVec);

        if (dic <= range)
        {
            return true;
        }
        return false;
    }

    public static float Angle2D(Vector3 from_, Vector3 to_)
    {
        //两点的x、y值
        float x = from_.x - to_.x;
        float y = from_.y - to_.y;

        //斜边长度
        float hypotenuse = Mathf.Sqrt(Mathf.Pow(x, 2f) + Mathf.Pow(y, 2f));

        //求出弧度
        float cos = x / hypotenuse;
        float radian = Mathf.Acos(cos);

        //用弧度算出角度    
        float angle = 180 / (Mathf.PI / radian);

        if (y < 0)
        {
            angle = -angle;
        }
        else if ((y == 0) && (x < 0))
        {
            angle = 180;
        }
        return angle;
    }
    public static float Angle2D2(Vector3 from_, Vector3 to_)
    {
        //两点的x、y值
        float x = from_.x - to_.x;
        float y = from_.z - to_.z;

        //斜边长度
        float hypotenuse = Mathf.Sqrt(Mathf.Pow(x, 2f) + Mathf.Pow(y, 2f));

        //求出弧度
        float cos = x / hypotenuse;
        float radian = Mathf.Acos(cos);

        //用弧度算出角度    
        float angle = 180 / (Mathf.PI / radian);

        if (y > 0)
        {
            angle = -angle;
        }
        else if ((y == 0) && (x < 0))
        {
            angle = 180;
        }
        return angle;
    }

    public static float Angle2D(Vector3 from_, Vector3 to_, Transform transform)
    {
        Vector3 targetDir = to_ - from_; // 目标坐标与当前坐标差的向量
                                         // Debug.Log(this.angleX);
        float angle = Vector2.Angle(transform.forward, targetDir);
        // if (y < 0)
        // {
        //     angle = -angle;
        // }
        // else if ((y == 0) && (x < 0))
        // {
        //     angle = 180;
        // }

        return angle;
    }

    // 2D 扇形随机点生成
    public static Vector3 GetRandomPoint2D(float radius, float startAngleDeg, float angleLengthDeg)
    {
        // 生成均匀分布的半径和角度
        float randomRadius = radius;
        // float randomRadius = radius * Mathf.Sqrt(Random.value);
        float randomAngleDeg = startAngleDeg + Random.value * angleLengthDeg;
        float angleRad = randomAngleDeg * Mathf.Deg2Rad;

        // Debug.Log("randomRadius==" + randomAngleDeg);
        // 转换为笛卡尔坐标
        float x = randomRadius * Mathf.Cos(angleRad);
        float y = randomRadius * Mathf.Sin(angleRad);

        return new Vector3(x, y, 0);
    }

}
public class RoomInfo
{
    //
    public float x;
    public float y;
    public float width;
    public float height;

}