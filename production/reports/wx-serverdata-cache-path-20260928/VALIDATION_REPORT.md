# Validation report: WeChat ServerData cache path

Change: MiniGameConfig.asset now includes ServerData/WebGL in bundlePathIdentifier and excludes .hash alongside json, preventing catalog hash files in the added directory from entering automatic caching.
Scope: only two adjacent source configuration lines, shared by current WeChat builds. No runtime scripts, resource paths, builds or deployment changed.
Validation: implementer confirmed exact byte-preserving replacement; SVN diff shows exactly the two intended lines. Independent reviewer /root/download_findings_review executed the original SDK predicate with final configuration: 7/7 bundle, JSON, hash and unrelated-path cases passed. Review PASS, no blocking findings.
Limitations: no Unity MCP available, no compile/Console result claimed. No real-device cache persistence test or export performed. New build and device verification still required to establish cache persistence and reduced network traffic. No claim that live 0.0.19 is fixed.
Delivery: user explicitly requested SVN commit. Committed only Client/Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset as r549. Initial sandbox authentication failed; normal-environment retry succeeded using existing credentials.
