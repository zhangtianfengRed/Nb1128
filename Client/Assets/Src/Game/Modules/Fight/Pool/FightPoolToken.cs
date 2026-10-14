using UnityEngine;

public enum FightPoolCategory
{
    Role,
    Bullet,
    FloatingText,
}

/// <summary>
/// 对象池标记组件（挂在被池化的实例上）。
/// 注意：这是运行时自动 AddComponent 的脚本，但依然保持“类名=文件名”的 Unity 习惯，便于定位与序列化排查。
/// </summary>
public sealed class FightPoolToken : MonoBehaviour
{
    public string poolKey;
    public FightPoolCategory category;
    public int maxCache = -1;

    public bool hasInitialTransform;
    public Vector3 initialLocalPosition;
    public Quaternion initialLocalRotation;
    public Vector3 initialLocalScale;

    // 角色/怪物朝向通常由 "body" 子节点的 scale/rotation 控制；池化复用时必须还原，否则跨回合会残留翻转状态。
    public bool hasInitialBodyTransform;
    public Vector3 initialBodyLocalScale;
    public Vector3 initialBodyLocalEulerAngles;

    // 骨骼姿态缓存（解决：die 动画写了 bone_1，但 idle 不写 => 骨骼无法自行恢复）
    // 约定：优先以 "bone_1" 定位骨骼树的根（取其父节点），仅缓存该子树，避免全层级重置的副作用。
    [System.NonSerialized] public bool hasInitialBonePose;
    [System.NonSerialized] public Transform boneRoot;
    [System.NonSerialized] public Transform[] boneTransforms;
    [System.NonSerialized] public Vector3[] boneLocalPos;
    [System.NonSerialized] public Quaternion[] boneLocalRot;
    [System.NonSerialized] public Vector3[] boneLocalScale;
}

