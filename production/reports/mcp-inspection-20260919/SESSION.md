# Unity MCP 六小时巡检

- 开始：2026-09-19 18:04 +08:00；截止：2026-09-20 00:04 +08:00。
- 范围：当前 E:/numberBattle/Client；Unity 2022.3.62f3c1。
- 约束：不修改代码、配置、资源和存档，不执行 GM 清档/发道具；仅保存巡检证据和报告。会产生存档或服务器写入的操作需识别后跳过或使用已有隔离测试。
- 规范：仓库 start → Pipeline 06、regression-check、validation-report、run-validation。未发现单独命名“占城 MCP 标准”的文件，采用用户给出的覆盖清单和现有项目规范，不宣称已读取外部占城标准。
- 18:04：Unity PID 35428，Main 场景，PlayMode 英雄卡池页面可见。
- 18:05：启动本地 MCP HTTP 服务（终端 session 22608）；18:06 点击 Start Session 后成功连接 Client@7067218b4083337f。
- 首次 editor/state：未编译、未导入；tests.is_running=false / current_job_id=null；状态缓存 stale，需要再次读取。
- 原始响应与截图按轮保存；报告区分已验证、失败、阻塞、未覆盖，编辑器模拟广告不等同渠道真机通过。

## 18:10 首轮进展

- 已创建本任务 heartbeat 自动续检，automationId=`unity-mcp`，每10分钟继续；截止后应暂停。
- 首次 EditMode job `0748e5225afd4c60a86bc36ac59fd94c` 因当前 PlayMode 无法启动，0 tests；已通过 MCP stop 正常退出，随后重试成功。这是执行前置条件失败，不记为游戏缺陷。
- job `07b50bb8bd4745e4b0e64b327495fea1`：CardDetailReplacementTests、UnlockedCharacterFragmentPoolTests、FightPVPLoadingCompatibilityTests、UnlockCelebrationPresentationTests 共25/25 PASS。
- job `ccf7ba1743564dca8dfea98b08261b61`：RoundSkillRefreshTests 18/18 PASS，覆盖模拟广告关闭/取消/失败/重试、重复迟到回调、三次刷新上限和倒计时排除广告时长。不是渠道广告实机验证。
- 当前已验证43项 EditMode；未运行全量174项。MainUIResourcePackedModeRuntimeTests 会 CleanPlayerContent/BuildPlayerContent 并切 Addressables 配置，暂不执行；其余测试先检查副作用。
- 初始 console 有24条警告/错误（历史累计）：缺失脚本2条、ResMgr.GetAssetCache:301 空引用、RoundSkillOptionItem.TryPlayIdleAnim:317 AnimatorController错误多条、SoundRef id 1/10005/0缺失、PlayerId unavailable导致结算统计跳过、DOTween容量扩张。原始栈见 console-initial.json；尚不能归因当前巡检新触发。
- 下一步：读取 PlayMode 测试发现结果，检查编译日志；继续安全测试和运行时入口检查。避免直接改账号/存档；不要为了覆盖率执行有资源清理或数据写入副作用的用例。

## 18:13 第二轮进展

- job `607d982087a24c21a942b346c22895db` PlayMode 返回 succeeded，但 summary.total=0、passed=0，仅根节点numberBattle。必须标记无可执行PlayMode测试，不能算1项通过。
- job `54744aa4fb8a484f9d7e263cbad7d506` EditMode 47/47 PASS（DataNexusIdentity、DataNexusIaaRuntime、DataNexusRewardCountBoundary、WXRewardedLifetime）；累计90项通过。
- 当前 Editor.log 编译错误关键字扫描无匹配；未强制重编译，不能宣称全新编译成功。
- 从Loading重新进入PlayMode，18:11启动日志再次记录缺失脚本两条和ResMgr.GetAssetCache:301空引用；18:12完成战斗加载进入新手布阵。截图1811-startup-battle-loading.png、1812-startup-tutorial.png。
- 新手提示“鹅军们，开始战斗吧”与当前三国人物表现可能不一致，P3文案候选，截图1812-tutorial-goose-text.png；需核对当前产品应使用的称谓。
- MCP get_rendering_stats不被当前编辑器插件支持，错误为巡检工具兼容问题，不能算游戏运行错误。可用Unity Stats面板替代，勿重复调用。
- 桌面操作两次报告 user input was detected；均已重新读取状态，未重放陈旧坐标。引导从拖动阶段推进到开战阶段可能有用户并发输入，不能把这一推进归因AI拖拽验证成功。
- 当前PlayMode新手战斗等待开始，未GM跳过或清档。只做普通UI测试；下一轮先观察是否还存在用户并发输入。

