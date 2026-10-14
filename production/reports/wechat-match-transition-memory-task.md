# WeChat Match Transition Frame And Memory Peak Task

## Goal

Preserve the existing two-second match and three-second realtime watchdog while guaranteeing one rendered matched frame before full battle Addressables preload, preventing stale callbacks after close/re-entry, and reducing mini-game preload peak memory without changing gameplay or resource membership.

## Baseline

- `InitB` switches Match to VS and starts the full preload in the same frame.
- `matchLoadToken` is reset to zero, so a reused view can reuse a prior numeric token.
- The conservative match-stage preload defaults on and loads up to 16 assets while the later full preload can start three asset loads concurrently.
- Cancellation releases tracked handles, but the view contract does not explicitly bind timer/preload completion to a monotonically unique view session.

## Boundaries

- Keep match timing at 2s plus the existing 1s watchdog grace.
- Keep the battle resource key set and gameplay unchanged.
- Keep Xiaobing heap at the SDK-supported 496MiB absent device measurements.
- No WeChat/CDN upload, review, publication, or SVN commit.

## Implemented Plan

- Keep the 2s timer and 3s watchdog on one token-bound, idempotent transition gate; never reset the monotonic session token.
- Render the matched state for at least one frame before releasing Main and starting the complete fight preload.
- Remove the unowned matching-stage `loadAssets:true` preload. On WeChat only, serialize the complete preload and disable retry/fallback overlap; preserve Douyin behavior.
- Wait for the same Main unload operation to settle before rebuilding Main on cancel/timeout, and make the preloader own generation invalidation and handle cleanup.
- Retain the small BGM prewarm, but move it after Main unload. Do not change the resource key set, match duration, or 496MiB heap.

## Result

- Implementation and targeted Unity validation completed.
- Safe local WeChat 0.0.9 build succeeded with the confirmed CDN path, 18 bundles, and 496MiB initial memory. No upload/deploy step ran.
- Remaining gate: target-device visual timing, cancellation/re-entry, network timeout, and peak-memory validation.
