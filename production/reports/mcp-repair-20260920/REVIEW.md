# 独立代码审查（等待实现与验证）

- Reviewer：`/root/inspection_performance_audit`，independent review；不是实现方自审。
- 范围：repair_runtime（U01/U02/U07/U05）及repair_content（U03/U04/U06/S01/S02）；S03明确不改。
- 当前结论：**PENDING，不能交付为PASS**。尚未收到完整真实改动与当前轮编译/测试/控制台证据。
- 修复前性能/稳定性候选见同目录PERFORMANCE_REVIEW.md，不当作已修复问题。
- 最终检查要求：真实diff与源文件、资源绑定/配置来源一致性、生命周期与异步清理、范围无漂移、针对性测试与集成证据、缺失测试和真机风险。

## 首轮独立审查：需整改/补证，不予PASS

证据：`20260920-115616-426-targeted-results.json`实际完成12项、6项失败。不能用progress.total=185当作已执行185项，也不能用当前Console error=0覆盖测试失败。

1. **P2 验证缺陷：分配计数器没有通过正对照。** `AffixDamageDiagnosticTests.DisabledTraceAllocatesNoManagedBytesInIsolatedHotpath`两例均在`oldBuilderFloor > disabledBytes`失败，双方为0。API存在不证明计数可靠。应以明确保留的分配对象验证计数器有效性；无法观测时Ignore并写明未测，不把0计数当零分配实证。生产Affix改动静态可确认移除了日志关闭路径的builder，但没有量化验收。
2. **P2 验证缺陷：数值等价断言的期望表达式舍入路径不一致。** 同文件LoggingSwitch两例期望/实际差约1.5e-5。期望用单表达式`100*(1+expectedAdd)*.8`，生产连续两次写回float；Mono中间精度可导致1ULP差。建议基线按生产步骤计算，开/关结果精确互比，公式期望使用窄容差，Random.state仍精确检查。当前失败不能直接证明伤害回归，也不能删去数值/随机验证。
3. **待重跑：runtime两失败为EditMode生命周期假设问题的候选。** 当前源码已显式调用OnDisable以补充普通MonoBehaviour在EditMode不自动回调；必须对更新后的文件重编译/重跑，不能将第一次失败结果抹去。该测试只检验hook，不等于PlayMode隐藏/销毁实际链路已通过。

### 已读真实变更的初步结论

- AffixMgr对基线`performance-baseline/AffixMgr.cs.before`的真实diff仅添加局部captureTrace及11处Append/最终格式化门控；未改变Random.Range位置、次数、数值累计及伤害乘法。未发现生产数值语义漂移。测试尚未有效闭环，S03/S04不在此diff内。
- ResMgr当前代码为size失败与0字节分离、60秒单操作超时、owner/generation、finally清理。等待点之后检查代数，取消先推进代数并释放句柄，旧finally不释放新代数的handle，方向正确。仍需完成pending handle取消→重启→旧迭代器恢复、超时、owner隔离的真实测试；目前反射设置state的Cancel测试不足以证明这些交错路径。
- RoundSkillOptionItem每次RefreshIcon及OnDisable/Destroy递增token，异步Sprite与Prefab使用IsCurrentIconLoad；可见SkeletonAnimation先播放idle，未强开旧inactive Animator，fallback检查active/initialized。需迟到完成与眼睛隐藏/复开集成证据；当前token测试不是实际异步乱序完成测试。
- MainRewardEffectView真实diff提供owner CleanupEffects重入保护、目标链接、专属ID Kill及引用字典清空；BaseHome的Punch与DelayedCall分别绑定目标/owner。静态未发现新增共享资源释放或全局Kill。需运行时目标先销毁、owner先隐藏、飞行OnKill回调重入的覆盖，现有单个Punch hook测试未全覆盖。
- runtime源码仍在被owner编辑，此审查是快照，不是最终文件冻结审查。内容通道尚未完整审阅；U02真实资源定位与修复仍须补证，不允许只靠忽略日志过门禁。

最终状态仍PENDING/首轮未通过；待实现owner整改测试与主代理统一验证后复审。未改游戏文件、未操作Unity/MCP。

## 冻结实现复审（2026-09-20，覆盖前文阶段结论）

**结论：限定本轮实际改动的独立代码审查PASS，未发现新增P0—P3代码/资源阻断项；不等于所有巡检问题已根治或真机发布通过。** U02根因未定位、S04未实施、分配量NOT MEASURED及下述人工门禁必须保留在交付报告。

### 证据与首轮发现关闭

