# Restore part-rig Priest

用户选回附件中的赤褐短发金头带、奶油/灰蓝袍八部件角色，并要求先保留参考原动作的基础版，之后自行细调。恢复最后完整rigVersion2，不重新做美术或展开动作迭代。

来源：native-puzzle-rebuild/baseline（原重做前最后分件版，含18节点/8Sprite/已修肩位与HandGrip→Staff）。恢复源Prefab、七个可编辑Transform clips、controller、普通RGBA材质、原GUID、Editor作者保护和六个蓝红三档包装。

实施前完整归档当前native版：native-archive/及native-archive-hashes.json，90文件；移出不再使用的native色图/帽/Shader和专用生成模块。保留root1001、Preview18角色、全部玩法配置及其他角色。

活动生成入口无参数不写，重生成必须显式--rebuild-parts-overwrite-clips。README提供源Prefab和七动画绝对路径。Runtime planarAim分支因分件版没有aimer而无效，保留代码不扩大修改。

实施负责人implement_assets；独立审查review_integration。禁止启动Unity/编译。基础动作待用户实际编辑器验收与微调。
