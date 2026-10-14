# 网络PVP（Mirror）改造排查与改造清单（新方案整理版）

> 目标：在**微信小游戏（WebGL）**平台，将现有“伪PVP/人机对战”改造为**实时网络PVP**。  
> 新方案：**局外 ProtoWS（匹配/排队/排行） + 匹配成功拉起对局 DS + 局内 Mirror 权威 DS（RPC/SyncVar）**。  
> 约束：**不支持 P2P**；反作弊暂不考虑；战斗内不维护显式协议表（由 Mirror 承载网络交互）。

---

## 1. 新方案总览（评审先看这里）

### 1.1 组件划分与职责
- **客户端（Unity WebGL/微信小游戏）**
  - **局外**：连接 `Lobby WS（Proto）`，处理匹配/排行/账号态
  - **局内**：连接 `Battle DS（Mirror）`，发送输入（布阵/敲鼓/Ready），接收权威状态/结果
- **局外主服务（Lobby Service，Proto over WebSocket）**
  - 匹配、排队、下发 `matchToken/roomId` 与 `battleWssUrl`
  - 负责**拉起 DS**（或调用编排系统）并等待 DS `ready`
  - 接收 DS 结果回传，用于写榜/发奖/战报
- **对局服（Battle DS，Unity Headless + Mirror 权威）**
  - 权威推进阶段（准备/翻牌/开战/结算），权威裁决随机（敲鼓、战斗随机等）
  - 通过 Mirror 的 `Command/RPC/SyncVar` 与客户端交互
- **DS 编排/资源管理（可内置在 Lobby 或独立）**
  - 拉起/回收 DS、端口与路由、健康检查、崩溃/超时兜底策略

### 1.2 端到端主链路（必须闭环）
- **Step A：匹配（Lobby WS）**
  - Client `MatchStart` -> Lobby `MatchUpdate`（排队中）-> Lobby 触发拉起 DS
- **Step B：拉起 DS（服务端侧）**
  - Lobby/编排系统拉起 DS（每场实例或从池分配）
  - DS 启动后上报 `ready(roomId, endpoint, buildVersion)`
- **Step C：下发连接信息（Lobby WS）**
  - Lobby 在收到 DS ready 后下发：`battleWssUrl/roomId/matchToken/(seed)`
- **Step D：连接对局（Mirror）**
  - Client 连接 DS（WSS），Mirror Authenticator 校验 `matchToken/roomId`
- **Step E：对局准备与开战（Mirror 权威）**
  - Client 上报 `PlayerInit/ArrangeSnapshot/Ready`
  - DS 校验、汇总双方数据，广播开局/阶段推进，进入战斗
- **Step F：结算与回传**
  - DS 产出权威结果 -> 回传 Lobby（写榜/奖励/战报）
- **Step G：回收**
  - 对局结束 DS 退出/回池；超时无人连接自动回收

---

## 2. 平台与传输约束（决定技术路线）

### 2.1 微信小游戏（WebGL）关键点
- 需要 **WebSocket/WSS**（两条长连：Lobby WS + Battle Mirror Transport）
- 域名白名单、证书、断线重连、心跳策略必须在方案中明确
- WebGL 内存峰值需评估（Addressables 预加载 + 网络缓冲 + 场景资源）

### 2.2 协议分层约定（最终口径）
- **局外（主界面）**：**Proto -> C# + 自研 WebSocket 长连**
  - 匹配/队列/排行/账号态/心跳等
- **局内（战斗）**：**Mirror 权威 DS**
  - 使用 Mirror 的 `Command / TargetRpc / ClientRpc / SyncVar` 进行同步
  - 不维护“显式协议号表”，但需要定义 Mirror 可序列化 DTO（payload）与版本策略

---

## 3. 现状排查（为何必须做权威 DS）

### 3.1 当前所谓 PVP 实际是“本地生成对手”
- 入口：`MainLevelView.OnShowFight()` -> `PanelOpen.FightPVPLoading()`  
  文件：`Client/Assets/Src/Game/Modules/Main/Tab/Level/MainLevelView.cs`
- Loading：`FightPVPLoadingView.ShowAsync()` 直接 `FightMgr.Instance.OnPrepare()` -> 预加载 -> `PanelOpen.Fight()`  
  文件：`Client/Assets/Src/Game/Modules/Fight/PVP/FightPVPLoadingView.cs`
- 对手生成：`EnemyData.OnPrepare()` 随机生成 B（名字/头像/分数/阵容）  
  文件：`Client/Assets/Src/Game/Modules/Fight/VO/EnemyData.cs`

