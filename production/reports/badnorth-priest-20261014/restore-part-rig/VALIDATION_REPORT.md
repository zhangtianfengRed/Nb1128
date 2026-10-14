# Restore part-rig validation

恢复完成并冻结。不是新动作美化：精确恢复最后完整分件版的基础动作，供用户编辑器微调。

独立终审：`/root/review_restore` PASS，无需修复项，详见 REVIEW.md；该通道未参与实现。核验16项源/动作/控制器/材质/参数与前版基线三方SHA一致，并独立重跑七动作静态验证。

- baseline：native-puzzle-rebuild/baseline，rigVersion2/18节点/8Sprite/62bindings每clip，源Prefab/7clips/controller/material/authoring与baseline字节相同；root1001及原GUID保持。
- 当前native版在任何覆盖前归档90文件，native-archive-hashes.json记录原SHA；新增native资源/工具已移出活动路径，可从归档完整恢复。
- badnorth-verify-priest.py：PASS。7×61最终序列化Hermite/quaternion样本，手掌/杖杆、支撑足、脸避让、循环及Cast→Heal连续性；原PNG/材质/GUID/Preview不变；6包装挂点/碰撞不变、其他150Prefab及23JSON不变。
- badnorth-integrate-prefabs.py（只读）：PASS。522依赖资源、147clip引用、412动画路径、15透明材质；90mapped/66retained/156GUID闭环。
- 默认badnorth-create-priest.py：预期exit2，提示显式覆盖开关；调用前后全部Priest文件hash完全一致，证明默认不写。用户手调后不应运行显式覆盖命令。restoration-evidence.json记录验证和源文件hash。
- Editor作者保护分支恢复，只验证保留普通RGBA源/7动作，不重写动画。源内无SpearAim/BowAimer，现Priest-only planarAim自然return，未改运行C#。

手调入口及七动作绝对路径见Priest/README.md。Cast0.8/释放0.5/实际成功治疗Heal0.3、技能300001、配置数值保持。七动作包括待机/走/跑/施法/治疗/受击/死亡，可编辑Transform curves作为基础动作。

未覆盖：按用户要求未启动Unity、未编译、未读取Unity Console；静态检查不证明真实视觉质量。最终造型/动作观感和后续微调由用户验收，独立审查另行记录。未重新进行图生或动画风格迭代。

主代理独立重跑 badnorth-verify-priest.py PASS，并目视核对对应恢复基线的 Cast16帧离线图。Gate0编译/Gate1 Unity测试/Gate3实际战斗与视觉验收均未执行；Gate2资源/动作静态验证通过。当前七动作是可编辑基础版，未声明动画自然度最终通过。
