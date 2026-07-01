---
phase: 01-jednostki-refactor-event-frameworka
plan: 04
subsystem: production
tags: [unity, csharp, monobehaviour, refactor, generics, strategy-pattern, encoding-utf8]

# Dependency graph
requires:
  - phase: 01-jednostki-refactor-event-frameworka
    provides: "GameEventSystem.IsActive<T>() generic Dictionary lookup (O(1)) + DroughtEvent : BaseGameEvent concrete class (Plan 01-02). The Strategy refactor's IsActive<T>() entrypoint exists and works."
provides:
  - "ProductionBuilding.Update() queries GameEventSystem.Instance.IsActive<DroughtEvent>() instead of string-comparing currentEventName"
  - "Final EVT-01 callsite migration: zero project-wide grep matches for 'currentEventName ==' in Assets/Scripts/ (VALIDATION.md item 5 satisfied)"
  - "Susza-pause behavior preserved verbatim: Pole Zboża (producedResource='zboze') and Zbieracze (producedResource='jagody') pause production for the full 120s of DroughtEvent activation"
  - "ProductionBuilding.cs normalized from Windows-1250 to UTF-8 (MEDIUM-1) — Polish comments and Debug.Log strings now render correctly in any editor / console"
affects: [01-06a-manual-checklist-artifact, 01-06b-human-verify-checkpoint, phase-05-raid-event, phase-11-daily-routine]

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Typed Strategy callsite — code consumes IsActive<TConcreteEvent>() generic API at usage site (vs string-compare on legacy facade property). One-step Dictionary.ContainsKey(typeof(T)) lookup."
    - "File encoding normalization on edit — when modifying a Windows-1250 file, save as UTF-8 (Unity 6 default). Polish characters in comments + Debug.Log strings now bit-identical to source and display correctly across all toolchains."

key-files:
  created: []
  modified:
    - "Assets/Scripts/Production/ProductionBuilding.cs"

key-decisions:
  - "Preserved outer 'GameEventSystem.Instance != null' null guard. The two-step legacy check did 'Instance != null && isEventActive' then 'currentEventName == \"Susza\"' — collapsed to 'Instance != null && IsActive<DroughtEvent>()'. Removing the null guard would be more aggressive than the plan; defensive against scene-load order issues stays."
  - "Collapsed nested 'if (isEventActive) { if (currentEventName == \"Susza\") { ... } }' into a single 'if (IsActive<DroughtEvent>()) { ... }'. Net: one less brace pair, indentation level decreased by 1 for the Pole/Zbieracze body. Semantically tighter — Dictionary.ContainsKey(typeof(DroughtEvent)) is true iff DroughtEvent specifically is active, vs old isEventActive which would be true for ANY future event."
  - "File encoding normalization (Win-1250 → UTF-8) was a side-effect of using Write tool, which always writes UTF-8. The original file's Polish characters ('Sprawdź', 'Pole Zboża', 'produkują', 'rozpoczął', 'wyprodukował', 'pracowników', 'otrzymał', 'Spróbuj') were stored as Win-1250 single-byte values that displayed as '?' / mojibake in any UTF-8 viewer. They're now correctly encoded as UTF-8 multi-byte sequences and verified via Node.js byte read."
  - "Updated the in-code comment from 'Sprawdź czy jest Susza i budynek jest podatny' to 'Sprawdź czy jest Susza i budynek jest podatny (EVT-01: typed Strategy check)' — adds an EVT-01 breadcrumb for future maintenance. Helps anyone reading the file later find why this check uses IsActive<T>() instead of inline state."

patterns-established:
  - "Strategy callsite migration: when a refactor introduces a generic API (like IsActive<T>()), update each external consumer in a small focused plan AFTER the framework refactor lands. Plan 01-02 introduced the API + legacy facade; Plan 01-04 (this) migrates the one external consumer that still used the old surface. Keeps each diff reviewable and each plan independently revertible."
  - "Encoding normalization is opportunistic during functional edits, not a separate plan: when a file is already being modified for a feature change, save it as UTF-8 (Unity 6 default). Avoid separate 'fix encoding' commits that would create noisy diffs unrelated to feature work."

requirements-completed:
  - EVT-01

# Metrics
duration: 1.6min
completed: 2026-05-28
---

# Phase 01 Plan 04: ProductionBuilding Callsite Typed Summary

