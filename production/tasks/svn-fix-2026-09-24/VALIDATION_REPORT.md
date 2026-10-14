# Validation — useful SVN fixes

## Scope and outcome

Completed missing identity mappings across C#, WebGL bridge and server for eleven products; updated formal product/regression expectations and exact historical release-scanner fixtures. Repaired Zhenqian/Shouxin Loading parent-child serialization without changing image pixels/layout. Includes pending useful variant configs, title assets, Nao preprocessing fix, tests and source documentation.

## Executed gates

- Unity MCP unavailable (no callable Unity tools). Equivalent matched Unity 2022.3.62f3c1 batch validation used; unrelated user Unity project left running untouched.
- Full EditMode suite under actual WECHAT_MINIGAME (no DOUYIN_MINIGAME): 206/206 PASS, zero failures/skips, including reciprocal scene structure and both runtime ApplyNow logo cases. No C# or Burst compiler errors found in this log; existing compiler warnings remain.
- Native bridge identity: 20/20 PASS, exact eleven-product equality across client/bridge/server.
- Server: 50/50 PASS independently, per-product secret isolation, unknown-app rejection and network/error boundaries.
- Strict historical/current allowlist tests PASS; eleven-product release matrix PASS; SDK1.5.11 hash/acceptance and FIFO/bridge tests PASS; Nao5 URL isolation15 PASS.
- Independent reviewer svn_audit: no blocking source finding. Candidate credential-pattern scan found no matching private keys/access keys/literal secrets.
- Non-Editor WebGL Player scripts compile PASS (`DataNexusPlayerCompileCheck.Run`), retry process exit0 and explicit PASS marker, no CS/BC errors. Initial run was interrupted without a completion receipt; only completed retry is counted.
- Temporary platform defines and runInBackground restored; ProjectSettings exact pretest SHA256 36BD2EB60BA5BC4DFE765F1204CDB147BB38608B04E3C306392CB640DE71DE2B. Addressable settings exact pretest SHA256 DF919FA8BF07CDD92D7C303A786BA248B12ED1ED6EAD2DB9336A3AEC7BEC820B.
- Submission whitelist:45 useful files plus2 required parent directories, depth-empty commit. Local evidence logs/XML are retained under production/temp and excluded from SVN.

## Submission boundary

Explicit file whitelist only; generated Addressables hashes/schemas/content state, ProjectSettings build state, session state, caches, logs, build/platform/CDN outputs, reinjection/preview helpers and credentials excluded. Excluded local files are preserved. Remote changes outside the whitelist are not merged or overwritten.

## Remaining gates

SVN source submission does NOT deploy SCF or upload/release game packages. Deployed handler and each product's own environment variable must be checked before new client upload. Real-device login, fresh DN events and dashboard quality acceptance remain unverified; these repairs cannot be described as having fixed live data by themselves. Logo phone/visual acceptance remains separate from structural and runtime visibility tests.
