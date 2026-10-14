# 原生牧师重做：独立终审

审查：`/root/review_integration`，非资产/运行时实现 owner。2026-10-14。

## 结论

**本轮资产与静态集成审查通过，无尚未解决的具体 finding。** 最终版本采用一个原生编码整身 Sprite、原身体帧/动作、独立法杖、一个白金十字帽及成功治疗效果；没有恢复肩、袖、颈或四肢拼装骨架。此前18骨方案和早期native造型报告仅为历史，不能作为当前造型已被用户接受的证据。

已独立核对 `native-freeze-evidence.json` 的65项文件hash，全部吻合；最后源生成时间为 UTC 2026-10-14 07:47:06。独立目视最终 Idle、Run、Cast、Hit、Death 多帧图，帽随原帧头部移动/倾斜，未见此前的明显脱离；主代理另进行了最终离线目视。**未启动 Unity、未编译或运行客户端；最终 Unity 显示、自然度与战斗验收仍由用户完成。**

## 已发现并修复

1. **P2：Hit 的 PPtr cache 不一致。** 初稿修改了 `m_PPtrCurves` 的短受击/反向帧，却保留完整Fall的 `pptrCurveMapping`。生成器现按最终PPtr逐key重建缓存；七动作最终两套序列逐项相等。未以离线只读PPtr的结果推断原不一致文件可安全导入。
2. **P2：近竖向法杖变为侧面。** 旧通用Aim在接近正上/下时用 back 作up，使新杖sprite投影面积为0。仅Priest改用 `(-local.y,local.x,0)`；非Priest原fallback表达式及函数外源码保持。独立读取实际杖quaternion并测2,880例全角度、X/Y四种符号与非均匀scale：最小投影面积0.66，杖轴对世界目标dot≥0.9999999999999998。证据见 `independent-staff-aim-projection.py/.json`。
3. **P2：受击结束停在Fall首帧。** 初稿反向回到Archer0029，而controller没有自动回Idle。现Hit首/尾明确为原Idle默认Archer0002，缓存和帽轨道从最终帧序列生成；最终QA确认Hit .3与Idle 0的帧和全部世界矩阵相同。
4. **P2：帽初稿悬浮。** 固定UV锚点虽然能保持逐帧同源矩阵，仍出现可见帽檐暗隙。早期极少opaque交集也不足以证明帽戴稳。现取真实头部opaque cloud沿头轴的最高点下嵌，并使用帽中央实际alpha底部作pivot。独立最终检查：32个PPtr姿态、23个唯一身体帧、82个帧间step探针，帽基座交集最低92个0.00119单位网格cells，实际中央帽檐下嵌为头高 **13.56%–20.70%**，近似眼像素遮挡为0。独立Idle中央像素与多帧目视未见原暗缝。不同于实现侧1500px/local的412cells，不混用两种网格计数。

## 原生帧、动作与附件

独立全域扫描原Archer/Spearman全部37个身体帧，另核对Onehanded等候选源帧，确认不能把PartTex的64宽sprite子区当shader完整域。最终合同使用原Archer shape offset `(256,128)`、完整128逻辑域及 `ColorUV=encoded.rg`，保留少量超过R127的边缘采样。镜像不改变编码RG域；没有假称原shader会自动选相邻front槽。

`independent-native-contract.py` 直接比较最终序列化曲线：Idle/Run/Walk/Death的原身体PPtr帧与原Transform曲线保持；新增帽/效果轨道不重做原身体运动。Cast与Heal复用原Spearman_Attack的SpearAnim位移/缩放，明确重映射 `.3→.5` 释放、`.5→.8`收势；676个独立Hermite采样最大误差3.51e-9，Cast .5与Heal 0连续。Cast没有SpearAim旋转曲线与LateUpdate争写。七个Priest状态名保留现有family与治疗业务接口，非只改名字的七个Idle动作。

帽挂在**实际身体SpriteRenderer节点** `BodyAnim/BodySprite/BodySprite` 下，继承原Death等动作的3D变换；其Position/Rotation/Scale按最终身体PPtr时点使用Infinity step。独立读取实际轨道、纹理alpha、rect/pivot/PPU检查，未使用生成器pose表作为对齐证明；实际使用的所有身体帧metadata均符合128×128、pivot(.5,.25)、PPU140。Cast/Heal显式恢复默认帧帽姿态，Hit采用修复后的最终帧，帧间帽不自行平滑漂移。结果见 `independent-headwear-geometry.py/.json`。

法杖沿原Spear独立链；实际visual quaternion `(0.5,-0.5,-0.5,0.5)` 与运行Aim组合，其轴匹配原武器forward。最终生产QA从实际YAML做七动作×61采样×10目标方向×2镜像，共8,540例，包含近竖向、帽世界跟随、Cast→Heal及Hit恢复；本审查独立运行该只读验证并通过。

## 材质、显示与业务

Priest专用NativeEncoded shader保留原_MainTex编码与原PartTex两层SDF，仅从新ColorTex取RGB；**生成图alpha不参与身体轮廓**。保留encoded.B亮度、vertex RGBA、现有BattleTint、透明3000队列与ZWriteOff；独立帽/杖/效果用普通RGBA shader。编码图sRGB=0及原import/hash保持，新颜色/普通RGBA附件按颜色纹理导入；项目当前为Gamma。SpriteRenderer沿已有renderer级MPB路径，未恢复会遮蔽自动_MainTex的indexed block缺陷。

离线身体诊断采用**先双线性采样encoded RGBA、再UV查色/SDF**的顺序，未把decode后nearest放大图当原生SDF视觉证明。最终动作渲染也先插值编码再查色。离线SDF导数/光栅近似及颜色mask仍非Unity GPU逐像素验证，报告不将其等同实际渲染。

治疗仍走原业务：攻击impact先标记/清空callback，原技能真正ChangeHp后才NotifyHealPerformed切换0.3秒Heal；sigil是独立成功效果，不参与身体拼装，也不增加HP、伤害、冷却或回调。Cancel/OnDisable/Rebind路径保持现有池化/换动作契约，本轮仅静态审查，没有执行池化/复活验证。

Editor `RegisterAuthoredPriest` 在普通PrepareMaterials/AdaptClip之前保留自制资源，白名单已包含NativeEncoded与SpriteRGBA；默认生成入口改为native构建，不会再生成18骨旧方案。源root fileID1001/GUID与七动作GUI入口保持，保存的BadNorthPreview与本轮前文件完整字节一致、Priest仍首位。旧普通attack-preview按钮不被宣称为牧师完整治疗预览。

## 保留与最终验证

- 独立258项原生参考hash不变：原编码帧及meta、原Archer/Spear clips/prefabs/material、原PartTex/SDF。
- 使用本轮编辑前保存的manifest比较，其他 **150** prefab完整字节、全部 **156** 加载meta不变；六个Priest wrapper视觉同步，原业务包装/hooks通过验证。
- 与最初原始baseline比较，**23** Ref JSON hash保持，原技能/数值未改。
- 独立最新资源验证：**526 reachable resources / 147 clip references / 313 binding paths / 15 materials / 90 mapped / 66 retained / 156 GUIDs**。24个原弓手持箭视觉保持；历史13材质baseline验证exit0。
- 三份独立补充结果为 `independent-native-contract-results.json`、`independent-staff-aim-projection.json`、`independent-headwear-geometry.json`；正式冻结hash65项全部一致。

剩余门禁仅为未执行的Unity导入/编译、实际Preview与战斗/UI渲染、主观造型/自然度及回收/复活。用户已否决过旧方案，因此上述静态与离线通过不替代本次用户最终视觉确认。
