# 补齐已确认的运行时外观变体

用户授权：补上一轮source audit中明确缺少的英雄/普通兵外观分支、等级与巨人体型、Berserker8随机盾、英雄旗面，以及统一比例对照预览。头像不要；现有作品不覆盖。以实际PC源序列化与脚本为依据，不把13个基础Prefab或15装备声称为全部外观。

Stage: Production / Modify Existing System。hero_editor负责组装器、配方、英雄/士兵层、体型与随机盾接入、编辑器固定倍率；implement_assets负责旗面helper/目录/必要运行时动画与旧Preview比例；review_restore独立审核；root协调证据和验收。双方通过独立helper协作，hero_editor独占旧编辑器文件。

来源：production/reports/badnorth-variant-audit-20261016/INDEPENDENT_SOURCE_REVIEW.md。Giant实际序列化倍率1.2/1.225/1.245/1.255，不用类默认值替代；英雄层/士兵层按MonoHero.MakeHero分流；盾牌8项按RandomMesh原数组；旗面独立于旗杆等级。

最小验证：每选项有真实来源及适用对象；英雄/士兵输出有正确层差异；比例应用和旗杆补偿可算、固定镜头有真实大小差异；8盾映射不被clip覆盖；旗面持久化/生命周期和可动画预览；recipe保存/载入及旧配方兼容；原Preview登记；protected-before.json所有旧作品/原角色/材质等不变。独立review required。

约束：不启动Unity或编译，不自动提交推送。离线检查、截图近似与Unity实际执行门禁必须区分。临时数据D盘。不要导入原游戏AI/玩法技能，体型/外观不自动改本项目数值。
