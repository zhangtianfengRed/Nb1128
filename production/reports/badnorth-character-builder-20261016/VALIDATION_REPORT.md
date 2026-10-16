# 完整角色组装器交付验证

## 范围与结果

已把头像驱动的创作器改为完整动画角色组装器，删除头像预览和新头像输出；已有文件不删。13原生兵种保留原装造型，English兼容族可选择5种真实头部/衣甲、3档护甲及适用冠饰。实际装备目录含15项：12项PC运行时等级装备（弓/盾/长矛/旗杆各3）与3项维京原生兼容变体。身体内编码的武器随完整兵种动作，不伪造自由换装。

菜单 Tools > Bad North > 角色组装器；旧英雄创作器菜单仍转到新窗口。动作预览、完整Prefab/独立材质/配方保存、旧配方迁移、原浏览器登记已实现。MyHero_Repaired已加入原BadNorthPreview，原MyHero保留作故障对照。

## 错误修复

- 原MyHero查表上下方向错误：使用底左坐标的确定性CPU合成，避免原GPU投影/读回方向风险。
- 仅按_PartTex属性匹配会把阴影也换图：改为精确身体shader识别。
- 头像配色不作用小人：移除头像专用控件，仅保留实际身体/装备染色与当前可见金属部件颜色。
- 静态Prefab附件漏等级变体：核对原LevelMesh/LevelSprite数组并建立实际资源索引。
- 修正长矛预览朝向、保存默认姿态及失败后重建；独立样例归零根位置并采默认Idle。

## 已执行证据

- 主线程执行 production/scripts/badnorth-verify-character-builder.py：PASS_OFFLINE，41用户文件原样、15装备/12等级资源、4完整Idle帧非空、Preview单次登记。
- 独立reviewer_acceptance：19clips/65paths、持久资源引用、临时标记、body/shadow材质绑定及用户保护PASS。
- 独立15组合reference与实现Python fixture对照：alpha完全一致，RGB最多1/255舍入差；没有倒置。此项不是执行C#窗口。
- 原PC动态等级引用逐source/target GUID/path/sourceLevel核对PASS；原Characters/Models/RebuiltSprites5096受检文件SHA保持。
- 主线程目视repaired-full-idle.png，4帧身体、剑和盾均可见。图为实际保存资源的离线近似重建，非Unity截图。
- 原PartTex36个Renderer均Sprites/Default，无新增RGBmask证据；蓝色来自源基础素材，不杜撰肤色变换。原BlurAlphaBlit完整效果未恢复，不宣称原游戏渲染逐像素复刻。

## 门控

- Gate 0 编译：NOT RUN，遵守既有不启动Unity/不编译约束。
- Gate 1 Unity EditMode测试：NOT RUN。
- Gate 2 离线交叉验证：PASS（范围如上）。
- Gate 3 运行时统计：NOT RUN，本任务不涉及谜题生成统计。
- 人工门禁：Unity导入、组装窗口交互、保存/重载、动画播放、真实战斗渲染仍待检查。不得将静态审查当作运行验证。

## 交付与风险

独立实现owner hero_editor，reviewer review_restore。详见REVIEW.md、IMPLEMENTATION-VALIDATION.md及GeneratedHeroes/README.md。工具不自动分配本项目玩法数值/技能。已有MyHero不覆盖；使用新MyHero_Repaired或从旧Recipe载入后另存。

未提交/推送本轮改动。报告baseline本地副本已忽略。复盘production/retros/badnorth-character-builder-20261016.md；已更新项目asset-resource-standard的Composed Character Assets规则。
