# Mini-Game Optimization

This document captures WeChat / Douyin / WebGL-style optimization expectations for `numberBattle`.

## Required Checks

- first-package / main-package size
- package split and remote-resource strategy
- Addressables or bundle profile alignment
- build-chain output and upload precheck
- memory pressure under mini-game runtime limits
- texture, shader, and resource rules that affect WebGL or mini-game delivery

## Build-step and package evidence

- A configured optimization flag is not proof that the optimization ran. When a variant relies on `stripPlatformUiNodes` or static-font preprocessing, require successful `PerfPreprocess` in the actual build manifest and inspect the built asset report for product isolation.
- Keep temporary source changes recoverable and verify restoration after the build. Do not permanently remove other variants' assets to reduce one product package.
- Measure the effective upload file set, main package, each subpackage and their total; additional splitting does not remove a total-size limit. Use the actual platform upload response as the final size gate.
- Changed builds must use a fresh resource version; verify every remote dependency by size and hash before development upload. Do not overwrite a previously deployed version with different bytes.

## Local Reference Inputs

- `Client/Assets/Editor/BuildTool/Adapters/WeChatPlatformBuilder.cs`
- `Client/Assets/Editor/BuildTool/Adapters/DouyinPlatformBuilder.cs`
- `Client/Assets/Editor/BuildTool/README.md`
