# 微信产品打包配置

构建流程仍以 `Client/Assets/Editor/BuildTool/README.md` 为准；此表仅记录产品事实，禁止跨产品混用。

| 产品 | 配置（Configs/ 下） | AppID | CDN 基址（https://static2.zcoregames.com/ 下） | Loading Logo |
| --- | --- | --- | --- | --- |
| 小兵闯列国 | BuildToolConfig_WX_Xiaobing.asset | wx5cefe41aeab223dc | xiaobingclg2026/ | Title 5.png |
| 脆皮攻坚战 | BuildToolConfig_WX_Cuipi.asset | wx4d6062397df765c0 | cuipigongjianzhan2026/ | Title Cuipi.png |
| 步步过险关 | BuildToolConfig_WX_Bubu.asset | wx1e40d5c4672b1012 | bubuguoxianguang2026/ | Title Bubu.png |
| 小兵攻坚战 | BuildToolConfig_WX_Xbgj.asset | wxa0fa3d9adafd5eea | xiaobinggongjianzhan2026/ | Title Xbgj.png |
| 天穹防线 | BuildToolConfig_WX_Tianqiong.asset | wx875db20ecac366b9 | tianqiongfangxian2026/ | Title Tianqiong.png |
| 攻城小分队 | BuildToolConfig_WX_Gongcheng.asset | wx4acbd76678156d21 | gongchengxiaofendui2026/ | Title Gongcheng.png |
| 谁能站上顶峰 | BuildToolConfig_WX_Dingfeng.asset | wx56ffd5735d49973a | shuinengzhanshangdf09101200/ | Title Dingfeng.png |
| 强者的试炼 | BuildToolConfig_WX_Shilian.asset | wx6fa25d2079a71097 | qiangzhedesl09101239/ | Title Shilian.png |
| 一齐冲 | BuildToolConfig_WX_Yiqichong.asset | wx2ae6ef6b52a007d8 | yiqichong09150955/ | Title Yiqichong.png |
| 阵前对决 | BuildToolConfig_WX_Zhenqian.asset | wx879a5d90c8a4c94b | zhenqianduijue09181118/ | Title Zhenqian.png |
| 向着最强出发 | BuildToolConfig_WX_Shouxin.asset | wx7386ffedabfcb4d0 | xiangzhequiqcf09201052/ | Title Shouxin.png |

- 2026-09-15 一齐冲：独立配置初始版本0.0.1，固定BuildOutputYiqichong、BuildArtifactsYiqichong/ServerData、WXProjYiqichong及v{version}/{platform}_Yiqichong。激励adunit-10cf73cb1d48c5fb、原生adunit-120ec77a50a29935、DataNexus1224021982，自动采集开启；统计密钥仅从DATANEXUS_YIQICHONG_SECRET_KEY读取。原生位仅配置，复用现有展示逻辑；友盟/P8和旧缓存广告位按独立产品策略禁用。Loading按AppID仅显示Title Yiqichong.png。客户端、WebGL桥及本地云函数新增身份映射；正式登录还需部署新云函数代码并设置服务端WX_APP_SECRET_YIQICHONG。此次本地接入不代表云函数部署、CDN资源上传或微信包上传完成。

