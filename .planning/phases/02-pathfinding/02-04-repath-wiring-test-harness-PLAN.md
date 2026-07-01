---
phase: 02-pathfinding
plan: 04
type: execute
wave: 2
depends_on: ["02-02"]
files_modified:
  - Assets/Scripts/Buildings/BuildingSystem.cs
  - Assets/Scripts/UI/RaidButtonHandler.cs
autonomous: true
requirements: [PATH-02, PATH-01]
requirements_addressed: [PATH-02, PATH-01]

must_haves:
  truths:
    - "Placing a building raises the grid-changed event, so in-motion units re-path around it"
    - "Removing a building raises the grid-changed event, so units may take a freshly-opened shorter route"
    - "The raid test button sends enemies from their spawn edge to a random cell on the OPPOSITE edge (long cross-map path)"
  artifacts:
    - path: "Assets/Scripts/Buildings/BuildingSystem.cs"
      provides: "RaiseGridChanged() emitted after every SetCellsOccupied (place/remove/citadel)"
      contains: "GridManager.RaiseGridChanged();"
    - path: "Assets/Scripts/UI/RaidButtonHandler.cs"
      provides: "Opposite-edge target selection for long-path testing (ROADMAP crit 1)"
      contains: "GetOppositeEdgeCell"
  key_links:
    - from: "BuildingSystem.PlaceBuilding / RemoveBuilding / PlaceCitadel"
      to: "GridManager.RaiseGridChanged()"
      via: "call AFTER SetCellsOccupied (Pitfall 6 ordering)"
      pattern: "SetCellsOccupied[\\s\\S]{0,120}RaiseGridChanged\\(\\)"
    - from: "RaidButtonHandler.SpawnEnemyWave"
      to: "Unit.MoveTo(opposite-edge cell)"
      via: "GetOppositeEdgeCell(edgeCell, w, h)"
      pattern: "GetOppositeEdgeCell\\("
---

<objective>
Two wiring changes that make PATH-02 fully observable and give the phase a proper long-path test:
1. `BuildingSystem` calls `GridManager.RaiseGridChanged()` immediately AFTER each `SetCellsOccupied(...)` so
   in-motion units re-path on every building placement/removal (D-05, PATH-02).
2. `RaidButtonHandler` retargets spawned enemies from a random interior cell to a random cell on the OPPOSITE
   edge from their spawn — long cross-map routes that must navigate around placed buildings (ROADMAP crit 1).

Purpose: PATH-02 (re-path mid-move) + a strong PATH-01 manual test surface.
Output: edits to `Assets/Scripts/Buildings/BuildingSystem.cs` (3 emit calls) and
`Assets/Scripts/UI/RaidButtonHandler.cs` (opposite-edge helper + retarget).

ENCODING GOTCHA (RESEARCH Pitfall 8, Open Question 4): `BuildingSystem.cs` is **Windows-1250** (its Polish
comments read as mojibake when decoded as UTF-8). The lines you touch — the `SetCellsOccupied(...)` call lines
and the new `GridManager.RaiseGridChanged();` lines — are PURE ASCII. Prefer a targeted Edit that anchors ONLY
on those ASCII lines (do NOT include surrounding mojibake comments in old_string). If the Edit tool struggles
with the mojibake context, fall back to a full UTF-8 rewrite of the file (the precedent is Plan 01-04, which
rewrote `ProductionBuilding.cs` from Windows-1250 to UTF-8). `RaidButtonHandler.cs` is already UTF-8 (Phase 1).
</objective>

<execution_context>
@$HOME/.claude/get-shit-done/workflows/execute-plan.md
@$HOME/.claude/get-shit-done/templates/summary.md
</execution_context>

<context>
@.planning/PROJECT.md
@.planning/STATE.md
@.planning/phases/02-pathfinding/02-RESEARCH.md
@.planning/phases/02-pathfinding/02-CONTEXT.md

