# Phase 9 — Plan 09-01: Ranged Enemy Archers (Łucznicy)

**Phase:** 09-ranged-combat-lucznicy
**Plan:** 09-01-ranged-enemy-archers
**Created:** 2026-05-30
**Status:** Ready to execute (after Phase 8)
**Requirements:** RANGE-01, RANGE-02, RANGE-03
**Depends on:** Phase 8 (EnemyData: isRanged/attackRange/damage/attackInterval), Phase 3 (IDamageable + Unit.CombatTick), Phase 5 (EnemyAI brain), Pathfinder (grid A*).
**Spec:** `09-CONTEXT.md` (D-01..D-05), `09-RESEARCH.md` (GROUND TRUTH §1 — czytaj PRZED kodowaniem).

---

## Goal

Wróg-łucznik (`isRanged == true`) atakuje z dystansu: podchodzi (Pathfinder A*) do komórki w `rangedRange` (Chebyshev, ~4) od celu, **zatrzymuje się** i strzela co `attackInterval` (2s) — **instant hit** (`target.TakeDamage(damage)`) + **LineRenderer** linia ~0.3s. Cel = najbliższy obrońca (`UnitRegistry.Defenders`), fallback Cytadela (`CitadelTarget`). Wilk/miecznik (melee) bez zmian — `Unit.CombatTick` (8-adjacency) nietknięty. Ranged napisany generycznie (`IDamageable` target, opcjonalny `RangedAttack` helper), w v1 używany tylko przez wroga.

> **Reality note (z RESEARCH §1 — KRYTYCZNE):** walka melee jest w **`Unit.CombatTick`** (8-adjacency), NIE w EnemyAI. EnemyAI to „mózg" (`AiMode { MarchToCitadel, HuntDefender }`) + osobny timer ataku Cytadeli. Dystanse są **gridowe int Chebyshev** (`gridX/gridY`, `Mathf.Max(dx,dy)`), ruch przez `Unit.MoveTo`→`Pathfinder.FindPath(Vector2Int,Vector2Int)`. `IDamageable` ma `CurrentHP/MaxHP/TakeDamage/OnHealthChanged` (BRAK `IsAlive`, brak namespace). `EnemyData`/`isRanged` jeszcze NIE istnieją (Phase 8). Plan trzyma się TEGO, nie CONTEXT-owego world/manhattan/Pathfinder-niewykorzystany.

---

## Acceptance criteria (tied to requirements)

### RANGE-01 — Atak z dystansu (instant hit)
- [ ] Gdy cel w `rangedRange` (Chebyshev w komórkach: `Mathf.Max(|dx|,|dy|) <= rangedRange`) i cooldown gotowy → `target.TakeDamage(damage)` natychmiast (bez pocisku).
- [ ] Strzały co `attackInterval` (2s dla łucznika), gated akumulatorem dt (wzór: `citadelAttackTimer`).
- [ ] Łucznik **nie strzela** gdy cel poza zasięgiem (najpierw podchodzi przez `MoveTo`).
- [ ] Hit = grid distance check (NIE physics raycast, NIE world `Vector2.Distance`).

### RANGE-02 — Wizual strzału
- [ ] Po każdym strzale LineRenderer rysuje linię łucznik→cel (world-pos przez `GridToWorld`), widoczną ~0.3s, potem chowaną (timer-in-Update, nie coroutine).
- [ ] LR tworzony w runtime (per-archer, reuse — bez alokacji per strzał), `sortingOrder > 1000` (nad jednostkami — `Unit` używa 1000+), bez magenta (material OK w URP).
- [ ] (Opcjonalnie) `impactPrefab != null` → particle-burst na pozycji celu przy trafieniu.

### RANGE-03 — Target selection
- [ ] Cel = **najbliższy żywy obrońca** (Chebyshev, via `UnitRegistry.Defenders`); brak → **Cytadela** (`CitadelTarget.Health`).
- [ ] Cel ginie/znika → re-select (Unit po `Die()` jest Destroy → null-check; Cytadela → `Health.CurrentHP>0`); brak NRE.

### Move-to-in-range (D-04) + kontrast
- [ ] Łucznik path-uje do komórki w `rangedRange` od celu (stand-off), **zatrzymuje się** i strzela — NIE wchodzi na adjacency.
- [ ] Wilk/miecznik (`isRanged=false`) nadal wchodzi w melee przez `Unit.CombatTick` — brak regresji; kontrast widoczny.

### Perf
- [ ] 20+ łuczników jednocześnie bez spadków FPS / bez GC spike per strzał (throttle repath + stagger już w `Configure`).

---

## Tasks

