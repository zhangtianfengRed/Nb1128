# Arrange lifecycle repair

Implementation owner: `/root/implement_battle`. Date: 2026-10-14. No client compiler or Unity launch invoked.

Existing Editor.log at `C:/Users/admin/AppData/Local/Unity/Editor/Editor.log` records a fresh `Assets/Scenes/Main.unity` load before the 11:54:53 chain: `TimeManager.Tick -> FightViewTop.OnChangeTime -> FightMgr.OnStopArrange -> FightPanel.OnStopArrange`, ending in destroyed scene/view/map components. This demonstrates a surviving callback invoking destroyed presentation; its relationship to invisible characters remains unproven.

`TimeManager` persists across scenes and retains delegates. `FightViewTop.Hide` previously removed event listeners without cancelling countdown/emote timers, and had no disable/destroy cleanup. `FightPanel` is a managed object cached by `PanelMgr`; `BasePanel.Dispose` destroys presentation without calling `Hide`, while manager event removal existed only in `FightPanel.Hide`.

Changes:

- Top captures its timer/event owners. Hide, disable, destroy and phase completion remove all owned timer duplicates; new phases cancel previous callbacks before scheduling. Lifecycle callbacks reject destroyed, hidden or disabled owners before gameplay calls. No singleton is created during cleanup.
- View destruction notifies its managed panel. Panel clears captured event owners and pending start timer on destruction, Hide and Dispose. Dispose detaches view destruction callback; destruction does not submit result analytics or run gameplay on destroyed scenes.
- Cached panels recreate missing scene/view presentation before Show. The normal Show, Hide analytics/music and active countdown transitions remain in place.
- StopArrange rejects a closed panel's already-captured event invocation and uses Unity liveness checks for scene/view. Active missing-dependency diagnostics and exception reports remain present.

An additional exact logged delegate, `FightBgMgr.StartNextCard -> FightBgCenter.OnStartNextCard`, also survived direct destruction and could abort the new board's multicast invocation by trying to start a coroutine on its destroyed owner. FightBgCenter now captures/removes its two event owners on Show deduplication, Hide and direct destroy. It does not run child Hide during destruction; callback entry checks Unity liveness for a previously captured invocation. Other centers and unrelated Bullet/Skill lifecycles were not broadly changed.

Baseline copies of the four modified scripts are in `baseline/`. `verify-lifecycle.py` performs read-only source checks for timer ownership, all nine panel and two board event subscribe/unsubscribe pairs, disposal, scene destruction and cached panel recreation. It passed using bundled Python. Brace checks passed. These checks are static and do not exercise Unity lifecycle ordering.

Manual validation remains: normal arrange countdown and manual start; hide/dispose during arrange; scene replacement while a countdown is pending; returning to Main then entering another fight with domain reload disabled; no old callback or duplicate events; normal result analytics unchanged. Independent review is tracked separately.
