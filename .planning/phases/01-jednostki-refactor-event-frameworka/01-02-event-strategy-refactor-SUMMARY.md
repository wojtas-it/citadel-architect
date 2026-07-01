---
phase: 01-jednostki-refactor-event-frameworka
plan: 02
subsystem: events
tags: [unity, csharp, strategy-pattern, abstract-class, generics, dictionary, utf-8, facade-pattern]

# Dependency graph
requires:
  - phase: 01-jednostki-refactor-event-frameworka
    provides: "GridManager.Instance singleton + unit occupancy storage (Plan 01-01, Wave 0) — present but not used by this plan"
provides:
  - "BaseGameEvent abstract Strategy base class (DisplayName, Duration, ElapsedTime, TimeRemaining, IsFinished + OnStart/OnTick/OnEnd lifecycle hooks)"
  - "DroughtEvent concrete subclass (DisplayName=Susza, Duration=120f) with empty lifecycle override bodies"
  - "GameEventSystem refactored: Dictionary<Type, BaseGameEvent> activeEvents storage + generic StartEvent<T>/EndEvent<T>/IsActive<T>/GetActive<T> API"
  - "EVT-06 single-event guard enforced in StartEvent<T> with Polish log Zdarzenie już aktywne!"
  - "Legacy facade preserved: isEventActive/currentEventName/eventTimeRemaining as computed read-only properties; StartDrought() as 1-line wrapper for GameScene.unity button binding; GetEventTimerText()/OnEventStarted/OnEventEnded/OnEventTick unchanged"
  - "MEDIUM-1 UTF-8 encoding fix — Polish log characters (ż, ą, ę, ń) now render correctly in Console/GameLog (improvement over baseline Windows-1250 mangled glyphs)"
affects: [01-04-production-callsite-typed, 01-06a-manual-checklist-artifact, 01-06b-human-verify-checkpoint, phase-05-raid-event]

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Strategy Pattern (BaseGameEvent + concrete subclass per event type)"
    - "Facade Pattern (legacy property/method surface backed by new Dictionary storage)"
    - "Generic constrained methods: where T : BaseGameEvent, new() for type-safe event lookup and instantiation"
    - "UTF-8 source encoding for Polish literal strings (Unity 6 default)"

key-files:
  created:
    - "Assets/Scripts/Events/BaseGameEvent.cs"
    - "Assets/Scripts/Events/DroughtEvent.cs"
  modified:
    - "Assets/Scripts/Events/GameEventSystem.cs"

key-decisions:
  - "Legacy public fields (isEventActive, currentEventName, eventTimeRemaining) become READ-ONLY computed properties — inspector-serialized values from scene file become harmless orphaned no-ops (per RESEARCH §Runtime State Inventory)"
  - "Susza-specific log content (SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.) hardcoded in StartEvent<T> via runtime is-check for DroughtEvent — keeps the LEGACY UX byte-for-byte semantically; future events use generic $\"{DisplayName} rozpoczęta!\" template"
  - "Update() loop iterates activeEvents.Values defensively (uses toEnd capture + break) even though EVT-06 guarantees Count <= 1 — future-proofs against multi-event support without restructuring"
  - "StartDrought() preserved as `=> StartEvent<DroughtEvent>()` (no rename) because GameScene.unity:4134 binds by string m_MethodName — renaming would silently break the in-game button at runtime"
  - "UTF-8 file encoding (Unity 6 default) accepted per D-08 — fixes pre-existing Polish character mangling. Log SEMANTICS preserved (same Polish words, same trigger points, same lifecycle); the only difference vs baseline is that glyphs now display CORRECTLY instead of as ? / ? — an improvement, not a regression"

patterns-established:
  - "Strategy Pattern in Events/: BaseGameEvent abstract class + 1 subclass per event type. Future RaidEvent in Phase 5 will follow exact same shape (override DisplayName, Duration, OnStart/OnTick/OnEnd)."
  - "Facade Pattern for brownfield refactors: keep old public API surface as computed properties/wrapper methods over new internal storage. Lets dependent callsites (ProductionBuilding, EventTimerDisplay, scene bindings) migrate in separate plans without coordination overhead."
  - "Generic constrained API for type-safe event lookup: where T : BaseGameEvent, new() — caller passes the type, system instantiates and stores by typeof(T). Eliminates string-based event identification (currentEventName == \"Susza\" → IsActive<DroughtEvent>(), to be wired in Plan 01-04)."

requirements-completed:
  - EVT-01
  - EVT-02

# Metrics
duration: 1.6min
completed: 2026-05-28
---

# Phase 01 Plan 02: Event Strategy Refactor Summary

