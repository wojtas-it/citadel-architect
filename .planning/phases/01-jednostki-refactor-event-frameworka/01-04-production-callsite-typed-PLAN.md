---
phase: 01-jednostki-refactor-event-frameworka
plan: 04
type: execute
wave: 2
depends_on:
  - 02
files_modified:
  - Assets/Scripts/Production/ProductionBuilding.cs
autonomous: true
requirements:
  - EVT-01
requirements_addressed:
  - EVT-01
must_haves:
  truths:
    - "ProductionBuilding.Update() queries GameEventSystem.Instance.IsActive<DroughtEvent>() instead of string-comparing currentEventName"
    - "Susza behavior preserved: Pole Zboża and Zbieracze still pause production for 120s when Susza is active"
    - "After this plan there are ZERO grep matches for 'currentEventName ==' in Assets/Scripts/"
  artifacts:
    - path: "Assets/Scripts/Production/ProductionBuilding.cs"
      provides: "Updated production-pause check using typed Strategy API"
      contains: "GameEventSystem.Instance.IsActive<DroughtEvent>()"
  key_links:
    - from: "ProductionBuilding.Update()"
      to: "GameEventSystem.IsActive<DroughtEvent>()"
      via: "Replaces string compare 'currentEventName == \"Susza\"' at lines 31-41"
      pattern: "GameEventSystem\\.Instance\\.IsActive<DroughtEvent>"
---

<objective>
Replace the fragile string compare `currentEventName == "Susza"` in ProductionBuilding.cs:33 with the typed Strategy API `GameEventSystem.Instance.IsActive<DroughtEvent>()`. This is the final EVT-01 acceptance criterion (per VALIDATION.md item 5: "Optional grep check: `Grep 'currentEventName ==' Assets/Scripts` should return zero matches").

Purpose: Eliminate the last string-typed event identification site. Verifies the Strategy refactor is truly complete (Plan 02 introduced the generic API; this plan exercises it from the one external consumer that still used the old surface).

Output: One file edited — `Assets/Scripts/Production/ProductionBuilding.cs` lines 27-42 (Susza-check block).
</objective>

<execution_context>
- Depends on Plan 02 (GameEventSystem refactor + DroughtEvent class must exist)
- Wave 2 sibling: Plan 05 (Editor menus + Raid button) — touches disjoint files (UI/, Units/Editor/, GameScene.unity), no conflict
- Plan 06 (verification artifact) depends on this plan
</execution_context>

<context>
@CLAUDE.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md
@.planning/phases/01-jednostki-refactor-event-frameworka/01-RESEARCH.md
@Assets/Scripts/Production/ProductionBuilding.cs
@Assets/Scripts/Events/GameEventSystem.cs
@Assets/Scripts/Events/DroughtEvent.cs

<interfaces>
<!-- New API from Plan 02 (GameEventSystem) — use this: -->
- public bool IsActive<T>() where T : BaseGameEvent     // O(1) Dictionary lookup

<!-- DroughtEvent class from Plan 02: -->
- public class DroughtEvent : BaseGameEvent             // DisplayName="Susza", Duration=120f

<!-- Current ProductionBuilding.cs:27-42 (block to replace): -->
void Update()
{
    if (!isProducing) return;

    // Sprawdź czy jest Susza i budynek jest podatny
    if (GameEventSystem.Instance != null && GameEventSystem.Instance.isEventActive)
    {
        if (GameEventSystem.Instance.currentEventName == "Susza")
        {
            // Pole Zboża i Zbieracze nie produkują podczas Suszy
            if (producedResource == "zboze" || producedResource == "jagody")
            {
                return; // Nie produkuj
            }
        }
    }
    // ... rest of Update unchanged
}
</interfaces>
</context>

<tasks>

