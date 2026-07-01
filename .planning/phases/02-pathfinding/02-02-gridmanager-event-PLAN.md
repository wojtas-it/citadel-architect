---
phase: 02-pathfinding
plan: 02
type: execute
wave: 1
depends_on: []
files_modified:
  - Assets/Scripts/Grid/GridManager.cs
autonomous: true
requirements: [PATH-02]
requirements_addressed: [PATH-02]

must_haves:
  truths:
    - "GridManager exposes a grid-changed event that any subscriber can react to"
    - "A single call raises the event for all subscribers without requiring a GridManager reference"
  artifacts:
    - path: "Assets/Scripts/Grid/GridManager.cs"
      provides: "Static OnGridChanged event + RaiseGridChanged() emitter"
      contains: "public static event Action OnGridChanged"
  key_links:
    - from: "GridManager.RaiseGridChanged"
      to: "OnGridChanged subscribers (Unit in Plan 02-03)"
      via: "static C# event invocation"
      pattern: "OnGridChanged\\?\\.Invoke\\(\\)"
---

<objective>
Add the re-path notification primitive that PATH-02 depends on: a `static event Action OnGridChanged` on
`GridManager` plus a `RaiseGridChanged()` emitter. This is small, additive, and standalone — it introduces
NO behavior change on its own. Plan 02-04 wires `BuildingSystem` to call `RaiseGridChanged()` after every
occupancy change; Plan 02-03 subscribes `Unit` to re-path.

Purpose: foundation for PATH-02 (re-path on building placed/removed mid-move).
Output: two additions to `Assets/Scripts/Grid/GridManager.cs` (a `using System;`, the event, the emitter).

Why STATIC event (RESEARCH Pattern 4): there is exactly one grid; units must be able to subscribe without
holding a `GridManager` reference, and the event fires only on rare discrete player actions (zero per-frame
cost). Why an event over a polled dirty-flag: polling would add per-frame work for every unit for no benefit.
</objective>

<execution_context>
@$HOME/.claude/get-shit-done/workflows/execute-plan.md
@$HOME/.claude/get-shit-done/templates/summary.md
</execution_context>

<context>
@.planning/PROJECT.md
@.planning/STATE.md
@.planning/phases/02-pathfinding/02-RESEARCH.md

<interfaces>
<!-- GridManager.cs is UTF-8 (Phase 1 output) and contains NO Polish strings in the area being edited. -->
<!-- Current top of file (verified): -->
  using UnityEngine;
  using System.Collections.Generic;
  public class GridManager : MonoBehaviour { ... }
<!-- The class already exposes IsCellOccupied / SetCellsOccupied / GetGridWidth / GetGridHeight / -->
<!-- RegisterUnit / UnregisterUnit / GetUnitAt. The closing brace of the class is the last line (L213). -->
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Add OnGridChanged static event + RaiseGridChanged() to GridManager</name>
  <files>Assets/Scripts/Grid/GridManager.cs</files>

  <read_first>
    - Assets/Scripts/Grid/GridManager.cs (full file — it's 213 lines, UTF-8; confirm the current `using` block at top and the class closing brace at the bottom)
    - .planning/phases/02-pathfinding/02-RESEARCH.md §"Code Examples → GridManager.cs additions" (lines 443-453) + §"Architecture Patterns → Pattern 4" + §"Common Pitfalls → Pitfall 6" (call ordering rationale, enforced in Plan 02-04)
  </read_first>

  <action>
Make TWO edits to `Assets/Scripts/Grid/GridManager.cs`. The file is UTF-8 and the touched lines are pure ASCII —
use the Edit tool (targeted patch), NOT a full rewrite.

EDIT 1 — add `using System;` to the existing using block at the top. Current top two lines are:
```csharp
using UnityEngine;
using System.Collections.Generic;
```
Change to:
```csharp
using UnityEngine;
using System;
using System.Collections.Generic;
```

EDIT 2 — add the event + emitter as public members of the `GridManager` class. Place them immediately AFTER
the `public static GridManager Instance { get; private set; }` line (currently L6), so they sit with the other
static surface. Insert:
```csharp
    /// <summary>Raised after the walkable grid changes (building placed/removed). Units re-path (D-05/PATH-02).</summary>
    public static event Action OnGridChanged;

    /// <summary>Call AFTER occupancy is updated (SetCellsOccupied) so subscribers see fresh state (Pitfall 6).</summary>
    public static void RaiseGridChanged() => OnGridChanged?.Invoke();
```

Constraints:
- Do NOT call `RaiseGridChanged()` from anywhere in this plan — Plan 02-04 owns the BuildingSystem call sites.
- Do NOT change any existing method. This is purely additive.
- Keep it a STATIC event (not instance) and a STATIC emitter (RESEARCH Pattern 4).
- The `?.Invoke()` null-conditional is required (no NRE when there are zero subscribers).
  </action>

  <verify>
    <automated>MISSING — no test framework (manual play-mode only). Grep-verifiable substitute: Grep `public static event Action OnGridChanged` in Assets/Scripts/Grid/GridManager.cs returns 1 match; Grep `public static void RaiseGridChanged\(\) =&gt; OnGridChanged\?\.Invoke\(\);` returns 1 match; Grep `^using System;` returns 1 match. Compile gate: open Unity Editor, Console clean after recompile.</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: `GridManager.cs` contains `public static event Action OnGridChanged`.
    - Grep-verifiable: `GridManager.cs` contains `public static void RaiseGridChanged() => OnGridChanged?.Invoke();`.
    - Grep-verifiable: `GridManager.cs` contains `using System;` (added; required for `Action`).
    - Grep-verifiable: no existing method body changed — `SetCellsOccupied`, `IsCellOccupied`, `RegisterUnit` etc. are byte-identical except for the two additions above (no `RaiseGridChanged()` call inside GridManager).
    - Manual (compile smoke test): open Unity Editor → recompile → Console no errors.
  </acceptance_criteria>

  <done>
`GridManager` exposes `OnGridChanged` (static `event Action`) and `RaiseGridChanged()` (static emitter using
`?.Invoke()`); `using System;` is present; the file compiles; no existing behavior changed.
  </done>
</task>

</tasks>

<verification>
- `GridManager.cs` compiles (Console clean), exposes the static event + emitter, no behavior change.
- Event is static (subscribable without a GridManager reference); emitter is null-safe.
</verification>

<success_criteria>
The re-path notification primitive exists. PATH-02 is not yet observable (needs Plan 02-04 emit calls + Plan
02-03 Unit subscription), but the contract other plans bind to is in place.
</success_criteria>

<output>
After completion, create `.planning/phases/02-pathfinding/02-02-SUMMARY.md` noting the event signature
(`static event Action OnGridChanged`), the emitter, and that call sites are wired in Plan 02-04.
</output>
