# Phase 11: Daily Workforce Routine (ZWINIĘTA) — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (cienki domyk po 04.2 + Phase 5/6)

> **Większość Phase 11 wchłonięta przez fundament 04.2** (fizyczni osadnicy chodzą dom↔praca o zmierzchu/świcie, śpią nocą, produkcja stoi nocą — slice WORKFLOW-04 już zrobiony przy Phase 10). Phase 11 zostaje jako **cienki domyk integracji noc↔raid**.

<domain>
## Phase Boundary
Domknięcie wyjątku: **raid w nocy budzi wojowników** (WORKFLOW-05 exception) + finalna integracja noc↔raid↔hide.

**Phase 11 covers (residual):** WORKFLOW-05 (wyjątek raid-w-nocy). WORKFLOW-01..04 zrealizowane w 04.2 (+ Phase 10 slice).
**NIE obejmuje:** sama rutyna dom↔praca (04.2) · behavior cywili (Phase 6).

</domain>

<decisions>
## Implementation Decisions
- **D-01 — Raid w nocy budzi wojowników:** gdy raid startuje w nocy, wojownicy z Koszar **ignorują 'śpij'** i wychodzą bronić (deploy jak Phase 5); cywile zostają w domach (chowają się jak Phase 6). Po raidzie — jeśli nadal noc — wracają spać.
- **D-02 — Integracja stanów:** rozstrzygnięcie priorytetu stanów jednostki (sen vs hide vs defend vs rally) — jeden spójny stan-machine (na bazie 04.2 + Phase 6). Raid > noc dla wojowników; noc/hide dla cywili (chyba że defend).
- **D-03 — Cienki zakres:** jeśli 04.2 + Phase 5/6 pokryją to w całości, Phase 11 może zredukować się do testu integracyjnego (weryfikacja, nie nowy kod). Planner oceni co realnie zostało.

</decisions>

<canonical_refs>
## Canonical References
- `.planning/phases/04.2-fizyczni-osadnicy-ruch/04.2-CONTEXT.md` — rutyna dom↔praca/noc (WORKFLOW-01..04)
- `.planning/phases/05-ai-wroga-event-najazdu/` (deploy wojowników) + `06-...` (cywile hide)
- `.planning/REQUIREMENTS.md` — WORKFLOW-05 (wyjątek raid-noc); WORKFLOW-01..04 (w 04.2)
- Kod: `Core/DayNightCycle.cs` (IsNight/OnPhaseChanged), `Events/RaidEvent.cs` (start w nocy → budzi), jednostki stan-machine (04.2/Phase 6)

</canonical_refs>

<code_context>
## Existing Code Insights
- Noc + produkcja-stop + sen = 04.2. Raid deploy = Phase 5. Hide cywili = Phase 6. Phase 11 = tylko skleić „raid w nocy budzi wojowników" + priorytety stanów.
### Test
- Raid w nocy: wojownicy budzą się i bronią, cywile w domach; po raidzie (noc) wracają spać; FPS stabilne.

</code_context>

<deferred>
## Deferred Ideas
- Jeśli całość pokryta wcześniej → Phase 11 = test integracyjny (część Phase 13).

</deferred>

---

*Phase: 11-daily-workforce-routine (zwinięta; residual po 04.2)*
*Context gathered: 2026-05-30*
