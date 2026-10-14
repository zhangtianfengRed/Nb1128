# 腾讯广告微信小游戏 SDK 接入说明

## 目标

- 仅在微信小游戏链路接入腾讯广告 SDK。
- 抖音链路不加载、不调用腾讯广告逻辑。
- 不直接维护 `WXProj/minigame` 导出目录，统一通过 BuildTool 后处理注入。

## 核心接入结构

- 2026-09-12：共享微信 SDK vendor 已从 1.5.8 升级到 **1.5.11**，使用官方 npm 包的原始 UMD 文件；来源、完整性与 SHA256 见 `Client/ThirdParty/TencentAdsSDK/SOURCE.md`。
- 本次只更新 SDK 依赖和离线回归，不修改各产品 AppID、数据源、密钥来源、Logo、CDN、OpenID 桥或业务事件口径；抖音不注入该 SDK。
- 仅影响后续重新构建的微信包，既有导出包与线上版本不会自动升级；尚需按授权单独构建、上传和真机回传验收。

- Unity C# 事件层：
  - `Client/Assets/Src/SDK/TencentAdsMgr.cs`
  - `Client/Assets/Src/SDK/TencentAdsBridge.cs`
- WebGL bridge：
  - `Client/Assets/Plugins/WebGL/TencentAdsBridge.jslib`
- 微信构建注入：
  - `Client/Assets/Editor/BuildTool/Editor/TencentAdsInjectorApi.cs`
  - `Client/Assets/Editor/BuildTool/Steps/TencentAdsInjectStep.cs`

链路为：

- Unity C# -> `TencentAdsBridge` -> `TencentAdsBridge.jslib` -> `GameGlobal.dnSDK`

## 初始化参数与凭据边界

- `user_action_set_id` 从每个 BuildTool 配置的 `tencentAdsUserActionSetId` 读取，避免多个微信包共用错误的数据源。
- `secret_key` 不得写入源码、配置资产或文档；构建时从配置指定的产品环境变量读取，未指定时兼容 `DATANEXUS_SECRET_KEY`。Cuipi 使用 `DATANEXUS_CUIPI_SECRET_KEY`。
- 未配置数据源 ID 的微信产品会明确跳过 DataNexus 注入；一旦配置了数据源，密钥缺失或格式无效时 `TencentAdsInject` 会失败关闭，不会生成携带错误凭据的微信包。
- 微信 AppSecret 属于服务端凭据，本客户端构建链路不读取、不注入。

小兵闯列国使用独立的数据源 ID；平台项目编号只用于 DataNexus 后台识别，不作为当前 SDK 构造参数。

## 启动与平台隔离

- 微信小游戏构建时，BuildTool 会在导出的 `game.js` 头部注入腾讯广告 SDK UMD 包和初始化脚本。
- 注入脚本的 `auto_track` 由各产品 BuildTool 配置 `tencentAdsAutoTrack` 决定；2026-09-10修复后，脆皮攻坚战与小兵闯列国的源码配置均为开启。
- `auto_track = true` 时由 SDK 自动采集应用生命周期，项目不再重复手动调用相应生命周期事件；仅在 `auto_track = false` 时手动调用一次 `onAppStart()`。教程、关卡、广告等业务事件仍保留，不因开启自动采集而取消。
- 配置修改仅影响后续重新构建的包，不改变已交付脆皮0.0.17包中的关闭状态，也不等于DataNexus后台已验收通过。
- Editor 不初始化真实 SDK，只打印 `[TencentAdsMock]`
- 抖音链路不触发注入，也不调用腾讯广告 bridge

## OpenID 与注册回流

