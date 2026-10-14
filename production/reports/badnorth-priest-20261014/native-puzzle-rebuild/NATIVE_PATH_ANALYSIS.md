# 原生编码拼图路径：独立方案审查

审查 lane `/root/review_integration`；2026-10-14。当前仅为只读分析与方案建议，不是实现/视觉验收。用户已再次用实际显示否决肩袖拼装；上一轮数值 PASS 不作为本轮造型有效性的证据。

## 真正可复用的原生路径

`English_Militia.prefab` 的身体显示是 `BodyAnim/BodySprite/BodySprite` 上**一个** SpriteRenderer，不是头/肩/袖/脚独立关节。`Onehanded_Attack.anim` 在同一路径上每 0.083333 秒切换一个完整编码 sprite，共八帧；原 Run/Walk 也使用该路径的 sprite 帧与整体位移/影子曲线。身体各区域在原帧内已经拼合并按动作重排；复用这些帧才保留原有接缝和动作轮廓。

当前 `Unlit_ColoredCharacter.shader` 的实际公式为：

```
encoded = sample(_MainTex, spriteUV)
partUV = (_PartOffset.xy + encoded.rg * _PartTexTiling.xy) / PartTexSize
part = sample(_PartTex, partUV)
alpha = SdfCoverage(encoded.a) * SdfCoverage(part.a) * Tint.a
rgb = part.rgb * (1 + encoded.b) * Tint.rgb
```

之后应用已有 BattleTint。R/G 是查部件纹理坐标，B 是亮度调制，A 是帧自身 SDF；PartTex.A 是另一层 SDF。`English_Militia_Body.mat` 的 `_PartOffset=(0,128)`、`_PartTexTiling=(128,128)`；PartTex 为 512×256。meta 里 `PartTex_English` 实际 rect 是 x=0,y=128,width=64,height=126。这个 sprite 子区不是 shader 的 lookup clamp 边界，不能仅依据它或单帧决定 ColorTex 宽度。

新增独立全域扫描见 `independent-native-uv-scan.py/.json`：读取 English_Archer、English_Spear、English_Militia 的所有实际 body PPtr curves，另扫描全部 Archer37、Onehanded58、Swordsman71 个候选源帧。Spear/Archer 各37个唯一 body 帧已覆盖全部37 Archer图；A≥128 的 R 最大130，仅3个像素 R≥128（Archer0027一像素130，0029/0043各一像素128），没有 R≥192；A>0 的边缘 R 最大131。Militia 所引用57帧以及全部58 Onehanded图 R 最大130。额外 Swordsman71图 R 最大144、仅6像素>128，不属于目前 Spear/Archer 首选路线。

因此没有证据表明现有 Spear/Archer 动作帧会整片采样相邻64宽的 front 槽；但也**不能**把新图严格压成64宽并无条件 `R*2` 后 clamp：R=130 对应局部 x=65.255，R=131 对应65.757，已有少量轮廓像素越过64。推荐保留原完整128 lookup 范围及邻边/padding，使用 ColorTex 与原 atlas 同UV；若做缩小纹理，需明确覆盖和边界策略。镜像只变空间/采样位置，所有纹理像素 RG 值域不变；当前 shader 并无按朝向选择 `+64` front/back 的逻辑。原图中相邻 front/back 图案存在不代表当前简化 shader 已选择它；任何新增选择必须明确作为新 shader 行为，不宣称是已有帧自动完成。

材质遗留 `_ColorR`、`_ColorHeadR` 等颜色属性当前未被这个 shader 读取，不能把修改这些属性当成皮肤/衣色实施方案。身体目前直接取 PartTex RGB；武器 Billboard/Palette 属另一条材质路径，需要单独选定。

## 建议合同：保留形状，只换颜色与独立杖

同意主代理提出的 Priest 专用双纹理 decode：完整保留原 `_MainTex` 编码帧、原 `_PartTex` 的 SDF alpha，以及原身体 renderer/hierarchy/动画路径；新增 `_ColorTex` 只给出与原部件 UV 对应的 RGB。shader 用新 RGB 与原 encoded.B 得到颜色，两个 SDF 仍全取原资产；绝不读 imagegen 输出 alpha 来决定形状。这样不要求生成模型输出精确 SDF 数值，也不会因生成图肩/袖边缘不准再次挖开身体。

推荐最终 ColorTex 与原 atlas 同为 512×256、同 UV；图生素材用于角色颜色区域并保留 lookup 的边缘覆盖，复制/组合时严格固定坐标。若最终用独立较小图，必须明确 `partUV` 到它的 local UV 变换与上述越界像素的策略，不能直接沿用全 atlas UV。RGB 应用大块无纹样衣色，避免生成的边界/五官投到错误解剖区域。颜色图不能改变原帧轮廓、生成原帧以外长袍或改宽袖；这些形体限制应在新极简概念中接受，不应暗示能完整还原先前复杂牧师造型。

