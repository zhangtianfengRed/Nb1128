# PC Bad North asset integration retrospective

- Worked: independent pixel/source-binding audits caught semantic losses that reference-only checks could not. Protected snapshots separated authorized PC migration from user artwork/material edits. Existing Preview remains the single browser.
- Problems corrected: Windows casefold collisions, Texture aliases masquerading as Sprite identities, discarded visual aim curves, unused ship shader properties, and temporary hero composition objects left in the user scene.
- Reusable learning: source identity must include original file/path IDs; preserve transparent RGB for encoded textures; classify custom animation channels by actual consumer evidence; register generated assets in loaded scenes through Undo and dirty state instead of overwriting scene files.
- Validation: static independent review passed; Unity compilation/GPU/visual execution explicitly unrun under user constraint. Unknown Longship legacy properties remain documented source-only limitations.
- Promotion review: no additional standard change this turn. These asset-format-specific rules are already captured in the package README, reproducible import/verification scripts, catalogs and independent evidence. Their Unity behavior is not yet runtime-validated; avoid promoting an unverified portable rendering approximation into a repository-wide standard.
