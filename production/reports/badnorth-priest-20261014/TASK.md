# 新牧师角色资源与动作

日期：2026-10-14。用户已认可 `production/art/badnorth-priest/priest-v1.png` 的造型，并要求制作对应动作、适配材质，将资源按 BadNorthReusable 目录规则存放。

## 目标

把认可的牧师造型制作成可由现有 Animator 驱动的部件角色，补齐待机、移动、施法攻击、实际治疗、受击和死亡动作，接入角色 ID 1005 三档红蓝双方的原加载地址。保留 26 类兵种、原治疗技能 300001、CD、攻击/血量等全部配置及存档语义。

## 资源与约定

- 新资源位于 `Client/Assets/BadNorthReusable/Characters/Priest/`，按 Prefabs、Animations、Texture2D、Material、Source 分类。
- 认可造型和拆件图由内置 image_gen 生成；拆件图为普通 RGBA，不冒充原版编码部件图或恢复的原游戏动画。
- 使用 SpriteRenderer 部件与真实 Transform 动画复用现有 BadNorthCharacter / BadNorthBattleAnimator 和 UI 展示链路，材质遵守已修复的透明队列、Renderer 级动态贴图与实例换色规则。
- Cast 长度 0.8 秒、出手在 0.5 秒；真正治疗成功时由原有业务通知切入 0.3 秒 Heal 视觉。单次原有攻击回调，不增加额外治疗、伤害或投射物。
- 不改其他角色造型，不改变技能和数值，不主动启动 Unity 或编译客户端。用户编辑器完成导入、编译和视觉验收。

## 分工

- `/root`：协调、图像生成与目视检查、目标/验证/交接记录。
- `/root/implement_assets`：拆件导入设置、部件 Prefab、真实动作/控制器、六个原牧师包装 Prefab、映射/清单迁移与编辑器准备工具兼容。
- `/root/implement_battle`：Priest 原生动作路由、真正治疗后的视觉通知、UI 映射入口。
- `/root/review_integration`：独立审查材质/切片/动作路径、一次性攻击回调、原技能链路和资源准备工具保留自定义资产。

## 最小验证与风险

2026-10-14 预览场景补充：用户要求将牧师直接加入 `BadNorthPreview.unity` 以检查动作。最小范围为预览器角色列表首位新增 Priest，默认进入即可看到牧师，保留原 17 项顺序。复用已有动作按钮列表，不改战斗或技能；资产实现通道负责场景，独立复审通道核对 Prefab GUID/root fileID、18 项唯一性、七动作入口及场景改动范围。仍不启动 Unity 或编译。

保存六个原牧师包装节点及 GUID 基线。验证 90 替换 / 66 保留 / 156 GUID，原 23 份 Ref JSON 不变，所有 Sprite/动作/材质引用闭环，角色名与 Animator 状态路径匹配。检查普通 RGBA 与 Shader 解码约定、部件拼接和左右朝向、脚步/手臂动作、施法时点、治疗条件与 CD 未改变、池化取消、材质队列/子排序、UI 和 Prepare 菜单兼容。

静态检查不能证明编译或视觉完美。角色比例、关节接缝、施法姿态、治疗提示、死亡和实际战场/UI 显示均保留用户人工门禁。