## 18:16 战斗、结算与设置

- 引导自动推进原因已从日志确认：Guide步骤100010—100040均触发“玩家10s无操作”跳过，因此不能单凭画面推进认定有用户操作。
- 成功点击战斗按钮，按钮隐藏进入等候/攻击，观察城堡血量40→37→31→17→失败结算。未采到逐击伤害、暴击或闪避，不宣称这些通过。
- 失败结算展示碎片1、金币6、扣分20与“确定/免扣分”；点击确定后返回主界面，金币显示506、积分0，普通流程会自动更新运行时奖励/存档。未手动编辑数据、未使用GM；后续不声称存档完全无自动变化。
- 截图1816-battle-observation.png实际为失败结算；1816-settlement-return-main.png为返回主界面；1816-settings.png为设置窗口（版本0.0.8，声音/振动，无语言选项）。
- 新发现音效缺失已当前复现：战斗SoundRef10005/0，打开设置SoundRef1；静态tb_sound_ref.json均无这些id，MyButton默认soundId=1。
- Stats采样：布阵59.8FPS/16.7ms、30 batches、23 SetPass；失败结算59.5FPS/16.8ms、34 batches、19 SetPass。仅Windows编辑器瞬时样本，不是手机性能结论。
- 主界面当前可见入口：头像、金币加号、侧边栏、设置、背包、桌面、段位进度、战斗、底部三页签。仍待逐一打开。
- 当前停留设置弹窗，Game视图已最大化、Stats开启。下一轮关闭设置后检查背包、侧边栏、角色页、商店，保留每轮截图日志。

## 18:23 主界面与英雄入口

- 背包宝石页为空、碎片页数量5/5/1，重戟士碎片详情数量1；窗口打开关闭正常，未合成/洗炼。
- 侧边栏说明弹窗正常；点击打开后明确提示“打开侧边栏失败”，日志宿主不支持或checkScene未通过。按Editor渠道能力阻塞记录；点击遮罩可关闭。说明文字游戏名为“主公来对战”，图片为“同境界最强”，产品名称一致性候选。
- 英雄卡池可加载；弓兵等级1详情显示攻击36（升级+10）、生命50（+15）、攻速0.3、射程4、升级金币10；仅查看未升级。空宝石槽打开“暂无可镶嵌宝石”，两层返回正常。
- 商城点击提示“段位达到黑铁2段后解锁商城”，当前黑铁3段0分；不GM改数据绕过。
- 英雄页头像点击无可见变化，暂不认定按钮失效，待核对是否设计为可点击。
- 当前在英雄页，下一轮回战斗主页继续检查金币加号、段位入口、桌面说明；再核对好友/礼包/神器是否存在本版本入口。
- round4-state仍为缓存stale，tests无任务；画面和console实时可用，无需被stale无限阻塞。round4-console新增可见DOTween访问已销毁RectTransform警告，发生时点还需对齐。
- 截图1821-sidebar-unavailable、1822-hero-pool、1822-archer-detail、1823-gem-empty、1823-shop-rank-gate已保存。

## 18:27 广告确认与补充自动测试

- 金币加号可打开广告二次确认，奖励124金币；点“我再想想”返回，余额506不变。截图1824-gold-ad-confirm.png。未播放/发放广告奖励。
- 桌面说明显示“添加成功后可获得20个随机英雄碎片”，打开及遮罩关闭正常；未创建桌面快捷方式/领取。截图1825-desktop-instructions.png。
- 段位进度条点击无可见响应，待核对是否预期交互；头像源码明确五连点才打开GM，故单次头像点击无反应不记缺陷。未使用GM命令。
- 正常退出PlayMode后补跑job c26c532212c742f4914ae8f4d9247910：NaoSidebarBrandingContractTests、WeChatXbgjVariantContractTests、DataNexusAutoTrackTests、WeChatXiaobingAdsDataNexusContractTests共19/19通过。其中部分是同仓其它产品配置隔离契约，不当作当前渠道真机通过。Nao测试产生字体Underline字符缺失警告，仅测试变体暂不计当前同境界运行缺陷。
- job 660c82415ae64bbab6ccb35e5cffa386：DingfengHiddenGMTests和MainUIResourceOwnershipTests共27/27通过，包含隐藏入口射线点击、窗口关闭复开、权限边界及跨场景资源所有权静态断言。未执行数据修改型GM。
- 累计独立EditMode测试136项通过。Packed/FastMode资源运行测试仍未执行（更改构建配置/清理产物副作用）；含PlayerPrefs写入的变体测试尚未运行。
- 当前Editor已退出PlayMode，无运行测试。下一步先读状态/控制台，再继续当前版本启动复测、三选一与战斗细节；核对缺失脚本对象、好友/礼包/神器入口是否本版本实际存在。

