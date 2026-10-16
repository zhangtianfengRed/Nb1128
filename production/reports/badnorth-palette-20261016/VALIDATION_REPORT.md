# Character assembler regional palettes

## Change and scope

The existing assembler now creates recipe v4 compositions with independent body/equipment color-region replacements. Its panel includes original swatches, per-region color, locate/white/restore, global restore/white, and a collapsed small-detail list. The locator is a source-region diagram, not a pose render. Existing v1–3 recipes retain legacy tint behavior until explicitly converted; conversion uses the current appearance as its baseline and saves into a new unique directory.

The editor-only backend preserves encoded sprite RG/B/A, lookup SDF and source assets. Connected regions are keyed by stable source appearance and geometry; disconnected equal-color areas remain separate. Only edited materials get independent color resources. An empty palette is a no-op; explicit white replaces inherited hue even for nearly-white clusters. Texture filtering border RGB is assigned without modifying alpha. Unsupported source types produce visible warnings. The current implementation is scoped to the project's Gamma color space, with an explicit guard for Linear mode.

## Validation performed

- Leader reran `production/scripts/badnorth-palette-verify.py`: exit0, PASS48 offline cases, covering13 native bodies, a composed body, legacy tinted body, native equipment/legacy shield, and23 selectable equipment variants. The composed fixture was subsequently aligned to its actual Standard animation inventory and checked separately.
- Body/equipment model checks cover default equality, unchanged alpha, white chroma0, single-region RGB replacement and unchanged other effective regions. These are Python/source-math checks, not execution of the C# backend or GPU shader.
- Leader inspected original/white/single-red-region and legacy-tint diagnostic renders. These simplified body-only images omit full equipment poses and derivative antialiasing.
- Palette_Demo is a new independent serialized example with a128×128 RGBAFloat lookup, material, animated prefab and v4 recipe. Its alpha matches the source float data; external references resolve. This is an offline fixture, not evidence that Unity executed SaveAsPrefabAsset.
- BadNorthPreview registers Palette_Demo by one appended reference:24→25. Removing that exact line restores the original scene bytes. No previous prefab, texture, material or recipe was edited.
- Leader ran `verify_closeout.py`:PASS_OFFLINE across6112 protected old assets/JSON and48 model cases; the exact one-line Preview registration is the sole existing asset change. Independent Demo decoding confirmed262144 bytes of RGBAFloat data, bit-exact source alpha and1630 recolored pixels with target RGB ratio error below8.1e-8.

## Gates

| Gate | Status | Scope |
|---|---|---|
| 0 Compilation | NOT RUN | User instruction forbids Unity launch/compilation. |
| 1 Unity tests | NOT RUN | No actual editor interaction or save/load execution. |
| 2 Cross-check | PASS, offline scope | Pixel models, serialized resources, source rules and protected-resource checks. |
| 3 Runtime statistics | NOT RUN | No running Unity session. |

Human gate: import the new resources, open Tools > Bad North > 角色组装器, test a new palette and an explicitly converted old recipe, save/reopen and play relevant actions. Unity color-picker behavior, importer acceptance, actual rendering and performance remain unverified. BattleUnitTint gameplay behavior is unchanged and may still apply its own runtime faction effect.

## Closeout

Independent REVIEW.md accepts the static/offline scope with no confirmed remaining blocker. Implementation/compatibility details are in EDITOR-INTEGRATION.md and the model/persistence reports. Existing assets and JSON are protected by pre-task hashes, with only the exact browser registration separately allowed. No Git commit or push. Retrospective and standards-promotion review: production/retros/badnorth-palette-20261016.md.
