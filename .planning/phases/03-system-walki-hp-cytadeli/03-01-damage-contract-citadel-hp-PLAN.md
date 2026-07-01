---
phase: 03-system-walki-hp-cytadeli
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  - Assets/Scripts/Combat/IDamageable.cs
  - Assets/Scripts/Combat/Health.cs
  - Assets/Scripts/Buildings/BuildingData.cs
  - Assets/Scripts/Buildings/Building.cs
  - Assets/Scripts/Buildings/Data/Citadel.asset
autonomous: true
requirements: [COMBAT-01, CIT-01]
requirements_addressed: [COMBAT-01, CIT-01]

must_haves:
  truths:
    - "A shared IDamageable contract (HP readback + TakeDamage + OnHealthChanged) exists so units and the Citadel share one damage vocabulary (D-08)"
    - "A Health MonoBehaviour implements IDamageable for non-Unit damageables (Citadel) with currentHP/maxHP visible in the inspector"
    - "BuildingData has a maxHP field (0 = non-combat building); Citadel.asset sets maxHP=150"
    - "Building.Initialize attaches a Health component seeded to maxHP ONLY when data.maxHP > 0, so non-combat buildings are unchanged"
    - "Citadel shows currentHP=150 / maxHP=150 readable in the inspector; it is NOT attacked in Phase 3 (read-only)"
  artifacts:
    - path: "Assets/Scripts/Combat/IDamageable.cs"
      provides: "Shared damage contract"
      contains: "void TakeDamage"
      min_lines: 10
    - path: "Assets/Scripts/Combat/Health.cs"
      provides: "IDamageable component for Citadel"
      contains: "IDamageable"
      min_lines: 25
    - path: "Assets/Scripts/Buildings/BuildingData.cs"
      provides: "maxHP data field"
      contains: "maxHP"
      min_lines: 30
    - path: "Assets/Scripts/Buildings/Building.cs"
      provides: "Health attach on combat buildings"
      contains: "Health"
      min_lines: 80
  key_links:
    - from: "Building.Initialize"
      to: "Health"
      via: "AddComponent<Health>() when data.maxHP > 0"
      pattern: "AddComponent<Health>"
    - from: "Health"
      to: "IDamageable"
      via: "implements interface"
      pattern: "class Health : MonoBehaviour, IDamageable"
---

<objective>
Establish the **shared damage contract** (D-08) and **Citadel HP** (D-05 / CIT-01) so the combat layer in
Plan 03-02 plugs in uniformly and Phase 5 (enemy hits Citadel) / Phase 9 (ranged) reuse the same `TakeDamage`
path. This plan adds NO attack logic — it only creates the contract + the Citadel's readable HP.

Purpose: COMBAT-01 (Citadel has currentHP/maxHP visible in inspector), CIT-01 (Citadel 150/150, readable,
NOT attacked in Phase 3).
Output: `Assets/Scripts/Combat/IDamageable.cs`, `Assets/Scripts/Combat/Health.cs`, edits to
`BuildingData.cs` / `Building.cs`, and `Citadel.asset` maxHP=150 (+ best-effort `.meta` for new files/folder).

CODE-ONLY constraint: do NOT touch any scene file. The `.asset` edit is a data value (ScriptableObject), not
scene authoring — allowed. The `Health` component is added at RUNTIME in `Building.Initialize` — no scene edit.
</objective>

<context>
@.planning/PROJECT.md
@.planning/phases/03-system-walki-hp-cytadeli/03-CONTEXT.md
@.planning/phases/03-system-walki-hp-cytadeli/03-RESEARCH.md

<interfaces>
BuildingData (Assets/Scripts/Buildings/BuildingData.cs — existing SO):
  public string buildingName; public Vector2Int gridSize; public float spriteScale;
  public int woodCost, stoneCost; public int populationProvided, workersRequired;
  public bool isProducer; ... public bool canBeDestroyed = true;   // Citadel = false
  // ADD: public int maxHP = 0;   // 0 = non-combat building; Citadel = 150

Building (Assets/Scripts/Buildings/Building.cs — existing MonoBehaviour):
  public BuildingData buildingData; public int gridX, gridY; public Vector2Int gridSize;
  public void Initialize(int x, int y, BuildingData data)   // sets fields from data, sprite, scale
  // ADD inside the data != null branch: if (data.maxHP > 0) attach + seed a Health component.