<task type="auto">
  <name>Task 4.1: Replace string compare with IsActive&lt;DroughtEvent&gt;() typed check</name>
  <files>Assets/Scripts/Production/ProductionBuilding.cs</files>
  <read_first>
    - Assets/Scripts/Production/ProductionBuilding.cs (FULL — confirm current Susza-check at lines 27-42; understand what comes before and after the block. NOTE: the existing file is saved in Windows-1250 encoding, so Polish comments may DISPLAY mangled when read as UTF-8 — see ENCODING NOTE in <action>.)
    - Assets/Scripts/Events/GameEventSystem.cs (post-Plan 02 — confirm IsActive&lt;T&gt; signature)
    - Assets/Scripts/Events/DroughtEvent.cs (post-Plan 02 — confirm class name)
  </read_first>
  <action>
    **ENCODING NOTE (MEDIUM-1 fix):** The existing `Assets/Scripts/Production/ProductionBuilding.cs` is saved in Windows-1250 encoding (not UTF-8). Polish comments like `// Sprawdź czy jest Susza i budynek jest podatny` and `// Pole Zboża i Zbieracze nie produkują podczas Suszy` may DISPLAY mangled when you read the file (`Sprawd?` / `Pole Zbo?a` etc.). When you SAVE the modified file, save it as **UTF-8** (Unity 6 default). The edit will normalize the file's encoding to UTF-8 — comments will then display correctly. This is acceptable: comments are not user-facing, and normalizing encoding across the codebase is a minor maintenance improvement (Plan 02 Task 2.3 makes the same normalization for GameEventSystem.cs).

    Open `Assets/Scripts/Production/ProductionBuilding.cs`. Locate the Susza-check block at lines 27-41 (inside the `Update()` method, immediately after `if (!isProducing) return;`):

    **CURRENT block to replace** (Polish comments may appear mangled in editor due to Win-1250 — that's expected; the new UTF-8 comments below render correctly):
    ```csharp
            // Sprawdź czy jest Susza i budynek jest podatny
            if (GameEventSystem.Instance != null && GameEventSystem.Instance.isEventActive)
            {
                if (GameEventSystem.Instance.currentEventName == "Susza")
                {
                    // Pole Zboża i Zbieracze nie produkują podczas Suszy
                    if (producedResource == "zboze" || producedResource == "jagody")
                    {
                        return; // Nie produkuj
                    }
                }
            }
    ```

    **REPLACE with** (UTF-8 — Polish comments will render correctly after save):
    ```csharp
            // Sprawdź czy jest Susza i budynek jest podatny (EVT-01: typed Strategy check)
            if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<DroughtEvent>())
            {
                // Pole Zboża i Zbieracze nie produkują podczas Suszy
                if (producedResource == "zboze" || producedResource == "jagody")
                {
                    return; // Nie produkuj
                }
            }
    ```

    Notes on the transformation:
    - **Save the modified file as UTF-8** — MEDIUM-1 fix. The original file had Win-1250 Polish comments which appear mangled; the edit will normalize to UTF-8. Comments are not user-facing so this is a non-breaking improvement.
    - **Outer null guard `GameEventSystem.Instance != null` PRESERVED** — defensive against scene-load order issues; behavior parity with original.
    - **`isEventActive` + `currentEventName == "Susza"` collapsed into single `IsActive<DroughtEvent>()`** — Dictionary.ContainsKey(typeof(DroughtEvent)) returns true iff the DroughtEvent specifically is the active event (more precise than the old `isEventActive` which would have been true for ANY future event).
    - **Indentation level decreases by one** — collapsing two nested `if` into one removes an inner brace pair; preserve formatting consistent with the rest of the file (4-space indent for method body).
    - **Comment updated** to reference EVT-01 (helpful breadcrumb for future maintenance).

    DO NOT change anything else in ProductionBuilding.cs:
    - `StartProduction()`, `AssignWorkers()`, `Produce()` UNCHANGED (comments inside these methods may also normalize from Win-1250 to UTF-8 if the IDE re-saves the whole file — that is acceptable, the comments will display correctly afterward)
    - The rest of `Update()` (workers assignment, productionTimer increment, Produce call) UNCHANGED
    - Field declarations UNCHANGED
    - Add NO new using directives (current `using UnityEngine;` is sufficient — DroughtEvent is in global namespace)
  </action>
  <verify>
    <automated>MISSING — manual project convention. Verify via grep + Unity compile + manual Susza play-mode regression.</automated>
  </verify>
  <acceptance_criteria>
    - `grep -c "GameEventSystem.Instance.IsActive<DroughtEvent>" Assets/Scripts/Production/ProductionBuilding.cs` returns 1
    - `grep -c "currentEventName ==" Assets/Scripts/Production/ProductionBuilding.cs` returns 0
    - `grep -rn "currentEventName ==" Assets/Scripts/` returns ZERO matches anywhere in Assets/Scripts/ (VALIDATION.md item 5 — full project-wide grep)
    - `grep -c "isEventActive" Assets/Scripts/Production/ProductionBuilding.cs` returns 0 (the old chained `isEventActive` reference is gone — EventTimerDisplay.cs still uses it via the facade, but ProductionBuilding no longer does)
    - `grep -c "producedResource == \"zboze\"" Assets/Scripts/Production/ProductionBuilding.cs` returns 1 (the Pole Zboża pause condition is preserved)
    - `grep -c "producedResource == \"jagody\"" Assets/Scripts/Production/ProductionBuilding.cs` returns 1 (Zbieracze pause condition preserved)
    - `grep -c "return; // Nie produkuj" Assets/Scripts/Production/ProductionBuilding.cs` returns 1 (early-return preserved)
    - Other methods present (sanity-check the rest of the file unchanged): `grep -c "public void StartProduction()" Assets/Scripts/Production/ProductionBuilding.cs` returns 1; `grep -c "void Produce()" Assets/Scripts/Production/ProductionBuilding.cs` returns 1; `grep -c "ResourceManager.Instance.AddResource" Assets/Scripts/Production/ProductionBuilding.cs` returns 1
    - Unity Editor compile clean (no errors)
    - **Manual play-mode Susza regression test (EVT-02)**: Open Unity → load GameScene → Press Play → place a Pole Zboża (build via existing UI; takes ~5s of game time per production interval) → observe ResourceManager.zboze increment in inspector → click "Wywołaj suszę" button → GameLog shows "SUSZA rozpoczęta!" → during the 120s, observe ResourceManager.zboze STOPS incrementing (Pole Zboża is paused) → after 120s GameLog shows "Susza zakończona!" → observe ResourceManager.zboze RESUMES incrementing.
  </acceptance_criteria>
  <done>
    String compare eliminated. ProductionBuilding uses typed `IsActive<DroughtEvent>()`. Project-wide grep confirms zero remaining `currentEventName ==` matches. File saved in UTF-8 (encoding normalized — comments display correctly). EVT-01 fully satisfied (refactor goal: no string-typed event identification). EVT-02 regression-free.
  </done>
</task>

</tasks>

<verification>
After this plan: ProductionBuilding queries the new Strategy API. Susza still pauses Pole Zboża + Zbieracze for 120s. Full project grep for `currentEventName ==` returns 0 matches (VALIDATION.md item 5 satisfied). The remaining legacy facade properties (`isEventActive`, `currentEventName`, `eventTimeRemaining`) are now ONLY used by EventTimerDisplay.cs (HUD) and the scene asset binding for `StartDrought()`.
</verification>

<success_criteria>
- One typed check replaces the two-step string compare
- Zero project-wide grep matches for `currentEventName ==`
- Pole Zboża and Zbieracze production pause for the full 120s of Susza, then resume
- Unity Editor compile clean
- File saved in UTF-8 (Polish comments display correctly — MEDIUM-1 normalization)
- Manual play-mode regression test passes (Susza identical behavior)
- EVT-01 closed completely
</success_criteria>

<output>
After completion: Strategy refactor fully consumed by every callsite. Commit message suggestion: `refactor(production): use typed IsActive<DroughtEvent>() instead of string compare (EVT-01)`.
</output>
</content>
</invoke>