> CODE = zmiany w `Assets/**` (przez kolejny GSD command). HUMAN = ręczna robota w Unity Editor.

### T1 — [CODE] Pre-flight: Phase 8 data + kontrakty (read-only verify)
Potwierdzone w RESEARCH §1, ale Phase 8 może dopiero powstać — zweryfikować realny stan:
- Czy istnieje `EnemyData` SO z `isRanged`, `attackRange` (int komórki), `damage`, `attackInterval`. **Dziś NIE** (Enemy.Awake placeholder; brak isRanged). Jeśli niegotowe → T2 fallback / decyzja zespołu.
- `IDamageable`: `CurrentHP/MaxHP/TakeDamage(int)/OnHealthChanged` — brak `IsAlive`. „Żywy" = `CurrentHP>0` lub null (Unit Destroy po śmierci).
- `EnemyAI`: `AiMode{MarchToCitadel,HuntDefender}`, `aggroRadius (Chebyshev cells)`, `repathInterval`, gałąź ataku Cytadeli (`citadelAttackTimer`→`citadel.Health.TakeDamage(self.damage)`) — wzór dla ranged.
- `Unit.MoveTo(Vector2Int)`→`Pathfinder.FindPath`; `Unit.CombatTick` = melee 8-adjacency (NIE ruszać); `gridX/gridY` int.
- `UnitRegistry.Defenders`, `CitadelTarget` (Health, RingCells, IsCellAdjacentToFootprint).
**Acceptance:** notatka o stanie Phase 8; wybrana ścieżka (Phase 8 data vs fallback T2).

### T2 — [CODE] Źródło `isRanged` / ranged-statów (data wiring)
- **Jeśli Phase 8 gotowy:** czytać `isRanged`, `attackRange` (int), `damage`, `attackInterval` z `EnemyData` (przez `Enemy`).
- **Fallback (Phase 8 niegotowy):** serializowane pola na `EnemyAI` (lub `Enemy.Awake`, styl placeholderów): `bool isRanged`, `int rangedRange (~4)`, ranged `attackInterval (~2)`, ranged `damage`. Łucznik = prefab z `isRanged=true`.
- Łucznik: `rangedRange` >> aggro/melee adjacency (kontrast). Wilk/miecznik bez zmian.
**Acceptance:** EnemyAI ma `isRanged` + ranged staty z jednego źródła; kompiluje; melee enemy nietknięte.

### T3 — [CODE] `RangedAttack` helper (generic, IDamageable, LR+particle+cooldown)
Lekki helper (komponent na łuczniku LUB plain class w EnemyAI):
- Pola: `int rangedRange`, `int damage`, `float attackInterval`, `Material lineMaterial`, `GameObject impactPrefab` (opcj.), `Color lineColor` (red).
- API: `bool InRange(int sx,int sy,int tx,int ty)` (Chebyshev), `void Shoot(IDamageable target, Vector3 from, Vector3 to)` (instant `TakeDamage` + linia + opcj. particle), `Tick()` (hide-line timer), cooldown po stronie wołającego lub w helperze.
- Null-safe (`target==null` → no-op).
- v1: wołany tylko z EnemyAI gdy `isRanged`; bez twardej zależności od Enemy (gotowe pod v2/ADV-03 — obrońca gracza).
**Acceptance:** kompiluje; `TakeDamage` tylko gdy in-range + cooldown; null = no-op (brak NRE).

### T4 — [CODE] LineRenderer visual (runtime, per-archer, ~0.3s)
- W kodzie: child GO + `AddComponent<LineRenderer>`: `positionCount=2`, `startWidth=endWidth=0.05`, `useWorldSpace=true`, `lineColor`, **`sortingOrder=2000`** (> Unit 1000+), `enabled=false`, material = `lineMaterial` z fallbackiem `new Material(Shader.Find("Sprites/Default"))`.
- Endpoints: `GridManager.GridToWorld(gridX,gridY)` łucznika i celu.
- Po strzale: `SetPosition(0/1)`, `enabled=true`, `lineHideAt=Time.time+0.3f`; w `Tick()`/`Update` `if(enabled && Time.time>=lineHideAt) enabled=false`. Reuse (zero alokacji/strzał).
**Acceptance:** linia widoczna ~0.3s i znika; nad jednostkami; bez magenta; bez GC spike/strzał.

### T5 — [CODE] Optional impact particle (skip-friendly)
- `impactPrefab != null` → burst na `GridToWorld(target.gridX,target.gridY)` przy trafieniu (jedna reużywana instancja: `ps.transform.position=pos; ps.Play()`).
- Null → tylko linia, zero błędów.
**Acceptance:** z prefabem widać burst; bez prefaba działa sama linia.