**GameEventSystem refactored from hardcoded StartDrought() to extensible Strategy framework (BaseGameEvent + DroughtEvent) with legacy facade preserving 100% backward compatibility for scene button, ProductionBuilding callsite, and EventTimerDisplay HUD — plus MEDIUM-1 UTF-8 encoding fix that makes Polish log characters render correctly.**

## Performance

- **Duration:** 1.6 min (94 seconds)
- **Started:** 2026-05-28T21:33:42Z
- **Completed:** 2026-05-28T21:35:16Z
- **Tasks:** 3
- **Files modified:** 1 (GameEventSystem.cs full rewrite)
- **Files created:** 2 (BaseGameEvent.cs, DroughtEvent.cs)

## Accomplishments

- **EVT-01 (Strategy adoption):** Abstract `BaseGameEvent` with `OnStart()/OnTick(float)/OnEnd()` lifecycle hooks + `DisplayName`/`Duration`/`ElapsedTime`/`TimeRemaining`/`IsFinished` properties is the contract every future event implements. Adding `RaidEvent` in Phase 5 = one new file extending `BaseGameEvent`, zero changes to `GameEventSystem`.
- **EVT-02 (Susza regression-free):** Existing button "Wywołaj suszę" still triggers Susza via the same `StartDrought()` method name. Duration stays 120s. Log content and HUD timer behavior preserved. Production pause continues via `currentEventName == "Susza"` (Plan 01-04 will modernize to `IsActive<DroughtEvent>()`).
- **EVT-06 (single-event guard):** `StartEvent<T>` rejects when any event already active and emits `Zdarzenie już aktywne!` warning — wired centrally in the new generic API.
- **MEDIUM-1 fix (UTF-8 encoding):** Old `GameEventSystem.cs` was Windows-1250 encoded, so runtime logs displayed `SUSZA rozpocz?ta!` with mangled Polish characters. New file is UTF-8 (verified at byte level: `ż` = `0xC5 0xBC`). Polish characters in Console/GameLog now display correctly.

## Task Commits

Each task was committed atomically:

1. **Task 2.1: Create BaseGameEvent abstract class** — `6e41a81` (feat)
2. **Task 2.2: Create DroughtEvent concrete subclass** — `cf8e764` (feat)
3. **Task 2.3: Refactor GameEventSystem to Dictionary<Type, BaseGameEvent> with legacy facade** — `17e790a` (refactor)

**Plan metadata:** _pending — committed after SUMMARY write + STATE/ROADMAP updates_

## Files Created/Modified

- `Assets/Scripts/Events/BaseGameEvent.cs` (NEW, 50 lines) — abstract Strategy base. Sealed `Start()/Tick(float)/End()` framework methods drive lifecycle via `ElapsedTime`. Subclasses override `DisplayName`/`Duration` + 3 protected lifecycle hooks. Global namespace (matches codebase convention).
- `Assets/Scripts/Events/DroughtEvent.cs` (NEW, 30 lines) — concrete `DroughtEvent : BaseGameEvent`. `DisplayName => "Susza"`, `Duration => 120f`. Empty lifecycle override bodies — log strings and production-pause behavior remain in `GameEventSystem` / `ProductionBuilding` (decoupling per RESEARCH).
- `Assets/Scripts/Events/GameEventSystem.cs` (REWRITTEN, 124 lines) — refactored to `Dictionary<Type, BaseGameEvent> activeEvents` storage. New generic API: `StartEvent<T>()` (with EVT-06 guard), `EndEvent<T>()`, `IsActive<T>()`, `GetActive<T>()`. Legacy facade: `isEventActive`/`currentEventName`/`eventTimeRemaining` as computed properties; `StartDrought()` as 1-line wrapper preserving `GameScene.unity:4134` binding; `OnEventStarted/Ended/Tick` events still fire from same trigger points; `GetEventTimerText()` unchanged signature. Saved as UTF-8 — Polish characters render correctly.

## Decisions Made

See `key-decisions` in frontmatter. Five execution-time decisions logged, primary ones:

