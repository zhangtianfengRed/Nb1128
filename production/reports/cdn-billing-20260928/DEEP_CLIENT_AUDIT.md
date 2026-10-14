# 客户端资源加载与重复下载深度排查

日期：2026-09-28。范围：微信小游戏，重点截图中的小兵 0.0.19 与攻城资源路径。只读审计，不修改客户端、SDK、构建配置或缓存，不构建/发布。

## 结论
当前仓库存在明确的微信自动缓存路径配置遗漏，最优先根因候选是“ServerData/WebGL 远程 bundle 不符合 SDK 自动缓存规则”，与每局结束释放内存、下一局重新加载叠加形成重复下载风险。没有找到业务每次启动或每局清空磁盘缓存的调用。

注意：确定的是当前配置缺口、原函数判定结果和调用链。线上0.0.19导出文件、正式微信UnityPlugin内部实现及真机网络尚未取得，因此不声称所有玩家每次必定重下65MB或账单全由此产生。先前仅以Addressables启用缓存推断缓存正常的依据不充分，应以本报告修正。

## P1：微信自动缓存目录未覆盖远程资源目录

证据链：
- Client/Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset:26 仅 bundlePathIdentifier: StreamingAssets;；27 行排除 json;。
- Runtime/wechat-default/unity-namespace.js:77-88，URL必须包含配置标识符且不含排除项才返回true。
- Editor/WXConvertCore.cs:1965 分割后剔除空项（尾部分号不会造成匹配所有路径）；2153、2177 将配置写入导出模板。
- SDK CHANGELOG.md:911-913 明确说明命中路径标识符才自动缓存。
- 实际截图的bundle URL位于 /xiaobingclg2026/v0.0.19/wechat_Xiaobing/ServerData/WebGL/，并无StreamingAssets。
- BuildTool相关代码未找到给bundlePathIdentifier补充ServerData的逻辑；AutoStreaming只补AS和CUS/CustomAB。

可重复的只读验证：用bundled Node读取当前asset，替换原始JS函数的两个配置占位符，在隔离vm执行，未发出HTTP请求。

| 输入路径 | 原始函数结果 |
|---|---|
| ServerData/WebGL/fightflyorb_assets_all_dec52014537d3b96c8707816498edec1.bundle | false |
| ServerData/WebGL/catalog_0.0.19.json | false |
| StreamingAssets/example.bundle | true |
| StreamingAssets/aa/settings.json | false |

特殊AssetBundle路径反证检查：Runtime/Plugins/WXAssetBundle.jslib:340-348 仍走UnityLoader.UnityCache.XMLHttpRequest；50行WXFS.disk实际是JS Map包装，并非持久文件已写入证明。319-333 UnloadbyPath移除内存/Map，不是unlink磁盘文件。正式缓存XHR在Runtime/wechat-default/game.js:46 requirePlugin('UnityPlugin')外部实现，仓库未含该实现，不能完全排除正式插件的额外特殊处理。

## P1放大路径：每局释放内存，再次加载依赖

正常调用闭环：
1. FightPVPLoadingView.cs:365、425 每次匹配后调用预加载。
2. FightUnitAddressablesPreloader.cs:70-92 收集双方阵容、技能特效和UI，647-668按单位类型收集link/link01/bulletLink/vfx，未按当前等级过滤。
3. :162 查大小；:197/208大于零时批量下载；:264释放下载handle；:350跳过已有内存资源；:379再LoadAssetAsync，:441-444写缓存并记录所有权。
4. FightWinView.cs:107、FightFailView.cs:50、FightBalanceView.cs:712在结束时释放战斗预载。
5. FightUnitAddressablesPreloader.cs:518清对象池；:602-604移除ResMgr内存记录；:614释放Addressables handle；:622卸载未使用资源。
6. 下一局重新执行以上流程。

这本来是节省内存的正常生命周期，不能单独称为删除下载缓存。但如果远程bundle未落盘，则缺少下局复用条件。下载依赖后Release，再Load同依赖也有重复传输风险；SDK短期内存复用可能避免部分请求，所以不宣称固定双倍或每key一次HTTP。

蓝/红资源请求数分层的定性解释：MainSoliderItem.cs:120/607、MainSoliderInfoView.cs:185/217可先加载蓝方角色；MainUIResourceReleaser.cs:14-32不包含这些角色Prefab。战斗仅释放自己写入的key。蓝方/图标有更长驻留机会，红方/子弹/FightUI更容易随局卸载，符合截图约23万vs9万的结构，但不能据此反推局数。

## P2：后台全量预下载与失败重试

- Loading.unity:2728-2737同时启用cdn_all后台预下载和基础蓝方预下载。
- Loading.cs:298、321、729-760分别启动标签预载，cdn_all覆盖15组565资源条目（非565个HTTP请求），并显式检查目录更新。
- ResMgr.cs:80同标签运行中/成功去重；107-136查大小并只在大于零时下载；该保护是运行期状态，不是跨进程持久缓存。
- ResMgr.cs:95-100等待超时60秒；176-198失败按2/4/8…60秒退避，无总次数上限。实际受Loading宿主生命周期限制，不应描述为后台永久跨场景运行。
- Loading.cs:274单场景加载Main，763-766在失活时停止协程并取消自身预下载。取消/释放handle不是网络底层立即终止的证明。
- Fight微信分支限制一次batch且无逐key fallback，不是自动无限战斗重试；其provider级RetryCount需按实际构建和SDK确认。

## 已排除或降级的说法