- 已读取`20260920-120403-420-frozen-results.json`：job `abc7537f9bc043008babca8934a2bab6`，68项实际结果，66 Passed / 0 Failed / 2 Skipped:Ignored；不是68全通过，也不是progress.total=198项已运行。runtime11、content8、Affix4项及既有相关43项通过。两个Ignored均为分配计数正对照仍返回0，明确NOT MEASURED。
- `20260920-120352-390-frozen-errors.json`返回0错误；主代理提供冻结assembly时间12:03:30。较早失败/旧assembly记录保留为历史，不用于当前成功计数。
- 原分配假零风险已通过2000个保留builder正对照与明确Ignore解除；不再声称实测零分配。源码关闭日志移除builder是静态事实，量化收益未测。
- 数值测试现在按两次字段写回建立期望，窄容差比较数学期望，同时开/关结果精确相等、Random.state精确相等；两种英雄条件已通过，首轮浮点期望不一致已解除。
- runtime hook测试显式调用EditMode生命周期，另有真实pending size operation、两个owner及旧迭代器恢复交错测试通过；不是只反射设置state后宣称网络取消通过。

### 独立源码与资源核对

- ResMgr保持预热缓存、区分查询失败/0大小、代数隔离旧协程finally及取消owner，未发现双释放新任务handle路径；Loading传owner并在禁用时停止协程/取消自身预下载。新测试使用独立ResourceManager并Dispose，不推进live manager。
- 三选一token覆盖全部换数据/禁用/销毁路径；异步Sprite/Prefab都校验当前代数，激活Spine优先且旧Animator保持隐藏。测试使用当前Blue_Spear01资源验证idle及UnscaledTime，未强行打开旧模型。
- 奖励Punch按专属ID清理、目标KillOnDisable及owner CleanupEffects重入保护，关闭后不让OnKill再创建Punch；BaseHome延迟回调绑定owner。未加入全局KillAll或共享资源释放。
- Affix真实基线diff只有诊断门控，数值、随机位置与调用次数未移动。S03/S04代码无改动。
- 独立逐字段对照JSON：Affix仅30025.effectPara1 200→100、40030.effectPara1 1000→100；Guide仅100050.des改“战士们，开始战斗吧”。S03记录未变。Sound仅新增id1/10005，0在GetRefById入口静音，正数失配仍警告。
- Audio组仅新增两个对应GUID/地址及audio_all/cdn_all标签，MP3 meta均forceToMono、已有导入策略，无新平行加载器；两条配置volume0.3、superposition=false，运行资源导入测试通过。
- 侧边栏Prefab只追加经核对Title 6原版Sprite引用；既有Nao分支保留，默认覆盖节点复用且Image不拦截raycast。content8测试包含原Sprite路径及重开不重复节点。视觉/听感不由代码测试代替。
- 源表ZIP定点修改/非目标单元格保护取自实现通道`content-static-verification.json`17项检查证据；审查者没有独立重跑表格导出。原Affix源表179行与运行表239行漂移已经明确，不允许本轮整表重导出覆盖其它内容。

### 保留风险、未覆盖及交付要求

1. U02 v2扫描`addressable-missing-scripts.txt`记录roots530/dependencies1740，无候选；`20260920-120454-658-startup-console.json`自然启动仅一条友盟重复初始化保护。本次未复现不等于找到或修复MissingScript根因。没有删除未知组件、屏蔽错误或伪称根治。
2. 60秒超时分支、pending下载阶段取消（已有pending size交错测试）、真实弱网/宿主销毁仍缺目标渠道验证；不把隔离编辑器测试扩大为网络真机通过。
3. 真实三选一快速隐藏/复开、旧回调迟到、奖励目标先销毁与飞行动画回调重入、U05原始具体复现路径仍需主代理PlayMode及人工体验门禁。
4. 两音频虽导入引用通过，听感/响度及手机播放仍人工门禁；新增Audio Addressables需正常内容构建发布，本轮未构建/上传，不可仅更新代码上线。
5. S04保留原问题：上限后撤销偏差未修；S03按用户明确要求未改。无GC分配字节、P95/P99、手机FPS或内存收益结论，也没有已修复Editor句柄泄漏的证据。

审查快照SHA256：ResMgr=`48E041A69D9B4E52962B50880ECF20600691E05AD396724B7F3E0369631EAC7C`；RoundSkillOptionItem=`D6891A1FEC5113ED152E0774035293FAC4A2D814AE3032168416C739094E3F62`；MainRewardEffectView=`20511C9B652DC77EBFD5A18B4C3FC09FDAE6291400AE134BEAD5C6CCAE4464C5`；AffixMgr=`981D20798412097FAF95C6B62798E2F419747284C669B149C54CEEF81EF2CFAA`。后续改动须复审。本通道仅更新报告，保持与实现及Unity操作通道独立。
