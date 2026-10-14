# 内容、音频与说明数值修复

实现负责人：`/root/repair_content`。Unity/MCP 实测由主代理统一执行，本通道未操作 Unity、存档、GM、广告或发布。

## 已实现

- U03：教程 id 100050 改为“战士们，开始战斗吧”。同步 `Guide.xlsx / tb_guide_ref!C9` 与运行时 `tb_guide_ref.json`。
- U04：`SoundMgr.GetRefById(0)` 直接返回无音效；0 来自 HurtData 默认音效/可选技能参数，不是需补资产的正 ID。其它缺失正 ID 仍保留 log-once 警告。补充点击 id 1、死亡 id 10005 的 SoundRef、Audio Addressables 地址和 Unity AudioImporter；不引入平行加载链。
- S01：40030 查理30级免伤词缀 `effectPara1` 从1000改100，按既有千分比执行即10%。同步 `Affix.xlsx / tb_affix_ref!P177`。
- S02：30025盾兵5级生命词缀 `effectPara1` 从200改100，即10%。同步 `Affix.xlsx / tb_affix_ref!P112`。
- U06：非Nao侧边栏说明中的“主公来对战”改“同境界最强”；复用 `Resources1/GUI/Loading/Title 6.png` 原版Sprite覆盖原banner银盔小兵头像，保留banner下方“同境界最强”、红箭头与交互区域。Nao专属品牌/字体/渠道逻辑保持。
- S03：明确未修改。JSON逐字段比对验证除指定两个参数外无其它词缀变更。

## 音频来源与导入

只复制用户授权目录中的 `button.MP3` 与 `spine/die1.MP3`，各7155字节，总计14310字节；外部原件及其Cocos meta未改、未复制到Unity。button在原项目枚举中是按钮点击，die1为士兵死亡短音候选，最终响度/听感人工门禁。

- `Client/Assets/AddressablesContent/Audio/Sound/button.mp3` → `Sound/button` → id1。
- `Client/Assets/AddressablesContent/Audio/Sound/die1.mp3` → `Sound/die1` → id10005。
- Unity meta使用当前put.mp3相同导入设置：mono、默认DecompressOnLoad、WebGL override与项目一致；两个声音均0.3音量，不允许同音效叠加，避免大量同时死亡/连点叠音。
- 新条目加入现有Audio组并沿用audio_all/cdn_all；未构建或上传CDN。因此发布前仍需正常Addressables内容构建，不能仅上传代码。

## 源表保护与生成链

`xls(1)/xls/tb2xlsx.txt`对应Guide/Affix/Sound；`xlsx2json64.bat`会删除整个Ref目录并导出23表。本轮没有运行该批处理，避免覆盖既有其它修改。源Affix只有179数据行，而运行表239行，此为已有源表漂移，未授权重建全部表。

按表格技能用artifact-tool定点编辑并渲染检查。导出会归一化Guide/Sound不相关样式，故不整本覆盖：仅将工具生成的目标单元格值移植到原ZIP的sheet1.xml，保持所有其它ZIP part字节完全一致。随后使用只读openpyxl逐单元格验证：非授权单元格值/公式/样式、工作表顺序均保持。Sound新增29、30两行同时供下次导出使用。

## 基线与验证

- 编辑前11个既有目标文件完整复制至 `content-baseline/`，含SHA256/字节清单；这些是任务开始工作副本，不把用户原改动误作本轮修改。
- `content-static-verification.json`：17项静态检查通过，覆盖JSON精确范围、三个源表一致性、非目标单元格/样式/ZIP part保护、两音频逐字节来源一致。
- 新增 `McpContentRepairTests` 共8项：文案1、词缀比例/单位绑定2、0无音效与正ID保留警告2、音频导入及Addressables引用2、原版侧边栏Sprite与重开复用1。等待主代理Unity执行，不在此声称实测通过。
- 音频听感、渠道设备播放、查理30/盾兵5合法存档战斗数值为人工门禁；不通过GM修改当前账号完成验证。

## U06图资源与视觉边界

主代理定位后，本通道已view_image确认 `Resources1/GUI/Loading/Title 6.png` 为用户参考图的红盾胡子鹅及“同境界最强”主体。直接复用GUID `e7f142cba835525408dc3a35c98bb4d8`，没有复制、修改或生成位图。`RawAssets/Other/icon.png` 旧鹅头像与银盔小兵不再作为本修复图标候选。

扩展既有 `NaoSidebarBranding`，非Nao产品创建一次 `TongjingBranding`，透明原图后放白色UI矩形，仅覆盖原头像区域；重开复用同一节点，所有新增Image关闭raycastTarget，不改变按钮坐标。底部名称使用原banner已有的“同境界最强”。这里复用原版素材，不声称与用户小图的红黄圆形背景逐像素一致；最终视觉为Unity人工门禁。
