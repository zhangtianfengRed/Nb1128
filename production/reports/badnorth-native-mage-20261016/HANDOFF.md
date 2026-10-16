# 原生 PC 法师纠正交接

当前 `Curated_1006_Mage` 已完全改用 English Spear 的 PC 原生身体、部件组合及动画，保留同一输出 GUID 与根 fileID 1001。原 Priest 1005 和其他旧角色保持原样。旧 Mage 分拆贴片/专属动画文件只作历史保留，当前 Source 与输出均不引用。

外观采用用户认可的灰蓝、暖白两主色：PC Beanie 布帽与手套为暖白，主体灰蓝；独立短木杖和小石体有真实三维厚度。原生布帽没有额外新增面部。攻击为原长兵前伸动作，不再使用 Priest Cast，也不改变技能数值。

打开 `Tools / Bad North / 角色组装器`，载入 `GeneratedHeroes/Curated_1006_Mage/Recipe.json`。配方实际兵种索引为 3（English Spear），squadLevel 1、普通分支、Beanie；第 14 个 PC 法师入口是同一 PC 家族的定制来源别名。自制装备锁定在 Source 的真实握持链，配色仍可通过分区面板修改后另存。

只读验证：`python production/scripts/badnorth-native-mage-verify.py`。实际参数重新合成 Parts 完全一致；27 条色块 key 均可重建；再次应用配方与保存 Float Lookup 的最大误差小于 1e-6。木杆和石体均有三轴厚度。

预览：`first-look.png` 和 `eight-directions.png`。后者采用运行时代码相同的近竖直 up-vector 规则，展示上下左右等八方向厚度；属于离线几何/颜色近似，不是 Unity 截图，不包含完整深度和导数抗锯齿。

`badnorth-native-mage.py` 默认 dry run。显式 `--write` 仅在基线存在且 NativePC 目录尚不存在时允许一次纠正；现有作品不会被再次覆盖。修改前 48 文件基线与快照位于 baseline.json、before-mage.zip。

本轮独立接入线程另负责雅典娜与关羽短武器以及 18 个 wrapper。此文档不以旧首批 14 条配方计数描述当前法师，法师现在有独立的 27 条分区。

未启动 Unity、未编译、未提交 Git。
