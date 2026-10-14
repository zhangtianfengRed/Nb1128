# Validation Report: Douyin JingJie API Updater Build Fix

## Summary

- SVN 工作副本已回退本地版本化改动、删除当时列出的未版本控制项并更新到当时 HEAD r446；修复与报告已提交为 r447。
- r447 仅删除错版本孤儿 `Google.VersionHandler.pdb` 及其 `.meta`，保留并验证 1.2.169 的 DLL/MDB 配对。
- 同版 Unity 2022.3.52f1c1 AssemblyUpdater A/B 证明：带错版 PDB 时复现 CI 的 `Mono.Cecil.ReadSymbols` / exit 131；删除后相同程序集处理 exit 0。
- 附件 #20 的最终 exit 70 不是上述 InstallDeps 异常直接导致。远端只读检查确认凭据仍存在；实际原因是 #20 没有 `ParametersAction`，旧流水线把缺失的业务凭据 ID 回退为空，因而未执行对应 `withCredentials` 绑定。
- `jenkins-config` 修复已作为 Git `fdcb4d669743bcf25d9f44af884592e12a35fad6` 推送，并由 seed #14788 部署。生产构建 #22 在 macOS Unity 2022.3.52f1c1 上完成 PlayerBuild、CDN、tmg 上传与归档，最终 SUCCESS。

## Validation Scope

- Source control cleanup and update status。
- `Client/Assets/ExternalDependencyManager/Editor/Google.VersionHandler.*` 的版本、manifest、符号身份和 Unity API Updater 行为。
- Unity 脚本刷新/编译。
- 附件日志中 InstallDeps、正式 Build 和退出码的时间顺序。
- Jenkins controller 上的 Job、构建参数动作、凭据 ID/类型/作用域和 seed-job 只读取证。
- `I:/Project/jenkins-config/pipelines/unity-buildtool/Jenkinsfile_numberBattle_douyin_jingjie` 的凭据参数回退修复。
- 不包含 Jenkins 凭据秘密读取/修改或终端设备上的二维码扫码/试玩验收。

## Process Validation

### Gate 0: Compile — PASS

- Unity executable: `D:/Unity/Unity2021.3.16/2022.3.52f1c1/Editor/Unity.exe`。
- Command: `Unity.exe -batchmode -nographics -quit -accept-apiupdate -projectPath I:/Project/numberBattle/Client -logFile C:/Users/Administrator/AppData/Local/Temp/numberBattle-unity-validation-20260720.log`。
- 现有 `Client/Library` 首轮编译中，缓存包 `com.unity.build-report-inspector@0.3.0-preview` 先出现 4 个 CS0619；API Updater 随后更新该缓存包源码。
- 最终结果：两次 `Tundra build success`，第二次编译 `ExitCode: 0`，Unity batchmode `return code 0`。因此结论是“最终编译 0 error”，不是“全程未出现编译诊断”。
- 最终日志中 `Google.VersionHandler`、`Error 131`、`ReadSymbols`、`InvalidOperationException` 相关目标匹配为 0。

### Gate 1: Unit Tests — NOT RUN

- 本次变更是版本化第三方符号资产删除，没有对应 EditMode/单元测试入口。
- 使用同版 AssemblyUpdater 隔离 A/B 作为针对性回归；该证据记录在 Gate 2。

### Gate 2: Cross-validation — PASS

- r446 基线 A：从 SVN 精确导出的 DLL + MDB + PDB 使用 Unity 2022.3.52f1c1 自带 AssemblyUpdater；复现 `System.InvalidOperationException` at `Mono.Cecil.ModuleDefinition.ReadSymbols`，exit 131，无输出程序集。
- 补丁 B：工作副本 DLL + MDB 使用相同 AssemblyUpdater 命令；exit 0，无相关错误。
- DLL MVID `037a625a-fbb7-4312-8786-a229f8a9a69a` 与 MDB header GUID 一致；匹配 MDB 可加载符号。
- DLL/MDB `.meta` 均标记 `gvh_version-1.2.169`；被删 PDB `.meta` 标记 `gvh_version-1.2.185`；1.2.169 manifest 只声明 DLL 与 MDB。
- `Google.VersionHandler.dll` 可被 .NET 加载，程序集名 `Google.VersionHandler, Version=1.2.0.0`。

### Gate 3: Statistical Validation — NOT RUN

- 本次为构建资产兼容修复，不存在数值/生成器统计门禁。

## Project-Specific Validation

- Unity MCP compile validation: NOT AVAILABLE；本会话没有 Unity MCP 工具，改用项目指定版本的本地 Unity batchmode。
- Unity MCP console check: NOT AVAILABLE；读取等价 batchmode 日志，最终编译成功且无目标相关错误。
- Config / Prefab / Resource checks: 未改配置、Prefab 或场景；已核对第三方 DLL/MDB、`.meta`、manifest 和 PDB 引用边界。
- Build / release fact source: `Client/Assets/Editor/BuildTool/README.md`。
- Source control: 初始 `svn update` 返回 `At revision 446`；修复提交为 r447，#22 明确检出 r447。

## CI Failure Timeline Verification

