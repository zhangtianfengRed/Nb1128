## BuildTool（通用构建流水线）

### 入口
- **CLI/Jenkins**：`-executeMethod BuildTool.Entry.BuildEntry.Build`
- **CLI/Jenkins（仅安装依赖）**：`-executeMethod BuildTool.Entry.BuildEntry.InstallDeps`
- **本地窗口**：`Tools/BuildTool`

### 配置
在窗口中点击“创建配置”生成 `BuildToolConfig.asset`。

CLI 参数会覆盖配置（不会写回 asset）：
- `-configPath`：配置资产路径（默认 `BuildToolConfig.DefaultAssetPath`）
- `-targetPlatform`：`WebGL/Android/iOS`（当前内置 `WebGL`）
- `-buildVersion`：版本号
- `-isDebug`：true/false
- `-resourcesOnly`：true/false（只构建资源：强制 steps=Init,AddressablesBuild,CDNUpload，并关闭 uploadToPlatform）
- `-cdnProvider`：`None/LocalFolder/Aliyun`
- `-cdnBaseUrl`：例如 `https://cdn.example.com/game`
- `-cdnAutoPrefixByVersion`：true/false（默认 true；开启后自动生成 cdnPrefix）
- `-cdnPrefixPattern`：默认 `v{version}/{platform}`（占位符：`{version}` `{platform}`）
- `-cdnPrefix`：手动覆盖前缀（会覆盖自动生成）
- `-cdnLocalFolder`：LocalFolder 上传目标根目录
- `-addressablesLoadMode`：`Remote/Builtin`（Remote：按 Remote.LoadPath 生成 URL；Builtin：强制同源/本地加载，规避 WebGL 跨域）
- `-addressablesBuildMode`：`CleanBuild/BuildOnly`
- `-addressablesBuildPath`：Addressables 输出目录（构建时会强制将 Addressables Profile 输出写入该目录的 `[BuildTarget]` 子目录）
- `-archiveContentStateFile`：true/false（已废弃：BuildTool 默认**不再本地归档**，此参数会被忽略，仅用于兼容旧配置）
- `-douyinProjectOutputDir`：抖音工程输出目录（可选；会尽量将抖音转换产物输出到该目录）
- `-douyinIdeCliCommand`：抖音 IDE CLI 命令名（默认 `tmg`，需要安装 `tt-minigame-ide-cli`）
- `-douyinUploadChannel`：上传测试版通道（1-24，可选；对应 `tmg upload --channel`）
- `-douyinDebugSymbolMode`：0/1/2（0=Off 1=External 2=Embedded；同步到 StarkBuilderSetting.symbolMode）
- `-douyinProfiling`：true/false（显示性能面板；同步到 StarkBuilderSetting.profiling）
- `-douyinBrotliCompression`：int（-1=不覆盖 0=关闭 1=开启；同步到 StarkBuilderSetting 的 Brotli 相关字段，字段名因版本可能不同）
- `-douyinDevelopmentBuild`：true/false（BuildOptions.Development）
- `-douyinConnectProfiler`：true/false（BuildOptions.ConnectWithProfiler）
- `-douyinAllowDebugging`：true/false（BuildOptions.AllowDebugging）
- `-douyinDeepProfiling`：true/false（BuildOptions.EnableDeepProfilingSupport）
- `-douyinBuildOptionsOverride`：int（-1=自动；>=0 直接覆盖 StarkBuilderSetting.buildOptions）
- `-steps`：逗号分隔步骤（默认 `Init,AddressablesBuild,CDNUpload,PlayerBuild,PostProcess,Deploy`）
- `-uploadToPlatform`：true/false（默认 false）
- `-autoInstallDeps`：true/false（无头/CI 自动安装软件依赖，如 tmg、Aliyun OSS SDK DLL。注意：导入 DLL/设置 Define 可能需要重启 Unity 再跑一次）
- `-douyinRewardedAdId` / `-douyinInterstitialAdId` / `-douyinBannerAdId`：抖音广告位 ID（构建注入到运行时配置，存档同 key 优先）
- `-wechatRewardedAdId` / `-wechatInterstitialAdId` / `-wechatBannerAdId` / `-wechatNativeAdId`：微信广告位 ID（构建注入到运行时配置，存档同 key 优先；原生模板位只配置、不自动展示）
- `-tencentAdsUserActionSetId`：DataNexus 数据源 ID（非密钥）。配置该 ID 并启用 `TencentAdsInject` 时，还必须由配置指定的环境变量提供密钥；旧配置默认使用 `DATANEXUS_SECRET_KEY`，多产品应设置独立变量名（例如 `DATANEXUS_CUIPI_SECRET_KEY`）。密钥不得写入配置资产、源码或日志。未配置数据源的微信产品会明确跳过注入。