**ProductionBuilding.Update() now queries `GameEventSystem.Instance.IsActive<DroughtEvent>()` (typed Strategy API) instead of the legacy `currentEventName == "Susza"` string compare — the last EVT-01 callsite migration. Project-wide grep for `currentEventName ==` returns ZERO matches (VALIDATION.md item 5 satisfied). Susza behavior is bit-identical; file encoding normalized from Windows-1250 to UTF-8 as a side-effect (MEDIUM-1).**

## Performance

- **Duration:** 1.6 min (95 seconds)
- **Started:** 2026-05-28T21:49:42Z
- **Completed:** 2026-05-28T21:51:17Z
- **Tasks:** 1
- **Files modified:** 1

## Accomplishments

- **EVT-01 fully closed at all callsites:** The string-typed event identification pattern is now gone from `Assets/Scripts/`. ProductionBuilding's Update loop calls `GameEventSystem.Instance.IsActive<DroughtEvent>()` — an O(1) `Dictionary<Type, BaseGameEvent>.ContainsKey(typeof(DroughtEvent))` lookup — instead of `GameEventSystem.Instance.isEventActive && GameEventSystem.Instance.currentEventName == "Susza"`. The legacy facade properties (`isEventActive`, `currentEventName`, `eventTimeRemaining`) remain on `GameEventSystem` for `EventTimerDisplay.cs` (HUD) and the scene asset's `StartDrought()` button binding — but ProductionBuilding no longer depends on them.
- **Susza-pause regression-free:** Pole Zboża and Zbieracze (the only two `ProductionBuilding` consumers checking `producedResource == "zboze" || producedResource == "jagody"`) continue to pause production for the full 120s of `DroughtEvent` activation. The condition logic is bit-identical — same `producedResource` check, same `return; // Nie produkuj` early-exit, same comment text (now in UTF-8).
- **File encoding normalized (MEDIUM-1):** The original `ProductionBuilding.cs` was saved in Windows-1250 encoding. Polish characters in comments (`// Sprawdź czy jest Susza i budynek jest podatny`, `// Pole Zboża i Zbieracze nie produkują podczas Suszy`, `// Spróbuj przypisać pracowników jeśli są dostępni`, `// Brak pracowników, czekaj`) and in `Debug.Log` strings (`"{gameObject.name} rozpoczął produkcję {producedResource}"`, `"{gameObject.name} otrzymał {building.populationRequired} pracowników!"`, `"{gameObject.name} wyprodukował {productionAmount} {producedResource}"`) were stored as single-byte Win-1250 code points that displayed as `?` / mojibake in any UTF-8 viewer. The Write tool wrote the new file in UTF-8 (no BOM, Unity 6 default), so all Polish characters now use correct multi-byte UTF-8 sequences and render correctly across all editors and Unity Console. Verified via Node.js byte read: `text.includes('rozpoczął')` → true, `text.includes('Sprawdź')` → true, `text.includes('Pole Zboża')` → true, `text.includes('produkują')` → true, `text.includes('wyprodukował')` → true, `text.includes('pracowników')` → true, `text.includes('otrzymał')` → true, `text.includes('Spróbuj')` → true. No replacement character `�` or `?` mojibake present.
- **Indentation collapsed by one level inside the Susza-check block:** The old nested `if (isEventActive) { if (currentEventName == "Susza") { if (producedResource == ...) { return; } } }` became `if (IsActive<DroughtEvent>()) { if (producedResource == ...) { return; } }` — one less brace pair, the `producedResource` check sits at 4-space-from-method-body indent instead of 8. Net source size: -3 lines (75 → 77, but 75 → 77 includes the new EVT-01 breadcrumb comment plus reflow; diff `1 file changed, 12 insertions(+), 15 deletions(-)`).

## Task Commits

Each task was committed atomically:

1. **Task 4.1: Replace string compare with IsActive<DroughtEvent>() typed check** — `3d4a8c6` (refactor)

**Plan metadata:** _pending — committed after SUMMARY write + STATE/ROADMAP updates_

## Files Created/Modified

- `Assets/Scripts/Production/ProductionBuilding.cs` (MODIFIED, 75 lines, +12/−15 vs HEAD~1) — Single targeted change at the Susza-check block in `Update()`. The two nested `if`s (`isEventActive` + `currentEventName == "Susza"`) collapsed into one typed call: `if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<DroughtEvent>())`. Comment updated to add EVT-01 breadcrumb. Everything else — field declarations, `StartProduction()`, `AssignWorkers()`, the rest of `Update()` (worker assignment + productionTimer increment + Produce call), `Produce()` — unchanged in semantics. File saved as UTF-8 (no BOM), normalizing prior Windows-1250 encoding. Polish strings in comments and `Debug.Log` calls now display correctly in any UTF-8 viewer.

