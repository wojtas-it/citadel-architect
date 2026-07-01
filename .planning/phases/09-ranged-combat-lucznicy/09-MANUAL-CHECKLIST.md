# Phase 9 — MANUAL CHECKLIST (HUMAN, in Unity Editor)

Code for plan 09-01 is committed on `feature/phase-09-exec`. No Unity/dotnet compile was run by the agent
(grep-verified only). Do these manual steps + play-test to verify.

> NOTE: this checklist is the manual-verification record for Phase 9. The agent did **not** mark anything
> "verified" — confirm each box yourself in the Editor.

## 0. Compile (first thing in Editor)
- [ ] Unity recompiles cleanly (no errors) after pulling `feature/phase-09-exec`.
      New file: `Assets/Scripts/Combat/RangedAttack.cs` (+ `.meta`). Edited: `EnemyAI.cs`, `CitadelTarget.cs`.

## 1. Archer data (T8 — required)
- [ ] An archer `EnemyData` asset exists with: `isRanged = true`, `attackRange ≈ 4` (cells, Chebyshev),
      `attackInterval ≈ 2` (s between shots), a sensible `damage`. (Phase 8 created `Łucznik`-style assets —
      reuse / confirm.)
- [ ] Melee enemies (`Wilk`/`Miecznik`) keep `isRanged = false`, `attackRange = 1` (unchanged).

## 2. Spawner — confirm the archer can spawn (T8)
`Assets/Scripts/Events/RaidEvent.cs` → `SpawnWave` already:
- `AddComponent<EnemyAI>()` then `ai.Configure(citadel, aggroRadius, repathInterval)` then `e.Configure(type)`.
  This wires both the citadel target (needed by ranged) and the EnemyData (isRanged/attackRange via ApplyData).
- [ ] Confirm `RaidConfig` type-mix (`PickType`) can roll the archer EnemyData so it actually appears in a raid.
      (No code change needed — the ranged code reads `Enemy.Data` directly each tick.)

## 3. Shot visual material (T8 — recommended)
- [ ] On the archer prefab's `EnemyAI`, assign **Shot Line Material** = an unlit/sprite material
      (e.g. a material using `Sprites/Default`, or URP `Unlit`). Runtime fallback `Sprites/Default` exists,
      but assigning guarantees correct color in URP (no magenta).
- [ ] (Optional) tweak **Shot Line Color** (default red-orange) / **Shot Line Duration** (default 0.3s).

## 4. Impact particle (T5 — optional, skip-friendly)
- [ ] (Optional) Assign **Impact Prefab** = a small one-shot `ParticleSystem` burst on the archer's EnemyAI.
      Null → line only, no errors.

## 5. PLAY-TEST (T9 / UAT)
- [ ] **Archer vs defender:** spawn an archer near a defender → it walks to ~`attackRange` (4) cells, **stops**,
      and fires every ~2s. A red line appears for ~0.3s each shot; the defender's HP bar drops.
- [ ] **Archer vs Citadel:** remove the defender → the archer targets the Citadel and fires when within range;
      Citadel HP drops. Log: `… strzela do Cytadeli (-N HP)`.
- [ ] **Melee contrast:** spawn a `Miecznik` (isRanged=false) alongside → it charges into 8-adjacency melee
      (does NOT stand off). Visible behavioral contrast.
- [ ] **Re-target:** kill an archer's defender target mid-fight → no NRE; archer re-selects (next defender or
      Citadel).
- [ ] **Perf:** spawn 20+ archers → no noticeable FPS drop; no per-shot GC spike (line/particle reused).
- [ ] **Console clean:** no NullReferenceExceptions / errors; lines render above units (not behind) and are
      not magenta.

## 6. Tuning (Phase 13 — later)
- [ ] Balance `attackRange` / `damage` / `attackInterval` / `aggroRadius` per playtest feel (all SerializeField
      / EnemyData — no code change needed).
