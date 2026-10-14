## BuildTool - Jenkins/CI 无头构建指南（用于生成 Jenkinsfile）

### 目标
- 在 Jenkins 上以 **Unity BatchMode（无头）**运行 BuildTool
- 支持 **参数覆盖**（CLI 覆盖 `BuildToolConfig`，不写回 asset）
- 通过 Jenkins **Credentials** 注入敏感信息（AK/SK、邮箱密码等），避免落盘/误提交
- 支持 **依赖预热**（自动安装 tmg、Aliyun OSS SDK）以及需要重启 Unity 的场景

---

### 项目目录结构与工作目录约定（重要）
> 让 Cursor 生成 Jenkinsfile 时“工作路径/归档路径”不出错。

#### 1）Unity Project Root
- 本仓库 Unity 工程根目录是：`Client/`
- Jenkins 在运行 Unity 时：
  - **必须**传：`-projectPath "<WORKSPACE>/Client"`
  - 下面提到的相对路径（如 `Assets/...`）均以 `Client/` 为根

#### 2）关键目录（CI 常用）
- **BuildTool 配置资产**（ScriptableObject）：
  - `Client/Assets/Editor/BuildTool/Configs/BuildToolConfig_*.asset`
- **BuildTool 输出目录**（默认/建议）：
  - `Client/BuildOutput/`
  - 其中会生成：`build-manifest.json`、上传二维码 png、以及平台产物目录等
- **Addressables 输出目录**（你们项目目前常用）：
  - `Client/ServerData/<BuildTarget>/`
  - BuildTool 会在构建后把 Addressables 实际输出“收敛/搬运”到该结构（确保上传稳定）
- **CI 依赖缓存目录（自动安装）**：
  - `Client/UserSettings/BuildTool/`
    - `DouyinCli/`：tmg + 便携 Node 安装位置（InstallDeps / autoInstallDeps 会用到）
    - `nuget-cache/`：Aliyun OSS SDK 的 nupkg 缓存
  - 注意：`UserSettings` 通常不进版本库，Jenkins 可选择缓存该目录加速构建

#### 3）建议 Jenkins 工作目录（Workspace）策略
- **Workspace 根**：例如 `$WORKSPACE/numberBattle/`
- **Unity projectPath**：`$WORKSPACE/numberBattle/Client`
- **日志输出**：建议放在 `$WORKSPACE/numberBattle/Client/BuildOutput/` 下（方便一起归档）

---

### 一、核心入口（-executeMethod）

#### 1）执行构建流水线
- 入口：`BuildTool.Entry.BuildEntry.Build`

#### 2）仅安装依赖（不构建）
- 入口：`BuildTool.Entry.BuildEntry.InstallDeps`
- 用途：CI 预热依赖（tmg/OSS SDK），减少构建阶段失败
- 退出码：
  - `0`：依赖已就绪
  - `12`（RequiresRestart）：已导入 DLL/设置 Define，建议 **重启 Unity 再跑一次**（CI 通常直接重跑 InstallDeps 或重跑 Build）

---

### 二、Unity 无头启动参数（建议固定）

#### 通用推荐参数
- `-batchmode -nographics -quit`
- `-projectPath "<ABS_PATH_TO_Client>"`
- `-logFile "<ABS_PATH_TO_LOG>"`

#### 示例（构建）
```bash
"/Applications/Unity/Hub/Editor/2022.3.52f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit \
  -projectPath "/ABS/PATH/numberBattle/Client" \
  -executeMethod BuildTool.Entry.BuildEntry.Build \
  -logFile "/ABS/PATH/numberBattle/Client/BuildOutput/ci-build.log" \
  -configPath "Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin.asset"
```

#### 示例（仅安装依赖）
```bash
"/Applications/Unity/Hub/Editor/2022.3.52f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit \
  -projectPath "/ABS/PATH/numberBattle/Client" \
  -executeMethod BuildTool.Entry.BuildEntry.InstallDeps \
  -installAllDeps true \
  -logFile "/ABS/PATH/numberBattle/Client/BuildOutput/ci-install-deps.log"
```

---

### 三、BuildTool CLI 参数（可覆盖配置，不写回）

#### 基础参数
- `-configPath`：配置资产路径（例如 `Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin.asset`）
- `-targetPlatform`：`WebGL/Douyin/WeChat/Android/iOS`
- `-buildVersion`：版本号（写入 `PlayerSettings.bundleVersion`）
- `-isDebug`：true/false
- `-outputRoot`：输出根目录（相对/绝对均可）
- `-steps`：逗号分隔（仅控制启用/禁用，不改变执行顺序）
- `-resourcesOnly`：true/false（只构建资源：强制 steps=Init,AddressablesBuild,CDNUpload，并关闭 uploadToPlatform）
- `-uploadToPlatform`：true/false（是否执行 Deploy 上传到平台）

#### 依赖自动安装（无头模式）
- `-autoInstallDeps`：true/false
  - 用于 BatchMode 下自动安装软件依赖（tmg、Aliyun OSS SDK DLL）
  - 注意：导入 DLL/设置 Define 可能触发编译/域重载，CI 最稳的策略是：先跑 `InstallDeps`，如退出码=12 则重跑一次，然后再跑 `Build`

