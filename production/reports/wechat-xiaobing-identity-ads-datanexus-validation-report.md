# 小兵闯列国微信身份、广告与 DataNexus 接入验证报告

## 验证范围

- Xiaobing 微信 AppID 与广告位配置。
- BuildTool 到 `ad_runtime_config.json` 的原生广告位配置闭环。
- DataNexus 按包选择数据源 ID、密钥边界和失败关闭行为。

## 实现归纳

- Xiaobing 配置保留其独立微信 AppID，并写入该产品的激励视频广告位、原生模板广告位和 DataNexus 数据源 ID。
- BuildTool 增加 `wechatNativeAdId`，经 CLI override、构建期 JSON 和运行时读取 API 完整传递。
- 原生模板广告位只配置，不会在没有业务 UI 挂点时自动创建或展示。
- DataNexus 注入改为读取每个 BuildTool 配置的数据源 ID，SDK 所需数据源 ID 以数值形式注入。
- 复用已有微信导出目录时会替换完整带标记的旧注入块；标记缺失/重复时失败，不会继续使用旧数据源、旧 AppID 或旧凭据。
- 删除源码和接入文档中的明文 DataNexus 密钥；构建只从 `DATANEXUS_SECRET_KEY` 环境变量读取，缺失或格式无效时停止注入和构建。
- 未配置 DataNexus 数据源的其他微信产品会明确跳过该步骤，不会被强制绑定到 Xiaobing 数据源；一旦配置数据源，缺密钥仍会失败关闭。
- 微信 AppSecret 与 DataNexus 平台项目编号没有写入客户端运行时配置。

## 执行检查与结果

- 配置链路静态扫描：PASS。
- DataNexus 数据源数值类型、按构建配置选择与旧注入块替换：PASS。
- 缺少/格式无效 DataNexus 构建密钥时的失败关闭路径：PASS。
- `Assets`、`Docs`、任务报告中的 `.cs` / `.md` / `.asset` / `.json` / `.js` 文件按 32 位十六进制 `secret_key` / `SecretKey` 赋值模式扫描：PASS，0 个文件；第三方 SDK 的字段名不会被误报。
- 用户本次提供的两项敏感凭据在 `Client`、`Docs`、`production` 正式内容中的精确扫描：PASS，均为 0 个文件。
- Unity 2022.3.52f1c1 EditMode `WeChatXiaobingAdsDataNexusContractTests`：6/6 PASS，进程返回码 0；同时完成 C# 编译，无新增编译错误。

## 未覆盖项

- 已生成微信 `0.0.11` 测试工程，但按 CDN 门禁尚未上传微信后台。
- 未在微信开发者工具或真机验证激励广告填充、展示、关闭奖励和 DataNexus 实际回传。
- 未实现原生模板广告 UI；缺少产品确认的页面、位置、尺寸、展示时机和关闭策略。

## 2026-09-03 发布预检

- DataNexus request 合法域名由用户确认已配置。
- 正式 BuildTool 配置仍为版本 `0.0.10`、`uploadToPlatform=false`；计划使用 CLI 隔离参数构建 `0.0.11` 并上传测试代码，不修改配置资产。
- Xiaobing AppID 对应的微信代码上传私钥文件存在且非空；本地可找到 miniprogram-ci 依赖，Node.js 可用。
- 当前进程、用户和机器环境均未提供 `DATANEXUS_SECRET_KEY`，安全预检失败；没有把对话中的密钥复制到命令行、文件、日志或环境持久存储，也没有绕过失败关闭。
- Aliyun OSS 上传凭据同样未注入；本轮未执行 CDN 上传。
- 本次 `ad_runtime_config.json` 会打入 Player data，因此完成正式构建后启动 data 将产生新内容/hash，需要上传新版本 CDN 启动对象。Addressables 业务资源本身未修改，bundle 是否复用须由构建后 SHA-256 对比确认。
- 结论：发布流程在构建前安全阻断；未生成包、未上传微信后台、未提交审核/发布、未提交 SVN。

## 已知风险

