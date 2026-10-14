# Workflow

1. 读取项目规则、交接文档和当前角色配置、Prefab、动画链路。
2. 三条实现通道先对齐映射和接口，再分别实施资源、运行时和 UI 接入。
3. 静态验证配置哈希不变、资源地址和引用完整、状态和攻击事件链路正确。
4. 独立审查并修复问题，生成 `VALIDATION_REPORT.md` 和人工验收步骤。

Project Stage Report：当前已有完整对战、26 类角色、养成、UI 和 Addressables 预加载，为 Production 阶段；本次属于既有系统的显示与动画替换。主要风险是 Spine 与分层 Animator 的调用约定不同、原素材动作缺失和 UI 渲染体系不同。

最终交接：三条实现通道冻结，`/root/review_integration` 独立审查及补充弓兵复审 PASS；最终资源验证和修改前哈希比对 PASS。复盘与标准沉淀复核已记录。按用户明确约束未运行编译或 Unity，实际编译、Console 和战斗/UI 视觉验收交由用户；任务保持待编辑器验证状态。
