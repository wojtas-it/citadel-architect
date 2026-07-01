# Phase 08-01 — EnemyData SO + runtime stats + per-type visuals — PLAN

**Requirements:** ENEMY-V2-01, ENEMY-V2-02, ENEMY-V2-03
**Depends on:** Phase 5 (05-01 ✓ merged)
**Blocks:** 08-02 (raid logic needs `EnemyData` + the 3 assets)
**Status:** PLANNED

---

## Goal

Introduce `EnemyData` ScriptableObject (D-01), define the 3 enemy types as `.asset` files (D-02), make `Enemy`/`EnemyAI` read all stats from the SO at runtime (D-07), and render per-type visuals — all red, distinct shapes, world-space word label (D-03). Archer ranged-shot **behavior + visual is Phase 9** (D-08); this plan only stores `isRanged`/`attackRange` as data.

---

## Tasks

### T1 — `EnemyData` ScriptableObject [CODE]
- New `Assets/Scripts/Units/EnemyData.cs`, mirror `Buildings/BuildingData.cs`.
- `[CreateAssetMenu(fileName="NewEnemy", menuName="Citadel/Enemy Data")]` — **match BuildingData's `Citadel/` menu root** (not `CitadelArchitect/`).
- New `enum EnemyShape { Square, Triangle, Diamond, Hexagon, Circle }`.
- Fields (RESEARCH §2): `enemyName`, `label`, `maxHP`, `damage`, `attackInterval`, `attackRange`, `isRanged`, `speed` (seconds/cell — `[Tooltip]` "LOWER = FASTER"), `color` (default red), `shape`, `spriteOverride` (optional Sprite).
- Computed `float DamagePerMinute => attackInterval > 0 ? damage*60f/attackInterval : 0f`.
- Store **maxHP only** (runtime HP lives on the Unit instance, like all units).

**Acceptance:**
- `Assets → Create → Citadel → Enemy Data` appears in the Editor.
- Compiles clean; field names match RESEARCH §2.

### T2 — `Unit` settable movement speed [CODE]
- `Unit.secondsPerCell` is `protected`. Add `protected void SetSecondsPerCell(float s) => secondsPerCell = Mathf.Max(0.01f, s);` (minimal, reusable for data-driven units).
- No behavior change to movement.

**Acceptance:** `Enemy.Configure` can set per-type movement speed (wolf faster than tank).

### T3 — `Enemy` reads stats from `EnemyData` [CODE]
- Add `[SerializeField] EnemyData data;` + `public EnemyData Data => data;`.
- Add `public void Configure(EnemyData d)`:
  - `data = d;`
  - `maxHP = d.maxHP; currentHP = d.maxHP; damage = d.damage; attackInterval = d.attackInterval;`
  - `SetSecondsPerCell(d.speed);` (T2)
  - `GetComponent<EnemyAI>()?.ApplyData(d);` (null-safe; EnemyAI is AddComponent-ed before Configure by the spawner)
  - fire `OnHealthChanged` (or re-init the HP bar) so the runtime HP bar reflects the SO maxHP (RESEARCH §7 caveat).
- Keep `Enemy.Awake()` hardcoded defaults as Inspector fallbacks (no NRE if data null).

**Acceptance:**
- An Enemy `Configure`d with Wilk data has maxHP 15 / dmg 3 / attackInterval 1; with Tank data maxHP 30 / dmg 7. Verify via runtime Inspector / debug log.
- Enemy with no data still spawns using fallbacks (no NRE).

### T4 — `EnemyAI` stores range/isRanged from data [CODE]
- Add `[SerializeField] int attackRange = 1;` and `[SerializeField] bool isRanged = false;`.
- Add `public void ApplyData(EnemyData d) { attackRange = Mathf.Max(1, d.attackRange); isRanged = d.isRanged; }`.
- **Do NOT** change the MarchToCitadel/HuntDefender state machine or the Citadel-attack timer — Phase 8 only stores the data (Phase 9 consumes range/isRanged for shooting).

