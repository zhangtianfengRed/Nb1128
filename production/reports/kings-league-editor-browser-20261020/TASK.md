# Kings League roster migration and editor browser

## Accepted scope
- User requests importing the 151 complete Kings League Spine animation groups into this Unity project and an editor browser with character, skin and animation playback.
- Latest steering supersedes the initial HTML browser and the intermediate three-role pilot: replace ALL 26 active soldier types and associated team/level wrappers with this new collection. Preserve code business behavior, skills, stats, addresses and gameplay roots.
- Synchronize animation playback, attack callbacks, speed, direction, death/revive and pooling. UI previews must show the same new visuals.
- Explicit user prohibition: do not compile (including standalone C# compilation), start Unity, request refresh/import, or enter Play Mode. User performs editor verification.

## Technical approach
Current plugin is spine-unity 4.2. New binary assets are Spine 3.6.39–3.6.53. Keep existing API consumers intact and supply a namespaced official 3.6 core for the new visuals. Do not overwrite the 4.2 package with an incompatible old API. New runtime rendering and gameplay animation adapter use the 3.6 data directly.

## Ownership
- root: coordination, 151-group resource import/definition assets, documentation, static delivery validation.
- spine_runtime: official isolated 3.6 core, definition/renderer components, shader and EditorWindow.
- unity_integration: roster mapping and visual prefabs/wrappers, gameplay animation bridge and UI preview connections.
- viewer_review: independent baseline/protection review, runtime/data/animation integration checks.

## Success and checks
151 valid definitions with source CRC/hash preservation and resolved atlas pages. 26 soldier mappings and all active team/level wrapper bindings. Real binary-derived animation/skin lists in editor. Static inspection of API consistency, lifecycle and exactly-once attack dispatch. Preserve configs/workbook/skills/gameplay data. Runtime rendering, compilation and all in-editor behavior remain explicit human gates.

## Risks
Legacy runtime conversion namespace/API compatibility; weighted meshes, clipping and draw-order; material blend/sorting; differing authored attack sequences; pool cancellation; UI preview framing. Static verification cannot establish compilation or live visual correctness.
