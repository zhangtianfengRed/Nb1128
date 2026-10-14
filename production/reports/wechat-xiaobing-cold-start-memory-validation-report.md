# WeChat Xiaobing Cold-Start Memory Validation Report

## Validation Scope

- BuildTool compile contract for the Xiaobing-only 496MiB temporary heap override and restoration.
- Main-scene release debug and UI Load-prewarm settings.
- Shop/DailyReward first-initialization refresh count contract.
- Empty unlocked-character pool behavior and warning hygiene.

## Checks

- Static source/config assertions: PASS. This covers the Xiaobing 496MiB value, SDK asset remaining 768MiB outside export, fail-fast export restoration/readback metadata, both prewarm gates, release debug gate, date-before-refresh ordering, warning-only abnormal pool state, silent expected empty pools, and absence of the legacy full-pool fallback.
- Unity 2022.3.52f1c1 compile: PASS. The final review fixes compiled in the already-open matching editor; `Editor.log` records `*** Tundra build success (3.59 seconds), 15 items updated, 1202 evaluated`, followed by successful assembly reload and zero post-build C# compilation errors.
- Direct Roslyn response-file compile: NOT COUNTED. It reached the project but was blocked by the pre-existing unrelated `NumberUtils.cs(124) CS0173`; the live Unity/Tundra compile above is the authoritative result.
- Unity EditMode Test Runner: PASS. `UnlockedCharacterFragmentPoolTests` was selected and run independently in the already-open editor; after the final diagnostic-only patch, the fixture completed green in 0.165s. It includes executable first-day/same-day/cross-day/invalid-date decisions and the WeChat SDK persisted-field restore contract. An earlier accidental EditMode Run All also completed 20/20 green in 33.838s; its Addressables test logged restoration of raw ContentStateBuildPath/editor builder state, and the temporary `runInBackground=1` side effect was restored to its baseline value `0` before the targeted run.
- Safe local WeChat build: PASS. Version `0.0.9`, Remote mode, `Init,AddressablesBuild,PlayerBuild,PostProcess,UmengInject,TencentAdsInject`; `CDNUpload`, `Deploy`, and platform upload were excluded. `BuildOutputOomFix/build-manifest.json` is `Succeeded` with 18 bundles and `wechat.export.restore.verified=True`.
- Player evidence for the OOM/URL/heap chain: PASS. Both `WXProjOomFix/webgl/Build/webgl.framework.js` and `WXProjOomFix/minigame/webgl.wasm.framework.unityweb.js` contain `INITIAL_MEMORY=Module["INITIAL_MEMORY"]||520093696`, exactly 496MiB. `game.js`, settings, and catalog contain the new CDN base/prefix and zero occurrences of the old domain. The catalog contains 18 remote bundle entries with 18 corresponding local bundles. This isolated Player predates the final warning-only diagnostic patch and is not claimed as a byte-for-byte build of the final source.
- Player code evidence: PASS. `webgl.symbols.json` contains `Main_InitGame`, `ShopMgr_InitShopItems`, `ShopMgr_CheckDailyRefresh`, `ShopMgr_ResolveDailyRefreshDecision`, and `ResMgr_PrewarmAddressables`; the shipped `Main.unity` serializes both prewarm opt-ins and `gameDebug` as `0`.
- Final P3 diagnostic follow-up: PASS. Full Shop refresh, old-save backfill/repair, and full DailyReward refresh now share caller-owned unavailable-item handling. Only an initialized genuinely empty pool is silent; missing `PlayerMgr` or a null pool emits one contextual warning, including shopId11. Unity assembly reload succeeded and the independently selected target fixture completed green in 0.165s.

## Result

