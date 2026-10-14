# WeChat Xiaobing 0.0.10 Startup CDN Repair Validation

Status: CDN remote gate and WeChat 0.0.10 test-code upload PASS; iOS 14 device gate remains.

## Before Evidence

- Required 0.0.9 startup objects returned 404:
  - `1cdb98ed66892cdd.webgl.data.unityweb.bin.txt`
  - `0d41dfde12b1fe71.webgl.wasm.code.unityweb.wasm.br`
- The prior 20-object validation omitted these `game.js`-derived keys and therefore could not prove startup closure.

## Build Evidence

- Manifest: `Client/BuildOutputV0010/build-manifest.json`, SHA256 `12F09FEC3EF2ECCE44F4D59EA8C59C233B1A69C66E22DA7CBCBED8A7108E0B91`.
- Result `Succeeded`, version `0.0.10`, CDN root `https://static2.zcoregames.com/xiaobingclg2026/v0.0.10/wechat_Xiaobing`.
- Steps: `Init,AddressablesBuild,PlayerBuild,PostProcess,UmengInject,TencentAdsInject`; no CDNUpload, Deploy, or platform upload.
- Player: `Client/WXProjV0010`; canonical isolated Addressables: `Client/ServerDataV0010`.
- WeChat export code `0`, restore verified `True`, heap 496MiB; generated frameworks both contain `INITIAL_MEMORY=520093696`.

## Startup And Addressables Closure

- `game.js`: DATA `f33c54332807f752`, CODE `0d41dfde12b1fe71`, CDN v0.0.10.
- Data exists, 31,384,905 bytes, SHA256 `2C99F05653CA8FF56BF1F105782DD507EDEB84B4E29E802B42B49D7AF60D4695`.
- Wasm exists, 8,061,241 bytes, SHA256 `442C040C8BBB37D614716D5737030F4FDEC51F99B1DE4098FC5E2DC4BC7334E8`.
- Embedded settings/catalog and remote catalog scan: v0.0.10 URL 37 hits; v0.0.9 0; old domain 0. The generated SDK has `streamingUrlPrefixPath: ''`, so the actual CDN keys are `StreamingAssets/aa/settings.json` and `StreamingAssets/aa/catalog.json`.
- Catalog output: `catalog_0.0.10.json` and `.hash`; 18 bundles present.
- All 18 bundle filenames, sizes, and SHA256 values are identical to the validated 0.0.9 resources. They may be server-side copied, but the full ZIP also carries them for direct manual upload.

## CDN Deliverables

- Corrected direct full 24-object ZIP: `temp/wechat-xiaobing-cdn-v0.0.10-full24-corrected-20260901.zip`, 53,111,792 bytes, SHA256 `B871B6E41A994D42E7E74313FE80EAC8C36D884171718B2D89B0161D41363BA5`.
- Corrected advanced minimal ZIP: `temp/wechat-xiaobing-cdn-v0.0.10-manual-6plus18copy-corrected-20260901.zip`, 29,946,154 bytes, SHA256 `A456D74522C9ED15A4C08B453F47A5D46EA293B3628420EFBFD8A1956D693EB9`.
- Full ZIP contains exactly 24 payload files under `v0.0.10/wechat_Xiaobing/`; all match `SHA256SUMS.csv`. The minimal ZIP contains 6 new payloads and an exact 18-object source/target copy map.
- Corrected ZIP self-check: exactly 2 `StreamingAssets/aa/*.json` keys and 0 incorrect root `aa/*` keys. The superseded ZIPs were renamed with `.INVALID_DO_NOT_DELIVER` and are not deliverables.

## Restoration

- Formal BuildTool config is intentionally versioned to 0.0.10, with production paths restored (`BuildOutput`, `ServerData`, `WXProj`), new CDN and 496MiB retained; SHA256 `F3991B0734D873C5FEC1C57FA6B9430DFEF9E574225CC2CAE0E1DE4BA9F8C12A`.
- ProjectSettings, Addressable settings/schemas, and SDK MiniGameConfig match their pre-build hashes.
- Temporary build helper, generated Addressables `link.xml`, and ServerData backup path are absent. Original `Client/ServerData` is restored.

## Remote And WeChat Upload Evidence

- User uploaded the corrected full24 payload to the v0.0.10 CDN prefix.
- Remote verification downloaded all 24 exact runtime objects: 24/24 HTTP 200, Content-Length match, and SHA256 match.
- WeChat test-code upload: version `0.0.10`, robot `1`, `Upload success`.
- Task ID: `4674993238783868933`; new hash: `268423b82704337cf4af5e62eabda302`.
- Only test code was uploaded; no review submission, production publication, automatic CDN upload, or SVN commit was performed.

## Human Gate

- Run developer-tools and the user-confirmed iOS 14 target-device startup/match regression: cold start, cancel/re-enter, weak-network recovery, repeated battles, and peak-memory/OOM observation.
