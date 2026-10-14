# 角色显示为空回归修复

日期：2026-10-14。用户实际反馈：替换后，战斗和相关 UI 的角色均为空。用户补充怀疑原有角色均为 Spine 导致入口不兼容。

目标：修复新素材在战场及 UI 中不显示的问题，继续保留 26 类角色技能/数值、映射范围和统一配色；不以恢复旧素材代替接入修复。

范围：共用 BattleUnitTint / SpriteRenderer 贴图绑定，核对旧 Spine 入口到 BadNorth Animator/UI 展示的路由。用户不编译客户端的约束继续有效，本轮不启动 Unity、不主动编译。

实施：`/root/implement_battle` 负责共用渲染修复；`/root/implement_ui` 核对 UI/Spine 入口；`/root/review_integration` 独立诊断与复审；`/root` 负责整合、静态检查、验证记录。

风险：SpriteRenderer 自动逐帧纹理与用户属性块的优先级、热重载残留的旧材质槽覆盖、Spine 多材质页保持兼容、UI 相机取样时机。静态引用检查不能证明实际像素可见，修复后仍需用户编辑器重新验证。
