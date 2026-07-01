# Phase 9: Ranged Combat (Łucznicy) — RESEARCH

**Phase:** 09-ranged-combat-lucznicy
**Researched:** 2026-05-30
**Status:** Planning only (no game code)
**Depends on:** Phase 8 (EnemyData: isRanged / attackRange / damage / attackInterval), Phase 3 (IDamageable + Unit.CombatTick), Phase 5 (EnemyAI brain), Pathfinder (grid A*).

> Research oparty na ODCZYCIE realnego kodu (`EnemyAI.cs`, `Unit.cs`, `Enemy.cs`, `IDamageable.cs`, `Health.cs`, `Pathfinder.cs`, `UnitRegistry.cs`, `CitadelTarget.cs`). **Kilka założeń z 09-CONTEXT.md NIE odpowiada kodowi** — patrz §1 + §1.7. Plan trzyma się kodu.

---

## 0. TL;DR

| Topic | Recommendation |
|---|---|
| Hit / range model | **Grid distance (Chebyshev)** w komórkach — JAK reszta gry (`gridX/gridY`, `Vector2Int`, Pathfinder). NIE physics raycast. NIE world-space `Vector2.Distance` (gra jest grid-based). Manhattan z CONTEXT ≈ OK koncepcyjnie, ale kod używa **Chebyshev** (`Mathf.Max(dx,dy)`) — trzymać Chebyshev dla spójności z `aggroRadius`/melee. |
| Attack model | **Instant hit** — gdy obrońca/Cytadela w `rangedRange` (komórki) i cooldown gotowy → `target.TakeDamage(damage)`. Tick w EnemyAI (NIE w `Unit.CombatTick`, które jest tylko 8-adjacency melee). |
| Visual | **LineRenderer** per-łucznik, 2 pkt, enabled ~0.3s → disabled. Reuse (bez alokacji/strzał). Hide przez **timer-in-Update** (nie coroutine/strzał). |
| Impact particle | **Optional**, serialized prefab; null → tylko linia. Skip-friendly. |
| AI switch | Łucznik to **nowy AiMode `RangedAttack`** w `EnemyAI` (obok `MarchToCitadel`/`HuntDefender`). NIE dotykamy `Unit.CombatTick` (melee zostaje dla wilka/miecznika). |
| Move-to-in-range | `Enemy.MoveTo(cell)` → Pathfinder A*. Łucznik path-uje do **komórki oddalonej o `rangedRange` od celu** i tam stoi; gdy `cheb(self,target) <= rangedRange` → przestań MoveTo, strzelaj. |
| Data source | Phase 8 `EnemyData` (isRanged/attackRange/damage/attackInterval). **Dziś nie istnieje** — `Enemy` ma `damage/attackInterval` z `Unit`, brak `isRanged`. Fallback w T2. |

---

## 1. GROUND TRUTH — jak NAPRAWDĘ działa kod (kluczowe!)

### 1.1 Combat NIE jest w EnemyAI — jest w `Unit.CombatTick` (Phase 3)
- **`Unit.cs` `CombatTick()`** (per-frame): skanuje **8 sąsiednich komórek** (`Neighbors8`, Chebyshev) przez `GridManager.GetUnitAt`, znajduje najbliższego wrogiego `Unit`, co `attackInterval` → `target.TakeDamage(damage)`. **To jest cały melee** — w pełni autonomiczny, oparty na adjacency gridowej.
- `HasHostileNeighbor()` → jeśli wrogi sąsiad istnieje, **ruch zamarza** (KEEP path), jednostka stoi i bije. `IsEngagedInMelee` to eksponuje publicznie.
- Wniosek: **łucznik NIE może użyć `CombatTick`** (to tylko dystans 1, melee). Ranged atak musi być **osobnym tickiem w EnemyAI** (tak jak już jest osobny tick na Cytadelę — patrz 1.2).