- 构建系统必须在 Unity 进程环境中安全提供 `DATANEXUS_SECRET_KEY`，否则 `TencentAdsInject` 会按设计失败。
- 广告位是否已在微信后台启用、是否有填充与频控结果只能通过后台和真机确认。

## 人工门禁

- 在受控构建环境注入凭据并生成测试包。
- 微信开发者工具及真机验证激励视频完整链路。
- DataNexus 日志与 T+1 看板确认数据源归属。
- 产品确认原生模板广告的 UI 挂点后再接展示逻辑。

## 0.0.11 隔离构建与 CDN 交付

- 首次启动返回 `RequiresRestart`，原因是微信平台 define 切换；重启后最终隔离构建成功。
- 最终 manifest：`Client/BuildOutputDataNexusV0011Final/build-manifest.json`，结果 `Succeeded`。
- 构建步骤：`Init,AddressablesBuild,PlayerBuild,PostProcess,UmengInject,TencentAdsInject`；未执行 `CDNUpload`、`Deploy` 或平台上传。
- Addressables：`Client/BuildArtifactsDataNexusV0011/ServerData/WebGL`，18 bundles。
- 微信工程：`Client/WXProjDataNexusV0011Final/minigame`；AppID 正确，`game.js` JavaScript 语法检查通过。
- `game.js` 中 DataNexus 开始/结束标记均唯一，数据源 ID 以数值形式存在，fallback AppID 正确；构建凭据只在生成的注入块中出现一次，构建日志和 manifest 中为 0 次。
- `ad_runtime_config.json` 被构建日志确认打入 Player data；manifest 记录的微信 AppID、激励广告位和原生广告位均正确。
- 远程基址为 `https://static2.zcoregames.com/xiaobingclg2026/v0.0.11/wechat_Xiaobing`；settings 命中 1 次，catalog 18 条 bundle URL 全部使用 `/ServerData/WebGL/` 正确路径，旧 `0.0.10` URL 为 0。
- 18/18 Addressables bundles 与 `ServerDataV0010` 的文件名、长度和 SHA256 全部一致；无需重新传 bundle 内容，但新版本路径仍需在 CDN 建立对应对象。
- 完整 24 对象手动上传包：`temp/wechat-xiaobing-cdn-v0.0.11-full24-20260903.zip`。
- 上传清单：`temp/wechat-xiaobing-cdn-v0.0.11-full24-20260903-manifest.csv`；载荷 24 个对象、65,282,171 bytes，ZIP 为 53,092,049 bytes。
- ZIP SHA-256：`CE1BA44D62B5C7C11BC9C3A1E598B3376A8A6B24574028778E281FDF70CEA77F`；重新打开校验 24/24 文件条目，大小不匹配 0。
- CDN 对象路径从 `v0.0.11/wechat_Xiaobing/` 开始；若 OSS 控制台当前目录已经是 `xiaobingclg2026/`，应上传 ZIP 解压后的目录内容并保留这一层级。
- 构建完成后的首次 CDN 检查中，24/24 个预期 URL 均返回 HTTP 404、长度匹配 0/24；当时按门禁未上传微信测试代码。后续状态见下一节。
- 初始交付阶段没有上传 CDN 或微信、没有提交 SVN；用户完成 CDN 上传后继续执行了复验与微信测试版上传。

## CDN 门禁通过与微信测试版上传

- 独立复核确认公网 CDN 24/24 对象均为 HTTP 200，Content-Length 与本地清单一致，SHA-256 全部匹配。
- 使用 `Client/WXProjDataNexusV0011Final/minigame` 上传微信小游戏测试代码，版本 `0.0.11`、robot `1`。
- 上传描述：`小兵闯列国 0.0.11：接入微信广告与 DataNexus 数据上报`。
- `miniprogram-ci` 返回 `Upload success`，进程退出码 `0`。
- 微信 CI task_id：`4677925008172957703`；new_hash：`3cabe90f1aa60e90d1c7d0d24130baa2`。
- 脱敏上传证据：`production/temp/wechat-xiaobing-v0011-ci-upload-sanitized.log`。
- 发布边界：仅上传测试代码；未提交审核、未正式发布、未提交 SVN。
