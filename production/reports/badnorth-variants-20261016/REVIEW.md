# Independent review — accepted for static/offline scope

Reviewer: review_restore, independent from hero_editor and implement_assets. Final code and serialized-resource review found no remaining blocking issue in the authorized portable appearance scope. Unity import/compilation/editor-window/save/runtime are **NOT RUN**, per user instruction; this is not a Unity execution pass.

## Findings resolved

- Confirmed real FlagPole component ancestor is BounceAnim/Standard/Billboard. Giant compensates that ancestor, not the named leaf.
- Initial banner draft discarded left/top border, fitted the trait icon in the wrong direction, lacked editor sampling and persisted-mesh restoration. Current code fits Banner2 to infoSprite, keeps border semantics, samples only while preview plays, and calls PrepareForSave before SaveAsPrefabAsset.
- Initial red/black intermediate masks were not valid final artwork. Current source-based portable shader decodes cloth/selected-color/contrasting motif; Decal modifies the color mask without expanding cloth alpha. Original unsupported inversion was removed.
- Depth-only waving was invisible under frontal orthographic unlit preview. Current horizontal/depth deformation produces a visible frame difference with the pole edge fixed. Runtime clone cleanup and baseMesh restoration keep shared assets unchanged.
- C# generated mesh now explicitly supplies white vertex colors, matching offline fixtures and the shader input contract.

## Independent evidence

- `reviewer-30-pixel-results.json`: five helmet families × three armor tiers × two identity branches, no crown; all30 match independent raw-source affine/sampling references within1/255. All15 hero/minion pairs differ. These compare implementation Python fixtures to independent Python references, **not execution of C#**.
- `reviewer-source-coverage-results.json`: original12 level options retained; all8 Berserker RandomMesh source references exact, isolated to the correct family;23 total choices. Recipient PPtr curves do not override those shields.
- `reviewer-example-scale-results.json`: normal/hero root1.12; Giant1.255; Billboard local.892430279, net pole1.12. `reviewer-scale-bindings.json`: no English animation scale bindings on root or that ancestor.
- Four `reviewer-acceptance-*.json`: persistent references, valid body materials, no transient flags, controller paths resolve. Standard examples each19clips/52bound paths; Berserker19/72; Giant now includes17 hierarchy paths with banner.
- `reviewer-banner-motif-sources.json`: all13 catalog motifs resolve exactly to original Hero_Trait infoSprite objects via raw object identity and portable mappings.
- `reviewer-banner-persistence-results.json`: actual Giant prefab MeshFilter equals persistent Wave.baseMesh;26vertices; material, Runtime shader and texture resolve. Independent saved-mesh sampling at0/.25 seconds has maximum frontal X displacement.0078477 and fixed pole edge. Actual mask contains transparent cloth exterior and motif data.
- Viewed `fixed-scale-bodies.png`, decoded `banner-shapes.png`, and `banner-wave-frame-difference.png`: body size and identity difference visible, five blue/white source shapes and Giant motif present, wave frames differ at the same projection. These are offline approximations, not Unity screenshots.
- `reviewer-leader-baseline-results.json`: independent rehash of all5696 leader-protected files, zero changes/missing. `reviewer-protection-results.json`: independent5196-file source/generated/importer baseline has no unauthorized change; the exact authorized GeneratedHeroes/README.md documentation change is reported separately. Existing user works are preserved.

## Limits and source boundaries

Hero/minion follows original minimum-level shift/removal, not just crown toggling. Giant uses serialized1.2/1.225/1.245/1.255 and is limited to the Standard hero. No gameplay values or portraits are added. Existing v1/v2 recipes retain native scale on migration; save creates a unique new output and does not rewrite prior work.

Flag color decode and waving are a bounded portable adaptation. The original compiled Flag shader/inverter and island physics were not recovered; crop uses visible SpriteRenderer bounds rather than original PsdGroup inner bounds. Manual dimension sliders are not the original random distribution. These limitations are correctly recorded in BANNER_VALIDATION.md; do not describe output as pixel-identical original-game simulation.

Actual Unity import/compilation, live window preview/save/load, play-mode lifecycle and final visual acceptance remain unexecuted. Current static review and offline evidence support the implementation, not a claim that these runtime gates passed.