#### Addressables
- `-addressablesLoadMode`：`Remote/Builtin`
  - Remote：默认行为（当 `cdnBaseUrl` 有值时，BuildTool 会将 Remote.LoadPath 写成远端 URL）
  - Builtin：强制 Addressables 使用 Local.LoadPath（同源相对路径，例如 `ServerData/[BuildTarget]`），并使用本地 catalog（BuildRemoteCatalog=false），用于规避 WebGL 跨域
- `-addressablesBuildMode`：`CleanBuild/BuildOnly`
- `-addressablesBuildPath`：Addressables 输出根目录（最终会收敛到 `<BuildPath>/<BuildTarget>`）
- `-contentMode`：`Full/Update`
- `-previousContentStatePath`：Update 模式必填
- `-archiveContentStateFile`：true/false（已废弃：BuildTool 默认**不再本地归档**，此参数会被忽略，仅用于兼容旧配置）

#### CDN（通用）
- `-cdnProvider`：`None/LocalFolder/Aliyun`
- `-cdnBaseUrl`：例如 `https://cdn.example.com/game`
- `-cdnAutoPrefixByVersion`：true/false
- `-cdnPrefixPattern`：默认 `v{version}/{platform}`
- `-cdnPrefix`：手动覆盖前缀
- `-cdnUseMd5`：true/false

#### Douyin（tmg 上传）
- `-douyinProjectOutputDir`：抖音工程输出目录
- `-douyinIdeCliCommand`：tmg 可执行路径或命令名（默认 `tmg`）
- `-douyinUploadChannel`：测试通道 `1-24`

#### Douyin（构建选项，同步到 StarkBuilderSetting.asset）
- `-douyinDebugSymbolMode`：0/1/2（0=Off 1=External 2=Embedded；→ `symbolMode`）
- `-douyinProfiling`：true/false（显示性能面板；→ `profiling`）
- `-douyinBrotliCompression`：int（-1=不覆盖 0=关闭 1=开启；→ Brotli 相关字段，字段名因 TTSDK 版本可能不同）
- `-douyinDevelopmentBuild`：true/false（BuildOptions.Development）
- `-douyinConnectProfiler`：true/false（BuildOptions.ConnectWithProfiler）
- `-douyinAllowDebugging`：true/false（BuildOptions.AllowDebugging）
- `-douyinDeepProfiling`：true/false（BuildOptions.EnableDeepProfilingSupport）
- `-douyinBuildOptionsOverride`：int（-1=自动；>=0 直接覆盖 buildOptions 位掩码）

#### AppId
- `-appId`：抖音 `project.config.json` 的 appid（构建前同步到 `StarkBuilderSetting.asset` 的 `_appId`，并在生成工程后兜底写回 `tt-minigame/project.config.json`）

#### AdIds（构建注入运行时配置）
- `-douyinRewardedAdId` / `-douyinInterstitialAdId` / `-douyinBannerAdId`
- `-wechatRewardedAdId` / `-wechatInterstitialAdId` / `-wechatBannerAdId`
- 说明：构建阶段会生成 `Resources/Build/ad_runtime_config.json` 供运行时读取；若运行时同 key 的 `PlayerPrefs/TTStorage` 已有值，则以存档值优先。

---

### 四、敏感信息注入（必须走 Jenkins Credentials）

#### 1）Aliyun OSS（通过环境变量注入）
BuildTool 不会保存 AK/SK 到磁盘，CI 必须注入：
- `ALIYUN_OSS_ACCESS_KEY_ID`
- `ALIYUN_OSS_ACCESS_KEY_SECRET`

（非敏感的 endpoint/bucket 建议放在 `BuildToolConfig` 或 CLI 参数）

#### 2）Douyin tmg 登录（通过环境变量注入）
CI 必须注入：
- `DOUYIN_TMG_EMAIL`
- `DOUYIN_TMG_PASSWORD`
- 可选：`DOUYIN_TMG_PROXY`

> 约束：登录不自动重试（避免触发平台限制）。CI 需要保证账号/密码正确、网络代理可用。

---

### 五、Jenkins Pipeline 建议结构（两阶段）

#### 阶段 A：InstallDeps（依赖预热）
- 执行 `BuildTool.Entry.BuildEntry.InstallDeps -installAllDeps true`
- 如果退出码为 `12`：重启 Unity 进程再跑一次 InstallDeps 或直接进入阶段 B（推荐重跑一次 InstallDeps）

#### 阶段 B：Build（真正构建）
- 执行 `BuildTool.Entry.BuildEntry.Build`
- 建议显式传：`-configPath -buildVersion -targetPlatform -autoInstallDeps`

---

### 六、日志与产物定位
- Unity 日志：使用 `-logFile` 指定到工作空间路径，便于 Jenkins 归档
- BuildTool 产物：`outputRoot` 下会生成 `build-manifest.json`
  - 包含每个 step 的结果与 meta（tmg stdout/stderr、appid before/after、上传二维码路径/shortUrl 等）

---

### 七、常见无头失败点（CI 排查清单）
- **tmg 找不到 / node 找不到**：
  - mac：确保 `tmg` 在 PATH，或先跑 InstallDeps，让 BuildTool 使用便携 node+tmg.js
- **Aliyun OSS SDK 刚安装但同进程仍无法引用**：
  - 这是 Unity 导入 DLL/define 后的编译/域重载问题；按 `RequiresRestart(12)` 退出码重跑即可
- **Addressables 输出目录为空**：
  - BuildTool 会嗅探并搬运到 `<addressablesBuildPath>/<BuildTarget>`，仍为空则检查 Addressables 分组/构建配置