- 附件 `E:/Downloads/#20 (2).txt`：InstallDeps 中 API Updater 于日志 30916-30929 处理错版符号失败，但该 Unity 进程在 89022-89028 明确以 RC=0 结束。
- 正式 Build 在 89085-89087 传入 `-uploadToPlatform true`。
- 89500-89525 明确提示缺少 `DOUYIN_TMG_EMAIL` / `DOUYIN_TMG_PASSWORD` 并从 Preflight 退出。
- `BuildErrorCode.DeployFailed` 的值是 70；90217-90221 与 90580-90581 记录最终 RC=70/FAILURE。
- #21 仍使用旧 Jenkins 脚本：InstallDeps 在 seed 覆盖前绑定了三项业务凭据；到 Build 阶段 Job 参数属性已被 seed 清除，旧空 fallback 使 binder 消失，再次 RC=70。这验证了跨阶段竞态。

## Jenkins Controller And Pipeline Verification

- 以只读方式连接 `ubuntu@jenkins.dongyang.fun`；Jenkins service 为 active，`JENKINS_HOME=/var/lib/jenkins`。未解密、输出或修改任何秘密。
- `unity-buildtool` Folder 的 global domain 中存在 `aliyun-oss-aksk`、`tencent-cos-aksk`、`douyin-tmg-email` 与 `svn-numberBattle-cred`；目标三项业务凭据均为 Username/Password 类型，可由子 Job 继承。
- 目标 Job 远端内嵌脚本 SHA-256 与补丁前本地 `feishu_build_notify.groovy + Jenkinsfile_numberBattle_douyin_jingjie` 完全一致；远端 seed job 使用最新 `jenkins-config` revision `2bf023d64a46d05fa86bccf80f386424c2d9dbb1`。
- #20 于 2026-07-20 14:56:42 CST 启动，`ParametersAction=0`、参数数为 0；日志仅显示 `$SVN_PASSWORD` masking，不存在 credential lookup failure，也没有三项业务凭据 masking。这证明业务 binder 未被加入，而不是凭据 ID 查找失败。
- #13-#15 带 `DOUYIN_TMG_CRED_ID=douyin-tmg-email` 等参数时，三项业务凭据均进入 masking，构建结果均为 SUCCESS。
- `seed-jobs` 每 10 分钟生成目标 Job；#14758 于 #20 启动后约 37 秒执行。当前目标 Job config 不含 `ParametersDefinitionProperty`，Job DSL 也未定义参数，因此无参启动会依赖 Jenkinsfile 代码 fallback。
- `jenkins-config` 工作树先 fast-forward 到 `origin/main`，再新增 absent-only `credentialIdParam`：raw 参数缺失时采用声明默认 ID；显式空串/空白保持为空；自定义 ID trim 后使用。InstallDeps 与 Build 两阶段的 Aliyun、Tencent、Douyin 六处调用已统一使用该 helper。
- 补丁后 `feishu_build_notify.groovy + Jenkinsfile_numberBattle_douyin_jingjie` 的预期内嵌脚本 SHA-256 为 `26a472dc77f385dfd5e4c47efddb6c403d0b831e2152554a5518c2c78bcb4040`；seed reload 后可用它确认生产 Job 已切换到新脚本。
- 静态门禁：仅目标 Jenkinsfile 修改；`git diff --check` PASS；参数声明、两阶段调用、binder 映射和 helper truth table 均 PASS；未新增明文秘密、shell、路径、节点或平台分支。
- 部署门禁：Git `fdcb4d6` 已推送；seed #14788 SUCCESS 且检出该 revision；生产 Job 内嵌脚本 SHA-256 精确等于 `26a472dc77f385dfd5e4c47efddb6c403d0b831e2152554a5518c2c78bcb4040`，`credentialIdParam` 已生效。
- #22 于 2026-07-20 19:54:50 CST 启动并检出 SVN r447；InstallDeps RC=0，Build 阶段再次显示 Aliyun/Tencent/Douyin 三项业务凭据 masking，证明 seed 覆盖后 absent-only fallback 正常工作。
- #22 完成 PlayerBuild、Addressables、CDN、P8SDKInject 与 Deploy；`tmg Upload success`、`Douyin tmg upload OK`、manifest `Result=Succeeded`、Build RC=0、Jenkins 最终 SUCCESS，总耗时 519,997 ms。
- #22 日志中无 Error 131/`ReadSymbols`、无 `DOUYIN_TMG_EMAIL / DOUYIN_TMG_PASSWORD` 缺失、无 credential lookup failure、无 `error CS*`；Jenkins 登录秘密字面量未进入构建日志。
- 归档完整性：`build-manifest.json` 22,162 B（SHA-256 `0e53b17e24e913630092a95bc972c5f7ce4220ea526ca43342bfaf4997877e07`）；二维码 PNG 148×148、1,362 B（SHA-256 `de0f7e761f80726592e7d6068e09a602fd40dd6825b3e925fdb8c6cb155d43c3`）；`douyin-tt-minigame.tar.gz` 26,823,904 B、46 个文件（SHA-256 `05a2414c7ca27671ec1cacbe30619fbb25f6493db24a695157657369cb0ab4f4`）。
- TTSDK 工程根 `tt-minigame/game.js` 为 45,077 B；三个分包目录的 0-byte `game.js` 是与 `game.json` subpackages 对应的合法入口占位。#13/#14/#15/#22 成功包结构完全一致；sharing violation 只发生在非关键镜像尝试，失败后继续使用真实 `tt-minigame` 目录，不影响上传或归档。