### 1.2 `Units/EnemyAI.cs` (Phase 5) — „mózg", nie walka
- `enum AiMode { MarchToCitadel, HuntDefender }` (NIE March/Attack/Hunt z CONTEXT).
- Pola: `aggroRadius = 3f` (**komórki, Chebyshev**), `repathInterval = 0.5f`. Brak `attackRange`/`attackDamage` na EnemyAI — używa `self.damage`/`self.attackInterval` z `Enemy`/`Unit`.
- `Configure(CitadelTarget, aggro, repath)` — wstrzykiwane przez `RaidEvent.SpawnWave`, z losowym stagger pierwszego repath (anty-spike A*).
- `Update()`:
  - jeśli `self.IsEngagedInMelee` → return (Phase 3 freeze prowadzi walkę; nie re-path).
  - co `repathInterval` → `Decide()` (throttled, NIE per-frame).
  - **dedykowana gałąź ataku Cytadeli**: gdy `mode==MarchToCitadel` && `IsAdjacentToCitadel()` → akumuluj `citadelAttackTimer`, co `self.attackInterval` → `citadel.Health.TakeDamage(self.damage)`. **To jest wzorzec do skopiowania dla ranged** (osobny timer + TakeDamage w EnemyAI).
- `Decide()`: `FindNearestDefenderInAggro()` (Chebyshev po `UnitRegistry.Defenders`) → jeśli jest, `mode=HuntDefender`, `MoveTo(CellAdjacentToUnit(defender))`; inaczej `mode=MarchToCitadel`, `MoveTo(NearestRingCell())`.
- `FindNearestDefenderInAggro()`: iteruje **`UnitRegistry.Defenders`** (nie AllUnits/FindObjects), Chebyshev `Mathf.Max(dx,dy)`, w promieniu `Mathf.CeilToInt(aggroRadius)`.
- `IssueMove(goal)`: de-dupe — `MoveTo` tylko gdy goal się zmienił.

### 1.3 `Units/Enemy.cs` — Phase 8 placeholder
- `Enemy : Unit`. `Awake()`: `maxHP=20, currentHP=20, damage=8, attackInterval=1.0f` (placeholdery, balance Phase 13). Komentarz: *"Phase 8 replaces this with EnemyData SO + 3 types (Wilk/Łucznik/Miecznik)"*. **`isRanged`/`attackRange` NIE istnieją** — wchodzą w Phase 8.

### 1.4 `Units/Unit.cs` — baza
- `abstract Unit : MonoBehaviour, IDamageable`. Pola: `gridX, gridY (int)`, `maxHP, currentHP, damage (int)`, `attackInterval (float)`, `secondsPerCell`.
- `MoveTo(Vector2Int target)` → `ComputePath` → `Pathfinder.FindPath(start, target)` → krokowy lerp po komórkach. Re-path na `OnGridChanged`.
- `CurrentHP/MaxHP`, `event OnHealthChanged`, `TakeDamage(int)`, `Die()` (Destroy + `OnUnitDied`).
- `IsHostileTo(other)` = `(this is Enemy) != (other is Enemy)` (brak Faction enum w v1).
- **Wszystko grid-based** (`Vector2Int`, `gridX/gridY`). World-pos tylko do renderu (`GridToWorld`).

### 1.5 `Combat/IDamageable.cs` (Phase 3 / D-08)
- `interface IDamageable { int CurrentHP; int MaxHP; void TakeDamage(int amount); event Action OnHealthChanged; }`. **Brak namespace. Brak `IsAlive`.** (CONTEXT błędnie pisał `IsAlive`/namespace.)
- Implementowane przez `Unit` (jednostki) i `Health` (Cytadela/budynki). Komentarz wprost: *"future ... Phase 9 (ranged) all speak one vocabulary"* — kontrakt JEST przewidziany pod ranged.

