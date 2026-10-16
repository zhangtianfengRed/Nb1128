# Independent runtime-appearance source audit — 2026-10-16

结论：当前 13 原生角色 / 5 头盔族 / 15 装备选项不是 PC 原作全部运行时外观。已提取源资源不等于已将运行时选择、英雄生成、体型与旗面生成接入组装器。本次仅源调查，没有修改 Client、启动 Unity、编译或提交。

## 截图可支持的解释

截图中的长盔/高盔不能直接命名为某个未提取头盔；PartTex_Spriteshop 确有 Pointy、Kettle、Square、Beanie、Round 五个 Helmet Swap 家族，每个家族包含不同等级及 Hero/HasCrown/Guilded 子层。英雄与普通兵的层级筛选不同，因此同一家族也不止三个普通兵等级的显示结果。当前可选 crown 不等于完整英雄生成模式。

截图中的高个不能单凭图像确认 Giant。原 Agent.SetLevel 对 EnglishSquad 使用 scale = 1 + (squad.level + squadTemplate.level - 2) * .06；HeroTraitGiant 又对英雄直接设定 agentScale[squadLevel]。真实 Hero_Trait_Giant.asset 序列化值为 **1.2 / 1.225 / 1.245 / 1.255**（覆盖 C# 默认的 1.175 / 1.2 / 1.225 / 1.25）。FlagPole 另按 oldScale/newScale 反向补偿，不能只无差别缩放整棵 Prefab 当作原始 Giant 外观。当前工具没有这些角色体型来源选项。

前方大蓝白矩形可能是旗面，也可能是盾，不能据截图断言为某种盾。旗面有明确独立生成链：MonoHero.bannerSpriteGen → IHeroGraphics.flag → Standard.Setup → FlagMesh.SetHero。FlagMesh 在 Awake 创建 12 段、26 顶点的网格及镜像子渲染器；SetHero 使用生成旗图、hero.color、sprite bounds/border；FlagPhysics 节点驱动其网格。FlagPole 则控制持杆摆动。当前三种旗杆 LevelSprite 只代表杆，不包含这些旗面变体或物理效果。

## 已确认缺项

1. **英雄 vs 普通兵的实际合成分支**：MonoHero.MakeHero 删除 minion 侧 Hero 标记子树；hero 侧删除 maxLevel == 0 子树，并对其余 HeroLevelDependent 执行 minLevel--。Standard.Setup 实际绑定 agentSpriteHero；minion prefab 绑定 agentSpriteMinion。原截图可能来自英雄分支，不能以普通兵层组合覆盖性代替。
2. **英雄旗面**：原 Banners2_Spriteshop.prefab 有 Banner2 #Rook / #Twin / #Triple / #Trident / #Arrow 等组；MonoHero 还使用 traitSpriteBanner、IconSlot2、裁切和 border。当前工具没有完整旗面生成选择。
3. **等级及 Giant 体型**：数值及旗杆反向补偿如上；与头像 srcHead 的 1.15 缩放不是同一链，后者不能用于战斗角色缩放依据。
4. **Berserker 随机盾**：Viking_Berserker.prefab 的 RandomMesh 组件原数组包含 Weapons_VikingShield_2/3/4/6/7/8/9/10；RandomMesh.Setup 随机赋给 MeshFilter.sharedMesh。这 8 件均已导入 Shared/Models，但当前工具的固定原生选择未暴露完整随机变体。逐件源/目标 GUID 见 random-mesh-evidence.json。此项是确定的完整性缺口，不能据此把截图英军盾认作 Viking 盾。

## 可复核源码

原始根：D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets

- Scripts/Assembly-CSharp/Voxels/TowerDefense/Agent.cs：SetLevel、scale setter。
- Scripts/Assembly-CSharp/Voxels/TowerDefense/HeroTraitGiant.cs：ModifyHeroAgent。
- Resources/heroupgradedefinitions/Hero_Trait_Giant.asset：agentScale。
- Scripts/Assembly-CSharp/Voxels/TowerDefense/HeroGeneration/MonoHero.cs：232–254 输出；325–335 minion；488–508 hero/minion 分流；578–640 banner 构成与边界。
- Scripts/Assembly-CSharp/Voxels/TowerDefense/Standard.cs：Setup。
- Scripts/Assembly-CSharp/Voxels/TowerDefense/Flag/FlagMesh.cs、FlagPole.cs。
- GameObject/PartTex_Spriteshop.prefab、Banners2_Spriteshop.prefab。
- Scripts/Assembly-CSharp/Voxels/TowerDefense/RandomMesh.cs；GameObject/Viking_Berserker.prefab：组件 114672306508523268。

此报告证明当前工具的视觉范围仍有缺项，不声称已穷举原游戏全部组合，也不声称从截图恢复了确切配方。若后续补全，应先建 runtime selector / hero-minion / scale / banner 来源清单，再按兼容角色接入，保留源动画及挂点限制；不需要导入原游戏 AI 来支持这些视觉结果。

## 预览对身高的影响

另外核实 BadNorthHeroCreator.cs:224 按 frame.extents 自动设置相机 orthographicSize；BadNorthPreview.cs:26 按 bounds.size.y * .9 自动取景。单独查看不同尺寸角色时，相机缩放可能抵消屏幕上的身高差。当前没有固定世界标尺或同倍率并排比较，因此不能靠各自充满预览框的图像判断角色等高。这是显示测量限制，与缺少体型生成选项是两个独立问题。
