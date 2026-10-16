# Regional palette retrospective

The user wanted new palettes during assembly, not a global destructive recoloring of source assets. The work therefore uses copy-on-edit color resources and preserves every prior character and recipe. Encoded source sprites cannot be treated as display-color artwork: RG lookup coordinates, B lighting and SDF alpha remain intact.

Review found source-key collisions, save-time replacement of recolored lookups, filter-border hue retention, and explicit-white choices incorrectly treated as a no-op for near-white clusters. The corrected design distinguishes an empty/default palette from explicit color assignment, keys source regions deterministically, and preserves both resource lifetime and alpha. Small regions remain available in a separate foldout, with a locator instead of unproven anatomical labels.

Independent review and source-math fixtures complement each other; neither constitutes actual Unity execution. The no-Unity/compilation constraint remains an explicit delivery limit.

Promotion review: extended the existing Composed Character Assets standard with source-channel preservation, isolated generated color resources, deterministic region keys and white/filter-border/isolation checks. No new parallel standard or gameplay tint system was introduced.
