## BuildTool 无头构建调用指南（BatchMode/CI）

本项目的构建流水线入口为 `BuildTool.Entry.BuildEntry.Build`，支持在 **Unity BatchMode（无头）** 运行。

> 重要：你现在项目里默认配置资产 `Assets/Editor/BuildTool/BuildToolConfig.asset` 可能不存在/被删除，因此 **建议始终显式传 `-configPath`** 指向一个实际存在的 `BuildToolConfig` 资产（例如 `Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin.asset`）。

---

### 一、最常用：执行完整流水线（Build）

#### Windows（PowerShell 示例）

```powershell
$UNITY="D:\Unity\Unity2021.3.16\2022.3.10f1c1\Editor\Unity.exe"
$PROJ="I:\Project\RuinSurvivor\RuinsSurvivor"
$CFG ="Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin.asset"

& $UNITY -batchmode -quit -nographics -projectPath $PROJ `
  -executeMethod BuildTool.Entry.BuildEntry.Build `
  -configPath $CFG `
  -buildVersion "0.0.51" `
  -targetPlatform "Douyin"

exit $LASTEXITCODE
```

#### macOS/Linux（bash 示例）

```bash
UNITY="/Applications/Unity/Hub/Editor/2022.3.10f1/Unity.app/Contents/MacOS/Unity"
PROJ="/path/to/RuinsSurvivor"
CFG="Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin.asset"

"$UNITY" -batchmode -quit -nographics -projectPath "$PROJ" \
  -executeMethod BuildTool.Entry.BuildEntry.Build \
  -configPath "$CFG" \
  -buildVersion "0.0.51" \
  -targetPlatform "Douyin"

exit $?
```

---

### 二、仅预热依赖（InstallDeps）

用于 CI 先把软件/SDK 依赖装好（不跑构建），入口：

- `-executeMethod BuildTool.Entry.BuildEntry.InstallDeps`

可选参数：
- `-installAllDeps true`：安装全部（tmg + Aliyun OSS SDK + Tencent COS SDK）
- `-installTmg true`
- `-installAliyun true`
- `-installTencent true`

示例（Windows PowerShell）：

```powershell
& $UNITY -batchmode -quit -nographics -projectPath $PROJ `
  -executeMethod BuildTool.Entry.BuildEntry.InstallDeps `
  -configPath $CFG `
  -installAllDeps true
```

> 退出码：`12`（RequiresRestart）表示已导入 DLL/设置 Define，**需要重启 Unity 再跑一次**（CI 里通常做一次重试即可）。

---

### 三、常用 CLI 覆盖参数（不会写回 asset）

下面参数会覆盖 `BuildToolConfig` 资产的字段，但不会写回文件：

- `-configPath`：配置资产路径（强烈建议显式传）
- `-targetPlatform`：`WebGL/Douyin/WeChat/Android/iOS`
- `-buildVersion`：版本号
- `-isDebug`：true/false
- `-resourcesOnly`：true/false（只构建资源：强制 steps=Init,AddressablesBuild,CDNUpload，并关闭 uploadToPlatform）
- `-cdnProvider`：`None/LocalFolder/Aliyun/TencentCos`
- `-cdnBaseUrl` / `-cdnPrefixPattern` / `-cdnPrefix` / `-cdnUseMd5`
- `-extraDefines`：额外追加 Scripting Define Symbols（本次构建进程生效；用 `;`/`,`/空格 分隔）
- `-removeDefines`：额外移除 Scripting Define Symbols（本次构建进程生效；用 `;`/`,`/空格 分隔）
- `-steps`：逗号分隔步骤（控制是否启用 `UmengInject` 等 Step）
- `-uploadToPlatform`：true/false
- `-autoInstallDeps`：true/false（无头/CI 自动安装依赖；注意可能触发 RequiresRestart）
- `-wechatProjectOutputDir`：微信工程导出目录（可选）
- `-wechatAppId`：微信小游戏 AppId（可选；留空则复用 appId）
- `-wechatPrivateKeyPath`：微信上传私钥文件路径（可选；留空可用环境变量）
- `-wechatRobot`：微信上传 robot（0-30）
- `-wechatUploadVersion` / `-wechatUploadDesc`：上传版本/描述覆盖（可选）
- `-douyinRewardedAdId` / `-douyinInterstitialAdId` / `-douyinBannerAdId`：抖音广告位 ID（构建注入到运行时配置，存档同 key 优先）
- `-wechatRewardedAdId` / `-wechatInterstitialAdId` / `-wechatBannerAdId`：微信广告位 ID（构建注入到运行时配置，存档同 key 优先）

---

### 四、必须准备的环境变量（CI 推荐）

#### 1）抖音 tmg 自动上传（如果启用 Deploy 且 uploadToPlatform=true）

BuildTool 会在上传前读取以下环境变量：

- `DOUYIN_TMG_EMAIL`
- `DOUYIN_TMG_PASSWORD`
- 可选：`DOUYIN_TMG_PROXY`

#### 2）阿里云 OSS（cdnProvider=Aliyun 且启用 CDNUpload）

- `ALIYUN_OSS_ACCESS_KEY_ID`
- `ALIYUN_OSS_ACCESS_KEY_SECRET`

#### 3）腾讯云 COS（cdnProvider=TencentCos 且启用 CDNUpload）

- `TENCENT_COS_SECRET_ID`
- `TENCENT_COS_SECRET_KEY`

#### 4）友盟注入（UmengInject Step）

抖音构建场景下，`UmengInject` 会从 `BuildToolConfig.douyinProjectOutputDir`（例如 `DouyinProj`）里选择 **最新生成的 zip** 进行注入：

- 如果目录下找不到 zip：该 Step 会 **直接失败**（不回退、不跳过）。
- 注入脚本源文件来自项目内：
  - `Assets/Plugins/ByteGame/com.bytedance.starksdk/DefaultTemplate/umasdk/index.js`

---

### 五、Windows WebGL/Emscripten GBK 解码报错（已在项目内修复）

如果你在 WebGL/Emscripten 构建时遇到：

`UnicodeDecodeError: 'gbk' codec can't decode byte ...`

项目已在 Editor 启动时设置：
- `PYTHONUTF8=1`
- `PYTHONIOENCODING=utf-8`

#### 6）微信小游戏自动上传（miniprogram-ci）
微信小游戏自动上传需要“代码上传密钥”（私钥文件）：

- `WECHAT_CI_PRIVATE_KEY_PATH`：私钥文件绝对路径（推荐 CI 注入）

也可以在配置里填写：`wechatPrivateKeyPath`（不建议把私钥文件提交到版本库）。

如 CI 是“启动 Unity → 立刻构建”的方式，建议依然在 CI 环境里显式设置这两个变量（双保险）。

---

### 六、产物与日志

- 构建输出根目录：`BuildToolConfig.outputRoot`（默认 `BuildOutput`）
- 每次构建结束会写入：`<outputRoot>/build-manifest.json`
  - 包含各步骤耗时、错误信息，以及部分 meta（例如 `umeng.inject.target`）。

