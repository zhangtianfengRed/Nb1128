# Codex Adapter

本文档是 Codex 的轻量入口，不新增独立规则。

## 使用方式

1. 先读 `Docs/Standards/rules/AGENTS.md`。
2. 再读 `Docs/Standards/rules/process-rules.md`，确认流程要求。
3. 再读 `Docs/Standards/rules/project-business-rules.md`，确认项目专用业务要求。
4. 再读 `Docs/Standards/studio/workflows/start-task.md`，统一路由当前任务。
5. 需要实现时，进入对应的 `pipeline/` 文档。
6. 需要交接、验证、报告时，进入 `studio/` 下的对应工作流和模板。

## 说明

- 不要复制 `AGENTS.md`、`process-rules.md`、`project-business-rules.md` 的规则正文到其他入口文档。
- 若环境支持 Unity MCP，优先用它做编译验证、控制台检查、脚本校验和场景检查。
- 交付前必须把 Unity MCP 的编译校验结果和控制台检查结果写入 `VALIDATION_REPORT.md`。
- 若环境不支持 Unity MCP，使用等价的本地检查手段，但要在报告里说明替代原因。

## 字符串编码经验

- 编辑 `.cs`、`.md`、`.json`、`.txt` 等文本文件时，统一使用 `UTF-8`；不要混用 `GBK`、`ANSI`、`UTF-8 with BOM` 后再反复覆盖。
- 终端输出里如果已经出现乱码，不要直接复制乱码文本回写源码。先回到文件原文，或重新手输目标中文。
- 对包含中文的字符串字面量、`Tooltip`、`Debug.Log*`、注释，修改后要额外检查引号是否成对、括号是否闭合。编码损坏最容易把这一类行改成语法错误。
- 避免用会改变整文件编码的批量工具直接覆写源码；确实需要脚本写文件时，显式指定 `UTF-8` 编码。
- 对 prefab、yaml、markdown 这类文本资源，优先做局部修改，避免因为编码或换行风格变化制造整文件噪音。
- 如果文件里已经出现乱码，修复时优先恢复“可编译、可读”的中文或直接改成 ASCII/英文稳定文案，不要保留损坏字符串。
- 修改包含中文文本的脚本后，至少做一次快速语法检查：重点看未闭合字符串、重复变量声明、注释和代码粘连这三类问题。