### 1.6 `Combat/Health.cs`, `Pathfinder.cs`, `UnitRegistry.cs`, `CitadelTarget.cs`
- **`Health`**: `maxHP/currentHP` domyślnie 150 (NIE 1000), `Configure(max)` z `BuildingData.maxHP`, `TakeDamage(int)`. Game Over = Phase 7.
- **`Pathfinder`**: `static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)` — A* 8-kier. na 50×50, omija budynki, goal-cell dozwolony, **nearest-reachable** gdy goal nieosiągalny. NIE MonoBehaviour, NIE world-space (CONTEXT błędnie). **Jest realnie używany przez `Unit.MoveTo`.**
- **`UnitRegistry`**: `static`, `Defenders` (non-Enemy), `Enemies`, `EnemyCount`. Źródło celów — gotowe, bez FindObjects.
- **`CitadelTarget`** (Phase 5): cache Cytadeli — `Health`, footprint, `RingCells` (komórki marszu), `IsCellAdjacentToFootprint(x,y)`. Współdzielony przez wszystkie EnemyAI. To jest „cel gdy brak obrońcy".

### 1.7 CONTEXT vs RZECZYWISTOŚĆ (rozbieżności — świadome decyzje)

| 09-CONTEXT mówi | Kod naprawdę | Decyzja Phase 9 |
|---|---|---|
| `attackRange=4` **manhattan** | gra używa **Chebyshev** (`Mathf.Max(dx,dy)`) dla `aggroRadius` i melee (8-adjacency) | **Chebyshev w komórkach** (spójne z aggro/melee). „manhattan" w CONTEXT czytać jako „grid distance" — implementuj Chebyshev. **OQ-1.** |
| EnemyAI ma `attackRange/attackDamage` float, `Vector2.Distance` | EnemyAI NIE ma; dystanse są **gridowe int** (`gridX/gridY`); walka w `Unit.CombatTick` | Ranged range = **int komórki** na EnemyAI/EnemyData. Brak world-distance. |
| March/Hunt/Attack states | `MarchToCitadel/HuntDefender` (brak Attack — walka autonomiczna w Unit) | Dodać **`RangedAttack` AiMode** + ranged-tick w EnemyAI (wzór: istniejąca gałąź ataku Cytadeli). |
| Pathfinder NIE używany / world | Pathfinder A* **JEST** używany przez `MoveTo`, grid `Vector2Int` | Move-to-in-range = `MoveTo(standoffCell)` przez istniejący Pathfinder. |
| `IDamageable.IsAlive`, namespace Combat | brak `IsAlive`, brak namespace; jest `CurrentHP/MaxHP/OnHealthChanged` | Cel żywy = `CurrentHP > 0` (jak gałąź Cytadeli). |
| EnemyData (Phase 8) z isRanged | EnemyData nie istnieje; `Enemy` ma damage/attackInterval z Unit | Twarda zależność Phase 8; fallback serialized (T2). |
| attackInterval=2s | Enemy ma `1.0f` | Łucznik własny interval (2s) z EnemyData/pola. |

---

## 2. Range / hit detection: Chebyshev grid distance

### 2.1 Recommendation — Chebyshev w komórkach (jak aggro/melee)
Gra jest w pełni grid-based. `EnemyAI.FindNearestDefenderInAggro` już liczy `cheb = Mathf.Max(|dx|,|dy|)` w komórkach. Ranged MUSI używać tego samego, by:
- być spójnym z `aggroRadius`, melee 8-adjacency i Pathfinderem (`Vector2Int`),
- nie mieszać world-float i grid-int (jednostki adresowane `gridX/gridY`).

```
int Cheb(int ax,int ay,int bx,int by) => Mathf.Max(Mathf.Abs(ax-bx), Mathf.Abs(ay-by));
bool InRange(Unit self, Unit target, int range) => Cheb(self.gridX,self.gridY,target.gridX,target.gridY) <= range;
```
Dla Cytadeli: użyć `CitadelTarget` — jego `RingCells`/footprint do liczenia „w zasięgu" (np. Chebyshev do najbliższej footprint-cell).

