# Phase 7: UI Raidu + Game Over — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (po Phase 5 + 6)

<domain>
## Phase Boundary
Dopiąć UX pętli raidu: pasek HP Cytadeli, liczniki raidu, notyfikacja przed startem, GameLog raidu, Game Over screen. Buduje na Phase 5 (raid + HP Cytadeli + RaidConfig.warningSeconds) i Phase 6 (liczba obrońców).

**Phase 7 covers:** CIT-03, CIT-04, UI-01, UI-02, UI-03, UI-04, UI-05.
**NIE obejmuje:** logika raidu/walki (Phase 5) · behavior cywili (Phase 6) · typy wrogów (Phase 8).

</domain>

<decisions>
## Implementation Decisions (z dyskusji — wszystkie rekomendowane)

- **D-01 — Pasek HP Cytadeli (CIT-03):** **world-space nad Cytadelą, reuse `UnitHealthBar` z Phase 3** (zaprojektowany pod to). Widoczny podczas raidu / gdy HP<max.
- **D-02 — Liczniki raidu (UI-02):** **minimalny tekst** „Wrogowie: N | Obrońcy: M", widoczny tylko podczas raidu. **Osobny komponent** (wzorzec DayNightDisplay) — NIE ruszamy `HUDController.cs` (Win-1250). Dane z `UnitRegistry` (05-01).
- **D-03 — Notyfikacja przed raidem (UI-01):** **duży wyśrodkowany tekst** „NADCIĄGA NAJAZD! Xs" z countdownem (X = `RaidConfig.warningSeconds`), znika gdy raid startuje.
- **D-04 — Game Over (CIT-04, UI-05):** **prosty funkcjonalny fullscreen panel** przy HP Cytadeli=0: napis + „Restart scenariusza" (reload sceny) + „Powrót do menu" (MainMenu via `SceneLoader`). Detekcja HP=0 już jest hookowana w 05-01.
- **D-05 — GameLog raidu (UI-04):** wpisy „Najazd rozpoczęty!", „Wojownik zginął" (każda śmierć), „Cytadela zagrożona!" (HP<50%), „Najazd odparty!" (koniec). Reuse `GameLog`.

## Open (discretion)
- Forma/animacja paneli; próg „Cytadela zagrożona" (50% — konfigurowalne); czy liczniki pokazują też wrogów przed dojściem.

</decisions>

<canonical_refs>
## Canonical References
- `.planning/REQUIREMENTS.md` — CIT-03/04, UI-01..05
- `.planning/phases/05-ai-wroga-event-najazdu/05-01-...PLAN.md` — RaidEvent (start/end, HP=0 hook), RaidConfig.warningSeconds, UnitRegistry (liczniki), CitadelTarget/Health
- Kod: `UI/UnitHealthBar.cs` (Phase 3 — reuse nad Cytadelą), `Combat/Health.cs` (Cytadela HP), `Units/UnitRegistry.cs` (żywi wrogowie/obrońcy), `UI/GameLog.cs`, `Core/SceneLoader.cs` (reload/MainMenu), `Events/RaidEvent.cs`/`RaidConfig.cs`, `UI/HUDController.cs` (Win-1250 — NIE edytować; nowe komponenty osobno)

</canonical_refs>

<code_context>
## Existing Code Insights
- `UnitHealthBar` (Phase 3) zaprojektowany jako reużywalny pod Cytadelę — D-01 to bezpośrednie zastosowanie.
- `UnitRegistry` (05-01) ma żywe jednostki → liczniki D-02.
- HP=0 hook + RaidEvent OnEnd (05-01) → triggery Game Over / „Najazd odparty".
- `SceneLoader` → restart sceny / MainMenu.
- Wszystkie nowe UI jako osobne komponenty (Win-1250 HUDController nietknięty).

### Test
- Raid start → notyfikacja countdown → znika; podczas raidu pasek HP Cytadeli maleje, liczniki Wrogowie/Obrońcy live; GameLog wpisy; HP=0 → Game Over panel z restart/menu działającymi.

</code_context>

<deferred>
## Deferred Ideas
- Statystyki/score na Game Over (przetrwane dni, zabici) → ewent. później/Phase 13.
- Bogatsze animacje paneli → v2 polish.

</deferred>

---

*Phase: 07-ui-raidu-game-over (po Phase 5 + 6)*
*Context gathered: 2026-05-30*
