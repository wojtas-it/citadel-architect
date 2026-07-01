# Phase 6: Behavior Cywili (Hide/Defend) — Context

**Gathered:** 2026-05-30
**Status:** Ready for planning (buduje na fundamencie 04.2 + Phase 5 raid; po nich)

<domain>
## Phase Boundary

Cywile reagują na raid: **chowają się** (idą do domów, produkcja pauzuje) gdy na mapie żyje **≥1 wojownik**; **wychodzą bronić** gdy **brak wojowników** lub **ostatni padnie** w trakcie raidu. Po raidzie wracają do pracy. Buduje na **fundamencie 04.2** (fizyczni osadnicy + ruch dom↔praca) i **Phase 5** (raid + wojownicy).

**Phase 6 covers:** DEF-04, DEF-05, DEF-06, DEF-07.
**NIE obejmuje:** UI raidu / Game Over (Phase 7) · sam raid/AI wroga (Phase 5) · fizyczny ruch/dom (04.2 fundament).

</domain>

<decisions>
## Implementation Decisions (z dyskusji)

- **D-01 — Cywil-obrońca AI:** ta sama AI co wojownik **ale BEZ flagi rally** — idzie do najbliższego wroga, auto-engage (Phase 3). Niższe staty (DEF-07): np. cywil 20HP/3dmg vs wojownik 50/10 (konfigurowalne, balans Phase 13).
- **D-02 — Hide vs defend (trigger):** raid start + **≥1 żywy wojownik na mapie** → cywile **HIDE** (idą do domów przez ruch z 04.2, produkcja pauzuje aż raid się skończy). **0 wojowników** (brak Koszar/rekrutacji lub wszyscy martwi) → cywile **DEFEND**. **Ostatni wojownik ginie w trakcie raidu** → cywile w tym momencie wychodzą bronić.
- **D-03 — Którzy:** **WSZYSCY** cywile bronią (gdy defend), nie część.
- **D-04 — Powrót:** po odpartym raidzie cywile-obrońcy **wracają fizycznie** na swoje pozycje pracy (animowany ruch z 04.2), produkcja wznawia. Polegli cywile → „ranni" (Phase 4.1, leczenie+powrót).
- **D-05 — Hide = mechanizm 04.2:** „chowanie się" = ten sam ruch praca→dom co przy nocy (fundament 04.2); nie osobny system.

## Open (planner/discretion)
- Czy cywile-obrońcy mogą dostać flagę rally jak wojownicy? → NIE (user: bez flagi).
- Dokładne staty cywila-obrońcy → placeholder, balans Phase 13.
- Co gdy raid startuje a cywile są w trakcie ruchu dom↔praca (edge) → discretion.

</decisions>

<canonical_refs>
## Canonical References
- `.planning/phases/04.2-fizyczni-osadnicy-ruch/04.2-CONTEXT.md` — **fundament**: ruch dom↔praca, hide=praca→dom, powrót; fizyczni cywile
- `.planning/phases/05-ai-wroga-event-najazdu/05-CONTEXT.md` + `05-02-...PLAN.md` — raid + wojownicy (cywile defend gdy brak wojowników); WarriorAI (cywil reużywa bez flagi)
- `.planning/phases/04.1-leczenie-odradzanie-szpital/04.1-CONTEXT.md` — polegli cywile → ranni
- `.planning/REQUIREMENTS.md` — DEF-04/05/06/07
- Kod: `Units/Civilian.cs` (staty obrońcy), `Units/WarriorAI` (z 05-02, reuse bez flagi), `Events/RaidEvent.cs` (start/end → trigger hide/defend), `Core/PopulationManager.cs` (licznik żywych wojowników → warunek), `Production/ProductionBuilding.cs` (pauza podczas hide)

</canonical_refs>

<code_context>
## Existing Code Insights
- **RaidEvent (05-01)** start/end → hook dla hide/defend; licznik żywych wojowników (UnitRegistry/PopulationManager) → warunek D-02.
- **WarriorAI (05-02)** → cywil-obrońca reużywa tę samą AI, bez gałęzi flagi.
- **Ruch dom↔praca (04.2)** → hide = praca→dom, powrót = dom→praca.
- **ProductionBuilding** już pauzuje (Susza/noc) → dochodzi warunek „cywile schowane podczas raidu".

### Test
- Scenariusz A: ≥1 wojownik + raid → cywile do domów, produkcja stoi. B: 0 wojowników + raid → cywile wychodzą walczyć (niższe staty). C: ostatni wojownik ginie → cywile wychodzą. Po raidzie → wracają, produkcja wznawia; polegli → ranni.

</code_context>

<deferred>
## Deferred Ideas
- Flaga rally dla cywili → poza scope (tylko wojownicy).
- Staty/balans → Phase 13.

</deferred>

---

*Phase: 06-behavior-cywili-hide-defend (po 04.2 + Phase 5)*
*Context gathered: 2026-05-30*
