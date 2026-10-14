# Loading hierarchy precommit repair

## Scope and implementation

- Owner: svn_scene; independent review: svn_audit; Unity execution coordinated by root.
- Verified two scene RectTransforms (`2106000092` / BgIcon Zhenqian and `2106000102` / BgIcon Shouxin) had `m_Father: 93731902` but were missing from that parent's serialized `m_Children`.
- Added those two entries after existing product logos, before unrelated UI. No sprite, transform layout, logo texture, visibility rule, age notice or runtime script changed.
- Added a raw serialized hierarchy regression to LoadingLogoVisibilityTests. Unlike opening the scene, this detects omissions before Unity can repair them on import. It checks reciprocal links and missing/duplicate child listings across all scene transforms, resolving the existing stripped prefab root via its PrefabInstance `m_TransformParent`.
- Existing Shouxin ApplyNow assertion now covers both repaired products. It explicitly skips outside the WeChat compilation context (WeChat present and Douyin absent), rather than failing every legitimate Douyin test run. Static product matrix remains unconditional. A real WeChat run is required and is not replaced by the skip.

## Validation

- Read-only PowerShell equivalent serialized hierarchy check: PASS, 36 transforms, zero reciprocal-link errors (includes GamingAdvicePanel stripped prefab root).
- Unity MCP unavailable; root coordinates batch Unity 2022.3.62f3c1 compile and LoadingLogoVisibilityTests with actual WeChat defines, restoring user ProjectSettings afterwards. See root validation report for final results.
- Expected suite: 17 tests (14 platform/product data cases, 2 WeChat ApplyNow cases, 1 serialized hierarchy case).
- No Unity process launch, deployment, SVN action, scene save/reserialization or visual asset regeneration in this lane.

## Boundaries

This repairs serialized hierarchy consistency, not previously generated image content. No new game build or true-device visual validation; those are separate acceptance gates. Existing uncommitted scene and test content was preserved.