- `LoginService` 的微信统计身份链路使用原生 `wx.request` POST到腾讯云函数 `numberbattle-wechat-login`，不使用旧WSS或 `ClientWebSocket`。覆盖小兵闯列国、脆皮攻坚战、步步过险关、小兵攻坚战、天穹防线、攻城小分队六款；抖音与未知产品不调用。最多两次尝试，每次重新获取微信临时code；微信登录等待10秒，HTTPS请求等待15秒。
- HTTPS入口：`https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com`。客户端发送 `{appId, code}`；原生 `wx.getAccountInfoSync()` 的AppID须与包内配置一致，云函数使用该AppID自己的服务端AppSecret。仅接受HTTP200且 `{success:true, appid, openid}` 中appid匹配当前产品的回包，不接收session_key，不向客户端写入管理密钥或AppSecret。
- 拿到 `openid` 后：
  - 调 `NetworkMgr.SetOpenId`
  - 调 `TencentAdsMgr.OnOpenIdReady`
  - 清理该次独立RequestTask与超时；失败/取消后允许下一次尝试，忽略过期回调
- 注册 / 回流必须由服务端判定。客户端提供 `TencentAdsMgr.OnServerUserLifecycle(isNewUser, backFlowDays)`，不再根据本地存档推断；回流天数支持 0（非回流）、7、14、30。
- **待服务端接线**：现有 `ChessProtocol/client.proto` 的登录响应只有公共头等字段，没有新用户/回流状态，当前不能声称这两项验收完成。服务端返回权威判断后接入上述方法，或由服务端按平台规范直接上报。
- 云函数环境需支持六个产品各自的微信AppID及AppSecret；微信后台request合法域名需添加上述HTTPS入口域名。旧可选玩法联机协议未改动，但已移除统计身份链路对它的依赖。

## 六款微信产品新身份链路域名检查

| 微信后台配置项 | 域名 | 用途 |
| --- | --- | --- |
| request 合法域名 | `https://static2.zcoregames.com` | 游戏资源请求 |
| request 合法域名 | `https://api.datanexus.qq.com` | DataNexus数据上报 |
| request 合法域名 | `https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com` | 云函数获取真实微信OpenID |
| downloadFile 合法域名 | `https://static2.zcoregames.com` | 游戏资源下载 |

- 填域名，不附加产品目录、版本目录或 `/*`；以上为本次资源、DataNexus与身份链路，不包含其他可选SDK的域名。
- 新构建的统计身份链路不再要求 `wss://request.puffergame.cn`，不需要为此给socket项新增域名。已交付旧包仍含旧逻辑；确认旧版本及其他玩法连接无依赖前，不应直接删除已有后台域名。
- 历史诊断：2026-09-10旧域名证书已过期（有效期截至2026-06-16）。本次用有效TLS的云函数替代统计身份入口，没有关闭证书校验。源码配置和HTTP405/400端点探测不证明真实微信code换取OpenID成功；六款各自的真机登录及DataNexus异步回传仍须验证。

## 已接入事件

- `START_APP`
- `LOAD_FINISH`
- `TUTORIAL_START`
- `TUTORIAL_FINISH`
- `LEVEL_ENTER`
- `LEVEL_EXIT`
- `LEVEL_LOSE`
- `LEVEL_PASS`
- `AD_PLACEMENT_SHOW`
- `AD_CLICK`
- `AD_VIDEO_FINISH`
- `AD_IMPRESSION`（仅实际展示的非激励广告）

有调用不等于服务端接收成功：桥接层检查 SDK 接收结果，最终以 SDK `on_report_complete` 和 DataNexus 后台日志为准。

## 当前保留未接事件

- `SHARE`
- `ADD_TO_WISHLIST`
- `SUBSCRIBE`

当前项目没有真实功能入口，只保留扩展接口，不做伪上报。
没有相应功能的必报项需要与运营确认豁免；不能通过启动时伪造分享、收藏、订阅或注册来补齐清单。

## 字段口径

- `enter_level_id`：
  - 当前段位升段所需积分完成百分比
  - 计算来源：`LevelMgr.vo.LevelStep / LevelRef.currPoint`
  - 保留两位小数
- `level_id`：
  - `LevelMgr.data.levelRef.id`
- `coin_amount`：
  - `PlayerMgr.vo.Money`
- `level_value`：
  - `PlayerMgr.vo.Lv`
- `game_mode`：
  - 固定 `main_mode`