- 未发现业务层调用Caching.ClearCache、ClearDependencyCacheAsync、CleanBundleCache、WX.CleanAllFileCache或针对资源缓存的DeleteFile/Directory.Delete。SDK只暴露清理API不等于业务调用。
- ResMgr.cs:277-285 RemoveAssetCache仅移除Dictionary；ReleaseAssetCache和Resources.UnloadUnusedAssets清理内存引用，不等于删除磁盘文件。
- SDK的ttlAssetBundle:5是内存存活配置，不能解释成“每5秒删磁盘缓存”。
- SDK isErasableFile（unity-namespace.js:102起）允许非保护文件在达到缓存上限时被淘汰。maxStorage配置200MB不能证明设备已满，单份65MB不足以推出必淘汰。
- MiniGameConfig DeleteStreamingAssets属于编辑器导出清理（WXConvertCore.cs:203），不是用户设备清缓存；CleanPlayerContent同样属于构建侧。
- Main.unity:465-466两种UI后台预热为0，目前不应把Main.cs三路PrewarmAddressables列作生效主因。
- 子弹和兵生成经FightPoolMgr.cs:108内存取Prefab与实例化，不是每发子弹或每个兵都会发CDN请求。
- SoundMgr.cs:649起具备成功handle缓存与并发回调合并，不支持认定每播放一次音效就重复下载。
- ResMgr.GetOrLoadAddressableAsync没有统一in-flight task去重，但Addressables可能复用底层操作。仅凭多次调用不足以认定重复HTTP，不列作已证流量根因。
- Unity WebGL的Caching API与微信SDK文件缓存不是同一层，GetDownloadSizeAsync结果不能单独证明SDK缓存命中。

## 截图交叉证据

fightflyorb：558.8GB / 230,210请求，平均约2.486MB/请求；OSS文件2.258MB，比值约1.101。red_other和FightUI也约1.10倍。与阿里云计费增加10%网络消耗的口径一致，支持高频请求中存在大量近似完整bundle传输，而非主要都是304/小文件检查。

截图无法标记同一设备的首次/重复请求，也无法证明当时线上缓存配置与当前仓库完全一致。之前UV和流量量级接近不能排除重复下载，尤其不能把65MB等效下载次数当用户人数。

## 建议修复与验证顺序（未实施）

1. 首先核对线上0.0.19导出的unity-namespace.js是否同样仅StreamingAssets。若一致，优先补全ServerData/WebGL的bundle缓存路径，并在构建预检验证远程URL命中规则；不要取消内存释放来掩盖下载问题。
2. 保持同一设备/同一版本，不清缓存：首次进入并打一局，结束后再打一局，然后退出重进。分别记录各bundle URL/请求字节/SDK是否读缓存。第一次之后仍有完整bundle传输可直接定位重复下载。
3. 检查预下载→Release→Load之间是否重传，决定是否取消冗余预下载或延长下载handle持有至资产加载结束。
4. 再收缩cdn_all范围、限制异常重试；具体收益须按URL实际流量量化，不预估节省比例。

## 验证与独立复核

- 主代理：/root；检查启动、Main、ResMgr、UI/音频入口与相关删除API，执行原始JS缓存规则测试。
- 专项：/root/cdn_cache_audit；微信SDK/构建/缓存。
- 专项：/root/fight_download_audit；战斗调用/释放与截图对应。
- 独立复核：/root/download_findings_review；确认路径遗漏，审查特殊AB旁路、构建补写和证据边界，支持首要根因候选，不支持线上每次必全量重下的断言。
- 未进行Unity编译/控制台/真机测试；当前工具无Unity MCP，且无游戏代码变更，本次结论来自静态源码与纯函数执行。无线上发布产物、正式插件内部实现或逐设备抓包，因此这些为最终确认门槛。

参考：
- https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/MemoryManagement.html （通用引用计数/卸载语义，非本地1.22.3源码证明）
- https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Caching.html
- https://help.aliyun.com/zh/cdn/product-overview/traffic-amount-in-the-monitoring-and-usage-analytics-or-in-the-usage-statistics-feature-different-from-the-logged-traffic-amount
`n### SDK专项最终补充`n- WXAssetBundle.jslib:235起url2path会将DATA_CDN前缀替换为本地__GAME_FILE_CACHE并去掉query；因此版本目录变化不必然导致该路径的缓存键变化，不列作已确认重下原因。`n- 内存TTL清理只针对已标记可清理的数据；:282内存缺失可读磁盘，不把5秒TTL归因为每5秒网络下载。`n- 专项也独立执行当前原函数，小兵及攻城ServerData路径均false，StreamingAssets/bundle为true，与主代理验证一致。`n
`n## 官方文档复核与表述修正`n用户要求核对官方文档。Unity中国/团结引擎官方《微信资源缓存》明确：下载URL是否包含Bundle Path Identifier决定下载缓存；框架底层缓存对引擎不可见，已缓存URL再次请求可直接读缓存。官方《UOS文件上传和下载》也要求非默认AB目录在Bundle Path Identifier补充标识。规则不是强制必须存放在StreamingAssets，而是按项目所配置的路径标识匹配。`n- https://docs.unity.cn/cn/tuanjiemanual/Manual/WechatHttpCache.html`n- https://docs.unity.cn/cn/tuanjiemanual/1.1/Manual/UploadFileToUOS.html`n本次取得官方页面搜索索引正文；网页直接打开超时。微信原GitHub文档仓库当前访问显示disabled，旧GitHub Pages路径未成功读取，不将第三方fork冒充微信当前官方原文。`n确认程度：官方规则+当前仓库配置+原函数测试共同支持ServerData路径未纳入项目配置的自动缓存；并未完成线上0.0.19实包与真机落盘/重复下载验证。不能说StreamingAssets之外一概不能缓存，不能把再次调用下载API当作新增CDN流量。`n
