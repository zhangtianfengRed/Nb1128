using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraAutoFix : MonoBehaviour
{
    public static CameraAutoFix ins;
    // [SerializeField]
    public Transform background;
    private float designOrthographicSize;
    private float designHeight;
    private float designWidth;
    private float designAspect;
    public Camera _camera;
    private float fieldOfView;

    public void Awake()
    {
        Init();
    }
    void Start()
    {
        // Init();
    }

    public void Init()
    {
        if (_camera == null)
        {
            // _camera = this.gameObject.GetComponent<Camera>();
            return;
        }
        CameraAutoFix.ins = this;
        ScreenOrientation designAutoRotation = Screen.orientation;
        bool isOrthographic = _camera.orthographic;
        Rect rect = _camera.rect;
        float aspect = Screen.width / (float)Screen.height;
        aspect *= rect.width / rect.height;
        designHeight = 1920f;
        designWidth = 1080f;
        designAspect = designWidth / designHeight;
        this.fieldOfView = _camera.fieldOfView;

        // this.designFieldOfView = 10;
        if (isOrthographic)
        {
            OrthographicFix(designAutoRotation, aspect);
            return;
        }
        PerspectiveFix(designAutoRotation, aspect);
        Debug.Log("CameraAutoFix");
    }

    private void OrthographicFix(ScreenOrientation designAutoRotation, float aspect)
    {
        designOrthographicSize = _camera.orthographicSize;

        // 计算设计分辨率下的宽度和高度对应的正交尺寸
        float designWidthSize = designOrthographicSize * designAspect;  // 设计宽度对应的正交尺寸
        float designHeightSize = designOrthographicSize;                 // 设计高度对应的正交尺寸

        // 使用"Fit to Screen"策略：确保场景内容完整显示，不露出背景
        // 计算按宽度适配和按高度适配所需的正交尺寸，取较大值
        float widthBasedSize = designWidthSize / aspect;  // 按宽度适配：保证宽度内容完整
        float heightBasedSize = designHeightSize;         // 按高度适配：保证高度内容完整

        // 取较大值，确保场景内容完整显示且不露出背景
        _camera.orthographicSize = Mathf.Max(widthBasedSize, heightBasedSize);

        // 调试日志
        Debug.Log($"正交相机适配: 设计尺寸={designOrthographicSize}, 实际宽高比={aspect:F3}, " +
                  $"设计宽高比={designAspect:F3}, 最终尺寸={_camera.orthographicSize:F3}");
    }

    private void PerspectiveFix(ScreenOrientation designAutoRotation, float aspect)
    {
        float designFieldOfView = this.fieldOfView;

        // 使用"Fit to Screen"策略：确保场景内容完整显示，不露出背景
        // 计算按宽度适配和按高度适配所需的FOV，取较小值（FOV越小，视野越大）
        float widthBasedFOV = designFieldOfView * (designAspect / aspect);  // 按宽度适配
        float heightBasedFOV = designFieldOfView;                            // 按高度适配

        // 取较小值，确保场景内容完整显示且不露出背景
        _camera.fieldOfView = Mathf.Min(widthBasedFOV, heightBasedFOV);

        // 调试日志
        Debug.Log($"透视相机适配: 设计FOV={designFieldOfView}, 实际宽高比={aspect:F3}, " +
                  $"设计宽高比={designAspect:F3}, 最终FOV={_camera.fieldOfView:F3}");

        // 背景适配：根据实际宽高比和FOV变化调整背景缩放
        if (background)
        {
            Vector3 originalScale = background.localScale;
            float fovRatio = _camera.fieldOfView / designFieldOfView;
            float aspectRatio = aspect / designAspect;
            
            // 背景需要同时适配宽高比变化和FOV变化
            float scaleX = originalScale.x * aspectRatio * fovRatio;
            float scaleY = originalScale.y * fovRatio;  // Y轴只受FOV影响
            background.localScale = new Vector3(scaleX, scaleY, originalScale.z);
        }
    }
    public struct CamereArea
    {
        public float height;
        public float width;
        public override string ToString()
        {
            return "(height:" + height + ";width:" + width + ")";
        }
    }
    public CamereArea GetCameraAreaWithDistance(float distance)
    {
        float halfFOV = (_camera.fieldOfView * 0.5f) * Mathf.Deg2Rad;
        float aspect = _camera.aspect;
        float height = distance * Mathf.Tan(halfFOV);
        float width = height * aspect;
        CamereArea camereArea = new CamereArea() { height = height, width = width };
        return camereArea;
    }

    public Vector3 ConvertWordPositionToCameraPosition(Vector3 wordPosition, float aimZ)
    {
        CamereArea camereArea = GetCameraAreaWithDistance(wordPosition.z - _camera.transform.position.z);
        CamereArea camereAreaAim = GetCameraAreaWithDistance(aimZ - _camera.transform.position.z);
        //Debug.Log("camereArea=" + camereArea + ",camereAreaAim=" + camereAreaAim);
        float heightRadio = camereAreaAim.height / (camereArea.height);
        float widthRadio = camereAreaAim.width / (camereArea.width);
        // Debug.Log("wordPosition:(" + wordPosition.x + "," + wordPosition.x + "," + wordPosition.z + ")");
        // Debug.Log("heightRadio=" + heightRadio + ",widthRadio=" + widthRadio);
        Vector3 convertPosition = new Vector3(wordPosition.x * widthRadio, wordPosition.y * heightRadio, wordPosition.z);
        return convertPosition;
    }
    public Vector3 ConvertWordPositionToCameraPositionY(Vector3 wordPosition, float aim)
    {
        CamereArea camereArea = GetCameraAreaWithDistance(wordPosition.y - _camera.transform.position.y);
        CamereArea camereAreaAim = GetCameraAreaWithDistance(aim - _camera.transform.position.y);
        //Debug.Log("camereArea=" + camereArea + ",camereAreaAim=" + camereAreaAim);
        float heightRadio = camereAreaAim.height / (camereArea.height);
        float widthRadio = camereAreaAim.width / (camereArea.width);
        // Debug.Log("wordPosition:(" + wordPosition.x + "," + wordPosition.x + "," + wordPosition.z + ")");
        // Debug.Log("heightRadio=" + heightRadio + ",widthRadio=" + widthRadio);
        Vector3 convertPosition = new Vector3(wordPosition.x * widthRadio, wordPosition.y, wordPosition.z * heightRadio);
        return convertPosition;
    }
}