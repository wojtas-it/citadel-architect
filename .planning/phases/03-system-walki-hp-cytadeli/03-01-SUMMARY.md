# Plan 03-01 — Summary: Damage Contract + Citadel HP

**Completed:** 2026-05-29
**Requirements:** COMBAT-01 (Citadel HP visible), CIT-01 (Citadel 150/150, readable, not attacked)

## What was built

- **`Assets/Scripts/Combat/IDamageable.cs`** (NEW) — the shared damage contract (D-08):
  `int CurrentHP { get; }`, `int MaxHP { get; }`, `void TakeDamage(int amount)`, `event Action OnHealthChanged`.
  Implemented by `Unit` (Plan 03-02) AND by `Health`. One vocabulary for the combat layer, the HP bar, and
  future Phase 5 (enemy hits Citadel) / Phase 9 (ranged).
- **`Assets/Scripts/Combat/Health.cs`** (NEW) — `Health : MonoBehaviour, IDamageable` for NON-Unit
  damageables (the Citadel). Inspector-visible `[SerializeField] maxHP/currentHP`, `Configure(int max)` seed,
  `TakeDamage` clamps at 0 and raises `OnHealthChanged`. **No death/Game-Over logic** (CIT-04 is Phase 7).
- **`Assets/Scripts/Buildings/BuildingData.cs`** (EDIT) — added `[Header("Combat / HP")] public int maxHP = 0;`
  (0 = non-combat building; Polish tooltip).
- **`Assets/Scripts/Buildings/Building.cs`** (EDIT) — in `Initialize(int,int,BuildingData)`, inside the
  existing `if (data != null)` branch, attach + seed a `Health` component **only when `data.maxHP > 0`**.
  All existing sprite/scale logic untouched.
- **`Assets/Scripts/Buildings/Data/Citadel.asset`** (EDIT) — appended `maxHP: 150` (CRLF + indentation
  preserved; field order otherwise unchanged).

## Key decisions

- **Why HP stays on `Unit` (not moved into `Health`):** success criterion 1 + COMBAT-01 require
  `currentHP/maxHP/damage/attackInterval` visible **on the unit** in the inspector. Moving HP into a separate
  component would hide it and break the Phase 1 invariant. So units implement `IDamageable` directly (Plan
  03-02); `Health` is only for non-Unit damageables (Citadel). Both share the interface → the HP bar and
  attack code work over either.
- **`maxHP == 0` convention:** a building with `maxHP == 0` is "not a combat target" and gets NO `Health`
  component → House/WheatField/Sawmill/Quarry/Gatherers are all unchanged. Only the Citadel (150) opts in.
- **Data-driven (BAL-01 friendly):** the 150 lives in the `BuildingData` asset, not hardcoded — tunable
  without recompile, consistent with the project's SerializeField-everything balancing convention.
- **Phase boundary respected:** `Health.TakeDamage` exists for Phase 5 but is never called in Phase 3; no
  enemy attacks the Citadel, no debug hit. Phase 3 only sets + exposes 150/150 (D-05).

## .meta handling

Created best-effort `.meta` files matching the repo's exact byte format (verified via `xxd` against existing
metas: `fileFormatVersion: 2\r\nguid: <32hex>` with NO trailing newline for scripts; full
`folderAsset/DefaultImporter` block with trailing CRLF for the folder, diffed structurally against
`Buildings.meta`):
- `Assets/Scripts/Combat.meta` (folder, guid `b8fa8680...`)
- `Assets/Scripts/Combat/IDamageable.cs.meta` (guid `a1f04b38...`)
- `Assets/Scripts/Combat/Health.cs.meta` (guid `0e003efb...`)

GUIDs are freshly generated and unique. If Unity prefers to regenerate, deleting these is harmless.

## Deviations

None. Followed the plan exactly.
