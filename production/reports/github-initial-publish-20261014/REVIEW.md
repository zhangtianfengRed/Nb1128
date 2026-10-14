# Initial GitHub publication independent review

Reviewer: /root/review_git_publish (independent review, not implementation owner).
Scope: initial source publication only; no gameplay/build changes or Unity validation.

## Findings

No outstanding publication-blocking finding in the reviewed candidate set.

- Resolved credential exclusion: Client/Assets/Editor/BuildTool/private.wxf73af605a82172d2.key and its .meta are ignored; local originals remain intact. No secret values were printed.
- BuildTool Configs: wechatPrivateKeyPath is empty; tencentAdsSecretEnvVarName contains environment variable names, not secret values. ProjectSettings.asset:706 ps4NPTitleSecret and :863 metroCertificatePassword are empty.
- Credential-like literals in server/wechat-login/index.test.cjs and production/scripts/test-datanexus-bridge.cjs:92 are test fixtures. production/scripts/wx-all-sdk1511-cdn-gate.cjs:71 is a secret-detection regex. BuildTool credential classes declare environment variable names and empty data fields.
- ChessProtocol/.git is nested repository metadata. Main owner must preserve four protocol source files as ordinary blobs, never a mode 160000 gitlink, and exclude its metadata.

## Validation

- Reviewed root ignore rules and git check-ignore: private key plus meta and Unity Library excluded; PSD plus meta, vendored DLLs, BuildInputs, and Addressables content-state remain eligible.
- Candidate enumeration: 33,352 files at inspection; 52 PSD sources, 60 Assets DLLs, 16,993 Assets meta files and the BuildInputs derived SDK file retained. This count precedes this report and final publication reports.
- Cache/credential path check found no unintended Library, node_modules, .git/.svn, obj, UserSettings, Logs, signing-key files. Client/Tools/protoc/bin/protoc.exe is required vendored tooling; Docs/Temp/fight_counter_relation_groups.json is authored evidence, not a Unity cache.
- Targeted high-confidence private-key/GitHub token/AWS-key marker scans across ProjectSettings, BuildInputs, BuildTool, server, .codex, .gamestudio, production found only the detector regex noted above.

## Decision and limitations

Candidate selection PASS for commit. Final imported Git tree, LFS pointer/object availability, large ordinary blobs and remote hash verification remain the publishing owner's checks. This review is a targeted static scan, not a guarantee that all possible credential formats are absent. No network upload or application build was performed by this reviewer.