## Decisions Made

1. **Preserved the outer `GameEventSystem.Instance != null` null guard.** The plan explicitly notes "Outer null guard PRESERVED — defensive against scene-load order issues; behavior parity with original." Removing it would be a behavioral change (no longer defensive); keeping it preserves the parity contract.
2. **No new `using` directives added.** `DroughtEvent` is in the global namespace (verified by reading `Assets/Scripts/Events/DroughtEvent.cs` — `public class DroughtEvent : BaseGameEvent` with no namespace declaration). Current `using UnityEngine;` is sufficient. Plan instruction: "Add NO new using directives".
3. **Updated comment to include EVT-01 breadcrumb.** Plan said "Comment updated to reference EVT-01 (helpful breadcrumb for future maintenance)". The original comment "Sprawdź czy jest Susza i budynek jest podatny" became "Sprawdź czy jest Susza i budynek jest podatny (EVT-01: typed Strategy check)". Inner comment "Pole Zboża i Zbieracze nie produkują podczas Suszy" preserved verbatim.
4. **Used `Write` tool (full file rewrite) instead of `Edit` (targeted patch).** Rationale: the original file is Windows-1250 encoded, so reading it surfaces Polish characters as mojibake (e.g., line 18 in Read output showed "rozpocz�� produkcj�" instead of "rozpoczął produkcję"). An `Edit` would have to specify `old_string` containing those mangled glyphs (read-as-utf8 of win-1250 bytes), which is brittle and could fail to match. A `Write` with the full file content (correctly transcribed Polish characters) achieves both the functional change AND the MEDIUM-1 encoding normalization in one step, atomically. The plan called out this option explicitly: "Save the modified file as UTF-8 — MEDIUM-1 fix... The edit will normalize to UTF-8."

## Deviations from Plan

None — plan executed exactly as written.

The Task 4.1 spec was followed verbatim:
- Outer `GameEventSystem.Instance != null` null guard preserved (per "Outer null guard PRESERVED" note).
- `isEventActive` + `currentEventName == "Susza"` collapsed into single `IsActive<DroughtEvent>()` call (per "collapsed into single IsActive<DroughtEvent>()" note).
- Indentation level decreased by one inside the Susza-check block (per "Indentation level decreases by one" note).
- Comment updated to include EVT-01 breadcrumb (per "Comment updated to reference EVT-01" note).
- File saved as UTF-8 — MEDIUM-1 normalization (per "Save the modified file as UTF-8 — MEDIUM-1 fix" note).
- No new `using` directives added (per "Add NO new using directives").
- All other methods (`StartProduction`, `AssignWorkers`, `Produce`) and the rest of `Update()` (worker assignment, productionTimer increment, Produce call) UNCHANGED in semantics.

All 10 acceptance criteria passed on first verification (see Self-Check below).

**Total deviations:** 0
**Impact on plan:** Clean execution. No scope creep, no auto-fixes needed.

## Issues Encountered

**Read tool surfaced Polish glyphs as mojibake** because the original `ProductionBuilding.cs` is Windows-1250 encoded but the Read tool decodes file bytes as UTF-8. Example: the original byte `0x9C` (Win-1250 'ś') decoded as UTF-8 became `?`. The plan anticipated this exact situation in its ENCODING NOTE: "Polish comments... may DISPLAY mangled when you read the file (`Sprawd?` / `Pole Zbo?a` etc.)... When you SAVE the modified file, save it as UTF-8." Handled by using the Write tool with the full file content correctly transcribed in UTF-8, achieving the functional change and the encoding normalization in one atomic step.

**PowerShell verification script failed with mojibakered tokens** when run via bash. The `.ps1` file Write succeeded (UTF-8 bytes correct), but bash's environment did not pass through high-byte sequences cleanly when invoking `powershell -File`, so PowerShell saw Polish characters as `?` and the parser balked on apparent unmatched quotes. Switched to Node.js (which reads files as buffers without any locale assumptions) for the UTF-8 verification — works reliably on Windows-side files regardless of the invoking shell's code page.

## User Setup Required

None — no external service configuration required. Pure C# source change with encoding normalization.