<interfaces>
<!-- Event added in Plan 02-02 (Wave 1): -->
GridManager:
  public static void RaiseGridChanged();   // raise AFTER occupancy is updated (Pitfall 6)

<!-- BuildingSystem.cs SetCellsOccupied call sites (verified line numbers + ASCII anchor lines): -->
  L128 (PlaceBuilding):  gridManager.SetCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize, true);
  L296 (RemoveBuilding): gridManager.SetCellsOccupied(building.gridX, building.gridY, building.gridSize, false);
  L418 (PlaceCitadel):   gridManager.SetCellsOccupied(gridPos.x, gridPos.y, citadelData.gridSize, true);
<!-- 'gridManager' is the local/cached GridManager reference already in scope at each site. -->

<!-- RaidButtonHandler.cs current target block (UTF-8, verified L100-108): -->
  Vector2Int dest = new Vector2Int(
      Random.Range(5, Mathf.Max(6, w - 5)),
      Random.Range(5, Mathf.Max(6, h - 5))
  );
  e.MoveTo(dest);
<!-- GetRandomEdgeCell(w,h) already exists (L114-124) and returns the spawn edge cell. -->
<!-- Unit.MoveTo(Vector2Int) is the path-following version after Plan 02-03; signature unchanged from Phase 1. -->
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Emit RaiseGridChanged() after every SetCellsOccupied in BuildingSystem</name>
  <files>Assets/Scripts/Buildings/BuildingSystem.cs</files>

  <read_first>
    - Assets/Scripts/Buildings/BuildingSystem.cs (read around L122-138, L288-301, L412-423 to see the three ASCII call sites in context — note the file is Windows-1250 so comments display as mojibake)
    - .planning/phases/02-pathfinding/02-RESEARCH.md §"Code Examples → BuildingSystem.cs emit points" (lines 455-465) + §"Common Pitfalls → Pitfall 6" (call ordering) + §"Common Pitfalls → Pitfall 8" (encoding)
    - .planning/STATE.md §"Phase 1 — Decisions from execution (Plan 01-04, Wave 2)" (the Windows-1250 → UTF-8 rewrite precedent if full rewrite is needed)
  </read_first>

  <action>
Add `GridManager.RaiseGridChanged();` immediately AFTER each of the three `SetCellsOccupied(...)` calls in
`Assets/Scripts/Buildings/BuildingSystem.cs`. The call MUST come AFTER `SetCellsOccupied` so subscribers
(units) see the already-updated occupancy grid (Pitfall 6 — otherwise a unit re-paths against stale state and
walks through a brand-new building).