## 18:30 三选一与暂停

- 再次进入PlayMode正常回到主界面，余额506保持；18:27进入普通战斗，出现三选一召唤剑士/盾兵/弓兵各x3，刷新剩余3次。选择剑士后卡片消失，场上可见三名剑士。
- 该流程当前复现AnimatorController三条错误，U07已升级已复现；启动MissingScript/NullReference也再次出现。
- 两次从剑士可见位置拖到+1格未确认移动成功，仅目标格提示“兵数量增加1，有士兵驻扎时自动生效”；不记布阵通过，需区分工具输入与拖拽逻辑。
- 一回合后己方基地40→35。点游戏暂停，倒计时在47保持至少约30秒；点继续恢复47→39→27。暂停/继续功能已验证。
- 点剑士打开战斗内属性，等级1、攻20、生命72、攻速0.6、射程0.5；无升级按钮。等级30词缀描述每4次攻击后必暴击一次，当前等级不具备该解锁条件。普通暴击/闪避效果仍需另取证。
- 截图1828-three-choice.png、1829-pause-countdown.png、1830-battle-unit-detail.png。当前战斗第二回合已点击战斗等待准备完成，下一轮继续实况取证。
- 第二回合开战截图1830-damage-numbers.png采到红色普通伤害飘字（可见14等）、单位血条和近战交战；只验证普通伤害显示存在，尚未对逐击计算或暴击/闪避做结论。

## 18:34 伤害日志核对

- 当前对局继续三选一选择枪兵，最终再次失败，奖励界面显示碎片1/金币6/积分-20，尚未点确认。
- 通过现有Tools/战斗日志菜单启用诊断采集（不修改角色属性/代码），筛选Damage得到真实记录：时间302.330s，敌方枪兵→我方枪兵，攻击15、免伤0、护甲100，减伤100/(200+100)=1/3，最终伤害10.0。此单条普通物理伤害公式算术一致，不能推广为全数值通过。
- 仅暴击筛选结果详情为空，本次采集片段未取到暴击；不是暴击系统不存在或失败证据。已关闭日志窗口，停止额外诊断采集。
- 证据1833-damage-formula.png、1834-crit-filter-empty.png、1834-second-failure.png。
- Unity PID35428仍响应，WorkingSet2258546688、Private3456290816、CPU累计629.39s；与前次采样经历过PlayMode重启，不能用于连续内存泄漏比较。
- 当前停留第二次失败结算；下一轮继续未覆盖入口/静态数值边界和缺失脚本定位，避免重复失败局刷奖励。
- 18:37只读引用扫描：Addressables配置69个m_Script均可找到meta；Resources/Resources1中的prefab未发现缺失GUID或fileID=0脚本。全工程原始候选包含示例场景、内建脚本GUID和未启用的URP/后处理示例资产，不能直接认定全部为游戏缺陷。原始清单1836-missing-prefab-script-guids.json、1837-missing-asset-script-guids.json保留；U02具体启动对象仍未定位。

## 18:38—18:40 基础配置与环境边界

