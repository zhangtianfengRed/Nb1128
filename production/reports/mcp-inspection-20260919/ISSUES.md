# 最终问题索引（完整结论见VALIDATION_REPORT.md）

## U01 / P2 / 已复现：启动期间资源缓存空引用

- 步骤：Loading 场景进入 PlayMode，等待加载 Main 和首战。
- 实际：NullReferenceException，ResMgr.GetAssetCache:301 → UIGrayGroup.EnsureGreyMaterial:91 → OnValidateDelayed:76。
- 预期：编辑器异步 OnValidate 与启动初始化交错时仍可安全加载置灰材质。
- 证据：20260919-181245-032-startup-errors-stack.json、20260919-181155-436-startup-log.json。
- 源码线索：assetDic.ContainsKey 未检查 assetDic 初始化，调用方只检查 ResMgr.Instance。此为静态推断，尚未调试变量确认。
- 影响：错误明确发生；当前启动仍能进入战斗，未证明发布包受影响。

## U02 / P2 / 已复现：Addressables 启动出现两个 Missing Script

- 步骤：Loading 场景进入 PlayMode。
- 实际：The referenced script (Unknown) on this Behaviour is missing! 两条；调用栈来自 ResMgr.StartCdnPredownloadLabelOnce:97 → Addressables.GetDownloadSizeAsync。
- 预期：Addressables 设置及其依赖脚本完整，预下载无 Missing Script。
- 证据：20260919-181245-032-startup-errors-stack.json。
- 影响：当前仍可进入战斗；确切缺失对象待进一步定位。

## U03 / P3 / 文案候选：新手提示保留鹅主题称谓

- 步骤：当前版本启动首次战斗，到开始战斗提示。
- 实际：提示“鹅军们，开始战斗吧”，画面为三国士兵。
- 预期：提示称谓符合本版本主题；最终由产品确认。
- 证据：1812-tutorial-goose-text.png。

## T01 / 测试阻塞：PlayMode 空测试集

- 步骤：MCP run_tests(mode=PlayMode)，获取任务607d982087a24c21a942b346c22895db。
- 实际：任务显示succeeded/Passed，但summary.total=0，唯一结果为numberBattle根节点。
- 预期：存在可执行PlayMode用例；零用例不得算通过。
- 证据：20260919-181059-662-playmode-result.json。

## T02 / 工具阻塞：渲染统计资源与编辑器插件版本不兼容

- 步骤：读取服务声明的mcpforunity://rendering/stats。
- 实际：Unknown or unsupported command type: get_rendering_stats。
- 预期：服务和插件支持同一命令。
- 证据：20260919-181155-468-runtime-stats.json。
- 后续：用Stats面板与进程数据替代，不重复触发同一工具错误；不升级插件或修改工程。

## U04 / P2 / 已复现：交互和战斗音效配置缺失

- 步骤：正常首战，随后返回主界面打开设置等按钮。
- 实际：SoundRef id=10005（死亡）、0（战斗）、1（MyButton点击）查找失败警告；对应播放请求缺少配置。
- 预期：有效音效ID能找到配置；若0代表不播放则不应当按缺失配置报警。
- 证据：20260919-182314-060-round4-console.json；tb_sound_ref.json中无对应ID。
- 边界：已验证日志及代码路径，未做听音确认，不断言所有声音均失效。

## U05 / P3 / 已观察、待稳定复现：Tween访问已销毁UI

- 路径：首战失败结算→确定返回主界面→浏览弹窗。
- 实际：DOTween警告RectTransform has been destroyed，栈在DOPunchScale回调。
- 预期：UI销毁时停止其Tween，不访问已销毁对象。
- 证据：20260919-182314-060-round4-console.json。
- 边界：当前会话确有警告，尚未定位具体UI和单步触发动作，不宣称导致卡死。

## U06 / P3 / 文案候选：侧边栏游戏名称不一致

- 步骤：主界面打开侧边栏说明。
- 实际：步骤文字称“主公来对战”，配图显示“同境界最强”。
- 预期：操作指引使用当前渠道实际游戏名称。
- 证据：1818-sidebar-branding.png、1821-sidebar-unavailable.png；需产品确认正式名称。

## T03 / 渠道阻塞：Editor侧边栏不可用

- 步骤：打开侧边栏说明→打开侧边栏。
- 实际：提示失败，日志-1“宿主不支持或checkScene未通过”。
- 预期：真机支持宿主下能跳转；Editor模拟不能替代此验证。
- 证据：1821-sidebar-unavailable.png及round4-console.json。无需因此修改游戏或SDK。

## U07 / P2 / 已复现：三选一角色预览Animator状态异常

- 步骤：正常进入战斗，首次出现选择技能（召唤剑士/盾兵/弓兵）。
- 实际：三条Animator is not playing an AnimatorController错误；RoundSkillOptionItem.TryPlayIdleAnim:317 → LoadIconPrefabAsync:267。卡片可显示并可点击选择，未导致卡死。
- 预期：三张角色预览正常播放待机，无Animator错误。
- 证据：20260919-182801-201-round6-console.json、1828-three-choice.png。
- 源码线索：包括inactive节点查找Animator后直接HasState；是否未激活/未初始化为推断，未现场读取Animator变量。

## 待复现历史记录

- 无PlayerId导致结算统计跳过（Editor模拟环境下需分开判断）。
- DOTween容量从200/125自动增长为500/125，尚无性能采样证明卡顿。
