# Retrospective: Douyin JingJie API Updater Build Fix

## What Worked

- 先把 SVN 工作副本回退并更新到 r446，排除了本地脏改动干扰。
- 用日志时间顺序和每个 Unity 子进程的实际 RC 区分“首个 Console 异常”与“Jenkins 最终失败”。
- 使用失败环境同版本 Unity 的 AssemblyUpdater 做隔离 A/B，比仅看文件名或猜测 Mono.Cecil 行为更可靠。
- 实现与独立审查 lane 分离；reviewer 及时发现最终 exit 70 实际来自抖音上传凭据门禁。
- 远端只读检查把“凭据对象是否存在”“本次构建是否携带凭据 ID”“binder 是否实际执行”三件事拆开；#13-#15 与 #20 的参数/masking 对照直接证明了差异。
- 推送后用 seed revision、内嵌脚本 hash、Build 阶段 masking 和最终 RC 四层证据确认生产部署，而不是只看 Git push 成功。
- #22 对 manifest、二维码、tar 文件数/哈希和 TTSDK 根入口做产物级验证，最终确认真实构建与上传成功。

## What Failed Or Slowed Work Down

- 初步排查曾把日志中最早的 API Updater 异常误当成最终 exit 70 的直接原因；继续读取后续正式 Build 阶段才纠正。
- 附件约 13.5 MB，直接读取产生大量截断；后续改用精确模式和阶段行号提取。
- 工作副本是 SVN 而非 Git，首次 Git 状态检查无效；在读到 CI checkout 信息后切换到 SVN。
- 完整 Unity 验证使用温 `Client/Library`，只能作为最终编译证据，fresh 导入仍需 CI 门禁。
- Jenkins 初版修复直接复用 `trimmedParam` 非空 fallback，会让显式空值无法 opt-out；独立 reviewer 拦截后改为 absent-only helper。
- 初次看到 `StreamingAssets/game.js` 为 0 字节时误判为产物损坏；与 #13-#15 历史成功包及 `game.json` subpackages 对照后确认它是合法分包占位，真正门禁应检查根 `tt-minigame/game.js`。

## Reusable Learning

- CI 多阶段日志必须分别核对每个子进程退出码；“最早错误”不一定等于 job 最终失败原因。
- 第三方 DLL 的 PDB/MDB 必须与程序集版本和身份匹配；同名错版 portable PDB 可能抢占符号解析并让 Unity API Updater 失败。
- 平台上传凭据只应由 Jenkins Credentials 注入。构建与上传应作为两个明确意图：只产包时不要强制开启 `uploadToPlatform`。
- Job DSL/seed 可能清除 Declarative Pipeline 运行时写入的参数属性；无 `ParametersAction` 的构建必须依靠与声明一致的代码 fallback，不能假设“参数默认值总会出现在 `params`”。
- 可选凭据读取必须区分“参数缺失”和“用户显式清空”：前者可采用安全默认 ID，后者应保留 opt-out。
- 小游戏产物完整性不能用“任意 game.js 必须非空”判断：必须区分根入口与分包占位，并结合 `game.json` 的 subpackage roots 验证。
- 温缓存编译通过不能替代 fresh checkout/clean Library 的发布验证。

## Promotion Recommendation

- 候选学习具有复用价值，但当前仓库已有 `Client/Assets/Editor/BuildTool/README.md`、`CI_Jenkins.md` 和 BuildTool Preflight 明确约束抖音凭据；无需复制一套新规则。
- 错版 PDB 属于一次性第三方资产混装，任务与验证报告已提供足够追溯证据。
- sharing violation 属于现有 TTSDK 辅助镜像的非阻塞 P3，当前真实上传与历史 A/B 均通过；先保留为已知风险，不为单次告警提升新流程标准。
- 建议本次结论为“no standard change needed”；若以后再次出现第三方符号混装，再将 DLL/PDB/MDB 身份检查加入发布前 checklist。
