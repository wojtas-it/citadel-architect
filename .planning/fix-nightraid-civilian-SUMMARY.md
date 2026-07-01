# Fix: night go-home queue race vs raid (civilians sent to sleep mid-raid)

## Scope

Single file edited: `Assets/Scripts/Core/SettlerRegistry.cs`. Nothing else touched.

## The bug (already diagnosed, not re-investigated)

The night routine (`HandlePhaseChanged`, Night branch) enqueues every settler into
`movementQueue`. The queue is drained later, staggered across frames, by
`ProcessMovementQueue`, which in the night case issues `c.ReturnHome()` (= go home to
sleep) for each entry.

`HandlePhaseChanged` already has a correct raid guard: it early-returns when
`GameEventSystem.Instance.IsActive<RaidEvent>()` is true, so a raid that is already
active at dusk prevents anyone from being enqueued. That guard is KEPT, unchanged.

The hole: a raid can become active AFTER the night batch was enqueued but BEFORE the
queue finishes draining (it drains over several frames). The `HandlePhaseChanged` guard
cannot help already-queued entries, so those civilians were still being sent home to
sleep in the middle of a raid - pulling defending/hiding-eligible civilians off the
field mid-fight.

## The fix (one race closed)

1. Added a private helper with the SAME semantics as the existing `HandlePhaseChanged`
   guard:

   `bool RaidActive() => GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();`

   (No equivalent helper existed before - grep confirmed; no duplicate introduced.)
   `IsActive<T>()` confirmed in `GameEventSystem.cs` (line 94).

2. In `ProcessMovementQueue`, inside the NIGHT / go-home-to-sleep branch (the `else`
   of `queueIsDawn`), re-check `RaidActive()` immediately BEFORE issuing the sleep
   order, and SKIP that civilian if a raid is active:
   - The entry is still dequeued normally (Dequeue happens at the top of the loop), so
     there is no infinite loop and the queue keeps draining within budget.
   - On a positive re-check we `continue` - we do NOT call `LeaveBuilding`, do NOT set
     `ReturningHome`, and do NOT call `ReturnHome()` for that entry.
   - The civilian's correct post-raid state is resolved later by the existing
     post-raid reconciliation (`CivilianRaidController.OnRaidEnd` -> Civilian
     EndHide/EndDefend IsNight branches), which was NOT touched.

Only ADDED code; existing control flow matched exactly. ASCII-only additions; file
encoding (Windows-1250) and the existing Polish-diacritic comments left as-is. Braces
verified balanced; single `RaidActive()` declaration.

## What was deliberately NOT changed

- `HandlePhaseChanged` raid early-return guard: KEPT as-is (correct).
- Warrior behavior: warriors have NO night routine and only return at raid end. That is
  CORRECT and was NOT modified. When you re-test, expect warriors to stay deployed
  through the night during a raid and to return only when the raid ends - no change.
- Post-raid reconciliation (`Civilian.EndHide` / `EndDefend` IsNight branches that send
  civilians to sleep after a raid ENDS at night): CORRECT, NOT touched.
- No `.unity` scenes, no planning state files, no other stream's files were touched.

## UNITY STEPS FOR USER

NONE. Pure C# logic change in an existing MonoBehaviour method; no new fields, no
Inspector wiring, no scene edits, no prefab changes. Just let Unity recompile.

## Re-test expectation

Trigger a raid that starts during the night go-home window (or right after dusk while
the staggered queue is still draining): civilians that were already queued for sleep
should NOT walk home / disappear into houses once the raid is active; they remain
available to hide/defend. Warriors behave exactly as before (stay out until raid end).
