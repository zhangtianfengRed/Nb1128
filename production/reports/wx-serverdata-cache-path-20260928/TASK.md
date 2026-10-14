# Add WeChat ServerData cache identifier

User authorized adding ServerData/WebGL to the source SDK configuration.
Scope: one configuration line in Client/Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset. Keep StreamingAssets and json exclusion. No runtime changes, bundle movement, builds or publishing.
Success: SDK predicate accepts remote ServerData/WebGL bundle URLs and preserves existing StreamingAssets and JSON behavior.
Risk: shared config affects all WeChat variants using this SDK asset. Existing live clients require a newly exported/released client to adopt it. Catalog freshness policy is unchanged in this patch.
Ownership: implementation /root/add_wx_cache_path; leader /root; independent reviewer separate from implementer.
Validation: exact byte-level replacement, execution of original SDK cache function against bundle/JSON/control URLs; no Unity MCP available, so compilation/Console and device cache behavior remain unverified.

Scope correction from independent review: also append .hash to bundleExcludeExtensions (json;.hash;). Remote catalog hash shares the newly cached directory and startup catalog checks are enabled, so leaving hash cacheable could hide updates. User was informed; this is necessary to safely implement the requested directory addition.

