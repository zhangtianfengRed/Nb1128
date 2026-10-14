# P8SDK 接入成本评估（numberBattle）

参考需求/接口说明： [ShowDoc: P8SDK接入说明](http://showdoc.devp.play800.cn/web/#/98/2913)

## 现状梳理（与 P8SDK 相关的既有工程结构）

- **现有“SDK入口”**：业务侧存在一个 `SDKMgr`（MonoBehaviour 单例）作为旧的“SDK/广告/埋点”入口。
  - 关卡生命周期埋点：`FightMgr.OnPrepare()` 调 `SDKMgr.Instance.sdk.OnGameStarted(...)`；`LevelMgr` 多处调 `SDKMgr.Instance.sdk.OnGameFinished(...)`。
  - 商店/每日奖励看广告：`ShopMgr` 内直接调用 `SDKMgr.Instance.LookAdvert(...)` 决定是否发放奖励。
- **现有“广告抽象层”**：另外已有一套更清晰的广告模块 `AdMgr + IAdPlatformWrapper`，并提供抖音侧 `DouyinAdWrapper`（宏切平台）。
  - 但 `ShopMgr` 目前仍依赖 `SDKMgr.LookAdvert()`，未统一走 `AdMgr`。
- **SDK 抽象现状**：`BasePlatformsSDK` 目前仅有 `Init(...) / OnGameStarted / OnGameFinished` 的空实现，属于“预留壳”，可用来承载 P8SDK 的 Unity 侧封装。
- **Android 工程模板已自定义（关键风险点）**：
  - `Assets/Plugins/Android/AndroidManifest.xml` 中 `application android:name="androidx.multidex.MultiDexApplication"`，主 Activity 为 `com.unity3d.player.UnityPlayerActivity` 且 `launchMode="singleTask"`。
  - `Assets/Plugins/Android/mainTemplate.gradle` 已开启 `multiDexEnabled`、存在 Android Resolver（EDM4U）注入区块（`// Android Resolver Dependencies Start/End` + `**DEPS**`），便于追加 Maven 依赖。
  - Manifest 中已集成 Facebook/Adjust 等第三方组件（意味着“Application/Activity/Provider/权限”层面更容易与 P8 发生合并冲突）。
- **iOS 插件现状**：`Assets/Plugins/iOS` 目录下未见通用桥接/SDK 框架（目前只看到第三方震动库在 `NiceVibrations/Plugins/iOS`），因此 **若 P8SDK 含 iOS 原生库，对接成本会显著高于“已有一堆 iOS SDK 的项目”**。

## 需要对齐的信息（决定成本的关键问题）

以下问题只要有一个回答不明确，评估会从“低风险可控”变成“高风险需预研”：

- **平台范围**：P8SDK 是否只覆盖 Android？是否需要 iOS？是否还包括国内渠道包（多渠道）？
- **模块范围**：是否必须包含（登录/支付/实名/防沉迷/客服/分享/推送/归因/埋点）中的哪些？
- **原生侵入要求**：
  - Android 是否要求自定义 `Application` / `Activity`（或替换 UnityPlayerActivity）？
  - 是否要求接入 `onActivityResult`、`onNewIntent`（deep link / scheme）、`content provider`、`service`、`receiver`？
  - 是否要求添加 `queries`（Android 11+）、`exported`（Android 12+）等清单配置？
- **回调链路**：登录/支付/实名等回调是走 UnitySendMessage、C# 接口回调，还是需要自建 Java/ObjC 桥接？
- **合规与审核**：实名/防沉迷是否需要 UI/弹窗、是否要接后端、是否要按地区开关？

## 接入改造点（按工程分层）

### 1) Unity C# 层（建议改造点）

- **新增 P8 平台实现类**：建议以 `BasePlatformsSDK` 为基类，新增 `P8PlatformsSDK : BasePlatformsSDK`（或更贴近业务命名）。
  - 在 `Init(Action<bool,bool>)` 内完成：P8 初始化 + 隐私合规授权（如有）+ 回调转发。
  - 在 `OnGameStarted/OnGameFinished` 内完成：P8 事件上报或 session 相关调用。
- **决定“广告入口”走向**：
  - **方案A（最低改动）**：继续让 `ShopMgr` 走 `SDKMgr.LookAdvert()`，然后在 `SDKMgr` 内把广告实现替换/桥接到 P8（若 P8 提供广告）。
  - **方案B（更干净，稍多改动）**：把 `ShopMgr` 的广告逻辑迁移到 `AdMgr.ShowRewardedAd(...)`，`SDKMgr` 专注“平台SDK/埋点”。（该方案能降低后续渠道 SDK 接入的耦合成本）

### 2) Android 原生层（高风险、最可能吃工期）

基于现有模板，常见需要改动的点：

- **Gradle 依赖**：把 P8 的 Maven 仓库与依赖加入 `mainTemplate.gradle`（项目已具备 Android Resolver 注入区，通常可直接接入）。
- **Manifest 合并**：
  - 增加 P8 需要的权限、`provider`、`service`、`receiver`、`activity`、`meta-data`。
  - **冲突风险A：Application**  
    当前固定为 `androidx.multidex.MultiDexApplication`；若 P8 要求自定义 Application（例如 `P8Application`），需要做二选一或写“代理 Application/ContentProvider 初始化”方案。
  - **冲突风险B：Activity**  
    若 P8 要求使用其 `Activity` 或对 `UnityPlayerActivity` 插入生命周期回调（支付回调、登录回调、deep link），需要改 `AndroidManifest.xml`，并可能引入自定义 Java 类（UnityPlayerActivity 子类）。
- **回调桥接**：需要评估是否必须加 `Assets/Plugins/Android/*.java`（UnityPlayerActivity 子类 / Bridge）+ `UnitySendMessage` 回调到 C#。

### 3) iOS 原生层（是否接入决定成本）

若 P8 覆盖 iOS，通常需要：

- 导入 `.framework/.a` 与依赖（CocoaPods 或手工）；添加 `Info.plist`（URL Scheme、ATS、权限说明等）。
- AppDelegate 回调（openURL、continueUserActivity 等）与 Unity 桥接（Objective-C++/Swift 混编注意事项）。

## 工作量估算（人天）

> 说明：这里按“工程现状 + 常见 P8SDK 形态”给出区间；最终以 ShowDoc 的模块范围为准。

### 方案1：仅基础初始化 + 关键事件（最小闭环）

- **内容**：P8 Init（含隐私授权如需）+ 关卡开始/结束上报（复用 `FightMgr/LevelMgr` 现有调用点）+ 基础日志排查。
- **Unity C#**：1–2 人天
- **Android**：1–2 人天（仅 Gradle/Manifest/最少桥接）
- **iOS**：0 人天（不做）
- **联调/自测/出包验证**：1 人天
- **合计**：**3–5 人天**

### 方案2：基础初始化 + 登录（含回调链路）

- **内容**：方案1 + 登录（授权/游客/账号体系之一）+ 回调透传到 C# + 错误码处理 + 断线重登策略（如需）。
- **Unity C#**：2–3 人天
- **Android**：2–4 人天（Activity/Intent 回调、必要桥接）
- **iOS**：0–4 人天（若同时支持 iOS）
- **联调/自测/出包验证**：2 人天
- **合计**：**6–12 人天**（是否含 iOS 决定上限）

### 方案3：基础初始化 + 登录 + 支付（最高不确定性项之一）

- **内容**：方案2 + 支付下单/回调验签/补单（若涉及）+ 前后台切换与掉单处理。
- **Unity C#**：3–5 人天
- **Android**：4–7 人天（支付 SDK 往往要求更深的 Activity/Application 侵入）
- **iOS**：0–7 人天（若同时支持 iOS）
- **联调/自测/出包验证**：3–5 人天（含异常场景/补单）
- **合计**：**10–24 人天**

### 方案4：再叠加 实名/防沉迷/客服/分享/推送/归因（按需加总）

通常每个模块额外增加：
- **实名/防沉迷**：3–7 人天（包含 UI/流程、合规模拟、边界场景）
- **归因/埋点体系迁移**：2–5 人天（若要替换现有 TinySauce/Facebook/Adjust 等链路则更高）
- **客服/分享/推送**：各 1–3 人天（看原生侵入与 UI 要求）

## 主要风险与预案（建议优先预研）

- **Application 冲突（高）**：当前 AndroidManifest 固定 `androidx.multidex.MultiDexApplication`。  
  - **预案**：优先用“ContentProvider 初始化”或“无需替换 Application 的接入方式”；若必须替换，则评估是否可继承并合并 MultiDex/第三方 SDK 初始化逻辑。
- **Activity/Intent 回调链路（高）**：支付/登录/deeplink 常要求 `onActivityResult/onNewIntent`。  
  - **预案**：新增 `UnityPlayerActivity` 子类并在 Manifest 替换；同时确保现有第三方 SDK（Facebook 等）回调不被破坏。
- **Manifest 合并冲突（中）**：多 SDK 叠加，`provider authorities`、`exported`、`tools:replace` 容易互踩。  
  - **预案**：先在最小工程验证 P8 的清单需求，再回合并到当前工程模板。
- **iOS 接入不确定性（中-高）**：目前工程 iOS SDK 基础较少，一旦 P8 需要 iOS 原生改造，工期波动大。  
  - **预案**：先确定是否必须支持 iOS；若必须，优先用官方推荐的依赖管理方式（CocoaPods/UPM）减少手工集成风险。

## 验收清单（建议作为里程碑）

- **初始化**：冷启动/热启动、无网/弱网、隐私授权不同选择均不崩溃。
- **生命周期/事件**：关卡开始/结束事件在真实包可回传（含失败重试策略/日志）。
- **登录（如接）**：首次登录、登出重登、切账号、回调失败/取消路径完整。
- **支付（如接）**：下单成功/取消/失败/网络异常、补单/恢复、重复回调幂等。
- **合规（如接）**：实名/防沉迷流程、提示文案、开关策略符合要求。

