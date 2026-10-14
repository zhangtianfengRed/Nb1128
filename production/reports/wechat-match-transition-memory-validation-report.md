# WeChat Match Transition Frame And Memory Peak Validation

Status: local implementation/build validation PASS; target-device gate remains.

Required evidence:

- matched UI yields at least one frame before full preload;
- monotonic session token and removable token-bound timer reject stale callbacks;
- close/reset cancels view coroutines and tracked Addressables handles;
- mini-game full preload is frame-batched with bounded concurrency and failure/timeout release;
- Unity compile and targeted tests pass;
- safe isolated WeChat 0.0.9 build keeps 496MiB and the confirmed new CDN, with no upload/deploy step and all persistent settings restored.

## Implementation Evidence

- `FightPVPLoadingView`: matched UI yields one frame before full preload; monotonic session token rejects stale callbacks; reset/exit cancels timers, coroutines and preloader generation; cancel waits the active Main unload before reopening Main.
- Matching-stage unowned `loadAssets:true` preload was removed. The retained BGM prewarm runs only after Main unload.
- `FightUnitAddressablesPreloader`: WeChat uses one concurrent load, one attempt, no per-key fallback; cancellation invalidates the generation and releases tracked handles. Douyin retains its prior concurrency/retry/fallback semantics.
- `MainUIResourceReleaser.UnloadForFight` returns and reuses the active unload operation so timeout/cancel cannot race an immediate Main rebuild.

## Compile And Tests

- Unity 2022.3.52f1c1 Tundra compile PASS: `9 items updated, 1202 evaluated`; assembly reload succeeded and no new C# error was recorded in `%LOCALAPPDATA%/Unity/Editor/Editor.log`.
- Unity Test Runner UI: `FightPVPLoadingCompatibilityTests` 5/5 green. The fixture covers idempotent timer/watchdog completion, stale/inactive token rejection, one-frame ordering, WeChat serialized preload contract, and cancel/unload/Main-reopen ordering. No XML result was produced, so this is UI-observed evidence.

## Safe Build Evidence

- Manifest: `Client/BuildOutputMatchMemoryFix/build-manifest.json`; result `Succeeded`, version `0.0.9`.
- Steps: `Init,AddressablesBuild,PlayerBuild,PostProcess,UmengInject,TencentAdsInject`; `CDNUpload` and `Deploy` absent, platform upload disabled.
- Player: `Client/WXProjMatchMemoryFix`; canonical isolated resources: `Client/ServerDataMatchMemoryFixCanonicalPath`.
- `INITIAL_MEMORY=520093696` appears in both generated framework files (496MiB).
- Runtime Addressables load path is `https://static2.zcoregames.com/xiaobingclg2026/v0.0.9/wechat_Xiaobing/ServerData/[BuildTarget]`.
- Final text scan: correct `/ServerData/WebGL` URL 37 occurrences, wrong `/ServerDataMatchMemoryFix/` 0, old `https://static.zcoregames.com` 0. Resource output contains 18 bundles; `game.js` uses the confirmed new CDN.
- Minigame directory size: 23,261,867 bytes; complete WeChat export: 144,950,734 bytes.

## Restoration Evidence

- Formal build config restored while retaining the intended 496MiB/new-CDN settings: SHA256 `A204788222281FB74295BD0F79A28BBFA2AA8E7514DF69F70937D950D58CCC18`.
- SDK MiniGameConfig restored: `06C1B4E441A72132031C112AB9439C42DDB67FC7EC19F223B9E7692C1FE32E21`.
- ProjectSettings restored: `59024154CD988BC226CE80D1252280C992928C7E1B07F04BA52839590C7002A2`.
- Addressable settings restored: `BDE2992043D9C3DA7AA34F038A8566933E45452FE1ABA70CACAC1D7CDD44B662`; Map UI schema `D2D5FD851B067F3E668DBD741AC9DE8D910A9BA4CE99E41B70C2335CE1B28B21`; Spine schema `2E5377A996BB8F024DA12A02D2574188825E6A1ED57D4164276DE56878F6D9EC`.
- Temporary build helper, generated Addressables `link.xml`, and ServerData backup path are absent. The original `Client/ServerData` was restored by lossless directory move.

## Known Blind Spots / Human Gates

- Unity editor tests and static package checks do not measure real WeChat peak memory or prove device rendering cadence.
- Validate on the user-confirmed iOS 14 WeChat device: matched frame visibility, close/re-enter stale-callback rejection, network timeout recovery, return-to-Main reconstruction, and peak memory/OOM behavior. Earlier inferred Xiaomi 11 / iPhone 11 targets are invalid.
- `Client/ServerDataMatchMemoryFix` is an earlier invalid-path experimental output and must not be delivered; only `ServerDataMatchMemoryFixCanonicalPath` matches the final manifest.
- No WeChat/CDN upload, review submission, publication, or SVN commit was performed.