## Independent Review

- Reviewer: `review_jingjie_build_fix`，与实现负责人 `impl_jingjie_build_fix` 分离。
- Status: PASS；independent review 无 P0/P1/P2 阻断问题。
- Findings: 补丁仅删除错版 PDB 与 `.meta`，DLL/MDB 保持 r446 原样；根因、A/B 结果和 CI 退出码分层均有证据支持。
- Jenkins pipeline review: 初审发现直接使用非空 `trimmedParam` 会破坏显式空值 opt-out；实现改为 absent-only helper 后复审 PASS，无 P0-P3 finding，可合并。
- Final release review: PASS；#22 可视为当前流水线定义下有效的构建与抖音测试包上传成功。无 P0-P2；记录 1 个非阻塞 P3：辅助输出目录镜像偶发 sharing violation，失败后安全回退真实 TTSDK 目录，但父目录可能留下不完整的额外镜像，不能新增为发布输入。
- Missing-test note: #22 使用生产 Jenkins 的既有 workspace/Library，并非强制 clean Library；终端扫码/试玩属于可选人工冒烟，不属于本次自动构建门禁。

## Result

- Pass:
  - 本地修改回退与 SVN r446 更新。
  - 错版 PDB 根因证明和最小仓库补丁。
  - 同版 AssemblyUpdater A/B。
  - 当前工作副本最终 Unity 编译 0 error / return code 0。
  - 正式 Build exit 70 的凭据根因定位。
  - 远端凭据存在性/作用域、#20 无参数动作和 seed-job 重生成链路取证。
  - `jenkins-config` absent-only credential fallback 补丁静态验证与独立复审。
  - SVN r447、Git `fdcb4d6`、seed #14788 与生产 Jenkins #22 的端到端构建/上传/归档验证。
- Fail:
  - 无仓库内自动验证失败项。
  - 无发布自动化门禁失败项。

## Change Archive

- Feature Implementation Summary: 无新功能。
- Bug Fix Summary: 移除与 1.2.169 `Google.VersionHandler.dll` 不匹配、来自 1.2.185 的 portable PDB 与 `.meta`；同时修正 Jenkins 无参构建时业务 credential ID 被错误回退为空的问题，并保留显式空值 opt-out。
- Impact Scope: Unity Editor 资产导入/API Updater 与 Douyin JingJie Jenkins 凭据绑定；不改变运行时逻辑、JingJie 配置、广告位、场景或 Prefab。
- Verification Conclusion: 两个仓库补丁已部署，生产 Jenkins #22 完整构建与抖音上传 SUCCESS，任务成功标准已满足。
- Remaining Items: 无阻塞项；如需上线前体验确认，可扫码执行终端试玩冒烟。

## Not Covered

- 强制删除 `Client/Library` 后的 cold import；#22 使用生产 Job 的既有 workspace，但已检出 r447 并完成实际 PlayerBuild。
- 二维码扫码、真机/开发者工具试玩与玩法体验验收。
- 显式清空 credential ID 的 Jenkins 实际 opt-out 演练；当前已完成代码语义与独立静态审查。

## Known Risks

- 本地与 Jenkins 都未强制 cold Library；若未来再次怀疑缓存污染，应单独执行 clean Library 门禁。
- `EnsureProjectAtSpecifiedDir` 仍可能记录 sharing warning；历史 A/B 与实际产物证明它是非关键镜像告警。完整性检查必须验证根 `tt-minigame/game.js` 非零，同时允许分包占位 `game.js` 为 0 字节。
- tmg 测试包上传成功不等同于抖音正式审核上线；TTSDK/tmg 升级后应重新验证分包结构和真机加载。
- 账号密码是秘密，不得提交到 SVN。应使用 Jenkins Credentials；若只需产包，则传 `-uploadToPlatform false`。

## Human Gates

- Required: 否（针对“构建并上传成功”的请求）。
- Status: 自动发布门禁已由 #22 通过。
- Optional: 扫描归档二维码并做终端试玩冒烟。
- Acceptance: InstallDeps RC=0、无 `Google.VersionHandler` Error 131、Build RC=0、生成 `tt-minigame`/manifest/二维码、Deploy 成功且秘密被 masking；#22 全部满足。

## Standards Promotion Review

- Result: no standard change needed。
- Reason: 现有 `Client/Assets/Editor/BuildTool/README.md` 与 `CI_Jenkins.md` 已明确约束抖音凭据注入，重复新增规则会造成第二事实源；错版 PDB 属于一次性第三方资产污染。
- Follow-up trigger: 若再次出现第三方 DLL/PDB/MDB 混装，再把程序集/符号身份检查提升到发布前 checklist。
