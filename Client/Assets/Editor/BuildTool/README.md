## BuildTool（通用构建流水线）

### TapTap 小游戏

工程接入官方 `com.taptap.minigame` 2.0.21，使用 Unity 2022.3.62f3 和 WebGL Build Support。构建入口使用官方转换器。微信小游戏 SDK 与 TapTap 插件不兼容，需在独立 Unity 工程中构建微信版。

1. 在 TapTap 开发者后台创建小游戏，取得小游戏 AppID。准备一个独立版本的 HTTPS CDN 目录。
2. 关闭 Unity 编辑器中的 `Client`，在仓库根目录运行以下命令。也可双击批处理并按提示输入 AppID 和 CDN 目录，默认版本为 1.0.0。

```powershell
.\Build-TapTap-MiniGame.bat -AppId your-app-id -CdnUrl https://cdn.example.com/taptap/1.0.0/ -Version 1.0.0
```

3. 构建日志和产物写入 `production/taptap-builds/<版本>-<时间>/`。按官方资源部署说明，将 `export/webgl/` 中生成的首包资源、`StreamingAssets/` 和存在时的 `Assets/` 上传到上一步填写的 CDN，保留相对路径。
4. 在 TapTap 后台提交 `export/game.zip`。开启 Wasm 分包时使用 `export/game_wasm_split.zip`。上传后通过后台二维码在 TapTap 真机验证启动、战斗和卡牌加载。

还未取得小游戏 AppID 时，可运行 `.\Build-TapTap-MiniGame.bat -VerifySdk` 检查 SDK 导入、WebGL 目标和脚本编译。该模式输出日志。

在 Dirichlet 媒体管理平台创建「小游戏」媒体，并取得各类广告位 ID（`adUnitId`）。`Build-TapTap-MiniGame.bat` 和 `TapTap-Packager\Build-TapTap.bat` 均支持下列广告参数。

| 广告 | 打包参数 | 环境变量 |
| --- | --- | --- |
| 激励视频 | `-RewardedAdUnitId` | `NB_TAPTAP_REWARDED_AD_UNIT_ID` |
| 横幅 | `-BannerAdUnitId` | `NB_TAPTAP_BANNER_AD_UNIT_ID` |
| 插屏 | `-InterstitialAdUnitId` | `NB_TAPTAP_INTERSTITIAL_AD_UNIT_ID` |

测试媒体切换到正式媒体时，替换对应广告位 ID 后重新打包。TapTap 小游戏 AppID 仍由 `-AppId` 单独指定，快捷打包入口沿用其项目 AppID。缺少广告位 ID 时，对应广告不可用。

参考 [Dirichlet 小游戏媒体接入](https://ssp.dirichlet.cn/docs/mini-program-guide/) 和 [TapTap Unity 广告接口](https://developer.taptap.cn/minigameapidoc/dev/engine/unity-adaptation/unity-ad/)。

参考 [TapTap Unity 接入与打包](https://developer.taptap.cn/minigameapidoc/dev/engine/unity-adaptation/unity-webGL/) 和 [资源部署](https://developer.taptap.cn/minigameapidoc/dev/engine/unity-adaptation/resource/)。

### Windows 网页试玩包

在仓库根目录双击 `Build-WebGL.bat`。默认使用 `browser-年月日-时分秒` 作为版本，在 `production/webgl-builds/<版本>/` 下输出构建日志和文件。Unity 优先从项目版本对应的 Unity Hub 安装路径查找，找不到时检查 `D:/unity/Editor/Unity.exe`。

构建成功后，将 `production/webgl-builds/<版本>/player/WebGL/<版本>/` 整个上传 CDN，访问其中的 `index.html`。脚本会校验播放器和同源 Addressables 资源，上传由发布者执行。

从命令行指定版本、Unity 路径和产物根目录时，可用以下命令。相对产物路径以仓库根目录为准，已存在的版本目录需要另选版本名。

```bat
Build-WebGL.bat -Version browser-preview -UnityPath "D:\unity\Editor\Unity.exe" -OutputRoot "D:\WebGL Builds"
```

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
# Android APK 和 Addressables 本地构建

安装当前 Unity 版本的 Android Build Support、SDK、NDK 和 OpenJDK。在 **File → Build Settings** 将构建目标切换到 Android，然后从 **Tools → BuildTool → Android** 选择 **Build APK and Addressables**。正式构建使用 Player Settings 的 Android 签名。只做本机安装测试时，可手动选择 **Build APK and Addressables (Debug Signing)**。

批处理从仓库根目录运行，使用当前 Unity 版本对应的编辑器路径。

```powershell
& 'C:/path/to/Unity.exe' -batchmode -quit -projectPath (Resolve-Path ./Client).Path -buildTarget Android -executeMethod BuildTool.Entry.AndroidApkBuild.Build -logFile -
```

如需调试签名，给上述命令追加 `-androidDebugSigning`。正式构建前在 **Player Settings → Android** 核对包名、Keystore、别名和签名密码。

每次成功构建会创建 `Client/BuildOutput/Android/<versionCode>/`，其中包含以下文件：

- `NumberBattle-<version>.apk` 可直接安装。
- `Upload/Android/numberBattle/<version>/` 包含手动上传所需的 bundle、catalog JSON 和 hash。将 **`Upload/` 内的全部内容** 上传到域名 `gamecasual.redtianfeng.xyz` 的网站根目录，保留完整目录结构；不要额外套 `Upload` 或 `Addressables` 文件夹。最终资源地址为 `https://gamecasual.redtianfeng.xyz/Android/numberBattle/<version>/`。游戏部署标识 `numberBattle` 固定，不随显示名称变化，避免与其他游戏冲突。APK 保留在本次构建根目录，不放入资源上传目录。
- `build-info.txt` 记录版本、APK 文件名、游戏标识、相对上传根目录、服务器资源目录、签名选项和完整下载地址。`ContentState/` 用于留存 Addressables 内容状态文件。

版本号保留项目中的主、次版本，并按项目版本尾号、Android versionCode、本地版本记录、已有构建目录中的最大编号加一。成功版本保存在 `Client/UserSettings/AndroidApkBuild/last-version-code`，清理构建产物后仍可继续递增。若换机器构建，可迁移这个文件以延续版本。构建失败时编号不会提交。构建过程中不会上传文件。

已有 `0.0.9` 构建仍使用原 `/Android/0.0.9/` 地址，不要只移动旧资源到新游戏目录；新目录与下载地址从下一次新版本构建一起生效。