DataNexus 自动采集由产品配置资产中的 `tencentAdsAutoTrack` 控制（默认 false，不使用全局开关）。开启后 SDK 负责启动、前后台及其支持的平台交互采集，注入层停止重复手动启动/前后台上报；原有关卡、激励广告等业务事件保持不变。小兵闯列国和小兵攻坚战配置已分别开启，其他产品保持原设置。

### 无头：仅安装依赖（InstallDeps）

用于 CI 预热依赖（不跑构建）：
- `-executeMethod BuildTool.Entry.BuildEntry.InstallDeps`
- 可选参数：
  - `-installAllDeps`：true/false（安装 tmg + Aliyun OSS SDK）
  - `-installTmg`：true/false
  - `-installAliyun`：true/false
  - 如果都不传，会尝试按 `-configPath` 推断需要安装哪些依赖；推断失败则默认安装全部
- 退出码：`0` 成功；`12`（RequiresRestart）表示已导入 DLL/设置 Define，建议重启 Unity 再进行构建

构建结束会在 `outputRoot` 下生成 `build-manifest.json`。

### 抖音测试版自动上传（tmg）
参考文档：[抖音开发者工具 CLI（tt-minigame-ide-cli）](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/dev-tools/development-assistance/ide-cli)

- **安装**：`npm install -g tt-minigame-ide-cli`（命令名：`tmg`）
- **一键安装（推荐）**：`Tools/BuildTool/抖音 安装IDE CLI(tmg)`（会在 `UserSettings/BuildTool/DouyinCli` 下安装便携 Node.js+CLI，无需管理员权限）
- **macOS 说明**：
  - 推荐直接安装：`npm install -g tt-minigame-ide-cli`，并保证 `tmg` 在 PATH 中（BuildTool 会通过 `which tmg` 探测）
  - 一键安装器在 macOS 下会下载对应架构的 Node.js tar.gz 并用系统 `tar` 解压（需要系统自带 `tar`）
- **账号密码（GUI 环境变量）**：`Tools/BuildTool/抖音 账号密码(IDE CLI)`（写入环境变量；默认写入当前 Unity 进程，可选同步到 Windows 用户环境变量）
- **启用**：在配置里设置 `uploadToPlatform=true`，并确保 `targetPlatform=Douyin`
- **登录（可选，CI 推荐）**：通过环境变量提供账号密码，BuildTool 会在上传前自动执行 `tmg login-e`：
  - `DOUYIN_TMG_EMAIL`
  - `DOUYIN_TMG_PASSWORD`
  - 可选：`DOUYIN_TMG_PROXY`

### 阿里云 OSS（官方 SDK）
1. 导入 Aliyun OSS .NET SDK（项目内需能引用 `Aliyun.OSS`）
2. 在 Scripting Define Symbols 增加：`ALIYUN_OSS`
3. 通过 CI 环境变量注入密钥（**不落盘**）：
   - `ALIYUN_OSS_ACCESS_KEY_ID`
   - `ALIYUN_OSS_ACCESS_KEY_SECRET`
   - 可选：`ALIYUN_OSS_ENDPOINT` / `ALIYUN_OSS_BUCKET`（也可在 config 填）

> `cdnUseMd5=true` 时，上传会写入对象自定义元数据 `x-oss-meta-md5`，后续优先用它做跳过判断；ETag 仅作为回退（multipart upload 时 ETag 可能不等于 MD5）。

### 阿里云 OSS SDK 一键安装（跨平台）
- `Tools/BuildTool/阿里云 安装OSS SDK` 现在使用 **直接下载 nupkg + 解压导入 DLL** 的方式，不再依赖 `nuget.exe`，因此可在 Windows/macOS 上工作。