### T6 — [CODE] EnemyAI ranged branch (`isRanged`) — `RangedAttack` AiMode + tick
- Dodać `RangedAttack` do `enum AiMode` (lub osobny gating).
- Na początku `Update()` (po `IsEngagedInMelee` guard): `if (self.isRanged) { RangedTick(); return; }` — łucznik nie używa melee-freeze ani gałęzi melee Cytadeli.
- `RangedTick()` (wzór: istniejąca gałąź ataku Cytadeli — osobny timer + TakeDamage):
  - throttled (`repathInterval`) `SelectRangedTarget()` + `IssueStandoffMove(target)`.
  - jeśli cel null/martwy → march do `NearestRingCell` (Cytadela).
  - jeśli `InRange(self,target)` → akumuluj shotTimer; co `attackInterval` → `RangedAttack.Shoot(target, myWorld, targetWorld)`.
- `SelectRangedTarget()`: najbliższy obrońca (Chebyshev, `UnitRegistry.Defenders`, promień `max(aggroRadius,rangedRange)`); brak → `CitadelTarget`.
- `IssueStandoffMove`: `MoveTo(standoffCell)` w `rangedRange` od celu (de-dupe jak `IssueMove`); patrz T... (move-to-in-range w tym tasku lub osobno — patrz T7).
- Wilk/miecznik: `Update()` idzie starą ścieżką (Decide/March/Hunt) → `Unit.CombatTick` melee. NIETKNIĘTE.
**Acceptance:** łucznik: wybierz cel→podejdź do stand-off→stój→strzelaj (linia, dmg co 2s); miecznik nadal melee (brak regresji); kompiluje, czysta konsola.

### T7 — [CODE] Move-to-in-range stand-off cell (Pathfinder reuse)
- `standoffCell`: kierunek od celu do łucznika; pierwsza walkable (`!GridManager.IsCellOccupied`) komórka z `Cheb(cell,targetCell) <= rangedRange`, najbliżej łucznika. Dla Cytadeli: komórka Chebyshev `<= rangedRange` do footprint (reuse `RingCells`/`IsCellAdjacentToFootprint` rozszerzone o range).
- `MoveTo(standoffCell)` przez istniejący Pathfinder (nearest-reachable gdy zablokowane — graceful). Brak zmian w Pathfinderze.
- Stop & shoot gdy `InRange`; re-path do nowej stand-off dopiero gdy `cheb > rangedRange` (margines 1 — anty-wibracja).
**Acceptance:** łucznik staje ~rangedRange od celu i strzela; nie wchodzi na adjacency; nie re-path co frame; brak drgania na granicy.

### T8 — [HUMAN] Scene/prefab wiring (minimal)
W Unity Editor (NIE w worktree):
- Prefab łucznika: `isRanged=true`, `rangedRange (~4)`, ranged `attackInterval (~2)`, `damage` sensowny. (Jeśli Phase 8 gotowy — na `EnemyData` łucznika.)
- Przypisać `lineMaterial` (`Sprites/Default` lub URP unlit) — zalecane mimo fallbacku (pewność w URP).
- (Opcjonalnie) `impactPrefab` = mały ParticleSystem burst.
- Upewnić się, że `RaidEvent.SpawnWave`/spawner może wystawić łucznika (Phase 8 typy) i woła `EnemyAI.Configure`.
**Acceptance:** w Play mode linia widoczna (nie magenta); particle działa jeśli podpięty.

### T9 — [HUMAN] UAT (z CONTEXT §Test)
- 2 łuczników + 1 obrońca → stają ~3-4 komórki, strzelają (linia ~0.3s), obrońca `currentHP` maleje co ~2s.
- Usuń obrońcę → łucznik celuje w Cytadelę i strzela w zasięgu.
- Dodaj miecznika → wchodzi w melee (8-adjacency), kontrast widoczny.
- 20+ łuczników → brak spadków FPS / GC spike.
**Acceptance:** obserwacje zgodne; zero NRE/błędów w konsoli.

---

## CODE vs HUMAN split

| Task | Type | Summary |
|---|---|---|
| T1 | CODE (read-only) | Pre-flight: stan Phase 8 + kontrakty (IDamageable, EnemyAI, Pathfinder, registry) |
| T2 | CODE | Źródło `isRanged`/ranged-statów (EnemyData lub fallback serialized) |
| T3 | CODE | `RangedAttack` helper (generic, IDamageable, Chebyshev, LR+particle+cooldown) |
| T4 | CODE | LineRenderer runtime visual (per-archer, ~0.3s, sortingOrder>1000) |
| T5 | CODE | Optional impact particle (skip-friendly) |
| T6 | CODE | EnemyAI `RangedAttack` AiMode + `RangedTick` + target selection |
| T7 | CODE | Move-to-in-range stand-off cell (Pathfinder reuse, hystereza) |
| T8 | HUMAN | Prefab/EnemyData: isRanged+staty, lineMaterial, opcj. impactPrefab, spawner |
| T9 | HUMAN | UAT + perf sanity |

