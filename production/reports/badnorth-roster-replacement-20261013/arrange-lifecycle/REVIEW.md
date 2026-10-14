# Arrange teardown incident — independent review

Reviewer: `/root/review_integration`, independent review; no game implementation ownership. Date: 2026-10-14. Scope: the observed countdown → StopArrange chain, owned panel subscriptions, cached panel recreation, and FightBgCenter's two callbacks used by this same transition. No Unity launch or client compilation.

## Findings and status

1. **P1 — persistent countdown invoked an owner after its presentation was destroyed.** Actual Editor.log stack: `TimeManager.Tick → FightViewTop.OnChangeTime → FightMgr.OnStopArrange → FightPanel.OnStopArrange → destroyed FightScene/FightView/centers`. TimeManager is a DontDestroyOnLoad UnitySingleton and stores managed callback targets. The old Top.Hide did not remove its timers, and it had no OnDisable/OnDestroy cleanup. Latest log immediately before the 11:54:53 error burst records entering Play Mode with both Reload Domain and Reload Scene disabled; the initialization analytics timestamp is 11:54:47. Earlier errors involving BadNorthPreview do not establish that the latest burst was caused by opening that preview.

   Resolved in reviewed source: FightViewTop captures its TimeManager owner, removes all matching countdown/emote tasks on Hide, OnDisable, OnDestroy and phase termination, and deduplicates before starting either phase. Cleanup avoids creating a replacement TimeManager during destruction. OnChangeTime checks Unity liveness, logical display state and active/enabled state before forwarding into FightMgr. Normal active countdown completion retains the original arrange/attack calls.

2. **P1 — managed FightPanel outlived destroyed Unity view/scene and retained manager events.** A C# null-conditional call does not implement Unity destroyed-object equality; the old code logged `scene == null` then still invoked `scene?.OnStopArrange()`. PanelMgr caches plain managed panels across presentation destruction, so only skipping that callback would leave other event ownership and repeat-entry broken.

   Resolved in reviewed source: FightView signals destruction; its owning FightPanel removes all nine captured manager/UI event pairs and its delayed start, marks itself closed without calling gameplay/Hide or reporting another result, and invalidates deferred analytics. Dispose detaches the lifecycle signal and callbacks. A cached panel recreates missing view/scene before its next Show. StopArrange rejects a closed invocation snapshot, then uses explicit Unity `!= null` branches; active-owner missing-reference diagnostics remain visible.

3. **P1 — old FightBgCenter could still abort the next battle's StopArrange.** `FightBgMgr.StartNextCard` is an unguarded multicast event. A center destroyed during preparation retains `cardBatchFinished == false` / `cardBatchRunning == false`, so its stale `OnStartNextCard` subscriber calls StartCoroutine on a destroyed MonoBehaviour before the new subscriber can run. This matches the final MissingReferenceException in the same observed log chain. Its other owned callback, FightUIMgr.FightStartEffect → OnStartEffect, also accesses destroyed transforms. Initial three-file owner cleanup did not release these center subscriptions. Resolved and independently rereviewed in the fourth file: Show deduplicates and captures these two manager owners; Hide releases events before child teardown; OnDestroy only marks the owner closed and releases its captured subscriptions, without accessing destroyed child views or creating managers. Both handlers reject Unity-destroyed, closed or inactive owners before accessing transforms/coroutines.

## Additional compatibility inspection

- Recruit's eye button only toggles RoundSkillView's own mainContentRoot. Fight settings and ad pause use pause/timeScale; BaseFightView UI transitions translate the UI transform. No existing inspected temporary pause path deactivates FightViewTop/FightUI and expects an OnEnable timer resume. The new OnDisable cancellation therefore does not change these paths by source inspection; actual pause/recruit/ad lifecycle remains a runtime gate.
- Normal explicit FightPanel.Hide retains its existing analytics/music behavior. Destruction and Dispose cleanup do not duplicate that reporting or invoke destroyed scene methods.
- No role resources, material queue, native animation, skills, stats or global TimeManager scheduling algorithm were changed by this incident fix. The error burst does not prove why a role was invisible; this lifecycle repair and the earlier rendering repairs require separate acceptance.

## Verification limits and residual scope

The final targeted Python source validator was independently executed after all four files froze: PASS for timer cancellation and phase deduplication, nine panel event pairs, view-destruction and Dispose ownership, cached view/scene recreation, active countdown transitions/diagnostics, and two exact board event pairs with teardown/liveness handling. The assertions establish source ownership/control-flow structure; they do not execute Unity callback ordering, compile C#, or prove repeat-entry at runtime.

Other pre-existing centers (for example BulletCenter and SkillCenter) also release their manager subscriptions only through Hide. Their broader direct-destruction ownership was identified but is outside this observed StopArrange callback scope and was not refactored. Do not interpret this narrow approval as all scene lifecycle cleanup being complete.

User editor gates: compile/import; normal countdown and immediate-start transitions; leave during preparation and reenter; direct scene unload; repeated Play Mode entry with the existing reload options; settings/ad/recruit pause-resume; absence of stale StopArrange/FightBgCenter errors. No new runtime/visual recovery has been verified by this reviewer.

## Disposition

Independent static review PASS for the four-file observed countdown/panel/board callback scope; no outstanding actionable P0–P3 in this change. The repair cancels the actual owners, releases retained delegates and recovers cached presentation, rather than merely removing logs or swallowing initialization failures. The identified broader Bullet/Skill direct-destruction lifetime issue remains an explicit pre-existing residual outside this approval, and actual runtime acceptance remains pending.

