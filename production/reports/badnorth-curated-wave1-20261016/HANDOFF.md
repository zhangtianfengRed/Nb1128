# 首批五角色交接

入口：Unity `Tools / Bad North / 角色组装器`，载入对应 `GeneratedHeroes/Curated_*/Recipe.json`。每个配方保留独立 `Source/Base.prefab`，可重新预览动作、调分区颜色并另存；源角色不会被覆盖。已加入原 BadNorthPreview 浏览列表。

- `Curated_1006_Mage`：灰靛蓝法师与独立晶石杖；动作保留 Priest 前缀以兼容游戏适配器，列表不提供 Heal。原牧师资源完全保留。私有死亡动画使新杖一起淡出。
- `Curated_1011_Athena`：尖盔与精英细矛，灰白冷钢。
- `Curated_1012_GuanYu`：宽檐盔、灰橄榄衣甲与新偃月刃；真实长兵握点，当前使用刺击动作。
- `Curated_1013_Caesar`：方盔与精英盾，暗酒红；身体与盾面均有独立分区配方。
- `Curated_1015_Charlie`：宽重甲与原生武器，灰褐炭色；跳跃位移仍由游戏技能负责。

新杖、新刀由简单独立网格部件构成；在 Source 中可调整部件位置/材质，保存新作品前需重新载入配方。颜色面板可对白、原色、单个色块操作。修改源部件后旧分区 key 可能失配，工具会提示；重新挑选颜色并另存新配方。

实现修改限于 Creator 的授权 Source 入口、精确源目录保护与新 catalog、五个新作品、Preview 登记。集成由另一 lane 负责对应战斗/UI wrapper，不改变数值或技能。

验证命令：
`python production/scripts/badnorth-curated-recipe-verify.py`（只读 body key/像素与 Mage 动作列表）
独立 Mage alpha 检查：`python production/reports/badnorth-curated-wave1-20261016/reviewer_mage_alpha.py`

`badnorth-curated-wave1.py` 默认只列 dry run；`--write` 仅当五个目标目录全部不存在时允许创建，不能覆盖现有作品。不要以重生成方式修改用户作品。

`contactsheet-first.png` 为五新角色与三原 PC 角色同倍率离线近似图；`motion-reference-contactsheet.png` 是真实动画采样后的离线姿态图。未启动 Unity、未编译、未进行游戏运行验收。PC 阴影/导数抗锯齿与实际游戏灯光在离线预览中不完全复现。
