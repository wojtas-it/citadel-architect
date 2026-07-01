# Phase 12: Training & Levels — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (po Phase 4 — Koszary/panel; niezależne od Phase 5+)

<domain>
## Phase Boundary
Ulepszanie wojowników: klik Koszary → „Trenuj" konsumuje 1 chleb → wszyscy wojownicy tych Koszar +1 poziom (max 3); poziomy skalują HP/damage.

**Phase 12 covers:** TRAIN-01, TRAIN-02, TRAIN-03, TRAIN-04.
**NIE obejmuje:** trening cywili/innych jednostek (v1 tylko wojownicy) · upgrade budynków (v2 TIER).

</domain>

<decisions>
## Implementation Decisions (z dyskusji — jak ROADMAP)

- **D-01 — Przycisk „Trenuj":** w panelu Koszar (obok „Rekrutuj", `BuildingPanelController` z Phase 4) z info „Koszt: 1 chleb / poziom".
- **D-02 — Koszt (user: drożej niż 1 chleb, sensownie eskalujący):** koszt chleba **rośnie z poziomem** (chleb = koniec łańcucha Pole→Młyn→Piekarnia, więc cenny). Placeholder do balansu Phase 13, np. **lvl1→2 = 3 chleba, lvl2→3 = 6 chleba** (SerializeField `trainCostPerLevel[]` lub baza×poziom). Rozważyć też skalowanie liczbą wojowników w Koszarach (discretion — rec: koszt per-poziom-Koszar, niezależny od liczby, prościej).
- **D-07 — Trening TRWA W CZASIE z paskiem ładowania (user, NIE instant):** klik „Trenuj" → płaci chleb → uruchamia trening trwający **kilka sekund** (SerializeField `trainDuration`, np. 8-15s) z **paskiem postępu** (nad Koszarami / w panelu). Po ukończeniu → +1 poziom Koszar. **Noc przerywa trening: progres się ZAPISUJE i trening kończy się następnego dnia** (analogicznie do produkcji stojącej nocą / leczenia — używa `DayNightCycle.IsNight`; pasek zamarza nocą, wznawia o świcie z zachowanym %). Chleb pobierany na starcie treningu (nie zwracany jeśli przerwany — tylko pauza, nie anulowanie).
- **D-02b — Efekt:** po ukończeniu treningu wszyscy wojownicy tych Koszar +1 poziom (max 3).
- **D-03 — POZIOM JEST CECHĄ KOSZAR, nie pojedynczego wojownika:** trening podnosi poziom całych Koszar; każdy wojownik z nich (też świeżo zrekrutowany LUB wyleczony/wracający po Phase 4.1) ma **aktualny poziom tych Koszar**. Upraszcza interakcję z leczeniem (ranni to licznik, nie osoby — nie trzeba śledzić tożsamości/poziomu rannego).
- **D-04 — Skalowanie (placeholder, balans Phase 13):** lvl1 = baseline (HP=50, dmg=10), lvl2 = +20% (60/12), lvl3 = +50% (75/15). Staty wojownika wyprowadzane z poziomu Koszar (RecomputeStats z poziomu — spójne gdy wojownik deployuje na grid w Phase 5/wraca z leczenia).
- **D-05 — Wizual:** literka/numer „L1/L2/L3" na sprite wojownika (lub obwódka).
- **D-06 — Disabled:** „Trenuj" disabled (lub log) gdy: brak chleba LUB Koszary na max poziomie (3).

## Open (discretion)
- Gdzie żyje poziom Koszar (pole na WorkerSlots/Building Koszar); jak deploy wojownika (Phase 5) czyta poziom przy spawnie na grid; UI pokazania poziomu Koszar w panelu.

</decisions>

<canonical_refs>
## Canonical References
- `.planning/REQUIREMENTS.md` — TRAIN-01..04; COMBAT-04/HEAL (interakcja z leczeniem)
- `.planning/phases/04-koszary-rekrutacja-wojownik-w/04-CONTEXT.md` — panel Koszar (BuildingPanelController), WorkerSlots (wojownicy per Koszary)
- `.planning/phases/04.1-leczenie-odradzanie-szpital/04.1-CONTEXT.md` — ranni/leczenie (poziom-Koszar omija problem tożsamości rannego)
- `.planning/phases/05-ai-wroga-event-najazdu/05-02-...PLAN.md` — deploy wojownika na grid czyta staty z poziomu Koszar
- Kod: `UI/BuildingPanelController.cs` (przycisk Trenuj obok Rekrutuj), `Buildings/WorkerSlots.cs` (poziom Koszar?), `Units/Warrior.cs` (RecomputeStats z poziomu), `Core/ResourceManager.cs` (RemoveResource chleb), `Units/UnitSpawner.cs` (litera L1-3)

</canonical_refs>

<code_context>
## Existing Code Insights
- **BuildingPanelController (Phase 4)** — gotowy panel Koszar; dochodzi przycisk „Trenuj" + label poziomu.
- **WorkerSlots** (Koszary) — naturalne miejsce na pole `level` (poziom Koszar) + max.
- **ResourceManager.RemoveResource("chleb",1)** — gotowe; motywuje łańcuch Pole→Młyn→Piekarnia.
- **Warrior staty** — wyprowadzić z poziomu Koszar (RecomputeStats) by deploy (Phase 5) i powrót-z-leczenia (4.1) dawały spójne wartości.

### Test
- Klik Koszary → „Trenuj" (koszt 1 chleb): chleb -1, poziom Koszar +1, wojownicy mają wyższe HP/dmg (inspector + walka), litera L2/L3; brak chleba lub max3 → disabled. Wyleczony/zrekrutowany wojownik dostaje aktualny poziom Koszar.

</code_context>

<deferred>
## Deferred Ideas
- Trening cywili/łuczników gracza → out of scope v1.
- Upgrade tier Koszar (lepsze zbroje) → v2 (TIER-01).
- Poziom per pojedynczy wojownik → odrzucone (poziom-Koszar wybrany).
- Balans liczb → Phase 13.

</deferred>

---

*Phase: 12-training-levels (po Phase 4; niezależne od 5-9)*
*Context gathered: 2026-05-30*