- `chapter_id`：
  - 不报
- `stamina_value`：
  - 不报
- `ad_cnt`：
  - 仅统计当前挑战周期内激励视频完成次数
- `duration`：
  - 从本轮战斗进入事件到胜负确认或主动退出，不包含结算面板的入场等待

## 广告位映射

- `MainGetGold = 4`
- `DailyReward = 13`
- `BuyItem = 68`
- `FightSpeedUp = 9`
- `FightBuff = 68`
- `FightSettlementDoubleReward = 10`
- `FightSettlementWaiveFailScore = 68`
- `AD_PLACEMENT_SHOW` 在可见可用的游戏广告入口完成渲染后触发；点击之前发生。视频拉起回调不代表入口展示。
- `AD_CLICK` 记录真实点击，`AD_VIDEO_FINISH` 对应完整观看后的业务发奖回调；非激励广告才报告 `AD_IMPRESSION`。

无法精确匹配腾讯枚举的广告位统一用 `68 = 其他`。

## 微信广告位配置

- 激励视频广告位通过 `wechatRewardedAdId` 注入并由 `WXAdWrapper` 使用。
- 原生模板广告位通过 `wechatNativeAdId` 注入运行时配置；当前没有明确的原生广告 UI 挂点，因此不会自动创建或展示，也不会误用为 Banner/插屏。

## items 统计范围与映射

当前 `items` 统计以下行为：

- 兵种升级金币消耗
- 兵种升级碎片消耗
- 商城金币购买
- 免广告券使用
- 宝石合成
- 宝石分解

当前映射策略：

- 金币消耗 -> `4`
- 免广告券 -> `11`
- 宝石合成 -> `50`
- 碎片消耗 / 宝石分解 / 其他未精确匹配项 -> `68`

## 业务挂点

- 登录短连：
  - `Client/Assets/Src/Game/Com/Network/LoginService.cs`
- 启动完成：
  - `Client/Assets/Src/Main.cs`
- 新手引导：
  - `Client/Assets/Src/Game/Modules/Guide/GuideMgr.cs`
- 战斗进入 / 结果：
  - `Client/Assets/Src/Game/Modules/Fight/FightMgr.cs`
  - `Client/Assets/Src/Game/Modules/Fight/Statistics/Balance/FightBalanceView.cs`
- 广告点击 / 展示 / 完成：
  - `Client/Assets/Src/Game/Modules/Ad/AdMgr.cs`
  - `Client/Assets/Src/Game/Modules/Ad/Platform/WXAdWrapper.cs`
- 消耗统计：
  - `Client/Assets/Src/Game/Modules/Fight/FightAdHelper.cs`
  - `Client/Assets/Src/Game/Modules/Shop/ShopMgr.cs`
  - `Client/Assets/Src/Game/Modules/Gem/GemMgr.cs`
  - `Client/Assets/Src/Game/Modules/Main/Tab/Solider/MainSoliderInfoView.cs`
  - `Client/Assets/Src/Game/Modules/Main/Tab/Solider/MainSoliderItem.cs`

## 待人工执行

- 微信真机联调：
  - 云函数HTTPS获取各产品自己的真实 `openid`
  - 服务端新用户 / 回流返回及上报
  - 广告与主玩法事件
- 抖音回归：
  - 确认不受微信接入影响
- 微信云测试
- DataNexus 日志与 T+1 质量看板验收

## 验收步骤

1. 在正确 AppID 的真机测试包完成加载、教程、一局胜利、一局失败和中途退出，并实际点击与完整观看激励视频。
2. 检查日志中的身份就绪、事件排队与服务端回传结果；SDK 接收 `code:0` 仅表示入队，不能代替异步网络回传成功。
3. 在对应数据源的 DataNexus 日志查询逐项核对事件名称、同一局 `level_id`、`ad_cnt` 和一次进入对应一次结束；核对广告入口展示早于点击。
4. 注册/回流和不存在的功能按上述服务端接线/运营豁免处理，然后申请复验。