- 第二次失败结算停留55秒复查：console仍15条同样记录，未增新种类；Unity进程响应、WorkingSet2222788608、Private3455041536、CPU679.39s。截图1838-settlement-soak.png和settlement-soak-console.json。
- 当前ProjectSettings版本0.0.8，Standalone/WebGL包含DOUYIN_MINIGAME。PATH及Unity/用户Android SDK常见位置未找到adb；进程列表无可见渠道开发者工具窗口，仅后台WeChatAppEx/douyin_guard不构成手机连接证据。未确认可用真机，保持Editor验证与真机阻塞分开。
- 源码PanelId/Main入口及Src关键字核对，未定位好友/神器/独立竞技场入口；礼包仅出现通用物品解包注释。不能把未找到当作功能通过，后续报告按本版本未暴露/未覆盖列出。
- Ref目录23张表3987行全部JSON解析成功，无表内重复ID（1839-config-integrity.json）。
- 2418条单位记录未发现att<0、hp<=0、frequency<=0、attackRange<0、critical超出0..1000；正数hitSound引用均存在（1840-unit-config-boundaries.json）。并未校验完整关联或游戏平衡。
- 详情数值与配置抽样吻合：剑士1级攻击20/生命72/射程500→0.5，频率1700→约0.6次/秒；弓兵1级36/50/射程4000→4/频率3000→约0.3次/秒。默认四类1级单位critical=0，当前普通对局难自然触发暴击，仍不修改数值强制触发。
- 注意部分人工命名证据文件时间为轮次标签，真实采集时间以文件LastWriteTime或MCP时间戳为准。

## 18:49—18:56 连续采样与关联校验

- 20分钟进程采样仍进行，PID35428持续响应；18:40—18:55工作集约2.22GB降至2.13GB，私有内存约3.456GB，暂不支持持续增长/泄漏结论。完整采样结束后再汇总。
- 18:50控制台仍为15条同组记录，无新增错误种类；18:55截图1855-settlement-soak.png显示结算未关闭，Stats59.8FPS/33batches/16SetPass。不是高负载战斗性能或手机指标。
- 20260919-185418-config-references.json：按真实代码关系校验25组字段，未发现所检查正数引用失效。初轮错误地把Choice.itemId当物品引用，已由ThreeChoiceMgr.GetCardRef→TouchBallMgr.GetBuildingRef核正为卡牌表；185129原始候选不能当缺陷。Guide.nextId=200010超出MaxGuideId100050，GuideMgr.OrEnd/SaveGuideId明确按结束处理，不是引导断链。
- 每日奖励tb_dailyreward_ref id1001 minNum100/maxNum50存在顺序倒置；ShopMgr.GenerateDailyRewardItem传给NumberUtils.GetRange→Random.Range，尚未打开受段位限制的商城验证实际奖励，不宣称崩溃或奖励错误。先保留数值待确认项。
- 已重新审阅剩余变体测试：Bubu11项、Cuipi5项和Dingfeng/Tianqiong/Nao纯配置/Logo方法可执行；涉及PlayerPrefs写入的方法继续跳过。将在连续采样结束后退出PlayMode执行，不中断本段样本。

## 19:01—19:04 补充测试与比例检查

- 18:40:44—19:00:54完成23点连续结算停留采样，PID35428全部响应。WorkingSet2134335488—2222891008 bytes；Private3454906368—3457425408 bytes；Handles4044→4120。只说明本段Editor未无响应，句柄增长未定位来源，不作为游戏泄漏定论。
- 正常退出PlayMode，job9cc528390e9c4fdd9883f3cb51b17be8运行28项安全变体契约测试全部通过；按结果fullName去重累计164项Passed，索引editmode-verified-index.json已更新，剩余9项不为凑覆盖率强行执行。
- 再次启动Main，金币仍506，未确认第二次结算奖励。1080x2336运行中切换1080x1920后上下栏裁切；随后在1080x1920正常退出/进入PlayMode，顶部及底部导航完整显示。证据1903-runtime-resize-1080x1920.png、1904-startup-1080x1920.png。现象限定Editor运行中尺寸切换，不能据此宣称9:16冷启动失败或手机安全区缺陷。
- 19:05编辑队伍可打开；点击锁定武将提示“武将未解锁”；点左下返回回到卡池，未点完成编辑，未改变队伍。证据1905-edit-team-entry.png、1905-edit-team-locked.png。
- 普通卡池可打开未解锁“连弩飞军”详情，显示等级0/碎片0/5、六条等级词缀和解锁按钮；模型异步加载后出现，非缺图。没有点击解锁。1906-locked-hero-detail.png。
- 卡池滚轮未确认移动；拖拽尝试最终触发了详情，仍不能把工具输入失败判作游戏拖拽缺陷，交互拖拽项未验证。
- 19:05控制台5条：已有U01/U02、重复初始化保护、U04点击音效id1；无新增异常。19:06开始另一段30分钟同一PlayMode进程采样，当前英雄卡池（约90batches/47SetPass），不同于前一结算场景，不直接跨段判泄漏。