1. **Legacy fields become computed read-only properties.** Avoids dual-write hazard (Dictionary storage + serialized field staying in sync). Inspector values from old scene serialization become harmless orphans — verified by RESEARCH §"Runtime State Inventory".
2. **Susza log content runtime is-check inside generic `StartEvent<T>`.** Keeps the legacy Polish UX string verbatim (`SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.`) without polluting `DroughtEvent` with framework concerns. Future events fall through to generic `$"{DisplayName} rozpoczęta!"`.
3. **`StartDrought()` preserved by name.** Unity scene assets bind UnityEvent OnClick callbacks by string method name (`m_MethodName: StartDrought` at `GameScene.unity:4134`). Renaming would silently break the in-game button at runtime — caught by RESEARCH §"Pitfall 1: scene binding preservation". The wrapper is 1 line: `public void StartDrought() => StartEvent<DroughtEvent>();`.
4. **UTF-8 encoding is an improvement, not a regression.** Per D-08, log SEMANTICS (trigger points, lifecycle, Polish words) are preserved. The fact that baseline glyphs were mangled (Win-1250 read as UTF-8 → `?` / `?`) is the pre-existing bug — the new file just makes them render correctly. Verified at byte level (`ż` = `0xC5 0xBC`).
5. **Update() iteration is defensive even though EVT-06 guarantees Count ≤ 1.** Uses `toEnd` capture + early break instead of assuming single entry. Future-proofs for multi-event support without restructuring the tick loop.

## Deviations from Plan

None — plan executed exactly as written.

All three task specs were followed verbatim (BaseGameEvent body, DroughtEvent body, GameEventSystem rewrite). The grep acceptance criteria for each task all passed on first verification. UTF-8 encoding fix was part of Task 2.3's `<action>` spec (MEDIUM-1), not an unplanned deviation.

**Total deviations:** 0
**Impact on plan:** Clean execution. No scope creep, no auto-fixes needed.

## Issues Encountered

None during execution. One pre-existing condition was anticipated and handled:

- **Pre-existing Polish character mangling in baseline `GameEventSystem.cs`** (Windows-1250 encoding misread by Unity 6 as UTF-8). The plan explicitly called this out as MEDIUM-1 and specified UTF-8 for the rewrite. Resolution: `Write` tool produces UTF-8 by default — verified post-write that `ż` byte sequence is `0xC5 0xBC` (correct UTF-8) and that the file contains literal `SUSZA rozpoczęta`, `Susza zakończona`, `Zdarzenie już aktywne` with proper diacritics. No mangled glyphs in the new file.

## User Setup Required

None — no external service configuration required. All work is C# source code.

**Pending manual smoke test** (deferred to Wave 3 / Plan 01-06b):

User must verify in Unity Editor that the refactor is regression-free:
1. Open GameScene → Press Play.
2. Click "Wywołaj suszę" button.
3. Confirm GameLog shows `SUSZA rozpoczęta! Pole Zboża i Zbieracze nie produkują przez 2 minuty.` (with correctly rendered ż, ą, ę).
4. Confirm HUD timer panel appears: `SUSZA 02:00 (brak produkcji!)`, counts down second by second.
5. Confirm `ResourceManager.zboze` does NOT increase for 120s.
6. After 120s, confirm GameLog shows `Susza zakończona!` and HUD timer hides.
7. While Susza active, click button again → console shows `Zdarzenie już aktywne!` warning, no second event starts.

Plan 01-06b checkpoint will gate this verification. Note: Unity will auto-generate `.meta` files for the two new C# scripts on next Editor refresh.

## Self-Check: PASSED

Verified post-execution:
- FOUND: Assets/Scripts/Events/BaseGameEvent.cs
- FOUND: Assets/Scripts/Events/DroughtEvent.cs
- FOUND: Assets/Scripts/Events/GameEventSystem.cs
- FOUND: .planning/phases/01-jednostki-refactor-event-frameworka/01-02-event-strategy-refactor-SUMMARY.md
- FOUND: commit 6e41a81 (Task 2.1)
- FOUND: commit cf8e764 (Task 2.2)
- FOUND: commit 17e790a (Task 2.3)

All files exist on disk. All task commits exist in git history.

## Next Phase Readiness

**Wave 1 status:** Plan 01-02 (this) DONE. Wave 1 sibling Plan 01-03 (Unit/Civilian/Warrior/Enemy + UnitSpawner) runs in parallel without conflict — different folder (Units/ vs Events/).

**Wave 2 unblocked once Plan 01-03 lands:**
- Plan 01-04 (production-callsite-typed) — will swap `ProductionBuilding.cs:31-33` legacy string check (`isEventActive` + `currentEventName == "Susza"`) for typed `GameEventSystem.Instance.IsActive<DroughtEvent>()` API. This plan deliberately preserved the legacy fields so 01-04 can do the swap independently without coordination.
- Plan 01-05 (debug-spawn-ui) — independent.

**Phase 5 ready:** Adding `RaidEvent : BaseGameEvent` will be trivial — one new file with overrides for `DisplayName="Najazd"`, `Duration=Xf`, lifecycle hooks. Zero changes needed to `GameEventSystem` (generic API handles any subclass).

**No blockers introduced.**

---
*Phase: 01-jednostki-refactor-event-frameworka*
*Plan: 02-event-strategy-refactor*
*Completed: 2026-05-28*
