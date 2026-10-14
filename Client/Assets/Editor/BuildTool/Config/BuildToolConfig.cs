using UnityEngine;
using TMPro;

#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace BuildTool.Config
{
    public sealed class BuildToolConfig : ScriptableObject
    {
#if ODIN_INSPECTOR
        [FoldoutGroup("General", Expanded = true)]
        [LabelText("Build Version")]
#else
        [Header("General")]
#endif
        public string buildVersion = "0.0.0";

#if ODIN_INSPECTOR
        [FoldoutGroup("General")]
        [LabelText("Debug Build")]
#endif
        public bool isDebug = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Targets", Expanded = true)]
        [LabelText("Target Platform")]
        [ValueDropdown(nameof(TargetPlatformOptions))]
#else
        [Header("Targets")]
#endif
        public string targetPlatform = "WebGL"; // e.g. WebGL / WeChat / Douyin

#if ODIN_INSPECTOR
        [FoldoutGroup("Targets")]
        [LabelText("CDN Provider")]
        [ValueDropdown(nameof(CdnProviderOptions))]
#endif
        public string cdnProvider = "LocalFolder"; // e.g. Aliyun / Huawei / LocalFolder / None

#if ODIN_INSPECTOR
        [FoldoutGroup("Addressables", Expanded = true)]
        [LabelText("Load Mode")]
        [ValueDropdown(nameof(AddressablesLoadModeOptions))]
        [Tooltip("Remote：按 Remote.LoadPath 加载（通常是 CDN）；Builtin：按 Local.LoadPath/RuntimePath 同源加载（用于规避 WebGL 跨域）。")]
#endif
        public string addressablesLoadMode = "Remote"; // Remote / Builtin

#if ODIN_INSPECTOR
        [FoldoutGroup("Paths", Expanded = true)]
        [LabelText("Output Root")]
#else
        [Header("Paths")]
#endif
        public string outputRoot = "BuildOutput";

#if ODIN_INSPECTOR
        [FoldoutGroup("Paths")]
        [LabelText("Addressables Build Path")]
#endif
        public string addressablesBuildPath = "ServerData";

#if ODIN_INSPECTOR
        [FoldoutGroup("Addressables")]
        [LabelText("Build Mode")]
        [ValueDropdown(nameof(AddressablesBuildModeOptions))]
#else
        [Header("Addressables")]
#endif
        public string addressablesBuildMode = "CleanBuild"; // CleanBuild / BuildOnly

#if ODIN_INSPECTOR
        [FoldoutGroup("Addressables")]
        [LabelText("Content Mode")]
        [ValueDropdown(nameof(ContentModeOptions))]
#endif
        public string contentMode = "Full"; // Full / Update

#if ODIN_INSPECTOR
        [FoldoutGroup("Addressables")]
        [ShowIf(nameof(IsContentUpdate))]
        [LabelText("Previous Content State (.bin)")]
        [FilePath(Extensions = "bin", AbsolutePath = true, RequireExistingPath = true)]
#endif
        public string previousContentStatePath = ""; // addressables_content_state.bin for Update mode

#if ODIN_INSPECTOR
        [FoldoutGroup("Addressables")]
        [LabelText("Archive Content State File")]
#endif
        // CI policy: do not keep/produce local archives. Remote (Jenkins) will handle artifact retention.
        public bool archiveContentStateFile = false;

        // NOTE:
        // Keep this field for backward compatibility with existing *.asset configs.
        // Behavior has changed: BuildTool now persists the remote profile override by default when cdnBaseUrl is set.
        // This flag is currently informational (no longer gates the behavior).
#if ODIN_INSPECTOR
        [FoldoutGroup("Addressables")]
        [LabelText("Persist Remote Profile Override (Legacy)")]
        [Tooltip("兼容字段：保留用于旧配置资产序列化。当前构建在 cdnBaseUrl 有值时会默认持久化写入 Addressables Profiles，不再由该字段控制。")]
#endif
        public bool addressablesPersistRemoteProfile = true;

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN", Expanded = true)]
        [ShowIf(nameof(ShowCdnSection))]
        [LabelText("CDN Base Url")]
#else
        [Header("CDN")]
#endif
        public string cdnBaseUrl = "";     // e.g. https://cdn.example.com/game

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN")]
        [ShowIf(nameof(ShowCdnSection))]
        [LabelText("Auto Prefix (by version)")]
#endif
        public bool cdnAutoPrefixByVersion = true;

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN")]
        [ShowIf(nameof(ShowCdnSection))]
        [ShowIf(nameof(IsAutoCdnPrefixEnabled))]
        [LabelText("Prefix Pattern")]
        [Tooltip("支持占位符：{version} {platform}. 例如：v{version}/{platform}")]
#endif
        public string cdnPrefixPattern = "v{version}/{platform}";

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN")]
        [ShowIf(nameof(ShowCdnSection))]
        [ShowIf(nameof(IsAutoCdnPrefixEnabled))]
        [LabelText("Preview Prefix")]
        [ReadOnly]
        [ShowInInspector]
        private string CdnPrefixPreview => ComputeCdnPrefixPreview();
#endif

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN")]
        [ShowIf(nameof(ShowCdnSection))]
        [HideIf(nameof(IsAutoCdnPrefixEnabled))]
        [LabelText("CDN Prefix")]
#endif
        public string cdnPrefix = "";      // e.g. v1.0.5/douyin

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN")]
        [ShowIf(nameof(ShowCdnSection))]
        [ShowIf(nameof(IsLocalFolderCdn))]
        [LabelText("Local Folder Root")]
#endif
        public string cdnLocalFolder = ""; // for LocalFolder provider

#if ODIN_INSPECTOR
        [FoldoutGroup("CDN")]
        [ShowIf(nameof(ShowCdnSection))]
        [LabelText("Use MD5 Skip")]
#endif
        public bool cdnUseMd5 = true;

#if ODIN_INSPECTOR
        [FoldoutGroup("Aliyun OSS")]
        [ShowIf(nameof(IsAliyunCdn))]
        [LabelText("Endpoint")]
#else
        [Header("Aliyun OSS (Non-Secret)")]
#endif
        public string aliyunEndpoint = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Aliyun OSS")]
        [ShowIf(nameof(IsAliyunCdn))]
        [LabelText("Bucket")]
#endif
        public string aliyunBucket = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Tencent COS")]
        [ShowIf(nameof(IsTencentCosCdn))]
        [LabelText("Region")]
#else
        [Header("Tencent COS (Non-Secret)")]
#endif
        public string tencentCosRegion = ""; // e.g. ap-shanghai

#if ODIN_INSPECTOR
        [FoldoutGroup("Tencent COS")]
        [ShowIf(nameof(IsTencentCosCdn))]
        [LabelText("Bucket")]
        [Tooltip("建议填写完整 Bucket 名（通常包含 appid 后缀），例如：my-bucket-1250000000")]
#endif
        public string tencentCosBucket = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Tencent COS")]
        [ShowIf(nameof(IsTencentCosCdn))]
        [LabelText("AppId (optional)")]
        [Tooltip("可选。若 SDK 需要显式 appid，可填；否则可留空。")]
#endif
        public string tencentCosAppId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Tencent COS")]
        [ShowIf(nameof(IsTencentCosCdn))]
        [LabelText("HTTPS")]
#endif
        public bool tencentCosIsHttps = true;

#if ODIN_INSPECTOR
        [FoldoutGroup("Tencent COS")]
        [ShowIf(nameof(IsTencentCosCdn))]
        [LabelText("Endpoint Suffix (optional)")]
        [Tooltip("可选。高级用法：例如 cos.myqcloud.com。一般留空即可。")]
#endif
        public string tencentCosEndpointSuffix = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Tencent COS")]
        [ShowIf(nameof(IsTencentCosCdn))]
        [LabelText("Host (optional)")]
        [Tooltip("可选。高级用法：手动指定 host。一般留空即可。")]
#endif
        public string tencentCosHost = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform", Expanded = true)]
        [LabelText("AppId")]
#else
        [Header("Platform (Common)")]
#endif
        public string appId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform")]
        [LabelText("Build Description")]
        [TextArea(2, 6)]
#endif
        public string buildDesc = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform")]
        [LabelText("DevTools Path")]
        [FilePath(AbsolutePath = true)]
#endif
        public string devtoolsPath = ""; // optional CLI path (platform-specific)

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform")]
        [LabelText("Douyin Project Output Dir")]
        [FolderPath(AbsolutePath = true)]
        [Tooltip("抖音工程输出文件夹（可选）。填写后构建完成会将抖音工程放到该文件夹。")]
#endif
        public string douyinProjectOutputDir = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform")]
        [LabelText("Douyin IDE CLI Command")]
        [Tooltip("抖音开发者工具 CLI（tt-minigame-ide-cli）的命令名，默认 tmg。文档：https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/dev-tools/development-assistance/ide-cli")]
#endif
        public string douyinIdeCliCommand = "tmg";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform")]
        [LabelText("Douyin Upload Channel")]
        [Tooltip("测试通道 1-24；为空则使用默认通道。对应 tmg upload --channel。")]
#endif
        public string douyinUploadChannel = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options", Expanded = false)]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Debug Symbol Mode (0=Off,1=External,2=Embedded)")]