## 19:10—19:22 数值核对与持续观察

- 新增STATIC_FINDINGS.md，严格区分静态配置/代码分析与实机复现。S01查理30级40030文案10%免伤但参数1000‰；S02盾兵5级30025文案10%生命但参数200‰；S03罗宾汉20级40022文案点燃目标10%额外伤害、配置为150‰攻击增益；S04免伤Clamp后撤销原始加成的潜在回滚偏差，未实机复现。
- Check-AffixConsistency.ps1只读扫描，20260919-191553-affix-consistency.json保留239条词缀的枚举/概率边界结果（无越界）与3条desc优先的比例候选及对应unit引用。枪兵30007的name错字被正确desc覆盖，不当作玩家可见错误。
- 19:15截图1914-hero-soak.png（命名为轮次标签，实际LastWriteTime为准）显示英雄页60.2FPS/90batches/47SetPass；控制台仍5条同组记录。
- 测试发现计数包含无子节点的结构节点（TestRunnerService.CollectFromNode/CountLeafTests不排除suite），因此173-164不能直接作为9个真实未执行测试。源码逐类核对已执行项目一致；明确未执行6个PlayerPrefs写入用例和2个资源运行/构建用例；结构计数差异尚未获取完整发现列表定性。最终以164条成功结果为准。
- 19:21单位成长检查：按soliderType+quality分78组，共2418行；按level排序逐项检查连续性，以及att/hp不得下降，候选0。无游戏数据写入，不代表成长曲线数值平衡通过。
- 当前30分钟英雄页采样尚在运行（19:06:54开始），保持PlayMode不中断；19:21仍响应，后续完成采样后复核文案界面及关闭/复开回归。

## 19:37—19:44 性能记录与第三段驻留

- 第二段英雄页采样于19:37:09完成，34点全部响应；独立专项审查PERFORMANCE_AUDIT.md已完成。两段私有内存基本稳定，句柄增加需归因，不能判游戏泄漏。
- 打开内置Profiler，关闭录制后保存1938-hero-profiler.data（40,490,884 bytes，实际19:39保存）；未开Deep Profile。19:43检查2867帧分层：CPU16.70ms、EditorLoop15.62ms、PlayerLoop0.92ms / GC Alloc0.5KB，分配位于GUI.Repaint。1944-profiler-hero-hierarchy.png为轮次截图名。
- 停止录制末帧3039约38.46ms包含EditorLoop36.75ms，不当作游戏卡顿；抽查帧不是平均、P95/P99或手机数据。
- 已关闭Profiler窗口，19:43:58开始第三段60分钟英雄页驻留，进程采样session50783；首点WS2727186432、Private4056502272、Handles6045。刚加载并保存性能记录后Editor内存抬高，不能与之前无Profiler阶段直接判泄漏。
- 本段保持英雄页不操作、不重复开Profiler，以观察平台趋势；游戏仍506金币。
- 19:45控制台仍5条既有记录，无新增类型；19:47 editor/state依然stale，不作为卡死证据，进程采样和UI可响应。19:50只读核对526个Addressables条目GUID均解析到资产，目录条目0；因此没有通过目录间接纳入扫描候选的证据，U02仍未定位具体资产，不能因GUID均存在将MissingScript判为不存在。

## 20:04 两小时检查点（未完成六小时）

- 第三段采样仍运行，19:43:58至20:04:09各点均响应，尚不能称完整一小时。保持同一英雄页，无新奖励确认或数据操作。
- 2004-hero-soak.png显示506金币、当前英雄页完整，Stats59.6FPS/90batches/47SetPass。控制台20260919-200446-594-two-hour-console.json仍5条既有记录，无新增类型。
- Export-EvidenceManifest.ps1与evidence-manifest.json为报告辅助产物，记录PNG/JSON/DATA的SHA256、大小和时间；运行中采样文件会改变，最终收尾必须重新生成。空文件1835-addressables-missing-script-scan.json无有效JSON内容，不作为缺失脚本已定位的证据。

## 20:44—20:48 一小时驻留完成及下一局

