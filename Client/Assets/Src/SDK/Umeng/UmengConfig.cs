using System;
using UnityEngine;

/// <summary>
/// 友盟配置
/// </summary>
[Serializable]
public struct UmengConfig
{
    [Tooltip("友盟 AppKey")]
    public string AppKey;

    [Tooltip("渠道ID")]
    public string ChannelId;
}
