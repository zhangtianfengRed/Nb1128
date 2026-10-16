# Banner and preview implementation

Frozen for independent review. No Unity launch, compilation, commit or push.

Implemented five actual PC Banner2 groups (Rook/Twin/Triple/Trident/Arrow), optional source tip and pattern flip, manual X/Y range 2^±.4, and all13 valid Hero_Trait infoSprite selections. Source RandomTransform uses a signed product of random values then Pow(2,value); sliders are manual choices, not that original distribution.

Composer preserves source sprites/transforms, MonoHero Banner2 destination scale, trait scale/centering and scales Banner2 to fit IconSlot2. Crop adds8pixels at150PPU; mesh skips left border and raises top border at the pole, with12segments/26vertices. Portable crop uses visible SpriteRenderer bounds rather than every original PsdGroup innerBounds, so no claim of identical original bitmap bounds.

Actual source parts are black alpha silhouettes and half-alpha red Decal masks. Portable runtime shader explicitly produces white cloth/selected-color field and contrasting green-channel infoSprite; Decal never expands alpha into the cutouts. This is a functional source-mask adaptation, not a reconstruction of the unavailable original compiled Flag shader. Original traitInverter is not exposed; the dummy export cannot establish its original effect. Original PNGs and materials were not edited.

BadNorthBannerWave deforms a private clone of persistent baseMesh, fixing the pole edge. Horizontal/depth ripples remain visible in frontal unlit preview. Sample(time) supports the editor window; PrepareForSave restores baseMesh before prefab serialization. No original island/agent/collision flag physics is imported.

Six complete persistent samples are in Assets/BadNorthReusable/Environment/GeneratedBannerSamples. The new Variants_Hero_Standard_Giant example contains the Rook_Giant banner under the original FlagTop, with rotation compensating the original pole axis. Existing MyHero, Priest and native characters are not modified. Creator lane owns UI/save invocation and body scale compensation.

BadNorthPreview retains automatic framing; a toggle selects a shared orthographic size/world-Y ruler, so per-character auto zoom no longer hides height differences.

Evidence: banner-shapes.png (decoded blue/white), banner-wave.gif (60frames), banner-wave-frame-difference.png and banner-wave-qa.json. Saved mesh plus actual portable mask decode at the same frontal projection changes8449pixels between0/.25seconds; pole edge remains fixed. These are CPU QA, not Unity acceptance.

Read-only commands, using C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe:

- production/scripts/badnorth-banner-verify.py
- production/reports/badnorth-variants-20261016/check_protected.py

Source catalog and fixture generation are explicit write scripts: badnorth-banner-catalog.py, badnorth-banner-samples.py, badnorth-banner-attach-example.py. Do not rerun offline fixture generation over a manually edited saved example. Original PC AI/physics and exact flag shader remain outside this portable implementation. Unity import, compilation and visual/runtime behavior require the user's later check.