- 第三段19:43:58.964—20:44:29.821，60分30.856秒，67点全部响应，工作集净降17.621MiB、Private净降0.527MiB，句柄6045→6315（+270，拟合约4.37/分钟）；PERFORMANCE_AUDIT.md已独立追加复核。不能跨Profiler前后内存水平直接判泄漏。
- 2044-hero-soak-complete.png显示59.7FPS、506金币。首次MCP读取报Session not found；20:45重新initialize/initialized恢复，同一Client实例可读，未重启游戏。辅助脚本仅更新诊断会话ID。恢复后控制台仍5条既有记录。
- 主界面“即将解锁”图标、段位进度区域点击未打开窗口；未确认它们设计为可点击按钮，不作为交互失败。
- 20:46正常进入第三局，三选一枪兵/剑士/盾兵，选择盾兵；备战出现三名盾兵。一次格子拖拽仍未明确确认到达指定目标，继续标未验证，不强判游戏拖拽错误。
- 20:47打开CPU Profiler，开始并停止短时记录；未开启Deep Profile，尚需保存和确认本段具体运行阶段，不能直接冒称全程高负载战斗指标。
- 20:49保存2048-battle-session-profiler.data，40,922,212 bytes；关闭面板后确认对局正在推进（战斗53秒，己方HP36，后续28、11）。2049-shield-battle.png保存普通伤害-8/-9附近飘字；对局阶段混合且Profiler只保留有限历史，不作全局高负载性能结论。
- 20:50三选一的眼睛按钮可隐藏/恢复选项；随后选择弓兵，正常召唤。2050-choice-visible.png；20:51轮次截图2051-battle-counter-guide.png显示“克制关系”刺客/近战/远程循环及普通伤害-36/-10等，克制说明可打开关闭。不是暴击/闪避样本。
- 备战稳定单位位置再次拖拽到+2格仍未确认移动，仅显示格子“兵数量增加2，有士兵驻扎时自动生效”提示；操作工具拖拽有效性未确认，该项继续未验证。
- 20260919-205054-057-shield-battle-console.json为13条日志，U07 Animator再次复现，U04音效缺失再次出现；无新增异常类型。
- 第三局最终失败结算，2052-third-settlement.png显示碎片1、金币6、积分-20；未点击确定或广告。20:53:28开始第四段60分钟结算页驻留（session8338），首点PID35428、响应true、WS2579308544/Private4029177856、Handles5001。相比第三段末句柄下降，但段间有诊断会话恢复、Profiler采集、战斗与结算，不能归因为某一因素。
- 20:54读取仍运行的MCP服务session22608日志确认：旧诊断会话在20:34:46 idle timeout被终止，20:45:25新握手成功；不是Unity卡死，也没有为此重启游戏。
- 20260919-205440-236-drag-entry-verification.json按“开始拖动”过滤结果0；源码FightBgItemDrag在成功进入士兵/地块拖动分支时有该日志。当前未确认输入进入该分支，输入时序、射线命中、状态条件尚未区分，不能仅凭0日志断言工具或游戏一方故障。拖拽/格子效果实效继续未验证。

## 21:04—21:06 三小时检查点（尚未完成）

- 第四段采样仍运行，20:58:03句柄5002→4293（相邻样本），期间无游戏操作；不能把之前正斜率当作单调不回收泄漏。后续重新缓慢变化，待完整段落统计；来源仍未定位。
- 2104-settlement-soak.png为三小时轮次截图（实际21:05写入），结算仍停留，Stats59.5FPS/48batches/22SetPass，未确认奖励。
- 控制台三小时快照20260919-210544-703-three-hour-console.json共15条，已保存完整堆栈；六小时截止仍为00:04，不提前交付最终通过结论。

## 21:54—22:17 第四段结束与重启复查

- 第四段20:53:28.043—21:53:58.934完成67点，全部响应。WS净增1.094MiB、Private净增0.949MiB；句柄全段5001→4538，20:58明显回落后仍缓慢增加，非已定位游戏泄漏。独立PERFORMANCE_AUDIT.md已复核D段。四段合计191个离散样本，不冒称六小时连续帧采样。
- 21:58保存2154-settlement-soak-complete.png及控制台；21:59正常停止/进入PlayMode，不确认第三局奖励。2200-main-recovered.png显示Main仍506金币，黑铁3段0/60。
- 22:15—22:17重开英雄/盾兵详情正常；2216-shield-locked-affix-text.png明确显示等级5“盾兵生命+10%”，等级仍1，未升级。它补充S02玩家可见文案证据，20%实效依旧仅为静态配置/代码推导，不假称已实机升到5级验证。
- 20260919-221721-855-restarted-main-console.json有4条：U02两条、U01一条及友盟重复初始化防护警告。旧启动错误仍可复现，界面可继续使用。
- 22:17:22开始最后一段90分钟Main驻留（进程session49243，functions等待cell335），目标约23:48结束，留出截止前核验与报告时间。不再刷战斗奖励，不开Profiler，不改游戏数据。
- 22:34控制台仍为4条既有记录，无新增类型；2236-main-soak.png显示Main完整、506金币、Stats59.7FPS/40batches/14SetPass。此为瞬时截图，不作整段帧率结论。报告草稿VALIDATION_REPORT.md已建立并明确未到截止，不提前标完成。

