using UnityEngine;

/// <summary>
/// 动态列表占位组件（由 PSD→Prefab 转换流程自动挂载）。
/// 用于把“PSD 里画出的多项”转化为“运行时动态生成”的结构，并保留必要的需求沟通信息。
/// </summary>
public class PsdDynamicListPlaceholder : MonoBehaviour
{
    [Header("Runtime binding")]
    public Transform content;
    public GameObject itemPrefab;

    [Header("Notes")]
    [TextArea(2, 8)]
    public string notes;

    [Header("Open questions to confirm")]
    [TextArea(2, 8)]
    public string[] openQuestions;
}

