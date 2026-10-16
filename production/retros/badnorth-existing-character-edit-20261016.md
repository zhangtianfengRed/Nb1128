# Existing-work editor retrospective

- Worked: preserve native sample capabilities and recipes, keep optional complexity folded, and expose one part/image operation at a time. Separate implementation and independent review protected existing assets while integrating the new helper.
- Findings: constant-UV custom equipment only supports a solid color until its instance receives usable UVs. An initial export path returned the pre-override image; it now uses the effective output. Review also caught unchecked persistence, legacy update permission, JPEG handling and culture-dependent identity formatting.
- Verification: source checks and frozen-file hashes are useful protection evidence; actual triangle-interior pattern samples establish more than UV range alone. Neither substitutes for Unity compilation, rendering or save/reload tests, which were explicitly not run.
- Promotion: added project asset-standard requirements for private per-work texture inputs, effective appearance export, alpha/encoding preservation and meaningful UV texture support. No general workflow standard change needed.
- Residual: native shared UVs constrain independent painted faces; actual Editor import, serialized update recovery, animation visuals and user experience remain manual/Unity validation work.
