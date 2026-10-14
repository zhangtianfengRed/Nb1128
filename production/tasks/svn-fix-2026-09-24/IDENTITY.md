# Identity repair (2026-09-24)

## Scope and implementation

- Fixed missing Dingfeng/Shilian AppIDs in LoginService and WebGL native identity bridge; preserved host/AppID matching and unknown-product rejection.
- Server now maps all eleven client products, adding Shouxin, Dingfeng and Shilian with distinct WX_APP_SECRET_* environment names. No credentials added and no cross-product secret fallback.
- Updated NUnit formal-parameter contracts for the two products (own reward slot, own DN datasource/env, auto track and identity enrollment); cached foreign ad IDs remain rejected. Added missing identity/auto-track cases.
- Release scanner exempts only exact ordered historical lists of 6/7/8/9 products and current 11 products. These correspond to original six, Yiqichong, Zhenqian, Shouxin and current two-product repair. A 10-product subset, permutations, duplicates, foreign IDs, extra declarations or missing rejection guards still fail.
- Updated server README and product fact table to distinguish initial disabled state from current formal configuration and local repair from deployment.

## Validation

- `node production/scripts/datanexus-identity.test.cjs`: 20/20 PASS; exact client/bridge/server identity-set equality included.
- `node production/scripts/assert-shared-identity-allowlist.test.cjs`: PASS (historical/current allowlists and adversarial cases).
- `node --test server/wechat-login/index.test.cjs`: 50/50 PASS. Every product uses own synthetic secret; missing own secret with all others present rejects without network. Upstream errors, invalid input, unknown app and deadline remain covered.
- NUnit source edits ready for root's Unity validation; no Unity compilation result claimed by this lane.

## Boundaries and remaining gates

No cloud deployment, environment mutation, build, upload or SVN executed by this lane. Root coordinates independent review and SVN. A future deployed handler/environment readback plus new client package and real-device login/DataNexus logs are required before claiming online resolution; offline tests cannot establish backend data quality.
