# Project Stage Report and workflow

Stage: production/polish integration. Evidence: playable project has 156 configured unit prefab addresses, 90 mapped Bad North visual wrappers, dedicated preview scene and authored Priest, with user-reported visual adjustments still underway. This is not an empty asset import.

Apply modify-existing-system workflow: inventory raw PC assets and original animation binding facts; snapshot current destination; map source identities to stable target assets; adapt visual components, textures, shader inputs and clips; synchronize per-character preview and battle consumers; independently audit source coverage and destination reference closure; document runtime/visual gates.

Main risks are source-version differences, incorrect sprite reconstruction, custom-script animation bindings, unresolved hashed paths, GUID churn breaking existing consumers, material render-order regressions, and overwriting authored or unrelated local edits. Raw PC shaders are source evidence, not portable replacements for the project's working shaders without adaptation. PC precedence concerns the source artwork/geometry/animation data, while target compatibility fixes must remain effective.

Do not constrain discovery to the prior thirteen soldiers; inventory all PC prefab roots and controller dependencies. Keep ship assets organized in their existing Ships structure when encountered. Account for all extracted character clips, including ragdoll/death/secondary-layer clips, with evidence for every adaptation decision.

Validation: compare source-to-target manifests, texture pixels and metadata, native hierarchy/TRS, curve values/path and CRC binding consistency, controller layer/clip availability, stable GUIDs and consumer closure, existing game configuration hashes and authored Priest hashes. Inspect representative renders where feasible. Compilation/Console/runtime and subjective visual acceptance are distinct gates and remain unproven without running Unity.
