# Phase 13: Balance & Integration Test — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (ostatnia — po wszystkich)

<domain>
## Phase Boundary
Finalne balansowanie wszystkich statów + test integracji wszystkich systemów razem (raid + dzień/noc + typy + ranged + trening + osadnicy + leczenie) + edge cases + FPS.

**Phase 13 covers:** BAL-01, BAL-02 + sprzątnięcie known-issues.
**Depends on:** wszystkie poprzednie.

</domain>

<decisions>
## Implementation Decisions

- **D-01 — Pełny balans:** wszystkie kluczowe staty jako SerializeField (w większości już są): EnemyData (per typ), poziomy wojownika (Phase 12), długości cyklu (DayNightCycle), koszty rekrutacji/treningu (BuildingData), budżet/eskalacja raidu (RaidConfig), tempo leczenia (HealingManager), staty cywila-obrońcy. Iteracyjne strojenie.
- **D-02 — Test scenariuszy:** raid dzień / raid noc (wojownicy budzą się, cywile w domach) / raid bez wojowników (cywile bronią) / raid z wojownikami lvl3 (widoczna różnica) / auto-raid grace (X dni) / Susza-lock (EVT-06). FPS≥30 we wszystkich, brak crashy.
- **D-03 — Edge cases + known-issues:** **B1 (2×2 placement nachodzi na Cytadelę)** — domknąć jeśli nie naprawione wcześniej (user: wrzucone do fali agentów). Pierwszy auto-raid 60-120s/X dni po starcie. Pathfinding 30+ jednostek. Reconciliation populacja↔fizyczni osadnicy (04.2) bez desyncu.

</decisions>

<canonical_refs>
## Canonical References
- `.planning/REQUIREMENTS.md` — BAL-01/02 + wszystkie staty
- Wszystkie CONTEXT/PLAN faz 1-12 + 04.1/04.2
- Kod: EnemyData, RaidConfig, DayNightCycle, HealingManager, BuildingData, Warrior (poziomy), PopulationManager

</canonical_refs>

<code_context>
## Existing Code Insights
- Większość knobów to już SerializeField (świadomie przez wszystkie fazy) — Phase 13 to głównie strojenie wartości + scenariusze, nie nowy kod.
### Test
- Mock scenariusze (dzień/noc/bez wojowników/lvl3), FPS≥30, edge cases, B1 fix weryfikacja.

</code_context>

<deferred>
## Deferred Ideas
- Finalna grafika izometryczna → osobny milestone GFX (v2).
- Save/load, multiplayer, scenariusze → v2.

</deferred>

---

*Phase: 13-balance-integration-test (ostatnia)*
*Context gathered: 2026-05-30*
