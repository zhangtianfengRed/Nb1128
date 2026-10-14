# MCP巡检问题修复

## 目标与范围

修复已报告U01/U02/U07/U05；U04从用户指定LitBro声音目录挑选复用，U03“鹅军们”改“战士们”，U06使用Client内原版游戏icon；S01/S02按10%说明校正。S03明确不改。对其他性能、稳定性和恢复问题只实施有明确根因、范围可控、可验证的修复，优先高影响生命周期问题。

## 非目标与边界

不GM清档/发奖，不改账号段位，不上传/发布，不将编辑器插件问题当成游戏缺陷。无批准手机性能预算，不承诺无依据的帧率/内存提升。保留旧巡检原始报告和用户已有工作副本修改。外部音频目录只读，资产主观选择与真机体验保留人工门禁。

## Project Stage Report

Production / Release Hardening：已有启动、战斗、商城、角色、渠道SDK与自动化测试，当前修复巡检发现而非新建系统。采用Modify Existing System并行Performance Optimization流程。风险为异步资源生命周期、序列化/Addressables依赖、音频导入包体、配置源表同步和视觉回归。

## 分工

- 主代理/root：集成、Unity/MCP/UI独占操作、编译/测试验证、报告与任务状态。
- repair_runtime：U01/U02/U05/U07及针对性测试。
- repair_content：U03/U04/U06/S01/S02及源资源/配置同步测试。
- inspection_performance_audit：独立性能/稳定性查因与最终code-review，不实施游戏变更。

## 最小验证

编辑前原文件备份/哈希；Unity编译错误0；针对新增回归测试与相关既有EditMode；启动、三选一、结算/窗口关闭生命周期、音频引用/导入、icon引用/比例与词缀配置检查；Console无新增相关错误。零PlayMode用例不算通过；具备条件时增加隔离生命周期用例，不用真实存档造状态。