#endif
        public int douyinDebugSymbolMode = 1;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Show Profiling Panel")]
        [Tooltip("对应 StarkBuilderSetting.profiling（插件 UI：显示性能面板）。")]
#endif
        public bool douyinProfiling = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Development Build")]
#endif
        public bool douyinDevelopmentBuild = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Connect Profiler")]
#endif
        public bool douyinConnectProfiler = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Allow Debugging")]
#endif
        public bool douyinAllowDebugging = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Deep Profiling")]
#endif
        public bool douyinDeepProfiling = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("Brotli Compression (-1=Keep,0=Off,1=On)")]
        [Tooltip("抖音/TTSDK WebGL 构建的 Brotli 压缩开关（插件 UI 里常见的 Brotli 选项）。-1 表示不覆盖插件当前设置。")]
#endif
        public int douyinBrotliCompression = -1;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Douyin Build Options")]
        [ShowIf(nameof(IsDouyin))]
        [LabelText("BuildOptions Override (int, -1=auto)")]
        [Tooltip("高级用法：直接覆盖 StarkBuilderSetting.buildOptions（BuildOptions 位掩码）。-1 表示按上面开关自动计算。")]
#endif
        public int douyinBuildOptionsOverride = -1;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat", Expanded = false)]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat Project Output Dir")]
        [FolderPath(AbsolutePath = true)]
        [Tooltip("微信小游戏工程输出文件夹（可选）。留空则使用 outputRoot/<platform>/<version>/WeChatProj。")]
