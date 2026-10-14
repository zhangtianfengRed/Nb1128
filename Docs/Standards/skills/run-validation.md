# Skill: 运行验证管线

## 触发条件

当 Agent 完成某个流程阶段的实现后，应执行对应的验证。也可由人类主动触发。

## 统一接入约定

- 本 skill 受 `Docs/Standards/rules/AGENTS.md` 约束。
- 本 skill 可由 `Docs/Standards/studio/workflows/start-task.md` 直接路由进入。
- 本 skill 的适用角色为 `validation-release`，必要时与 `unity-implementation` 或 `puzzle-systems` 往返。
- 最终汇报格式优先复用 `Docs/Standards/studio/workflows/validation-report.md`。

## 验证原则

1. **Console 优先**：所有验证结果通过 `Debug.Log` 输出结构化文本，供 Agent 读取和判定
2. **节点结构辅助**：需要运行时验证时，通过临时 GameObject 挂载数据组件输出结构化结果，供 Agent 读取
3. **视觉不自动化**：任何涉及渲染效果、UI 布局、动画表现的验证标注为人类门控，不尝试自动化
4. **交叉验证优先**：用子系统 A 验证子系统 B 比 B 自测可靠性更高
5. **能力优先**：先满足编译检查、测试检查、交叉验证、结果汇报这些目标；具体工具按当前环境选择

## 执行流程

### Gate 0：编译门控

```
1. 运行脚本编译/诊断检查 → 检查所有脚本
2. 如有编译错误 → 修复后重新验证
3. 全部通过 → 进入 Gate 1
```

若环境提供 Unity MCP，推荐调用：`validate_script` / `getDiagnostics`

### Gate 1：单元测试门控

```
1. 运行 EditMode 测试 → 提交测试任务
2. 等待测试结果
3. 读取 Console 或等价日志 → 确认无错误
4. 全部通过 → 进入 Gate 2
5. 有失败 → 分析 Console 输出，修复后重跑
```

若环境提供 Unity MCP，推荐调用：`run_tests` → `get_test_job` → `read_console`

### Gate 2：交叉验证门控

按当前已实现的子系统组合执行：

| 已就绪子系统 | 交叉验证内容 | 测试方法 |
|-------------|-------------|---------|
| Solver + Generator | 生成关卡 → 唯一解 + 难度匹配 | EditMode 批量测试 |
| Solver + HintEngine | 提示链 → 单调推进 → 达到解答 | EditMode 闭环测试 |
| HintEngine + Solver | 提示等级 ≤ PeakLogicLevel | EditMode 断言 |
| Solver + Arranger | 主线序列 → Segment 约束全满足 | EditMode 序列验证 |

### Gate 3：统计门控

通过 Console 或等价日志读取结构化统计指标：

```
read_console(filter_text="[GeneratorValidation]")
read_console(filter_text="[HintValidation]")
read_console(filter_text="[ArrangerValidation]")
```

检查关键指标：
- 生成器成功率 ≥ 30%
- 多样性距离 ≥ 阈值
- 提示覆盖率 == 100%
- 技巧门控违反数 == 0

### 报告输出

验证完成后，Agent 向人类报告结果摘要。优先按 `Docs/Standards/studio/workflows/validation-report.md` 的结构输出；以下示例仍可作为字段参考：

```markdown
## 验证报告

### Gate 0: 编译 ✅
- 0 errors, 0 warnings

### Gate 1: 单元测试 ✅
- 15/15 tests passed

### Gate 2: 交叉验证 ✅
- Solver × Generator: 100/100 关卡唯一解 + 难度匹配
- Solver × HintEngine: 10/10 关卡提示链完整求解

### Gate 3: 统计 ✅
- 生成器成功率: 42% (≥30%)
- 最小多样性距离: 0.35 (≥0.20)
- 提示覆盖率: 100%

### 人类门控（待确认）
- [ ] 难度阈值校准
- [ ] 提示文案可读性
- [ ] 生成关卡视觉抽检
```

## Console 输出规范

为了让 Agent 可靠地解析验证结果，所有验证输出遵循统一格式：

```
[{ModuleName}Validation] key1=value1 key2=value2 {PASS|FAIL}
```

示例：
```
[SolverValidation] level=Test_5x5 solutionCount=1 peakLogic=1 PASS
[GeneratorValidation] batch=100 success=42 rate=0.42 PASS
[HintValidation] level=Test_7x7 steps=14 maxTechnique=L2 solved=true PASS
[ArrangerValidation] segment=0 violations=0 PASS
```

Agent 应一次性读取所有验证结果；若环境提供 Unity MCP，推荐使用 `read_console(filter_text="Validation]")`。

## 运行时验证（临时节点方式）

当需要验证运行时行为时（如 DomainLogic 在 PlayMode 下的表现），采用临时节点输出：

```csharp
// 创建临时验证节点，挂载验证结果
var go = new GameObject("[Validation_Result]");
var result = go.AddComponent<ValidationResultHolder>();
result.TestName = "RuntimeConstraintCheck";
result.Passed = true;
result.Details = "All 6 constraint types detected correctly";
// Agent 定位 [Validation_Result] 节点
// 通过资源读取或等价方式获取组件数据
// 验证完成后 Agent 删除临时节点
```

**注意**：此方式仅用于必须在运行时验证的逻辑。优先使用 EditMode 测试。若环境提供 Unity MCP，推荐使用 `find_gameobjects` 配合资源读取。

## 各阶段速查

| 阶段 | Agent 可验证 | 人类门控 |
|------|-------------|---------|
| 1. 玩法实现 | 约束检测、胜利条件、LevelConfig 验证 | 可游玩性（视觉） |
| 2. Solver | 解正确性、技巧顺序、步骤序列、幂等性 | 难度校准（体感） |
| 3. 生成器 | 唯一解、难度匹配、成功率、多样性 | 美观性（视觉） |
| 4. 提示 | 提示链闭环、最简优先、Phase 切换、结构完整性 | 文案可读性（主观） |
| 5. 编排 | 确定性、规则正确性、技巧门控、多样性 | 体验舒适度（主观） |