### 2.2 Manhattan vs Chebyshev (CONTEXT pisze manhattan)
CONTEXT D-01 mówi „manhattan", ale **całe AI używa Chebyshev**. Rekomendacja: **Chebyshev** (spójność > literalność CONTEXT). Różnica praktyczna mała przy range≈4. Odnotować jako OQ-1 (gdyby zespół chciał manhattan — trywialna zmiana wzoru, ale niespójna z aggro).

### 2.3 Why NOT physics raycast / world-distance — patrz §0 + §1.4. Gra nie używa colliderów do walki ani world-distance; wszystko gridowe.

### 2.4 LOS (budynki blokują strzał)? Out of scope v1 (brak w D-01..D-05). Pathfinder już zna `IsCellOccupied` — Bresenham-LOS gridowy możliwy w v2.

---

## 3. LineRenderer: setup, lifetime, pooling

### 3.1 Runtime setup (minimal HUMAN — brak GO w scenie)
```
var go = new GameObject("ShotLine"); go.transform.SetParent(transform, false);
lr = go.AddComponent<LineRenderer>();
lr.positionCount = 2; lr.startWidth = lr.endWidth = 0.05f; lr.useWorldSpace = true;
lr.material = lineMaterial != null ? lineMaterial : new Material(Shader.Find("Sprites/Default"));
lr.startColor = lr.endColor = lineColor;        // red = wróg
lr.sortingOrder = 2000;                          // > Unit sortingOrder (Unit używa 1000+; patrz Unit.UpdateSortingOrder)
lr.enabled = false;
```
> Uwaga: `Unit.UpdateSortingOrder` ustawia `1000 + (gw+gh) - (gridX+gridY)` → linia musi mieć **wyższy** sortingOrder (np. 2000) by być nad jednostkami.

Pozycje endpoints: `GridManager.GridToWorld(gridX,gridY)` dla łucznika i celu (spójne z renderem jednostek).

### 3.2 Per-shot ~0.3s (D-02) — timer-in-Update
Coroutine/strzał = GC przy 20-30 łucznikach. Timer:
```
void FireLine(Vector3 from, Vector3 to){ lr.SetPosition(0,from); lr.SetPosition(1,to); lr.enabled=true; lineHideAt=Time.time+0.3f; }
// Update(): if (lr.enabled && Time.time>=lineHideAt) lr.enabled=false;
```

### 3.3 Pooling — per-archer (rec), NIE central
Jeden LR/łucznik, reuse. ≤30 łuczników → ≤30 LR, pomijalne. Central pool = over-engineering (max 1 linia/łucznik/2s).

### 3.4 Unity 6 / URP material (najczęstszy bug)
- URP bez zgodnego materiału → **magenta**. `Sprites/Default` działa w URP i Built-in. `Shader.Find` może być strip'owany w buildzie → **serialized `Material lineMaterial`** + runtime fallback. OQ-4.
- sortingOrder > 1000 (patrz 3.1).

---

## 4. Impact particle (user idea — optional)
- Serialized `ParticleSystem`/`GameObject impactPrefab`. `!= null` → burst na world-pos celu (`GridToWorld(target.gridX,target.gridY)`).
- Reuse jednej instancji per łucznik (`ps.transform.position = pos; ps.Play();`) — bez Instantiate w hot path.
- null → tylko linia, zero błędów. NIE wymagane przez RANGE-01/02/03.

---

## 5. EnemyAI: melee ↔ ranged switch

### 5.1 Łucznik = nowy `AiMode.RangedAttack` (NIE ruszać Unit.CombatTick)
- `Unit.CombatTick` (8-adjacency melee) zostaje dla wilka/miecznika **bez zmian**.
- W `EnemyAI`: dodać `RangedAttack` do enum + gałąź. Gating: na początku `Update()` sprawdzić `if (self.isRanged) { RangedTick(); return; }` — łucznik ma własny przepływ (decide target → move-to-standoff → shoot), nie korzysta z melee-freeze ani z gałęzi Cytadeli melee.
- Wzorzec do skopiowania: istniejąca gałąź **ataku Cytadeli** w `Update()` (osobny `citadelAttackTimer` + `TakeDamage`) — ranged robi analogicznie, tylko z wyborem celu (obrońca/Cytadela) i LineRenderer.

