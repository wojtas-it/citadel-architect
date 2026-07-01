# Phase 9: Ranged Combat (Łucznicy) — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (po Phase 8 — EnemyData.isRanged/attackRange + Phase 3 combat)

<domain>
## Phase Boundary
Łucznicy (wróg `isRanged=true` z Phase 8) atakują z dystansu zamiast wchodzić w melee: instant hit + linia wizualna, podchodzą „in range" i stamtąd strzelają.

**Phase 9 covers:** RANGE-01, RANGE-02, RANGE-03.
**NIE obejmuje:** jednostki ranged gracza (v2, ADV-03 — w v1 tylko wróg) · definicja typów (Phase 8).

</domain>

<decisions>
## Implementation Decisions (z dyskusji — jak ROADMAP)

- **D-01 — Atak ranged:** łucznik w zasięgu `attackRange=4` (manhattan) od obrońcy/Cytadeli → strzela, **instant hit** (raycast/distance check), HP celu maleje o `damage`. attackInterval=2s (z EnemyData).
- **D-02 — Wizual:** **LineRenderer** linia między łucznikiem a celem ~0.3s po każdym strzale, potem znika.
- **D-03 — Target selection (RANGE-03):** najbliższy obrońca w zasięgu; jeśli żaden — Cytadela (gdy w zasięgu).
- **D-04 — Ruch „in range":** łucznik szuka pozycji w `attackRange` i stamtąd strzela (NIE wchodzi wprost na cel jak miecznik). Gdy podejdzie na range → zatrzymuje się i strzela.
- **D-05 — Tylko wrogowie:** w v1 ranged ma wyłącznie wróg-łucznik. System piszemy generycznie (reuse pod ew. v2/obrońców), ale używa go tylko Enemy. Łucznicy/wieże gracza = v2 (ADV-03, out of scope).

## Open (discretion)
- Raycast vs czysty distance check (rec: distance/manhattan — spójne z gridem); pula/recykling LineRenderer dla wielu łuczników (perf); jak EnemyAI (05-01) przełącza się melee↔ranged wg isRanged.

</decisions>

<canonical_refs>
## Canonical References
- `.planning/REQUIREMENTS.md` — RANGE-01/02/03; v2 ADV-03 (ranged gracza — out of scope)
- `.planning/phases/08-enemy-types-wilki-najemnicy/08-CONTEXT.md` — EnemyData.isRanged/attackRange/damage/attackInterval (Łucznik najemnik)
- Kod: `Units/EnemyAI.cs` (05-01 — dodać gałąź ranged: podejdź in-range + strzelaj), `Units/Enemy.cs`/`EnemyData` (Phase 8), `Combat/IDamageable.cs`+`Health.cs` (Phase 3 — cel przyjmuje dmg), `Units/Unit.cs` (combat base), `Pathfinding/Pathfinder.cs` (ruch do pozycji in-range)

</canonical_refs>

<code_context>
## Existing Code Insights
- **EnemyAI (05-01)** już ma stany march/hunt/attack — Phase 9 dodaje wariant „ranged": zamiast wejść w melee, zatrzymaj się w `attackRange` i strzelaj.
- **IDamageable/Health (Phase 3)** — cel (obrońca/Cytadela) przyjmuje instant dmg tym samym kontraktem.
- **isRanged/attackRange (Phase 8)** — dane sterujące; melee (wilk/miecznik) vs ranged (łucznik) z jednego SO.
- LineRenderer = nowy lekki wizual (recykling dla perf).

### Test
- Spawn 2 łuczników + 1 obrońca: łucznicy podchodzą na ~3-4 komórki, zatrzymują się, strzelają (linia widoczna ~0.3s), obrońca dostaje dmg; bez celu w zasięgu strzelają w Cytadelę gdy w range; miecznik dalej wchodzi w melee (kontrast).

</code_context>

<deferred>
## Deferred Ideas
- Jednostki/wieże ranged gracza → v2 (ADV-03).
- Pociski z łukiem/arc zamiast instant + linia → v2 polish.
- Balans range/dmg/interval → Phase 13.

</deferred>

---

*Phase: 09-ranged-combat-lucznicy (po Phase 8)*
*Context gathered: 2026-05-30*
