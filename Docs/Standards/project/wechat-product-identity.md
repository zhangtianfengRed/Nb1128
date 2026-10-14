# WeChat product identity isolation

## Scope

- Project: numberBattle
- Type: project-level standard

## Trigger

New product configuration and branding for a shared runtime.

## Problem Or Context

One shared game builds multiple WeChat products. Reusing a logo file or a prior product's commercial IDs can silently cross-brand or misattribute data.

## Standard

Use each product's own BuildTool asset, AppID-scoped Loading entry, sibling logo bitmap and CDN prefix. Never borrow another product's ad/analytics IDs when new IDs are unavailable. Keep upload keys outside the workspace and AppSecret out of client assets. Preserve the existing BuildTool release process.

## Implementation Pattern

- Product fact table: Docs/WeChatProductVariants.md (single source for named product mappings).
- Existing PlatformUINodeVisibility implements mutually exclusive branding; do not fork runtime or overwrite sibling artwork.
- No-analytics products require both omitted SDK injection and inactive reporting entry points; deliberate shared inert bridge code is not an SDK integration.
- Imagegen transparency must be verified as real alpha, not a painted checkerboard. Preserve image aspect for new differently-sized artwork.
- For apparent duplicate logos, inspect both scene visibility and pixels in the referenced texture. A single visible node can still contain baked-in old lettering; do not conceal it with a straight crop.
- Preserve legacy platform/AppID exclusions when changing a single visibility rule; an enabled single rule takes precedence over legacy rules. Regress all configured products after shared Loading changes.

## Validation

Run three-product scene/config tests and reporting opt-out regression, then verify final generated identity, resource URL closure, remote hashes and development upload receipt. Actual logo presentation/gameplay remain human gates.

For branding repairs, inspect the final exported package texture as well as a rendered Loading preview. Open the preview itself: successful rendering API calls or a log marker do not establish visible content. Distinguish Editor previews from phone screenshots and runtime visibility from physical asset stripping.

## Promotion Check

Project-level because this depends on numberBattle BuildTool, scene brand rules and commercial adapters; does not replace repository workflow rules.