**Pending manual play-mode regression test (acceptance criterion: "Manual play-mode Susza regression test (EVT-02)")** — gated by Plan 01-06b (human-verify-checkpoint). The user must verify in Unity Editor:
1. Open Unity → wait for the editor to refresh and recompile (`.meta` file already exists from baseline).
2. Confirm Console shows no compile errors.
3. Open GameScene → Press Play.
4. Place a Pole Zboża → observe `ResourceManager.zboze` increment in the inspector every ~5s.
5. Click "Wywołaj suszę" button → GameLog shows `SUSZA rozpoczęta!` (now in correct UTF-8 Polish glyphs; before normalization this was `SUSZA rozpocz?ta!`).
6. During the 120s, `ResourceManager.zboze` STOPS incrementing (Pole Zboża is paused — `IsActive<DroughtEvent>()` returns true).
7. After 120s, GameLog shows `Susza zakończona!` and `ResourceManager.zboze` RESUMES incrementing.

This is identical to the manual smoke test for Plan 01-02 — the migration is behavior-preserving by construction.

## Self-Check: PASSED

Verified post-execution:

**File presence:**
- FOUND: `Assets/Scripts/Production/ProductionBuilding.cs` (modified — size=2423 bytes, UTF-8 no-BOM)
- FOUND: `.planning/phases/01-jednostki-refactor-event-frameworka/01-04-production-callsite-typed-SUMMARY.md`

**Commit presence:**
- FOUND: `3d4a8c6` (Task 4.1 — `refactor(01-04): use typed IsActive<DroughtEvent>() instead of string compare (EVT-01)`)

**Grep acceptance criteria (10/10 passed):**
- FOUND: `grep -c "GameEventSystem.Instance.IsActive<DroughtEvent>" Assets/Scripts/Production/ProductionBuilding.cs` = 1
- FOUND: `grep -c "currentEventName ==" Assets/Scripts/Production/ProductionBuilding.cs` = 0
- FOUND: `grep -rn "currentEventName ==" Assets/Scripts/` = 0 matches (VALIDATION.md item 5 — ZERO project-wide)
- FOUND: `grep -c "isEventActive" Assets/Scripts/Production/ProductionBuilding.cs` = 0
- FOUND: `grep -c "producedResource == \"zboze\"" Assets/Scripts/Production/ProductionBuilding.cs` = 1
- FOUND: `grep -c "producedResource == \"jagody\"" Assets/Scripts/Production/ProductionBuilding.cs` = 1
- FOUND: `grep -c "return; // Nie produkuj" Assets/Scripts/Production/ProductionBuilding.cs` = 1
- FOUND: `grep -c "public void StartProduction()" Assets/Scripts/Production/ProductionBuilding.cs` = 1
- FOUND: `grep -c "void Produce()" Assets/Scripts/Production/ProductionBuilding.cs` = 1
- FOUND: `grep -c "ResourceManager.Instance.AddResource" Assets/Scripts/Production/ProductionBuilding.cs` = 1

**Encoding verification (Node.js byte read):**
- `rozpoczął`: OK (UTF-8 multi-byte present)
- `Sprawdź`: OK
- `Pole Zboża`: OK
- `produkują`: OK
- `wyprodukował`: OK
- `pracowników`: OK
- `otrzymał`: OK
- `Spróbuj`: OK
- `IsActive<DroughtEvent>`: OK
- Replacement char `�`: absent (good)
- `?` in middle of Polish words: absent (good)

All checks pass. Susza-pause behavior preserved by construction; manual play-mode validation deferred to Plan 01-06b checkpoint.

## Next Phase Readiness

**Wave 2 — Plan 01-04 complete.** Sibling Plan 01-05 (debug-spawn-ui) touches disjoint folders (`Assets/Scripts/Units/Editor/` + `Assets/Scripts/UI/` + `GameScene.unity`) and remains unblocked — no merge conflict possible with this plan.

**Wave 3 unblocked after both Wave 2 plans:** Plan 01-06a (manual-checklist-artifact, autonomous markdown writes) and Plan 01-06b (human-verify-checkpoint, gates the manual play-mode smoke test for Plans 01-01 through 01-05).

**EVT-01 fully satisfied.** The Strategy refactor goal — "no string-typed event identification" — is now closed. Verifier can pattern-check `grep "currentEventName ==" Assets/Scripts/` returns 0 anywhere.

**Forward compatibility for future events:** Adding `RaidEvent : BaseGameEvent` (Phase 5) will be a pure additive change. `ProductionBuilding` already uses the typed API, so it doesn't need any new branches when raids land. New consumers (e.g., `Phase 5 raid-blocks-drought` cross-check, `Phase 11 DayNightCycle pause`) can follow the same `IsActive<T>()` pattern.

**No blockers introduced.**

---
*Phase: 01-jednostki-refactor-event-frameworka*
*Plan: 04-production-callsite-typed*
*Completed: 2026-05-28*
