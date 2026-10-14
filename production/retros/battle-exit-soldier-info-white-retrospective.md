# Battle Exit Soldier Info White Retrospective

## What Worked

- 先更新到干净的 SVN r454，再做 path-specific `svn diff` / `svn blame`，排除了旧工作副本和近期资源改动干扰。
- 将截图中的“文字/角色仍正常、Prefab 静态 Sprite 变白”与 Prefab GUID、Addressables group 和释放调用链交叉核对，快速把问题收敛到资源 owner，而非 UI 布局或 Shader。
- r313 与 r432 的历史对比清楚暴露了所有权迁移：释放名单先存在，跨场景 Overlay 后出现，旧规则未同步。
- 最小补丁保留其他主界面释放行为，并用 ownership test 固化已知边界。
- 使用项目匹配的 Unity 2022.3.52f1c1 做真实脚本编译和 EditMode ownership 测试；再分别用 Addressables 官方 FastMode 与 fresh Player Content + Packed PlayMode 初始化，各在 3 个独立 Unity 进程复跑，避免把偶然通过或仅 AssetDatabase 行为当作稳定门禁。

## What Failed Or Slowed Work Down

- 用户观察到的是“战斗退出后重开白图”，最初自然把注意力放在退出清理；实际错误 release 在进入战斗时发生，退出后只是首次重新展示失效引用。
- 当前无可调用 Unity MCP，需要额外探测本地 Unity 安装并改用批处理日志。
- 最初在纯 EditMode 直接调用 Addressables `InitializeAsync` 的集成测试出现间歇挂起；该路径已废弃，单次成功不计入最终门禁。最终 fixture 使用官方 EnterPlayMode hook，测试后显式恢复 builder 与 runtime-data PlayerPrefs。
- Packed fixture 首轮暴露 EnterPlayMode 后 `[UnitySetUp]` 会再次进入，次轮又暴露 Addressables 会合法复用内容哈希未变的 bundle；二者都是测试夹具假设错误。最终以可恢复的 PlayMode 分支以及“新 catalog 精确引用唯一非空 bundle”作为稳定判定。
- 独立复核指出 `ContentStateBuildPath` 公开属性会把原始空字段/动态 profile 语义转换为显式路径，单看磁盘哈希无法发现同一 Editor 会话的内存污染；最终改为捕获并恢复三个 raw 序列化字段，并让 teardown 逐字段校验。
- 独立复核还指出最初 Packed 测试只持有详情 handle，未直接观察同 bundle sibling 的释放；最终同时预热三个 main-only sibling，确认清理会释放它们，但仍由详情 handle 保住 bundle 与 26 个图像依赖。
- Unity Test Runner 会把 `ProjectSettings.asset` 的 `runInBackground` 临时写为 1；每轮后用基线哈希审计并恢复为 0，同时清理 SDK 自动生成的无关 `.meta`，避免验证污染工作副本。
- 工作区存在并行的 TapTap 迁移任务文件；需要持续区分并保留非本任务改动。

## Reusable Learning

- 资源释放点必须按“当前存活 owner”分类，而不能按 Prefab 路径名称或最初模块归属分类。
- 当 UI 从单场景组件演化为静态跨场景 Overlay 时，必须同步审计释放名单、缓存任务、实例生命周期和 PackTogether bundle 影响。
- 静态缓存的 Unity Object/Prefab task 与 Addressables handle 必须同生共灭；若不能在 release 前清空所有消费者，就应由更长生命周期的 owner 持有。
- 结构性 ownership test、FastMode fixture 与 Packed fixture 分别约束“分类规则”“快速运行时链路”和“PackTogether AssetBundle 链路”，但都必须与目标小游戏宿主/GPU/真机渲染门禁分开表述。
- 对会派生/规范化值的配置属性，测试隔离不能只保存 getter 结果；应保存决定语义的原始字段，并同时做进程内恢复断言与磁盘状态审计。

## Promotion Recommendation

- 更新现有 `Docs/Standards/project/asset-resource-standard.md`，增加跨场景资源 owner 与 scene/module-specific releaser 规则。
- 不新增并行标准文档；具体 `MainSoliderInfoUI` key 继续由代码测试约束。
