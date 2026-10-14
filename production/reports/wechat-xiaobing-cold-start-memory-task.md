# WeChat Xiaobing Cold-Start Memory Repair Task

## Goal

Resolve the native WeChat `运行内存不足` termination observed about nine seconds into a cold start, without uploading or publishing anything.

## Scope

- Apply a Xiaobing-only Unity Heap override during WeChat export.
- Persist the confirmed `static2.zcoregames.com/xiaobingclg2026` production CDN base in the Xiaobing config and verify export-time SDK settings are restored by readback rather than best effort.
- Make both immediate Shop/Solider/Gem dependency prewarm and the one-second UI Load prewarm explicit opt-ins, disabled in the shipped Main scene.
- Disable release game debug and persistent file logging while preserving Editor/Development Build controls.
- Prevent duplicate first-day Shop/DailyReward refresh and suppress expected empty-pool warnings without restoring a full-character fallback.

## Evidence-Based Choice

The old SDK config uses 768MiB. `WXConvertCore` warns that values at or above 500MiB have a high startup-failure probability on 32-bit Android and iOS normal mode. The SDK editor recommends 496MiB for medium/light games, so this task uses 496MiB rather than the initially considered 512MiB.

## Non-Goals

- No WeChat/CDN upload, review submission, release, or SVN commit.
- No Addressables group redesign or asset-quality changes.
- No fallback from an empty unlocked-character pool to the full configured roster.
- No forced `wx.setEnableDebug` call; persisted host vConsole remains a device-side test precondition.