#endif
        public string wechatProjectOutputDir = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat AppId")]
        [Tooltip("微信小游戏 AppId（通常以 wx 开头）。留空则尝试复用 appId。")]
#endif
        public string wechatAppId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat Unity Heap (MB, 0=SDK config)")]
        [Tooltip("仅在本次微信导出期间临时覆盖 MiniGameConfig.MemorySize，导出结束后恢复。SDK 建议中轻度游戏使用 496MB，并警告 >=500MB 在 32 位 Android 与 iOS 普通模式下较大概率启动失败。")]
#endif
        public int wechatMemorySizeMb = 0;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat Private Key Path (.key)")]
        [FilePath(AbsolutePath = true, RequireExistingPath = true)]
        [Tooltip("微信小游戏自动上传的私钥文件路径（开发设置下载的代码上传密钥）。无头/CI 推荐通过参数覆盖或环境注入。")]
#endif
        public string wechatPrivateKeyPath = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat Robot (0-30)")]
        [Tooltip("miniprogram-ci robot 参数（通常 0-30）。")]
#endif
        public int wechatRobot = 0;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat Upload Version Override")]
        [Tooltip("可选。留空则使用 buildVersion。")]
#endif
        public string wechatUploadVersion = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/WeChat")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("WeChat Upload Desc Override")]
        [Tooltip("可选。留空则使用 buildDesc。")]
        [TextArea(2, 6)]