- Xiaobing alone requests 496MiB; other WeChat configurations retain the SDK asset's 768MiB default unless they opt in.
- The builder restores `MiniGameConfig.MemorySize` in `finally`, so the override does not persist into the shared SDK asset.
- Restore is now fail-fast: after applying/saving the original SDK values, the builder re-reads DST/AppID/DevelopBuild/MemorySize/CDN/StreamCDN and returns failure with manifest error metadata if any persisted value differs. The successful local build records `wechat.export.restore.verified=True`.
- Both dependency-download prewarm and delayed Load/cache prewarm are disabled in `Main.unity` and remain explicit developer opt-ins.
- Release builds cannot enable `LoggerManager` through the scene flag because runtime debug is also gated by `Debug.isDebugBuild`; Editor and Development Build retain the inspector switch.
- First-time Shop and DailyReward initialization now stamps the current date before its first refresh, preventing the immediately following daily check from refreshing the same data again.
- Empty unlocked-character/hero pools still return no item and never fall back to all configured characters; expected absence no longer emits startup warnings.
- Low-level random-fragment generators no longer duplicate abnormal-state warnings already owned by their caller.

## Modified Files

- `Client/Assets/Editor/BuildTool/Config/BuildToolConfig.cs`
- `Client/Assets/Editor/BuildTool/Config/BuildConfigResolver.cs`
- `Client/Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_Xiaobing.asset`
- `Client/Assets/Editor/BuildTool/Adapters/WeChatPlatformBuilder.cs`
- `Client/Assets/Src/Main.cs`
- `Client/Assets/Scenes/Main.unity`
- `Client/Assets/Src/Game/Modules/Shop/ShopMgr.cs`
- `Client/Assets/Editor/UnlockedCharacterFragmentPoolTests.cs`
- `production/session-state/active.md`
- `production/reports/wechat-xiaobing-cold-start-memory-task.md`
- `production/reports/wechat-xiaobing-cold-start-memory-validation-report.md`

## Known Blind Spots

- No Unity Memory Profiler capture exists for the target phone. 496MiB is the SDK's documented in-project medium/light recommendation and avoids its `>=500MiB` warning boundary, but target-device headroom still requires measurement.
- Persisted host vConsole is not forcibly changed by game code in this patch; acceptance testing must close it on the device.
- Visual/gameplay behavior and first-login Shop UI remain human gates.
- The isolated validation settings/catalog intentionally use the physical `ServerDataOomFix/WebGL` segment. Production config is restored to `ServerData/WebGL`; the isolated build was not uploaded and is not a CDN delivery package.
- The retained OomFix Player predates the final P3 warning-diagnostic follow-up. It contains the functional memory/prewarm/debug/refresh changes, but not this last diagnostic-only warning ownership adjustment.

## Build Side-Effect Audit

- Pre-build snapshot: `D:/numberBattle/temp/codex-oom-build-baseline-20260831-1946` (173 files).
- Formal Xiaobing config restored to version `0.0.9`, `BuildOutput` / `ServerData` / `WXProj`, normal step list, new CDN `https://static2.zcoregames.com/xiaobingclg2026`, and `wechatMemorySizeMb=496`; SHA-256 `A204788222281FB74295BD0F79A28BBFA2AA8E7514DF69F70937D950D58CCC18` exactly matches the pre-build snapshot.
- Shared SDK `MiniGameConfig.asset` restored/read back as `MemorySize: 768`, empty CDN/StreamCDN, original DST/AppID/DevelopBuild; SHA-256 `06C1B4E441A72132031C112AB9439C42DDB67FC7EC19F223B9E7692C1FE32E21`.
- `ProjectSettings` tree and `Assets/AddressableAssetsData` tree have zero file/hash differences from the pre-build snapshot after restoring four changed files and removing the two build-generated `AddressableAssetsData/link.xml(.meta)` files.
- Isolated verification artifacts are retained at `Client/BuildOutputOomFix`, `Client/ServerDataOomFix`, and `Client/WXProjOomFix`; they were not uploaded.

## Release Boundary

No CDN upload, WeChat upload, review submission, publication, or SVN commit was performed.

## Human Gate

The native host OOM can only be closed on the reported target devices with a test package built from this change. Runtime high-performance-mode activation and peak memory must be captured there.