### 3.2 玩家输入（你确认的范围）
- **布阵**
  - 地块拖拽（小队搬家/交换）：`FightBgItemDrag`（`.../FightBgItemDrag.cs`）
  - 单兵拖拽（合成升级）：`LivingDrag`（`.../LivingDrag.cs`）
  - 投放生成：`TouchBallDragView.OnChangeUseItem()` -> `SoliderMgr.OnAddSolider(...)`（`.../TouchBallDragView.cs`）
- **敲鼓 Buff**
  - UI：`FightViewBottom.OnDrumBtn()`（`.../FightViewBottom.cs`）
  - 逻辑：`DrumMgr.TryHit()`（`.../DrumMgr.cs`）

### 3.3 随机/非确定性来源（权威 DS 的直接理由）
当前战斗/布阵包含多处随机（仅列关键点）：
- 敲鼓抽取：`DrumMgr.PickOne()` 使用 `Random.Range`
- 士兵基础属性扰动：`SoliderData.SetRef()` 对 `moveSpeed/attRange` 做随机乘子  
  文件：`Client/Assets/Src/Game/Modules/Fight/Scene/Living/Solider/VO/SoliderData.cs`
- 触摸球投放与格子类型：`TouchBallMgr.GetGridItemDataType()`、`TouchBallDragView.OnRefreshItems()`
- 生成士兵随机：`SoliderMgr.OnAddSolider(...)` 在 `id==0` 分支 `GetRandomSoliderRef()`

> 结论：采用 **Mirror 权威 DS** 是最省一致性返工的方案：随机应由 DS 统一裁决，客户端只负责输入与表现。

---

## 4. 系统侧改造清单（按新方案拆分）

### 4.1 局外主服务（ProtoWS）需要具备的能力
- **连接/会话**
  - `Auth/Heartbeat/Kickoff` 等基础能力
- **匹配与拉起 DS（强关联）**
  - `MatchStart/MatchCancel/MatchUpdate/MatchSuccess`
  - `MatchSuccess` 需要依赖 **DS ready**：不能在 DS 未就绪时下发可连接信息
- **下发对局连接信息**
  - `battleWssUrl/roomId/matchToken/(seed)`（字段以你们 proto 为准）
- **结果回传/写榜**
  - DS 上报权威结果（或 Lobby 主动拉取），用于排行/奖励/战报

### 4.2 DS 编排（拉起/回收）需要具备的能力
- **拉起**
  - 进程/容器启动，分配端口、路由与证书（或走统一网关）
- **就绪**
  - DS 启动后上报 `ready(roomId, endpoint, buildVersion)`
- **回收**
  - 正常结束回收；无人连接超时回收；异常崩溃重试/失败兜底策略
- **SLA**
  - DS 冷启动时延会直接影响“匹配成功后的等待时长”，需要产品侧确认提示与超时策略

### 4.3 对局 DS（Mirror 权威服）需要具备的能力
- **Authenticator**
  - 校验 `matchToken/roomId`，拒绝越权连接
- **房间与开局**
  - 收集双方 `PlayerInit + ArrangeSnapshot + Ready`
  - 下发开局数据（RPC/SyncVar）
- **输入处理**
  - 布阵：推荐“准备结束提交快照”为最小实现；后续可扩展为操作流
  - 敲鼓：服务端裁决次数与 buff 结果
- **阶段推进**
  - 准备/翻牌/开战/结算由 DS 权威推进并广播
- **结果与回传**
  - DS 产出权威结果并回传 Lobby

---

## 5. 客户端改造清单（按代码模块分组）

### 5.1 PVP 流程与 UI
- **需要改**
  - `Client/Assets/Src/Game/Modules/Fight/PVP/FightPVPLoadingView.cs`
    - 当前：本地准备 + 模拟匹配
    - 新方案：等待 Lobby `MatchSuccess` -> 等 DS ready 下发连接 -> 连接 Mirror -> 等 DS 开局 -> 进入战斗
  - `Client/Assets/Src/Game/Com/Panel/PanelOpen.cs`（如新增匹配失败/重试/排队中 UI）

### 5.2 数据准备（A/B 双方数据来源调整）
- **必须改**
  - `Client/Assets/Src/Game/Modules/Fight/VO/EnemyData.cs`
    - 拆分“收集本地 A”与“应用远端 B”（B 不再本地随机）
  - `Client/Assets/Src/Game/Modules/Fight/VO/FightPlayerData.cs`
    - 增加/抽取可序列化 DTO（不要带 Unity 引用）

### 5.3 输入：布阵/敲鼓
- **布阵相关入口（需要网络化/快照化）**
  - `FightBgItemDrag`、`LivingDrag`、`TouchBallDragView`、`SoliderMgr`
  - 建议：准备结束由客户端导出 `ArrangeSnapshotDto`，提交给 DS
