# Independent review — useful SVN changes

Reviewer: `/root/svn_audit` (independent of `/root/svn_fix` and `/root/svn_scene`).

## Findings and disposition

- No blocking source-level finding remains in the reviewed identity and scene repairs. SVN submission is conditional on the leader's Unity compile/test gate and exact final target verification, not a claim of production acceptance.
- Resolved: stale eight-product scanner fixture; missing Dingfeng/Shilian client and bridge identities; missing Shouxin/Dingfeng/Shilian server mappings; missing Zhenqian/Shouxin reciprocal scene-child links; unconditional failure of the WeChat-only test under Douyin; stale formal-parameter NUnit expectations.
- Candidate manifest must include `Client/Assets/Editor/WeChatDingfengShilianVariantContractTests.cs` in addition to its initial 44 entries. All three new title images and matching metas are necessary dependencies of Loading.unity and are included; their GUIDs match scene references.

## Review scope

Reviewed tracked source/config/server/test/document diffs, the new Yiqichong/Zhenqian configs and metas, Loading logo tests and three title-meta bindings, current Nao v0.0.5 CDN safety scripts, and the candidate manifest at `production/temp/svn-20260924-candidates.txt`. Source modifications keep unknown/cross-product identity rejection, host matching, timeout/error sanitation and per-product environment lookup. Scanner accepts only exact ordered historical 6/7/8/9 and current 11 lists, not arbitrary subsets or foreign identities. Missing own server secret fails closed even when other secrets exist.

Scene review confirms both repaired children occur in their parent's child list. Regression source validates transform reciprocity including stripped prefab references. WeChat runtime tests remain explicit platform gates; skipping them under Douyin is not reported as a passed WeChat execution. No logo pixel edits were made by this repair.

## Independently executed offline checks

- `node production/scripts/assert-shared-identity-allowlist.test.cjs`: PASS.
- `node production/scripts/datanexus-identity.test.cjs`: 20/20 PASS, including exact client/bridge/server product-set equality.
- `node --test server/wechat-login/index.test.cjs`: 50/50 PASS.
- `node production/scripts/wx-all-sdk1511-release.test.cjs`: PASS, 11 product/config matrices and associated invariants.
- `node production/scripts/nao-v0005-cdn-gate.test.cjs`: PASS, 15 URL-isolation cases.
- Candidate content scan for private-key headers, cloud AccessKey ID formats and long literal secret assignments found no matching credentials. Configs refer to environment names; new upload private-key paths are blank. This is a scoped pattern scan, not proof against all possible secret encodings.

## Exclusions and remaining risk

Keep generated Addressables state/schema changes, ProjectSettings build state, session-state, Resources/Build, Assets/Temp, platform/build outputs, caches, credentials and temporary reinject/preview scripts out of this submission; preserve their local files. Nao release gate intentionally needs generated build artifacts when run, but those outputs are not source dependencies to commit.

This review did not execute Unity compilation or real-device rendering; the leader records that evidence separately. It does not deploy SCF, set secrets, upload packages/CDN, or establish DataNexus acceptance. Actual deployed handler/environment, newly built client, domain allowlist and fresh player-event logs remain release gates. Current source fixes alone must not be described as having repaired live data quality.