**HUMAN scene work minimalne:** LineRenderer tworzony w runtime (T4) — żaden GameObject linii w scenie. Ręczne kroki: staty łucznika (Phase 8 EnemyData lub prefab), (zalecany) materiał linii, (opcjonalny) particle prefab, spawner łucznika, testy.

---

## Dependencies

- **Phase 8 (TWARDA, dziś NIEGOTOWA):** `EnemyData.isRanged/attackRange/damage/attackInterval` — `EnemyData`/`isRanged` jeszcze nie istnieją (Enemy.Awake placeholder). Bez nich: fallback serialized (T2) lub wstrzymanie. **Decyzja w T1.** Także: spawner musi umieć wystawić łucznika (typy z Phase 8).
- **Phase 3:** `IDamageable` (CurrentHP/MaxHP/TakeDamage/OnHealthChanged) + `Unit.CombatTick` (melee — NIE ruszać). Cel przyjmuje instant `TakeDamage(int)`.
- **Phase 5:** `EnemyAI` (`MarchToCitadel/HuntDefender`, gałąź ataku Cytadeli = wzór ranged), `CitadelTarget`, `Configure`+stagger.
- **`UnitRegistry.Defenders`:** źródło obrońców (gotowe, bez FindObjects).
- **`Pathfinder.FindPath(Vector2Int,Vector2Int)`:** używany przez `MoveTo` — reuse bez zmian (różnica tylko goal=standoff).
- **Out of scope (v2):** ranged gracza (ADV-03), pociski arc/LOS, kiting/cofanie, balans liczb (Phase 13).

---

## Open questions (with recommended defaults)

| # | Question | Recommended default |
|---|---|---|
| OQ-1 | Manhattan (CONTEXT D-01) vs Chebyshev (kod używa wszędzie)? | **Chebyshev** (`Mathf.Max(dx,dy)`) — spójne z `aggroRadius`/melee 8-adjacency/Pathfinder. „manhattan" w CONTEXT = „grid distance"; różnica przy range≈4 mała. |
| OQ-2 | Combat tick: w EnemyAI czy reuse `Unit.CombatTick`? | **W EnemyAI** (osobny `RangedTick`). `Unit.CombatTick` to melee 8-adjacency — nie nadaje się do dystansu. Wzór: istniejąca gałąź ataku Cytadeli. |
| OQ-3 | Target selection: nearest defender w aggro/range (podejdź) czy tylko w range (pasywne)? | **Nearest defender w `max(aggroRadius,rangedRange)` + fallback Cytadela** — aktywne podchodzenie (D-04), reuse `FindNearestDefenderInAggro`. |
| OQ-4 | LineRenderer material: serialized (HUMAN) czy runtime `Shader.Find`? | **Serialized `lineMaterial` + runtime fallback** `Sprites/Default` — pewność w URP, bez magenta. sortingOrder=2000 (> Unit 1000+). |
| OQ-5 | Hystereza na granicy zasięgu? | **Tak** — strzelaj gdy `cheb<=range`, re-path do nowej stand-off dopiero gdy `cheb>range` (margines 1 komórka). |
| OQ-6 | Particle-burst na trafieniu w tym planie? | **Opcjonalnie (T5), skip-friendly** — działa bez prefaba. |
| OQ-7 | Źródło `isRanged` jeśli Phase 8 niegotowy? | **Serialized fallback** (`isRanged`+`rangedRange` na EnemyAI/Enemy, styl placeholderów w Enemy.Awake); migracja na EnemyData gdy Phase 8 gotowy. |
| OQ-8 | LOS (budynki blokują strzał)? | **Nie w v1** — instant hit zawsze trafia w zasięgu. Bresenham gridowy (Pathfinder zna `IsCellOccupied`) → v2. |
| OQ-9 | `RangedAttack` jako MonoBehaviour komponent czy plain class w EnemyAI? | **Plain class/embedded w EnemyAI** dla v1 (mniej GameObject overhead), API gotowe pod ekstrakcję do komponentu w v2 (obrońca gracza). |

---

*Plan 09-01 for Phase 09 — ranged-combat-lucznicy. Planning only; no Assets/** changes.*
