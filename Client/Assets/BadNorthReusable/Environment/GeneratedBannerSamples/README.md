# 可移植旗面样例

Rook / Twin / Triple / Trident / Arrow来自PC Banners2的五个真实组合。Rook_Giant另使用原Giant特性的infoSprite纹章，并已装入新Variants_Hero_Standard_Giant示例。

每目录含完整可持久化Prefab、26顶点12段Mesh、材质和线性mask纹理。Flag.png是R/G编码mask，不是最终美术颜色；运行BannerRGBA shader后显示白布、所选色区域与对比纹章，透明轮廓来自真实基础旗形。未还原原编译Flag shader或岛风物理，也不提供无法可靠还原的traitInverter。

创作器调用BadNorthBannerComposer.Apply，源尺寸与纹章选择见Editor/BannerCatalog.json。仅原English_Standard持旗层级支持；旗面挂原FlagTop，Giant补偿属于其Billboard祖先。

BadNorthBannerWave.Sample(time)更新私有网格副本。保存Prefab前调用PrepareForSave恢复持久baseMesh，避免保存临时副本；普通运行OnDisable也会恢复。编辑窗口已经接入这两个接口。

旧Bad North Preview的“固定倍率与世界标尺”可对比角色身高，关闭后保留自动取景。离线QA和只读检查位于production/reports/badnorth-variants-20261016，未启动Unity或编译。

离线样例写脚本会覆盖本样例文件。手动调整/保存自己的角色后不要重跑生成器覆盖作品。
