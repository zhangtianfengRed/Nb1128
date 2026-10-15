# PC Bad North 原始提取

## 已完成范围

- 只读输入：`D:/SteamLibrary/steamapps/common/BadNorth/BadNorth_Data`，155 个源文件均记录字节数与 SHA-256；提取后逐文件复核，0 个改变。
- 原始导出暂存：`D:/BadNorth_PC_Extract/raw-export`。项目适配资产另由集成流程写入 Client，本步骤没有改动 Client。
- AssetRipper 2.0.0.0，独立隐藏进程、仅本机 HTTP 端口 17873；成功导出 2532 个 collection，进程已退出。输入含 Unity 2018.3.11f1 / 2018.4.0f1，原始工程输出版本 2018.4.0f1。
- 完整导出保留原游戏脚本、组件、控制器 behaviour、动画曲线及事件，不运行旧 APK 的清理规则。`AuxiliaryFiles/path_id_map.json` 保留原始对象 ID 映射，`AuxiliaryFiles/GameAssemblies` 保留反查所需程序集。

## 证据与数量

- `source-manifest.json`：源文件指纹；`source-readonly-verification.json`：提取后只读验证。
- `source-object-inventory.json`：原始 asset file / pathID、组件关系、Transform 父子关系、Animator 控制器关联、Sprite 原画布/pivot/PPU/atlas 裁切参数；读取错误 0。
- `export-inventory.json`：Assets 下 7678 个文件（含 meta）的 SHA-256、GUID；111 个 prefab 的组件类型、节点名称、外部引用。
- 原始资源计数：102 AnimationClip、23 AnimatorController、1043 Sprite、146 Texture2D、1001 Mesh、103 Material、7581 GameObject、1725 MonoScript。

## 角色覆盖注意

PC 有 5 个 English 角色（包括 English_Standard）和 8 个 Viking 角色，均有实际渲染节点及 Animator。MonoHero 有 35 个节点、13 个 SpriteRenderer，但没有 Animator，是独立英雄外观拼装源，必须由集成审查单独处理。Archer / Militia / Infantry / Infantry_0 / Pikemen / Spears 等同名 prefab 只有一个 Transform 与一个 MonoBehaviour，是定义对象而非可见角色。Ragdoll 仅物理组件，无渲染器。4 种 Longship 也有动画与渲染结构。完整库存保留其他对象，不以这份初步分类替代集成覆盖检查。

## 可复用流程与边界

`production/scripts/badnorth-pc-extract.py` 支持 `--source`、`--tool`、`--output`（报告）、`--staging`（默认 D:/BadNorth_PC_Extract）、`--port`。已有 raw-export 会拒绝覆盖，防止误启动第二次导出。`production/scripts/badnorth-pc-inventory.py` 从只读 PC 数据和暂存导出重建库存。

首次沙箱调用因本机 socket WinError 10013 失败，确认退出后经工具审批允许本机通信，第二次成功。没有远端下载、Unity 启动、客户端编译或 Git 提交。原始 shader 导出设置为 Dummy；这份 raw 工程是完整提取证据，不能据此声称原游戏 shader 在现项目可直接渲染。可用材质、绑定、行为适配与覆盖证明由集成及独立审查阶段提供。
