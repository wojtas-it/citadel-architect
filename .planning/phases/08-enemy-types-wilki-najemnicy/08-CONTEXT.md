# Phase 8: Enemy Types (EnemyData SO) + Auto-raid + Budżet — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (po Phase 5; domyka eskalację odsuniętą z Phase 5)

<domain>
## Phase Boundary
Dywersyfikacja wrogów przez `EnemyData` ScriptableObject (3 typy) + **domknięcie eskalacji raidu** odłożonej z Phase 5: losowy mix typów, auto-trigger, budżet rosnący z czasem.

**Phase 8 covers:** ENEMY-V2-01..04 + (zmienione/przeniesione z Phase 5) ENEMY-04 (budżet), EVT-05 (auto-trigger).
**NIE obejmuje:** sam atak ranged łucznika (Phase 9 — Phase 8 tylko definiuje `isRanged`/`attackRange` w danych) · UI raidu (Phase 7).

</domain>

<decisions>
## Implementation Decisions (z dyskusji)

- **D-01 — EnemyData SO:** pola `enemyName`, `maxHP/currentHP`, `damage`, `speed` (sec/cell), `attackInterval`, `attackRange`, `isRanged` (bool), `color`, opcjonalnie litera. Wzorzec jak `BuildingData`.
- **D-02 — 3 typy (staty z ROADMAP, placeholdery, balans Phase 13):**
  - **Wilk**: HP=15, dmg=3, speed=0.4 s/cell (szybki), attackInterval=1s, range=1 (melee), kolor ciemnoszary, litera „W".
  - **Łucznik najemnik**: HP=20, dmg=5, speed=0.6, attackInterval=2s, range=4, **isRanged=true** (strzela od Phase 9), kolor zielonkawy, litera „Ł".
  - **Miecznik (tank)**: **HP=30, dmg=7** (user-adjusted), speed=0.8 (tank), attackInterval=1.5s, range=1 (melee).
- **D-03 — Wizual (user):** wszystkie wrogowie **czerwoni**, ale **różne KSZTAŁTY** per typ (np. trójkąt/romb/kwadrat — do czasu finalnej grafiki) + **mały napis nad jednostką**: „wilk" / „łucznik" / „tank". (Generowane runtime jak obecne kwadraty w `UnitSpawner`; napis = world-space TMP/tekst nad sprite, wzorzec jak pasek HP z Phase 3.)
- **D-08 — Particle/strzał łucznika (user pytanie → decyzja):** **wizual strzału należy do Phase 9** (RANGE-02: LineRenderer ~0.3s po strzale). Rekomendacja: linia + **opcjonalny mały particle-burst w punkcie trafienia** — dorzucimy w Phase 9, nie w Phase 8 (Phase 8 = tylko dane `isRanged`/`attackRange` + wygląd typu). Zapisane jako pomysł do Phase 9.
- **D-04 — Losowy mix:** każdy raid spawnuje mix typów wg wag konfigurowalnych per raid# (np. raid 1 = 60% wilki/30% łucznicy/10% miecznicy; późniejsze cięższe). Wagi w `RaidConfig`/EnemyData.
- **D-05 — Auto-trigger (EVT-05):** pierwszy raid auto po **X dniach grace** (DayNumber z DayNightCycle), kolejne częstsze. Manualny przycisk zostaje. (X knob w RaidConfig.)
- **D-06 — Budżet (ENEMY-04):** skład raidu losowy ale ograniczony: **suma HP wrogów ≤ X**, **łączny dmg/min ≤ Y**; X i Y **rosną z DayNumber**. Spawn dobiera typy do wyczerpania budżetu. (X/Y/krzywa wzrostu w RaidConfig — 05-01 zostawił `dmgPerMinBudget` jako reserved knob.)
- **D-07 — Runtime staty z SO:** Enemy czyta staty z przypisanego EnemyData (wilk faktycznie szybszy itd.), zastępuje hardcoded w `Enemy.cs`.

## Open (discretion)
- Krzywa wzrostu X/Y (liniowa per dzień? progi?); dokładne wagi mixu per raid#; jak EnemyAI (05-01) konsumuje speed/range z SO; wielofalowość (ENEMY-05 — single wave z 05-01, opcjonalnie fale tutaj).

</decisions>

<canonical_refs>
## Canonical References
- `.planning/REQUIREMENTS.md` — ENEMY-V2-01..04, ENEMY-04 (budżet), EVT-05 (auto), ENEMY-05 (fale)
- `.planning/phases/05-ai-wroga-event-najazdu/05-01-...PLAN.md` + `05-RESEARCH.md` — RaidEvent.SpawnWave (budżet HP istnieje, skaluje z DayNumber), RaidConfig (knoby, dmgPerMinBudget reserved), EnemyAI (skonsumuje speed/range/isRanged)
- `.planning/PROJECT.md` / ROADMAP §Phase 8 — staty 3 typów
- Kod: `Units/Enemy.cs` (hardcoded staty → EnemyData), `Units/EnemyAI.cs` (05-01), `Events/RaidEvent.cs` + `RaidConfig.cs` (spawn/budżet/auto), `Buildings/BuildingData.cs` (wzorzec SO), `Core/DayNightCycle.cs` (DayNumber → eskalacja/auto), `Units/UnitSpawner.cs` (kolor+litera sprite)

</canonical_refs>

<code_context>
## Existing Code Insights
- **RaidEvent/RaidConfig (05-01)** już mają budżet-HP skalowany DayNumber + reserved `dmgPerMinBudget` — Phase 8 wypełnia mix typów + dmg/min + auto-trigger.
- **EnemyAI (05-01)** decyduje ruch/atak — skonsumuje speed/attackRange/isRanged z SO (ranged faktycznie w Phase 9).
- **BuildingData** = wzorzec dla EnemyData (CreateAssetMenu).
- **DayNightCycle.DayNumber** = zegar eskalacji + grace dla auto-raidu.

### Test
- Raid spawnuje mix 3 kolorów+liter; wilk widocznie szybszy, miecznik tankuje; budżet rośnie z dniami (więcej/cięższych wrogów); auto-raid startuje po X dniach + kolejne częstsze; manualny dalej działa.

</code_context>

<deferred>
## Deferred Ideas
- Faktyczny atak ranged łucznika (instant hit + linia) → Phase 9 (Phase 8 tylko dane isRanged/range).
- Finalny balans wag/krzywych → Phase 13.
- Wielofalowe raidy → opcjonalnie (single wave z 05-01 wystarcza na teraz).

</deferred>

---

*Phase: 08-enemy-types-wilki-najemnicy (po Phase 5; domyka ENEMY-04/EVT-05)*
*Context gathered: 2026-05-30*
