# Source-layer audit

Leader independently read source-layer-import.json and recomputed the SHA256 of every actual destination file. Initial import contains1043rebuiltSprite,58Texture2D,988Mesh,102AnimationClip,23AnimatorController records.

Found three Windows case-insensitive path collisions in rebuilt hero parts: GuardLines1/Guardlines1 (sharedassets8.assets:407/424), GuardLines0/Guardlines0 (408/423), Guardlines2/GuardLines2 (425/442). Each pair has different image data and destination GUID but maps to the same filesystem filename. This both overwrites pixels and loses one metadata GUID. Source identity-aware collision disambiguation is required before final freeze, followed by all-record pixel/hash and unique casefold path/GUID verification. Reported to implementation owner; unresolved at this audit checkpoint.

The staged source PNGs remain intact and have identity-suffixed filenames. This is a target naming bug, not an extraction-pixel failure.

Follow-up after implementation fix: recomputed all2214actual destination SHA256 values and casefold paths;2214unique Windows paths, zero hash mismatches. The collision finding is resolved for the imported source layer. Per-character prefab/action adaptation and generated-hero integration remain under construction, so this source-layer PASS is not final integration acceptance.

Protection checkpoint after source/per-recipient import: independently recomputed all185files in reviewer-pre-pc-snapshot.json protected set, including authored Priest assets/six wrappers, original configuration JSON and unrelated user materials. Zero changes. Recheck at final freeze if further relevant writes occur.

Package-wide GUID scan checkpoint: all BadNorthReusable prefab/anim/controller/material references resolve inside the package or to built-in GUIDs except two UI font materials: CampaignDescriptionText.mat references9a0b8135949a5ac0b056a916f74237d4 and NameText.mat references839756823cd25cbbb79ca3a025328bb2. Core owner notified to either correctly include their font dependencies or exclude these unrelated new UI materials from active character output with source-only classification. Do not accept broken imports merely because current character consumers do not reach them.