Citadel.asset (Assets/Scripts/Buildings/Data/Citadel.asset — YAML, m_Name: Citadel):
  buildingName: Cytadela, gridSize {3,3}, canBeDestroyed: 0
  // ADD: maxHP: 150   (append as a new mapping line — Unity tolerates field order; place after canBeDestroyed)

GameLog / Debug.Log: Polish UI strings, English identifiers. UTF-8.
</interfaces>
</context>

<tasks>

<task type="auto" tdd="false">
  <name>Task 1: Create the shared IDamageable contract + Health component (D-08)</name>
  <files>Assets/Scripts/Combat/IDamageable.cs, Assets/Scripts/Combat/Health.cs</files>

  <read_first>
    - .planning/phases/03-system-walki-hp-cytadeli/03-RESEARCH.md §"Shared IDamageable contract" + §"Where Citadel HP lives"
    - Assets/Scripts/Units/Unit.cs (HP fields pattern — Health mirrors maxHP/currentHP shape)
    - Assets/Scripts/UI/GameLog.cs (Debug.Log surfaces in the on-screen log)
  </read_first>

  <action>
Create folder `Assets/Scripts/Combat/`.

`IDamageable.cs` — minimal shared contract (English identifiers):
```csharp
using System;

/// <summary>
/// Shared damage contract (D-08) — implemented by Unit and by the Citadel's Health component.
/// Lets the combat layer, the HP bar (UnitHealthBar), and future Phase 5 (enemy hits Citadel) /
/// Phase 9 (ranged) speak one vocabulary: read HP, deal damage, observe HP changes.
/// </summary>
public interface IDamageable
{
    int CurrentHP { get; }
    int MaxHP { get; }

    /// <summary>Apply 'amount' damage. Implementations clamp at 0 and handle death.</summary>
    void TakeDamage(int amount);

    /// <summary>Raised after CurrentHP changes (drives the HP bar without per-frame polling).</summary>
    event Action OnHealthChanged;
}
```

`Health.cs` — IDamageable for NON-Unit damageables (the Citadel). Units implement IDamageable themselves
(HP fields stay on Unit — Plan 03-02); Health is the standalone component for buildings:
```csharp
using System;
using UnityEngine;

/// <summary>
/// Damageable HP for non-Unit objects (Citadel). Seeded from BuildingData.maxHP in Building.Initialize.
/// Phase 3: VALUES ONLY — the Citadel is NOT attacked yet (CIT-02/04 are Phase 5/7). TakeDamage exists so
/// Phase 5 can call it and Phase 7 can show the same HP bar (UnitHealthBar binds to this IDamageable).
/// </summary>
public class Health : MonoBehaviour, IDamageable
{
    [Header("HP (CIT-01 — readable in inspector)")]
    [SerializeField] private int maxHP = 150;
    [SerializeField] private int currentHP = 150;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;

    public event Action OnHealthChanged;

    /// <summary>Seed HP from data (called by Building.Initialize). currentHP starts at full.</summary>
    public void Configure(int max)
    {
        maxHP = Mathf.Max(1, max);
        currentHP = maxHP;
        OnHealthChanged?.Invoke();
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || currentHP <= 0) return;
        currentHP = Mathf.Max(0, currentHP - amount);
        OnHealthChanged?.Invoke();
        // Phase 3: no death handling here. Citadel HP=0 → Game Over is Phase 7 (CIT-04).
    }
}
```

Create best-effort `.meta` files (2-line format confirmed in repo: `fileFormatVersion: 2` + fresh GUID, no
trailing newline) for `IDamageable.cs`, `Health.cs`, and the `Combat` folder. If unsure of folder-meta shape,
leave the folder meta out (Unity regenerates) and note it in the SUMMARY.
  </action>

  <acceptance_criteria>
    - Grep-verifiable: `Assets/Scripts/Combat/IDamageable.cs` contains `void TakeDamage(int amount)` and `event Action OnHealthChanged`.
    - Grep-verifiable: `Assets/Scripts/Combat/Health.cs` declares `class Health : MonoBehaviour, IDamageable` and has `[SerializeField] private int maxHP` + `[SerializeField] private int currentHP` (inspector-visible — CIT-01) and `Configure(int max)`.
    - Health.TakeDamage clamps at 0 and raises OnHealthChanged; NO Destroy / Game Over (Phase 3 boundary).
    - English identifiers; any future log strings Polish + UTF-8.
  </acceptance_criteria>

  <done>
