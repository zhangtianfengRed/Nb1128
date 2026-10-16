# Incremental independent findings

Reviewer review_restore; static review, no Unity execution.

1. Open: ColorBlocks slot key has renderer/material/property and pixel membership but no source appearance identity. Two different source textures/helmet variants with equal region geometry can reuse a saved choice. Root independently identified the same issue; owner is adding stable source identity. Runtime instance IDs are unsuitable.
2. Resolved in current Creator: do not unconditionally replace edited _PartTex with saved Parts.png. Remap only exact composed texture references across owned materials; persist palette non-material resources before their referring materials.
3. Resolved in current Panel: backend Chinese kind 身体 must not be displayed as 装备; backend unsupported-input warnings must be shown.
4. Pending evidence: alpha-zero RGB filter border. Current partition labels only positive-alpha pixels after seed expansion. Parts.png contains114 colored zero-alpha texels immediately adjacent to positive-alpha pixels; original PartTex contains1968. Actual reachable bilinear samples need verification for retained original hue when a block is whitened; preserve alpha/SDF rather than filling alpha.
5. Scope note: ProjectSettings currently Gamma (m_ActiveColorSpace:0). New RGBAFloat linear texture math must not be described as validated for Linear mode; source sRGB textures and gamma-to-linear conversion require an explicit policy.
6. No current 13-PC-clip evidence of renderer visibility or RGB-color curves: search found no m_Enabled/m_IsActive/m_Color.rgb/material._Tint curve among those animations. Thus initial active-renderer filtering is not presently established as a regression for these curated roles; do not expand scope speculatively.

Await actual region counts/visible slot atlas, independent default/one-slot/white pixel tests, current implementation fixes and persistence fixtures before final review.