Use targeted Edits anchored ONLY on the ASCII `SetCellsOccupied` lines (do NOT include the surrounding
mojibake Polish comments in old_string — that's the trap Phase 1 hit). Three edits:

EDIT 1 — PlaceBuilding (after L128):
```csharp
        gridManager.SetCellsOccupied(gridPos.x, gridPos.y, currentBuildingData.gridSize, true);
        GridManager.RaiseGridChanged();   // PATH-02: in-motion units re-path around the new building
```

EDIT 2 — RemoveBuilding (after L296):
```csharp
                gridManager.SetCellsOccupied(building.gridX, building.gridY, building.gridSize, false);
                GridManager.RaiseGridChanged();   // PATH-02: units may take a freshly-opened shorter route
```
(note the deeper indentation at this site — match it.)

EDIT 3 — PlaceCitadel (after L418):
```csharp
        gridManager.SetCellsOccupied(gridPos.x, gridPos.y, citadelData.gridSize, true);
        GridManager.RaiseGridChanged();   // PATH-02: completeness (citadel placed before units usually move)
```

Constraints:
- New lines are pure ASCII — they will NOT introduce mojibake regardless of the file's Windows-1250 encoding.
- If (and only if) the Edit tool cannot match because of surrounding mojibake, do a FULL UTF-8 rewrite of
  `BuildingSystem.cs` (transcribe the Polish comments correctly, as Plan 01-04 did for ProductionBuilding.cs),
  adding the three `RaiseGridChanged()` calls. Document the choice (targeted-edit vs full-rewrite) in the SUMMARY.
- Do NOT change any other behavior in BuildingSystem (no refactor beyond the three additions).
- `RaiseGridChanged()` is a STATIC method — call it as `GridManager.RaiseGridChanged()` (not via the
  `gridManager` instance, though both compile; static call is clearer).
  </action>

  <verify>
    <automated>MISSING — no test framework (manual play-mode only). Grep-verifiable substitute: Grep `GridManager\.RaiseGridChanged\(\);` in Assets/Scripts/Buildings/BuildingSystem.cs returns exactly 3 matches; each appears on the line immediately after a `SetCellsOccupied(` line (multiline grep `SetCellsOccupied[\s\S]{0,120}RaiseGridChanged` returns 3). Encoding check: if full rewrite was used, confirm no mojibake remains (Polish comments render correctly). Compile gate: Unity Console clean.</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: `BuildingSystem.cs` contains exactly 3 occurrences of `GridManager.RaiseGridChanged();`.
    - Grep-verifiable: each `RaiseGridChanged()` immediately follows a `SetCellsOccupied(...)` line (Pitfall 6 ordering — place, remove, citadel).
    - Grep-verifiable: no other method bodies changed (the diff is the 3 inserted lines, OR a full UTF-8 rewrite that is functionally identical plus the 3 lines).
    - Manual play-mode (PATH-02): Press Play, place Cytadela, raid-spawn enemies on a long path, then while one is moving place a building directly on its remaining path → the unit re-routes smoothly (no teleport) and continues. Remove a blocking building → unit may shorten its route. No Console errors.
    - Manual (smoke): Console clean at scene load; placing/removing buildings still works exactly as Phase 1 (no regression to occupancy, refund, population).
  </acceptance_criteria>

  <done>
`RaiseGridChanged()` fires after all three `SetCellsOccupied` sites (place/remove/citadel), in the correct
order (after occupancy update); in-motion units re-path on building changes; no other BuildingSystem behavior
changed; the file compiles with no mojibake introduced.
  </done>
</task>

<task type="auto" tdd="false">
  <name>Task 2: Retarget raid enemies to the OPPOSITE edge (long cross-map path test)</name>
  <files>Assets/Scripts/UI/RaidButtonHandler.cs</files>

  <read_first>
    - Assets/Scripts/UI/RaidButtonHandler.cs (full file — UTF-8, L77-124; the dest block L100-108 and GetRandomEdgeCell L114-124)
    - .planning/phases/02-pathfinding/02-RESEARCH.md §"Code Examples → RaidButtonHandler.cs — opposite-edge target" (lines 467-483)
    - .planning/ROADMAP.md §"Phase 2: Pathfinding" success criterion 1 (edge → opposite edge, crossing the map, avoiding buildings)
  </read_first>

  <action>
Edit `Assets/Scripts/UI/RaidButtonHandler.cs` (UTF-8 — use the Edit tool). Replace the random-interior
destination with an OPPOSITE-edge target so each enemy traverses the whole map and must route around placed
buildings (a much better PATH-01 test than a random interior cell).

EDIT 1 — in `SpawnEnemyWave()`, replace the current dest block (L103-107):
```csharp
            Vector2Int dest = new Vector2Int(
                Random.Range(5, Mathf.Max(6, w - 5)),
                Random.Range(5, Mathf.Max(6, h - 5))
            );
            e.MoveTo(dest);
```
with:
```csharp
            // Phase 2: target a random cell on the OPPOSITE edge so the path crosses the whole map
            // and must route around placed buildings (ROADMAP crit 1). D-07 allows occupied targets;
            // D-06 handles 'no full path' gracefully if the chosen cell is unreachable.
            Vector2Int dest = GetOppositeEdgeCell(edgeCell, w, h);
            e.MoveTo(dest);
```
(`edgeCell` is the spawn cell already computed in the loop via `GetRandomEdgeCell(w, h)`.)

EDIT 2 — add the helper method (place next to the existing `GetRandomEdgeCell`):
```csharp
    static Vector2Int GetOppositeEdgeCell(Vector2Int spawn, int w, int h)
    {
        // Determine which edge 'spawn' is on, pick a random cell on the opposite edge.
        if (spawn.y == h - 1) return new Vector2Int(Random.Range(0, w), 0);        // top  -> bottom
        if (spawn.y == 0)     return new Vector2Int(Random.Range(0, w), h - 1);    // bottom -> top
        if (spawn.x == 0)     return new Vector2Int(w - 1, Random.Range(0, h));    // left -> right
        return new Vector2Int(0, Random.Range(0, h));                              // right -> left
    }
```

Constraints:
- Keep the existing spawn loop, `enemyCount`, edge-occupancy skip, and `GetRandomEdgeCell` unchanged.
- Update the Phase-1-era comment on the old dest (which said "no pathfinding — direct lerp ... may pass through
  buildings") — that limitation is now fixed by Plan 02-03. The new comment above documents the opposite-edge
  intent. Do NOT leave the stale "passes through buildings" comment.
- Do NOT add retry-until-empty logic — D-07/D-06 make occupied/unreachable opposite-edge cells safe.
  </action>

  <verify>
    <automated>MISSING — no test framework (manual play-mode only). Grep-verifiable substitute: Grep `GetOppositeEdgeCell\(` in Assets/Scripts/UI/RaidButtonHandler.cs returns &gt;=2 matches (definition + call); Grep `Random\.Range\(5, Mathf\.Max\(6, w - 5\)\)` returns 0 matches (old interior dest removed). Compile gate: Unity Console clean.</automated>
  </verify>

  <acceptance_criteria>
    - Grep-verifiable: `RaidButtonHandler.cs` contains `static Vector2Int GetOppositeEdgeCell(` (definition) and `GetOppositeEdgeCell(edgeCell, w, h)` (call in SpawnEnemyWave).
    - Grep-verifiable: the old interior-destination expression `Random.Range(5, Mathf.Max(6, w - 5))` is GONE (0 matches).
    - Grep-verifiable: the stale Phase-1 "may pass through buildings" comment is removed/updated.
    - Manual play-mode (PATH-01 long path + ROADMAP crit 1): Press Play, place Cytadela + a few buildings mid-map, click "Wywołaj raid" → enemies spawn on a random edge and walk all the way to the OPPOSITE edge, visibly routing AROUND the buildings. GameLog still shows `Wywołano raid: N/4 ...`. No Console errors.
  </acceptance_criteria>

  <done>
Raid enemies target a random opposite-edge cell via `GetOppositeEdgeCell`, producing long cross-map paths that
exercise building avoidance; the old random-interior dest and its stale comment are removed; the spawn loop and
edge logic are otherwise unchanged; the file compiles.
  </done>
</task>

</tasks>

<verification>
- `BuildingSystem.cs` compiles (no mojibake introduced); `RaiseGridChanged()` fires after all 3 occupancy sites.
- `RaidButtonHandler.cs` compiles; enemies path edge → opposite edge around buildings.
- PATH-02 observable: placing/removing a building mid-move re-routes in-motion units smoothly.
</verification>

<success_criteria>
PATH-02 is fully observable end-to-end (BuildingSystem emits → Unit re-paths). The opposite-edge retarget gives
a strong PATH-01 manual test (ROADMAP criterion 1: edge → opposite edge, avoiding buildings). Combined with
Plans 02-01/02-03, all of PATH-01/02/03 are now demonstrable in play-mode.
</success_criteria>

<output>
After completion, create `.planning/phases/02-pathfinding/02-04-SUMMARY.md` documenting: the 3 emit sites + the
chosen approach for the Windows-1250 file (targeted ASCII edit vs full UTF-8 rewrite), the opposite-edge helper,
and any deviation.
</output>