`IDamageable` + `Health` exist; `Health` implements the contract with inspector-visible HP and a Configure
seed; no death/Game-Over logic (Phase 3 boundary). Best-effort metas created or noted.
  </done>
</task>

<task type="auto" tdd="false">
  <name>Task 2: Add maxHP to BuildingData + attach Health on combat buildings + Citadel.asset=150</name>
  <files>Assets/Scripts/Buildings/BuildingData.cs, Assets/Scripts/Buildings/Building.cs, Assets/Scripts/Buildings/Data/Citadel.asset</files>

  <read_first>
    - Assets/Scripts/Buildings/BuildingData.cs (full — add field in a new "Combat / HP" header)
    - Assets/Scripts/Buildings/Building.cs (Initialize(int,int,BuildingData) — the data != null branch)
    - Assets/Scripts/Buildings/Data/Citadel.asset (YAML — append maxHP after canBeDestroyed)
  </read_first>

  <action>
1. `BuildingData.cs` — add a combat HP field (0 = non-combat; Citadel = 150). Place after the `[Header("Special")]`
   / `canBeDestroyed` block:
```csharp
    [Header("Combat / HP")]
    [Tooltip("Maks. HP budynku jako cel ataku. 0 = budynek nie jest celem walki. Cytadela: 150 (CIT-01).")]
    public int maxHP = 0;
```

2. `Building.cs` — in `Initialize(int x, int y, BuildingData data)`, inside the existing `if (data != null)`
   branch (after the fields are copied), attach + seed a `Health` component when the building is a combat
   target. Keep all existing sprite/scale logic untouched:
```csharp
            // Phase 3 (D-05 / CIT-01): combat buildings (maxHP > 0, e.g. Cytadela=150) get a Health
            // component seeded to maxHP. Non-combat buildings (maxHP == 0) are unchanged.
            // Phase 3 only READS these values — the Citadel is not attacked until Phase 5 (CIT-02).
            if (data.maxHP > 0)
            {
                Health health = GetComponent<Health>();
                if (health == null) health = gameObject.AddComponent<Health>();
                health.Configure(data.maxHP);
            }
```

3. `Citadel.asset` — append `maxHP: 150` as a new mapping line after `canBeDestroyed: 0`. Match the file's
   existing 2-space indentation and YAML style. Do NOT reorder other fields.

Do NOT add a Health to any other building (House/WheatField/etc. have maxHP=0 by default → skipped).
  </action>

  <acceptance_criteria>
    - Grep-verifiable: `BuildingData.cs` contains `public int maxHP` under a `[Header("Combat / HP")]`.
    - Grep-verifiable: `Building.cs` contains `if (data.maxHP > 0)` and `AddComponent<Health>` and `health.Configure(data.maxHP)` inside the data != null branch.
    - Grep-verifiable: `Citadel.asset` contains `maxHP: 150` (and still has `canBeDestroyed: 0`, `buildingName: Cytadela`).
    - No scene file modified. No Health added when maxHP == 0.
    - Manual (CIT-01): placing the Cytadela in Play mode → the Citadel GameObject has a Health component showing currentHP=150 / maxHP=150 in the inspector.
  </acceptance_criteria>

  <done>
`BuildingData.maxHP` exists (0 default), `Building.Initialize` attaches+seeds `Health` only for combat buildings,
Citadel.asset=150 → Citadel shows 150/150 readable; no scene edits; non-combat buildings untouched.
  </done>
</task>

</tasks>

<verification>
- `IDamageable` + `Health` compile; `Health` HP is inspector-visible and clamps at 0 with no death logic.
- `BuildingData.maxHP` added (0 default); `Building.Initialize` attaches Health only when maxHP > 0.
- Citadel.asset = 150; Citadel shows 150/150 at runtime; no scene file touched.
</verification>

<success_criteria>
COMBAT-01 (Citadel HP visible in inspector) and CIT-01 (Citadel 150/150, readable, not attacked) satisfied.
The shared `IDamageable` contract is ready for Plan 03-02 (units implement it) and Phase 5/9 (TakeDamage reuse).
</success_criteria>

<output>
Create `.planning/phases/03-system-walki-hp-cytadeli/03-01-SUMMARY.md`: the contract shape, why HP stays on
Unit (Plan 02) vs Health for buildings, the maxHP=0 convention, the Citadel.asset edit, and any `.meta` note.
</output>
