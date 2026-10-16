# 原生法师与短武器接入冻结

最终18包装已同步：1006原生法师、1011短矛、1012短偃月刃，每ID三品质×双方6个。写入后默认只读验证exit0；其他138包装、配置、加载GUID、原PC动画/编码帧、旧Priest/旧作品及旧curated-manifest保持。

实际输出：9220既有文件保护，137可达依赖及metadata闭包，21角色材质queue3000/ZWriteOff。新增三个source目录中所有既有`.meta`也单独逐hash核验，不能通过目录例外跳过metadata。

1006为PC English_Spear完整身体/原控制器，15原生动作；原root GameObject1001和Prefab/Source GUID保留，Preview无须改引用。没有拆分Rig或Priest动作。普通攻击使用既有Spearman Attack0.5秒、0.3秒单次释放；BaseAnimator按原配置间隔缩放速度，RemoteSolider的原回调产生原子弹/技能buff。没有修改共享runtime或技能数值，也不新增治疗/箭袋业务。

1011/1012仅武器几何和源重建装备选择变化；身体scale、查色配方及原动作不变。两武器按作者scale1.12反补X长度，默认静态world握点到尖端0.49、总长0.67，与原生法师短杖同尺度；握手没有沿杆缩放。新武器为有厚度mesh；凹偃月刃使用耳切前后面与侧面，三角面积等于原多边形面积。老武器资产保留，只停用原视觉renderer；两source及output均持有新短版，Creator通过authoredSource+lockedEquipment重建，Recipe装备置0，未依赖未知JSON字段。

## 可编辑位置

- `Client/Assets/BadNorthReusable/GeneratedHeroes/Curated_1006_Mage/NativePC/`：原生法师查色图/魔杖。
- `Client/Assets/BadNorthReusable/GeneratedHeroes/Curated_1011_Athena/ShortWeapon/`：短矛mesh/material/WeaponSpec。
- `Client/Assets/BadNorthReusable/GeneratedHeroes/Curated_1012_GuanYu/ShortWeapon/`：短偃月刃mesh/material/WeaponSpec。
- 每角色`Source/Base.prefab`是可重建基准，`*_Animated.prefab`为成品；原控制器/动作保持PC源引用。

## 命令与证据

使用 bundled Python `C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`，从D:/Nb执行：

- `production/scripts/badnorth-native-mage-integrate.py`：当前默认严格只读验证。
- 同脚本显式`--write`：同步这18个表现子树，必须有冻结基线。
- `production/scripts/badnorth-short-weapons.py`：首次会保存报告基线；不写角色资产。显式`--write`为create-only生成，已有ShortWeapon目录则拒绝覆盖，避免覆盖手调。
- `production/scripts/badnorth-short-weapon-preview.py`：仅写报告固定360px/unit before/after。

固定尺图：`short-weapons-before-after-fixed-scale.png`。新接入事实：`native-mage-manifest.json`，含wrapper/依赖/meta/hook哈希。旧curated-manifest保留历史；旧curated脚本的Mage-Priest断言不适用于本轮。

## 基线误写修复

首次snapshot复用了循环变量`p`，导致7923条baseline JSON误写到旧unused `Source/MageParts.png.meta`，而非报告目录。这是实现缺陷。现已改专用`baseline_path/entry_path`；从`mage-before.zip`恢复metadata原字节，SHA256为`df0522ade31dac243be9baa3cc9bbc659aa5befbaf3e5ad1eba0e7709879bc9e`，与独立9338文件初始基线一致。

误写JSON另存`recovered-miswritten-integration-baseline.json`作事实证据，没有重新采当前状态。有效接入基线直接采用首次独立`reviewer-baseline.json`；完整archive逐条SHA核验一致（mage52/52，short76/76）。修复脚本`badnorth-native-mage-repair-baseline.py`，证据`metadata-repair-proof.json`。恢复后只读复验通过，没有为了修复重复写wrapper。

未启动Unity、未编译、未执行游戏战斗或Editor Save；离线CPU图不等同Unity视觉验收。没有commit/push。独立审查结果以同目录REVIEW为准。
