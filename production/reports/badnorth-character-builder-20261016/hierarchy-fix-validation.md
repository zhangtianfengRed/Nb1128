# Clone-root catalog validation fix — 2026-10-16

User screenshot: English SwordShield, Beanie, veteran fails with 部件目录与层级不匹配 and no preview.

Cause: PartTex catalog includes root path empty string named PartTex_Spriteshop. Actual serialized Prefab has matching names at all 89 paths, but Instantiate adds (Clone) to the root. Compose previously compared that generated root name literally to the catalog.

Change: restore clone root name from asset.name before validation. Do not set it from catalog metadata and do not skip validation. Child paths/names remain strict. Mismatch message now includes path, expected name and actual name.

Checks: 89 actual serialized paths/names match; modeled Instantiate root suffix fails old equality, restoring asset root passes, corrupt child still fails. Existing badnorth-verify-character-builder.py PASS_OFFLINE (41 protected files,15 equipment,12 level options,4 frames,Preview registration). Independent review: hierarchy-fix-review.md.

Gate0 compile and Gate1 Unity tests NOT RUN under the existing constraint. Gate2 offline source/contract checks PASS. Gate3 runtime statistics NOT RUN. Actual EditorWindow playback still requires user verification. No artwork, material, prefab or animation changed in this fix. No commit/push.

Retrospective: prior validation checked serialized source names and independent Python fixtures, not Unity instance naming. This runtime lifecycle difference was missed; generated root names must be normalized from the source before applying source-identity assertions. Existing project composed-asset standard already requires distinguishing offline from actual editor execution; no additional general standard needed for this one naming fix.