**Acceptance:**
- After `ApplyData(Lucznik)`, `attackRange==4` and `isRanged==true` (verify via Inspector at runtime). Brain behavior unchanged vs 05-01.

### T5 — Per-type shape sprite generation [CODE]
- Extend `UnitSpawner`: `static Sprite MakeShapeSprite(EnemyShape shape, Color color, int px=32)` — draw the shape into the pixel buffer (point-in-triangle / diamond / hexagon / circle; Square = existing full fill).
- Static cache `Dictionary<(EnemyShape,Color),Sprite>` — generate each combo once (RESEARCH §8), mirror `GetUnitSprite`/`GetBarSprite` caching.

**Acceptance:** Each `EnemyShape` yields a visibly distinct sprite; same shape+color reused from cache (not regenerated per spawn).

### T6 — World-space label + visual entry point [CODE]
- Add `static void ApplyEnemyVisual(Enemy e, EnemyData d)` to `UnitSpawner`:
  - set the enemy's `SpriteRenderer.sprite = d.spriteOverride != null ? d.spriteOverride : MakeShapeSprite(d.shape, d.color)`; keep color red via `d.color`/`UnitColor`.
  - add a child "Label" GameObject (parented under the enemy so it dies with it) with world-space text = `d.label`, anchored ~`+0.5` cell above, repositioned in `LateUpdate`, sorting just above the body (mirror `UnitHealthBar` pattern). Text set once (no per-frame alloc).
- Renderer: `TextMesh` (zero-dependency default) — see T6b.

**Acceptance:**
- Spawned Wilk/Łucznik/Miecznik are all red, visibly different shapes, each with the correct label ("wilk"/"łucznik"/"tank") floating above and following the unit. No per-frame string allocation.

### T6b — Confirm label renderer (TextMesh vs TMP) [HUMAN — Unity Editor]
- Decide `TextMesh` (zero new dependency, recommended) vs world-space `TextMeshPro` (crisper; TMP package already present but may prompt "Import TMP Essentials" once).
- If TMP chosen and the prompt appears → Import TMP Essentials.

**Acceptance:** Label renders in Play mode without missing-font / pink-material errors.

### T7 — Create the 3 EnemyData assets [HUMAN — Unity Editor]
- **After T1 compiles** (so `EnemyData.cs.meta` GUID exists), create via `Assets → Create → Citadel → Enemy Data` in a new `Assets/Scripts/Units/Data/` folder (mirrors `Buildings/Data/`):
  - **Wilk.asset** — enemyName "Wilk", label "wilk", maxHP 15, damage 3, attackInterval 1.0, attackRange 1, isRanged false, speed 0.4, color red, shape Triangle.
  - **Lucznik.asset** — "Łucznik"/"łucznik", maxHP 20, damage 5, attackInterval 2.0, attackRange 4, isRanged **true**, speed 0.6, color red, shape Diamond.
  - **Miecznik.asset** — "Miecznik"/"tank", maxHP 30, damage 7, attackInterval 1.5, attackRange 1, isRanged false, speed 0.8, color red, shape Hexagon.
- (HUMAN because the `.asset` YAML references the script GUID generated only after Unity imports `EnemyData.cs` — RESEARCH §1.1.)

**Acceptance:** 3 `.asset` files exist with values per the D-02 table; verify each in the Inspector.

---

## Notes / boundaries
- No new AI/targeting/attack behavior (EnemyAI March/Hunt logic untouched).
- Archer shot behavior + visual = **Phase 9** (D-08).
- The Enemy prefab's `data` slot can stay empty (RaidEvent sets it per spawn in 08-02); optionally assign a default for standalone testing (optional HUMAN).
- New folder `Assets/Scripts/Units/Data/` — consistent with `Buildings/Data/`.
