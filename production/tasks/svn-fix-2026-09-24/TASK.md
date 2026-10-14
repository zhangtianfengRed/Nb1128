# Useful SVN fixes and commit

Stage: Release Hardening. Existing production variants have pending configuration/resource changes; precommit checks found incomplete identity mapping and scene serialization.

Scope: complete per-product identity mappings and regression fixtures, repair verified Loading parent/child inconsistency, validate then commit useful source/config/resource/document changes only.

Owners: root SVN/inventory; svn_fix identity implementation; svn_scene scene implementation; svn_audit independent review.

Risks: cross-product credentials, stale historical allowlist checks, scene hierarchy and product logo isolation, accidental generated files/secrets in SVN.

Minimum validation: identity/server/allowlist/matrix tests, scene structural and logo tests, Unity compilation where available, secret scan, exact SVN target and remote revision verification. True-device behavior is not certified by static checks.

Non-goals: cloud deployment, game package upload, publication, unrelated gameplay changes or remote merge. Do not delete excluded local files.