- 配置目录：`Client/Assets/Editor/BuildTool/Configs/`；Logo目录：`Client/Assets/Resources1/GUI/Loading/`。
- 历史初始状态（2026-09-11，已被后续正式参数覆盖）：Dingfeng / Shilian 当时仅准备独立 Logo、AppID、CDN 和输出目录，未收到商业参数，所以广告和 DataNexus 留空、自动采集关闭。不得将此历史状态作为当前打包依据。
- 当前正式配置：Dingfeng 使用激励 adunit-2b906b0b1102de1d、DataNexus 1224288538、DATANEXUS_DINGFENG_SECRET_KEY；Shilian 使用激励 adunit-96420369db3e6f1a、DataNexus 1224309924、DATANEXUS_SHILIAN_SECRET_KEY。两者自动采集开启，友盟/P8和旧缓存广告位仍隔离，Logo/CDN/输出目录分别独立。2026-09-24 修补两款客户端/WebGL 身份白名单，并补齐两款及 Shouxin 的本地服务端映射；各自只读取 WX_APP_SECRET_DINGFENG、WX_APP_SECRET_SHILIAN、WX_APP_SECRET_SHOUXIN，不跨产品回退。本次源码修复不代表云函数部署或微信新包上传；部署代码、服务端环境变量、request 合法域名、实际新包登录及业务上报均需单独验收。AppSecret 不写入客户端或源码。
- Loading场景沿用 `PlatformUINodeVisibility` 按AppID互斥显示，无需覆盖其他产品图片。Bubu图片保持原始宽高比。
- 每次交付使用独立版本目录，例如 `v0.0.15/wechat_Bubu/`；`bubuguoxianguang2026` 按用户提供拼写保留，不擅自纠正。
- 步步过险关0.0.15为无广告/无DataNexus测试包。2026-09-09用户提供正式参数，本次0.0.16配置激励adunit-6eae2590d43b0356、原生adunit-cc0207dc2cdd7c17、DataNexus1224016094，独立DATANEXUS_BUBU_SECRET_KEY，保留原Logo。
- 天穹防线激励adunit-5830fe6a30207eb3、未配置原生位；DataNexus1223781287，独立DATANEXUS_TIANQIONG_SECRET_KEY。攻城小分队激励adunit-0d00d33c696c3fb1、原生adunit-113b0ce92551cb3a；DataNexus1223792925，独立DATANEXUS_GONGCHENG_SECRET_KEY。三款开启自动采集，均不借用旧友盟配置/缓存广告位。DataNexus平台账号不作为数据源ID写入。
- AppSecret不属于客户端配置；上传私钥只从仓库外路径读取，不提交SVN，不复制入Assets或微信包。
- 2026-09-10六款微信产品统一使用腾讯云函数 `numberbattle-wechat-login` 获取真实OpenID；客户端HTTPS入口为 `https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com`，需分别添加到六个微信后台的request合法域名。云函数按真实AppID匹配各自AppSecret，保留独立广告、DataNexus数据源、Logo与CDN；抖音不调用此入口。新代码不再通过旧WSS获取统计身份，已交付旧包不会因改源码自动迁移；确认旧版本无依赖前不要盲目删除后台旧域名。部署探测不等于真机OpenID和DataNexus验收，须以各产品新构建及真机上报结果为准。
- 2026-09-10：脆皮攻坚战后续构建开启DataNexus自动采集（0.0.17已交付包未开启），数据源1223632890及独立DATANEXUS_CUIPI_SECRET_KEY不变；小兵闯列国继续开启自动采集，数据源1223883256不变。90266779已由用户确认为误发，不作为这两款配置。源码开关与本地测试不等于已上传新版或平台业务事件验收通过，实际登录和上报仍须验证。
- 小兵攻坚战使用专属激励广告 `adunit-f4771f06c076756a`、原生广告 `adunit-a83a25e1f894dd71`、DataNexus数据源 `1223599063`，密钥仅由 `DATANEXUS_XBGJ_SECRET_KEY` 提供。未提供友盟参数，因此只禁用友盟初始化/上报并跳过UmengInject，DataNexus业务事件保持启用。原生广告位只配置，不擅自新增展示入口。
- 历史0.0.15交付使用一次性版本校验脚本，不作为后续发布入口。2026-09-14八款微信发布矩阵及校验归档位于 `production/scripts/wx-all-sdk1511-release.json` 和 `wx-all-sdk1511-cdn-gate.cjs`；脚本中的输出目录、版本及环境要求属于该次发布，不能直接用来覆盖旧包。后续构建仍以 BuildTool README 为准，并匹配 ProjectVersion.txt 指定的 Unity。版本升级须同步配置、资源清单和上传版本，重新执行校验，不能只改上传面板版本号。