### 5.2 RangedTick (pseudokod, grid-based)
```
void RangedTick()
{
    // throttled decide (jak Decide): wybierz cel
    repathTimer -= dt;
    if (repathTimer <= 0) { repathTimer = repathInterval; rangedTarget = SelectRangedTarget(); IssueStandoffMove(rangedTarget); }

    if (rangedTarget == null || !TargetAlive(rangedTarget)) { /* march to citadel ring */ return; }

    if (InRange(rangedTarget))
    {
        // stop moving (de-dupe: don't issue new MoveTo) + shoot on cooldown
        shotTimer += dt;
        if (shotTimer >= self.attackInterval) { shotTimer = 0; Shoot(rangedTarget); }
    }
    // else: MoveTo(standoffCell) już wydane w Decide; po prostu czekaj aż dojdzie
}
```
- `Shoot`: `target.TakeDamage(self.damage)` + `FireLine(myWorld, targetWorld)` + optional particle.
- `TargetAlive`: dla `Unit` → `currentHP>0` (lub null po Destroy); dla Cytadeli → `citadel.Health.CurrentHP>0`.

### 5.3 SelectRangedTarget (RANGE-03)
- **Najbliższy obrońca** (Chebyshev) — reuse logiki `FindNearestDefenderInAggro`, ale z promieniem = `max(aggroRadius, rangedRange)` (łucznik musi „widzieć" obrońcę, do którego podejdzie). Iteracja po `UnitRegistry.Defenders`.
- Brak obrońcy → **Cytadela** (`CitadelTarget`). To mapuje D-03 „nearest defender else Citadel".
- Cel jako wspólny uchwyt: można trzymać `IDamageable currentRangedTarget` + `gridX/gridY` źródła (Unit ma gridX/gridY; dla Cytadeli policzyć najbliższą footprint-cell).

### 5.4 Kontrast z melee (acceptance)
- Wilk/miecznik (`isRanged=false`): `Update()` idzie starą ścieżką → `Unit.CombatTick` melee (podchodzi na adjacency, bije). Łucznik (`isRanged=true`): `RangedTick`, staje w `rangedRange`, strzela. Test: spawn obu, obserwuj dystans + linię.

---

## 6. Move-to-in-range (D-04) — reuse Pathfinder

### 6.1 Stand-off cell
Łucznik path-uje do komórki w `rangedRange` od celu (NIE na komórkę celu):
- Tani wariant (rec): kierunek od celu do łucznika; pierwsza **walkable** komórka (`!GridManager.IsCellOccupied`) z `Cheb(cell,target) <= rangedRange`, najbliżej łucznika; `MoveTo(cell)` (de-dupe jak `IssueMove`).
- Dla Cytadeli: stand-off = komórka z Chebyshev `<= rangedRange` do footprint (można reużyć `RingCells` rozszerzony lub policzyć).
- Pathfinder zwraca nearest-reachable gdy zablokowane — graceful.

### 6.2 Stop & shoot
Gdy `InRange` → przestań wydawać nowe `MoveTo` (de-dupe goal); `Unit.MoveTo` skończy bieżący path i jednostka stanie. Strzelaj (§5.2). Anty-wibracja: re-path do nowej stand-off dopiero gdy `cheb > rangedRange` (margines 1 komórka). OQ-5.

### 6.3 Pathfinder bez zmian
`Unit.MoveTo` / `Pathfinder.FindPath(Vector2Int,Vector2Int)` — różnica tylko w **wyborze goal** (standoff zamiast adjacency-to-unit). Brak zmian w Pathfinderze.

---

## 7. Generic-but-enemy-only (D-05)
- Wydzielić `RangedAttack` jako lekki helper (MonoBehaviour komponent na łuczniku LUB plain class trzymana w EnemyAI): pola `rangedRange (int)`, `damage`, `attackInterval`, `Material lineMaterial`, `GameObject impactPrefab`, `Color lineColor`; metody `bool InRange(int sx,int sy,int tx,int ty)`, `Shoot(IDamageable target, Vector3 from, Vector3 to)`, `Tick()` (hide-line).
- Cel = `IDamageable` (kontrakt nie zna stronnictwa — `Unit` i `Health` oba go implementują) → ten sam kod dla obrońcy-łucznika gracza w v2 (ADV-03).
- `lineColor` konfigurowalny (red=wróg). W v1 wołany TYLKO z EnemyAI gdy `isRanged`.
- NIE budować Faction/targeting frameworku (gra używa `this is Enemy`).

---

## 8. Unity 6 / perf
- **NIE** używać `FindObjectsOfType` — jest `UnitRegistry.Defenders` (ograniczone, ≤15 obrońców / ≤30 wrogów per CONTEXT/RaidConfig).
- Decyzje (wybór celu, standoff) throttlowane `repathInterval=0.5s` + losowy stagger (już w `Configure`) → 20-30 łuczników nie liczy A* w tej samej klatce. Strzał gated `attackInterval`.
- GC: brak coroutine/strzał (§3.2), LR reuse (§3.3), iteracja po istniejącym `Defenders` (bez `new`).
- `Time.time`/akumulator dt cooldowny (wzór jak `citadelAttackTimer`).
- Skala: ranged tick to int-Chebyshev + (raz/2s) TakeDamage + 2× SetPosition — trywialne. Bottleneck = A* przy repath; mitigacja: de-dupe goal + throttle + nearest-reachable.
- URP material LR (§3.4) — realne ryzyko „nie widać/magenta".

---

## 9. Test plan (z 09-CONTEXT §Test)
- 2 łuczników + 1 obrońca: podchodzą na ~rangedRange (3-4 komórki), **stają**, strzelają — linia ~0.3s, obrońca `currentHP` maleje co ~2s.
- Bez obrońcy w zasięgu: łucznik → Cytadela, strzela gdy w zasięgu footprint.
- **Kontrast:** miecznik (`isRanged=false`) wchodzi w melee (8-adjacency, `Unit.CombatTick`); łucznik stoi dalej — różnica widoczna.
- Optional particle jeśli prefab podpięty.
- Perf: 20+ łuczników — brak spadków FPS / GC spike per strzał.

---

## 10. Risks

| Risk | Mitigation |
|---|---|
| Phase 8 `EnemyData`/`isRanged` niegotowe (dziś nie istnieją) | T1 gate; fallback serialized `isRanged`+`rangedRange` na EnemyAI/Enemy (styl placeholderów w Enemy.Awake). |
| Pomylenie modeli zasięgu (manhattan CONTEXT vs Chebyshev kod) | Chebyshev (spójne z aggro/melee). OQ-1. |
| Próba użycia `Unit.CombatTick` do ranged | NIE — to melee 8-adjacency. Ranged = osobny tick w EnemyAI (wzór: gałąź ataku Cytadeli). |
| LineRenderer magenta / pod jednostkami | Serialized material + `Sprites/Default` fallback; sortingOrder > 1000 (Unit używa 1000+). |
| Regresja melee (wilk/miecznik) | `Unit.CombatTick` nietknięty; ranged tylko za `if(isRanged)` w EnemyAI. |
| Cel znika mid-cooldown (Destroy) | `Unit` po `Die()` jest Destroy → null-check; Cytadela → `Health.CurrentHP>0`. |
| Drganie na granicy zasięgu | Margines 1 komórka do re-pathu (OQ-5). |
| A* spike przy wielu łucznikach | throttle + stagger (już w Configure) + de-dupe goal. |

---

*Research for Phase 09 — ranged-combat-lucznicy. Planning only; no Assets/** changes.*