## 23:04 五小时检查点

- E段主界面驻留仍运行，至目前各离散样本均存在且响应。无新游戏输入、Profiler保持关闭；句柄类型工具handle/handle64未在PATH发现，未安装额外诊断工具或注入代码。
- 20260919-225309-811-main-soak-second-console.json、20260919-230415-003-five-hour-console.json均为4条既有记录；2304-five-hour-main.png显示506金币、黑铁3段0/60、Stats59.3FPS/40batches/14SetPass。
- 五小时只是时间检查点，不等于五小时持续战斗或全功能通过。继续至00:04，届时停止新增测试、归档并暂停自动续检。

## 23:48—23:50 最后一段完成及收尾预检

- E段22:17:22.259—23:48:08.517完整结束，原始文件process-samples-20260919-221722.json；独立性能专项正在核算。采样进程session49243与等待cell335均正常结束，未再启动新段。
- 2348-main-soak-complete.png显示Main完整、506金币、60.3FPS/40batches/14SetPass。20260919-234835-894-main-soak-complete-console.json仍4条既有记录。
- 长驻留后正常打开设置并关闭，2349-settings-reopen.png保存版本0.0.8。post-soak-interaction-console变为5条：多出已知U04 SoundRef id1，非新类型；声音/振动开关未切换。
- 23:49重新查询6个成功EditMode job和PlayMode job，均succeeded且无current_test。PlayMode进度completed1是numberBattle根节点，仍不能将其算成1个测试通过。测试索引164个唯一FullName、全部Passed、引用的原始证据无缺失。
- 23:50证据清单暂计144个PNG/JSON/DATA，共89,223,270bytes；唯一无效JSON仍为此前空扫描文件，不作为证据。到00:04最终快照后再次生成清单。
- 23:51独立复核完成：E段100点均响应，WS-92.773MiB、Private-1.973MiB、句柄+426（约4.594/分钟）；末10间隔CPU平均高于首10间隔，来源未定位。A—E共291点，分段跨度合计4小时22分13.783秒，不是六小时持续帧采样。报告已补齐该边界，六小时截止仍未到。

## 2026-09-20 00:04 截止与最终交付

- 已达到约六小时窗口，00:04:27保存最终状态后不再新增测试；后续仅报告整理。0004-six-hour-final-main.png显示Main完整、余额506、黑铁3段0/60、59.4FPS/40batches/14SetPass。00:03读取仍为PID35428响应true，未重启Unity。
- 20260920-000138-256-closing-instance.json仍为同一Client实例；transport session字段变化不当作Unity重启证据。最终控制台20260920-000427-633-six-hour-final-console.json为5条，与23:49相同，无新增类型；历史缺陷证据继续保留。
- 六个EditMode任务164项通过；PlayMode零用例继续列阻塞。五段采样、等待进程均结束；没有遗留本轮运行中测试。
- 自动化unity-mcp已通过应用接口暂停并核对本地status=PAUSED，只处理本任务；未改其它自动化。游戏留在Main供后续查看，不关闭Unity，不清日志。
- 最终清单147个PNG/JSON/DATA，89,400,552bytes；1个历史空JSON无效且不用于结论。全部主报告链接已核对，164条索引引用无缺失。报告含已验证/失败/阻塞/未覆盖、问题复现与预期、性能边界、Gate 0—3、人工门禁、复盘与无需标准变更的理由。
- 最终报告：production/reports/mcp-inspection-20260919/VALIDATION_REPORT.md；复盘：production/retros/mcp-inspection-20260919.md。任务为QA报告交付，不签版本上线通过；没有实施游戏修复或优化。
