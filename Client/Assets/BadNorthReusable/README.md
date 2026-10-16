# Bad North PC 角色资源

本目录现以 PC Steam 2018.3/2018.4 导出为原始资源来源；当前 Unity 项目的透明队列、伤害染色和玩法适配保留；本轮为PC视觉曲线增加轻量瞄准参数适配，并补船UI效果。原始完整导出在 `D:/BadNorth_PC_Extract/raw-export`，无须把它加入 Unity。

- `Characters`：13 个 PC 兵种及项目自制 Priest；每个 PC 角色包含源外观 Prefab、独立 Animations、可逐动作播放的 Preview controller。源 controller 引用的63种不同角色动作全部保留，13角色共203动作条目。
- `Ships`：4船，每船6动作，包含原两种材质UI曲线；UI绑定提升至根Animator的独立层，避免子Animator覆盖。portable Longship shader已实际消费_Offset（轻微抬升）、_Highlight（选择色）、_Highlight1（白色高亮）；原编译shader无法从Dummy导出恢复，这些效果为有据参数范围内的可移植近似，不保证像素等价。
- `CharacterParts`、`Characters/MonoHero`：真实静态组合工作台/模板，不冒称原有动画角色。原脚本组件数据保存在各目录 `Source/PCAssemblyMetadata.json`，层级与兄弟顺序保留。
- `GeneratedHeroes`：角色组装器保存的完整动画角色；生成的 `_Animated.prefab` 加入现有浏览场景。旧头像文件保留，新工具不生成头像。菜单 `Tools → Bad North → 角色组装器`，用法和支持范围见该目录 README。
- `Shared/RebuiltSprites`：1043个PC原精灵，保原画布/pivot/PPU/透明下编码RGB；Windows大小写重名使用源identity后缀，不合并不同Sprite。
- `PCCharacterCatalog.json`、`PCAssemblyCatalog.json`、`PCImportSourceManifest.json`：可用角色动作、组合模板及来源映射。

在 Unity 中使用 `Tools > Bad North > Prepare and Open Preview` 浏览；Priest首项，之后原角色/船和生成英雄。`Refresh Preview Catalog` 不打开场景或启动Play；创作器保存后调用同一API。场景已打开时更新内存列表并标记需保存，保留用户其余未保存编辑；场景未打开时持久更新其数组。

原始 `SpriteAnimator.sprite` 已转换为 SpriteRenderer.m_Sprite。旧Head哈希解析为 `BodyAnim/BodySprite/Head`；原角色实际没有该节点，仅剔除此绑定（以及其他不存在的可选挂点），不再丢弃整动作。详见报告 `recipient-binding-exclusions.json`。完整原轨道保存在raw导出；Shared canonical clip转换SpriteAnimator与可识别视觉字段，播放使用各角色适配后的clips。

Priest源21节点/7动作及6战斗包装在PC迁移中逐字节保护；用户手调后不要运行覆盖式Priest生成器，具体手调路径见其目录README。所有兵种数值/技能、原战斗包装玩法节点/GUID不变。

## 重建与验证

Python：`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`。核心PC导入脚本使用Python标准库；Priest验证还需该解释器自带Pillow/NumPy。

显式迁移步骤（会覆盖PC导入生成物，不用于保护手调的生成英雄或Priest）：

1. `production/scripts/badnorth-pc-migrate.py --write-source`
2. 同脚本 `--write-assemblies`、`--write-environment`
3. `production/scripts/badnorth-pc-adapt.py`
4. `production/scripts/badnorth-integrate-prefabs.py --write`
5. `production/scripts/badnorth-pc-finalize.py`

只读验证：`badnorth-pc-verify.py`、`badnorth-integrate-prefabs.py`、`badnorth-verify-priest.py`、`badnorth-align-material-queues.py`。PC材质迁移不回写/伪造历史13材质队列维修基线。

本次未启动Unity或编译客户端；静态引用/曲线检查不是Unity运行验收。原PC程序化玩法脚本、UI字体材料和原游戏渲染管线不随角色可移植资源导入；未适用原件仍完整保存在raw导出。

## 原脚本曲线处置

37个角色/船脚本float绑定中，9个Archery.aimInterpolator已保原时序/值/切线并映射到BadNorthPcVisualMotion；Preview和Battle各自唯一瞄准写入处消费原插值，避免第二LateUpdate竞争。显式播放原默认权重0的层时临时启用该层，下次播放恢复源权重。

9个parry标志属于原Shield.ModifyAttack格挡伤害/音效，保持本项目战斗规则而排除。15个攻击/Clash标志在原二进制里脚本引用即为null，没有可恢复目标。另4个船Land消费条目中的DDA0FD2C原字段虽指向Longship，但无法在真实源类中解析，作为未知遗留channel未恢复，不能声称它已证明无视觉影响。所有这些原曲线逐条完整保存在raw及报告custom-binding-policy.json中；不删除整个动作。71种不同可识别兵船clip在17个Prefab内形成227动作入口。

本次运行文件有界修改仅为新增PC视觉参数组件、原两个bow瞄准消费者及显式动作层启用；原技能/伤害时机不变。未知原channel及原游戏完整渲染/AI仍是明确边界。