建议参考 English_Spear 原生身体与 `BounceAnim/SpearAim/SpearAnim` 的独立武器链，以少量法杖视觉替换原 spear 资源；身体继续完整原生帧。实际 `Spearman_Attack` 是独立 SpearAnim 位移/伸缩，**没有**重画或旋转身体四肢；上举相关 clip 控制 SpearAim。需要保留或明确整合该 controller 的 companion layers，不能只取单个武器 clip 就声称全套原生动作可用。Militia 剑挥砍帧也不能直接宣称为治疗举杖动作。

## 实施前需明确的风险

1. 新颜色纹理保留原 SDF 不等于颜色图能任意摆部件。必须用原 English 部件坐标的参考图生成、定位并离线解码全原帧检查，不能重新回到八件 RGBA 关节骨架。
2. 目前通用 ColoredCharacter 不读 vertex COLOR；若仍要求 Death vertex alpha 淡出，新 Priest 专用 decode shader 需显式接入。其他角色 shader 不改。新材质仍用 renderer 级 MPB、queue3000、ZWriteOff，防止已有透明/主纹理回归。
3. adapter 依赖 `Priest_Idle` 识别 family，`Priest_Cast` 长度与 `.625` release ratio 决定0.8/0.5触发，`Priest_Heal` 仅由实际成功治疗通知播放。直接换成 Spearman action 名会绕过牧师业务分支。应在不动技能的前提下明确原 clips 如何成为 Priest 状态/别名、施法与恢复的时点合同；动作内容是否复用、时间是否重映射要如实记录。
4. 保留身体编码帧及原采样率/import设置（特别是编码图 sRGB=0、无压缩、不透明修边）。ColorTex 是颜色纹理，gamma设置与编码纹理不同。原 PartTex alpha 也不应经 imagegen 或普通alpha抠图重建。
5. 只允许 Priest source 与六包装视觉变化；其余150 prefab、156 meta GUID、23配置、预览首位和 Editor authored preserve 分支继续校验。本轮需更新旧 verifier 的18-node/8-sprite/62bindings固定合同，不能用旧结构 PASS证明新native方案。

未启动 Unity、未编译。当前方案支持按原生拼装路径推进；最终资源、原帧颜色映射、武器握持及动作视觉尚待新方案实施后独立复审。

## 后续用户要求：衣色与单个头饰辨识

用户实际 native 预览已显示，但再次指出不像牧师；最新方向保留原动作/单身帧，使用奶油袍、灰蓝纵襟与少量手持/头戴物加强辨识，斗篷仅为举例。不能据上一版技术 PASS 宣称造型已接受。

独立检索现有角色 Prefab 只发现 Shield/ShieldAimer/ShieldAnim 等武器附件链，没有可直接复用的 Head/Hat/Cape 挂点；角盔/头型在 PartTex/SDF 中。新增一个独立头饰可以保持单身体原生架构，但“直接挂 BodyAnim”并不能让它自动跟随图内头部变化。

建议头饰挂实际 body SpriteRenderer 节点 `BodyAnim/BodySprite/BodySprite` 下，继承该节点在 Death 等动作中的完整3D变换。对最终所有 body sprite PPtr 引用帧，使用原 encoded.RG 的头部 lookup 区域/SDF opaque mask 求局部头顶位置及局部头轴，再按 PPtr 的离散时点生成 **step** 位置/旋转轨道；不能给帽平滑插值而身体仍逐帧跳变。转为局部坐标须使用真实 Sprite rect、pivot、PPU及flip；不能把纹理像素坐标直接写成世界坐标。Hit应读取截取/反向后的实际PPtr序列，不能继续用原Fall全帧序列。Cast/Heal没有身体PPtr时应明确恢复默认身体帧对应的头饰姿态，防止从Run或Hit继承旧姿态。最终要逐帧检查 Idle/Run/Walk/Hit/Death 与左右镜像，不能仅以父子层级存在或Idle图判断帽不会脱离。

颜色图仍按真实完整128域校准。此前独立 screen decode 已否决下半身大棕色带的迭代；随后肤色头/奶油边/灰蓝主体迭代虽改善，但用户仍要求更明确的奶油袍与灰蓝纵襟。衣色位置必须通过原帧UV诊断与native解码反馈校准，而非把一张直立牧师立绘任意缩入ColorTex。