#endif
        public string wechatUploadDesc = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Tencent Ads", Expanded = false)]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("DataNexus User Action Set Id")]
        [Tooltip("腾讯广告 DataNexus 数据源/行为数据源 ID（非密钥）。secret_key 只允许由构建环境变量 DATANEXUS_SECRET_KEY 提供。")]
#endif
        public string tencentAdsUserActionSetId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Tencent Ads")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("DataNexus Secret Environment Variable")]
        [Tooltip("DataNexus 密钥环境变量名。旧配置留空时兼容使用 DATANEXUS_SECRET_KEY；多产品必须配置产品专用变量，禁止共享密钥。")]
#endif
        public string tencentAdsSecretEnvVarName = "DATANEXUS_SECRET_KEY";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/Tencent Ads")]
        [ShowIf(nameof(IsWeChat))]
        [LabelText("DataNexus Auto Track")]
        [Tooltip("按产品开启 SDK 自动采集生命周期及平台交互；开启后不再重复手动上报启动和前后台事件。业务事件仍保留。")]
#endif
        public bool tencentAdsAutoTrack = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds", Expanded = false)]
        [LabelText("Douyin Rewarded AdId")]
        [Tooltip("抖音激励视频广告位ID。构建时会注入到运行时配置；运行时若 PlayerPrefs/TTStorage 同 key 有值，则以存档值优先。")]
#else
        [Header("Platform Ad IDs")]
#endif
        public string douyinRewardedAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds")]
        [LabelText("Douyin Interstitial AdId")]
#endif
        public string douyinInterstitialAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds")]
        [LabelText("Douyin Banner AdId")]
#endif
        public string douyinBannerAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds")]
        [LabelText("WeChat Rewarded AdId")]
        [Tooltip("微信激励视频广告位ID。构建时会注入到运行时配置；运行时若 PlayerPrefs 同 key 有值，则以存档值优先。")]
#endif
        public string wechatRewardedAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds")]
        [LabelText("WeChat Interstitial AdId")]
#endif
        public string wechatInterstitialAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds")]
        [LabelText("WeChat Banner AdId")]
#endif
        public string wechatBannerAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Platform/AdIds")]
        [LabelText("WeChat Native/Custom AdId")]
        [Tooltip("微信原生模板（CustomAd）广告位 ID。这里只注入运行时配置，不会自动展示；需由明确的业务 UI 挂点决定位置和生命周期。")]
#endif
        public string wechatNativeAdId = "";

#if ODIN_INSPECTOR
        [FoldoutGroup("Pipeline", Expanded = true)]
        [LabelText("Steps CSV")]
#else
        [Header("Pipeline")]
#endif
        public string steps = "Init,PerfPreprocess,AddressablesBuild,CDNUpload,PlayerBuild,PostProcess,UmengInject,TencentAdsInject,Deploy";

#if ODIN_INSPECTOR
        [FoldoutGroup("Pipeline")]
        [LabelText("Upload To Platform")]
#endif
        public bool uploadToPlatform = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Performance", Expanded = true)]
        [LabelText("Strip TTF Reference From Static TMP Fonts")]
        [Tooltip("构建前临时将指定 TMP_FontAsset 的 sourceFontFile(ttf/otf) 引用置空，避免该字体源文件被 Unity 视为依赖而打入包体。\n构建结束会自动还原引用，不会污染工程。")]
#else
        [Header("Performance")]
        [Tooltip("构建前临时将指定 TMP_FontAsset 的 sourceFontFile(ttf/otf) 引用置空，避免该字体源文件被 Unity 视为依赖而打入包体。\n构建结束会自动还原引用，不会污染工程。")]
#endif
        public bool stripTtfReferenceFromStaticTmpFonts = true;

#if ODIN_INSPECTOR
        [FoldoutGroup("Performance")]
        [LabelText("Strip Platform UI Nodes (Addressables Prefabs)")]
        [Tooltip("构建期资源优化：对包含 PlatformUINodeVisibility 的 Addressables Prefab 生成平台专用变体，删除非目标平台节点，从而移除其依赖资源。\n构建结束会自动回滚 Addressables 条目并删除临时资产，不会污染工程。")]
