# Tencent DataNexus mini-game SDK vendor

- Version: `@dn-sdk/minigame@1.5.11`, ISC; retrieved 2026-09-12.
- Official guide: https://datanexus.qq.com/doc/develop/guider/sdk/minigame/init
- Official guide supports npm `@dn-sdk/minigame`; pinned metadata: https://registry.npmjs.org/@dn-sdk/minigame/1.5.11
- Download: https://registry.npmjs.org/@dn-sdk/minigame/-/minigame-1.5.11.tgz
- Source member: `package/build/index.umd.js`. Copied byte-for-byte; no SDK modifications.
- npm archive integrity (verified): `sha512-LK6AO4cmgSN2SIhB8ekVM3BLHlOPTFxWBdzPPlbytlIICD4rpTMEgOi7mPHDYYJ+3+5lRKk8EKCN1kIUj+TaNA==`
- Vendor SHA256: `1FE7452DAB04C7B26337983022261A92346D9318C5AE29545B7317C50434061F`
- Vendor bytes: 65591.
- Previous 1.5.8 SHA256: `686AC91E2CE1FF54627F8289CE1AEF1BE85B425222A1DCB076F8E934B493E8AF` (64243 bytes).

The guide's zip distribution contains an ES module (`export`), not UMD. Do not rename that module to UMD: the existing BuildTool embeds this file in a CommonJS-compatible wrapper. Use the official npm UMD member above.

`production/scripts/test-datanexus-auto-sdk.cjs` pins the vendor hash and checks the initialized SDK version, product configuration, OpenID/event acceptance, and automatic/manual lifecycle ownership offline. A package rebuild and real-device DataNexus receipt are separate release gates.