- **敲鼓（必须服务端裁决）**
  - UI 入口：`FightViewBottom.OnDrumBtn()` 需要改为向 DS 发起请求
  - 逻辑入口：`DrumMgr.TryHit()` 需要拆出“客户端表现”和“服务端结果应用”的分支

### 5.4 阶段推进（本地倒计时如何处理）
当前链路：
- `FightViewTop.OnChangeTime()` 触发 `FightMgr.OnStopArrange()`
- `FightBgCenter.OnStopArrange()` 触发翻牌与最终 `FightMgr.OnStartAttack()`

新方案建议：
- 客户端倒计时仅做 UI 展示；真正的 `StopArrange/StartAttack` 由 DS 权威通知（RPC/SyncVar）

---

## 6. 局外 ProtoWS 与局内 Mirror 的“消息口径”（按新方案）

### 6.1 局外（ProtoWS）最小能力点清单（不展开字段）
- `Auth/Heartbeat`
- `MatchStart/MatchCancel/MatchUpdate/MatchSuccess`
- `RankQuery/RankResult`（是否走 WS 由你们决定）

### 6.2 局内（Mirror）需要覆盖的网络行为清单（不做显式协议表）
- **连接与鉴权**
  - Authenticator 校验 `matchToken/roomId`
- **开局**
  - Client 提交：`PlayerInit`、`ArrangeSnapshot`、`Ready`
  - DS 广播：开局数据（双方阵容/布阵/seed/时间戳）
- **敲鼓**
  - Client 请求敲鼓
  - DS 返回 buff 结果（包含 carryTimes/roundIndex/buff 实例）
- **阶段推进**
  - DS 广播：Prepare/Card/Attack 等阶段变化与截止时间
- **结算**
  - DS 广播最终结果，并回传 Lobby

---

## 7. 风险与评审 checklist（聚焦新方案）

### 7.1 DS 冷启动时延（体验与 SLA）
- 匹配成功并不等于立刻可连，需要 DS ready
- 需要：超时策略、UI 提示、失败兜底（重试/退回队列/判负）

### 7.2 WebSocket/WSS 与双长连并存
- Lobby WS 与 Battle WS（Mirror Transport）同时存在
- 需要：心跳/断线/重连策略、资源释放时机（离开战斗要断开 Battle 连接）

### 7.3 战斗随机与权威裁决范围
- 需要明确哪些随机必须 DS 决定（至少：敲鼓、触摸球/投放、士兵属性扰动等）

---

## 8. 关键文件索引（便于工程排查）

### 8.1 PVP 入口与 Loading
- `Client/Assets/Src/Game/Modules/Main/Tab/Level/MainLevelView.cs`
- `Client/Assets/Src/Game/Modules/Fight/PVP/FightPVPLoadingView.cs`
- `Client/Assets/Src/Game/Com/Panel/PanelOpen.cs`

### 8.2 战斗流程与阶段
- `Client/Assets/Src/Game/Modules/Fight/FightMgr.cs`
- `Client/Assets/Src/Game/Modules/Fight/FightPanel.cs`
- `Client/Assets/Src/Game/Modules/Fight/FightScene.cs`
- `Client/Assets/Src/Game/Modules/Fight/Scene/Bg/FightBgCenter.cs`
- `Client/Assets/Src/Game/Modules/Fight/View/Fight/FightViewTop.cs`

### 8.3 布阵/生成/合成
- `Client/Assets/Src/Game/Modules/Fight/Scene/Bg/Map/FightBgItemDrag.cs`
- `Client/Assets/Src/Game/Modules/Fight/Scene/Living/Solider/LivingDrag.cs`
- `Client/Assets/Src/Game/Modules/Fight/View/TouchBall/TouchBallDragView.cs`
- `Client/Assets/Src/Game/Modules/Fight/Scene/Living/Solider/SoliderMgr.cs`

### 8.4 敲鼓
- `Client/Assets/Src/Game/Modules/Fight/Drum/DrumMgr.cs`
- `Client/Assets/Src/Game/Modules/Fight/Drum/DrumData.cs`
- `Client/Assets/Src/Game/Modules/Fight/View/Fight/FightViewBottom.cs`

### 8.5 数据对象
- `Client/Assets/Src/Game/Modules/Fight/VO/EnemyData.cs`
- `Client/Assets/Src/Game/Modules/Fight/VO/FightPlayerData.cs`
- `Client/Assets/Src/Game/Modules/Fight/Scene/Bg/VO/FightBgData.cs`
- `Client/Assets/Src/Game/Modules/Fight/Scene/Bg/VO/FightBgItemData.cs`
- `Client/Assets/Src/Game/Modules/Fight/Scene/Living/Solider/VO/SoliderData.cs`

### 8.6 平台/构建
- `Client/Assets/Editor/BuildTool/Adapters/WeChatPlatformBuilder.cs`