#else
        [Tooltip("构建期资源优化：对包含 PlatformUINodeVisibility 的 Addressables Prefab 生成平台专用变体，删除非目标平台节点，从而移除其依赖资源。\n构建结束会自动回滚 Addressables 条目并删除临时资产，不会污染工程。")]
#endif
        public bool stripPlatformUiNodes = false;

#if ODIN_INSPECTOR
        [FoldoutGroup("Performance")]
        [ShowIf(nameof(stripTtfReferenceFromStaticTmpFonts))]
        [LabelText("Static TMP FontAssets")]
        [ListDrawerSettings(Expanded = true, DraggableItems = true, ShowIndexLabels = true)]
#endif
        public TMP_FontAsset[] staticTmpFontsToStripTtf = new TMP_FontAsset[0];

#if ODIN_INSPECTOR
        [FoldoutGroup("Pipeline")]
        [LabelText("Resources Only")]
#endif
        public bool resourcesOnly = false; // if true, force steps to Init+AddressablesBuild+CDNUpload

#if ODIN_INSPECTOR
        [FoldoutGroup("Pipeline")]
        [LabelText("Auto Install Deps (BatchMode)")]
        [Tooltip("无头/CI 模式下，如果缺少软件依赖（例如 tmg / Aliyun OSS SDK DLL），则自动下载并安装。注意：导入 DLL/修改 Define 可能需要重启 Unity 再跑一次。")]
#endif
        public bool autoInstallDeps = false;

        public const string DefaultAssetPath = "Assets/Editor/BuildTool/BuildToolConfig.asset";

#if ODIN_INSPECTOR
        private bool IsAliyunCdn() => string.Equals(cdnProvider, "Aliyun", System.StringComparison.OrdinalIgnoreCase);
        private bool IsTencentCosCdn() => string.Equals(cdnProvider, "TencentCos", System.StringComparison.OrdinalIgnoreCase);
        private bool IsLocalFolderCdn() => string.Equals(cdnProvider, "LocalFolder", System.StringComparison.OrdinalIgnoreCase);
        private bool IsContentUpdate() => string.Equals(contentMode, "Update", System.StringComparison.OrdinalIgnoreCase);
        private bool IsAutoCdnPrefixEnabled() => cdnAutoPrefixByVersion;
        private bool IsDouyin() => string.Equals(targetPlatform, "Douyin", System.StringComparison.OrdinalIgnoreCase);
        private bool IsWeChat() => string.Equals(targetPlatform, "WeChat", System.StringComparison.OrdinalIgnoreCase);
        private bool ShowCdnSection()
        {
            // Show only when remote distribution is in play (to avoid misleading users who do fully-local builds).
            if (IsContentUpdate()) return true;
            if (!string.IsNullOrEmpty(cdnBaseUrl)) return true;
            return !string.Equals(cdnProvider, "None", System.StringComparison.OrdinalIgnoreCase);
        }

        private string ComputeCdnPrefixPreview()
        {
            var version = buildVersion ?? string.Empty;
            var platform = (targetPlatform ?? string.Empty).Trim().ToLowerInvariant();
            var pattern = string.IsNullOrEmpty(cdnPrefixPattern) ? "v{version}/{platform}" : cdnPrefixPattern;
            return pattern.Replace("{version}", version).Replace("{platform}", platform).Trim().Trim('/');
        }

        private static readonly string[] TargetPlatformOptions = { "WebGL", "Douyin", "WeChat", "Android", "iOS" };
        private static readonly string[] CdnProviderOptions = { "None", "LocalFolder", "Aliyun", "TencentCos" };
        private static readonly string[] AddressablesLoadModeOptions = { "Remote", "Builtin" };
        private static readonly string[] AddressablesBuildModeOptions = { "CleanBuild", "BuildOnly" };
        private static readonly string[] ContentModeOptions = { "Full", "Update" };
#endif
    }
}
