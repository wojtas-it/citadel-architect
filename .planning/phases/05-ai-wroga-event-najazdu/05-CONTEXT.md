# Phase 5: AI Wroga + Event Najazdu - Context

**Gathered:** 2026-05-29
**Status:** Ready for planning (po wykonaniu Phase 4 — zależy od Koszar/wojowników)

> **Uwaga zakresowa:** dyskusja wprowadziła **system flag (rally) do sterowania wojownikami** — to świadome rozszerzenie. **Zmienia wcześniejszą granicę „brak manualnej kontroli jednostek"** (PROJECT Out of Scope „Patrolowanie wojowników") — flaga rally WCHODZI do v1. Zmienia też ENEMY-04 (stała liczba wrogów per raid → budżet losowy z limitami) i odsuwa EVT-05 (auto-trigger) na później. Do sformalizowania w ROADMAP/REQUIREMENTS.

<domain>
## Phase Boundary

`RaidEvent` w frameworku zdarzeń (Strategy z Phase 1, jak `DroughtEvent`): wrogowie (czerwone kwadraty, 1 typ) spawnują z losowej krawędzi, **pathfindingiem idą do Cytadeli i ją atakują** (CIT-02; Cytadela ma `Health` z Phase 3), walcząc po drodze z obrońcami. **Wojownicy z Koszar (Phase 4) wychodzą bronić** — domyślnie bronią Cytadeli/biją najbliższych, ale gracz może ich **kierować flagą rally**. Trigger: **manualny przycisk** „Wywołaj najazd" (auto-losowy odłożony). Tylko jedno zdarzenie naraz (EVT-06).

**Phase 5 covers:** ENEMY-01, ENEMY-02, ENEMY-03, COMBAT-05, CIT-02, EVT-03, EVT-04, EVT-06 + **system flag rally** (nowe). ENEMY-04/EVT-05 częściowo (model budżetu; auto-trigger odłożony).

**Phase 5 does NOT cover:** behavior cywili hide/defend → Phase 6 · UI raidu + pasek HP Cytadeli + Game Over screen → Phase 7 · typy wrogów (EnemyData) → Phase 8 · ranged → Phase 9 · pełny auto-losowy trigger z rosnącymi limitami → później (z Phase 8 typami).

</domain>

<decisions>
## Implementation Decisions

### AI wroga (cel + walka) — ENEMY-02, ENEMY-03, COMBAT-05
- **D-01:** Domyślny cel wroga = **Cytadela** (pathfinding + atak melee gdy w sąsiedztwie). Wróg **aktywnie poluje na najbliższego obrońcę w ~3 komórkach** (priorytet walki nad ruchem do Cytadeli); po zabiciu obrońcy **wraca do marszu na Cytadelę**. (wybrana opcja b). Promień „agro" (~3) jako SerializeField.

### Obrona wojowników + SYSTEM FLAG RALLY (nowe, rdzeń Phase 5)
- **D-02:** Po starcie raidu wojownicy przypisani do Koszar **wychodzą na grid** (spawn obok Koszar). **Domyślne zachowanie:** bronią Cytadeli i/lub atakują najbliższych wrogów (dokładny default — trzymać pozycję przy Cytadeli vs ruszać do najbliższego wroga — **Claude's discretion**). Po odpartym raidzie **wracają do swoich Koszar**.
- **D-02a (FLAGA RALLY):** Gracz może **kliknąć Koszary** (może być wiele Koszar = **wiele drużyn** wojowników, każda osobno) → w panelu (panel budynku z Phase 4) pojawia się **przycisk z ikoną flagi**. Klik → flaga „w ręce" → gracz **stawia ją na mapie** (ghost-placement jak przy budynkach) → wojownicy **tej** Koszary maszerują w stronę flagi.
- **D-02b (agro w drodze):** Po drodze do flagi, jeśli wojownik **napotka wroga** → **zawsze priorytetowo** przełącza agro na niego, walczy, a po jego pokonaniu **wraca do wyznaczonego celu (flagi)**.
- **D-02c (anulowanie):** Flagę można **anulować** stawiając nową LUB **prawym przyciskiem** na już postawionej. Wtedy wojownicy tej Koszary wracają do **domyślnej obrony** (Cytadela / najbliżsi wrogowie).
- **D-02d (Claude's discretion):** persystencja flagi po raidzie; czy flaga działa też poza raidem (gdy wojownicy w Koszarach); czy wojownicy „trzymają pozycję" na fladze czy patrolują wokół; wizual flagi; reużycie ghost-placement z `BuildingSystem`.
- **Integracja:** przycisk flagi dochodzi do **panelu Koszar budowanego w Phase 4** (`BuildingPanelController`) — Phase 5 go rozszerza.

### Trigger + eskalacja — EVT-04, EVT-03, (ENEMY-04/EVT-05 zmienione)
- **D-03:** **Na teraz: TYLKO manualny przycisk** „Wywołaj najazd" (analogiczny do „Wywołaj suszę"; przerabiamy obecny `RaidButtonHandler`, który dziś wysyła wrogów na krawędź, na prawdziwy `RaidEvent`). **Auto-losowy trigger odłożony** (poki co ręczny).
- **D-03a (model eskalacji — docelowy):** raidy będą **losowe, ale ograniczone budżetem**: suma HP wrogów ≤ **X**, łączny dmg/min ≤ **Y** (ew. inne limity). **X i Y rosną z czasem gry** → trudniejsze raidy z czasem, przy zachowaniu losowości składu. W Phase 5 (1 typ wroga) = manualny trigger + prosty budżet (np. konfigurowalna liczba/HP-cap); **pełny losowy auto-trigger z rosnącymi X/Y + mix typów wejdzie z Phase 8** (typy wrogów). Zmienia ENEMY-04 (sztywne „raid N = M wrogów" → budżet) — do aktualizacji w REQUIREMENTS.

### Koniec raidu (detekcja) — CIT-02 (lose), hook do Phase 6
- **D-04:** Raid kończy się gdy **wszyscy wrogowie martwi** → wojownicy **wracają do Koszar** → `RaidEvent.OnEnd` (odblokowuje kolejne zdarzenia). **Detekcja przegranej** gdy HP Cytadeli = 0 (sam **ekran Game Over = Phase 7**; tu tylko wykrycie + hook). **Hook „wszyscy wojownicy zginęli → cywile bronią" = Phase 6** (w Phase 5 tylko detekcja/zaczep, bez logiki cywili).

### EVT-06
- **D-05:** Tylko jedno zdarzenie aktywne naraz — raid blokuje Suszę i odwrotnie. Wymuszone w `GameEventSystem.StartEvent<T>()` (mechanizm już istnieje z Phase 1).

</decisions>

<canonical_refs>
## Canonical References
- `.planning/ROADMAP.md` §"Phase 5: AI Wroga + Event Najazdu" — 6 success criteria
- `.planning/REQUIREMENTS.md` — ENEMY-01..03, COMBAT-05, CIT-02, EVT-03/04/06 (oraz ENEMY-04/EVT-05 — zmienione/odłożone per D-03)
- `.planning/phases/04-koszary-rekrutacja-wojownik-w/04-CONTEXT.md` — model wojowników przypisanych do Koszar + panel budynku (flaga go rozszerza) + building-selection (`BuildingSelector`) + ghost-placement
- `.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md` — framework `BaseGameEvent`/Strategy (RaidEvent wzorowany na DroughtEvent)
- Kod:
  - `Assets/Scripts/Events/GameEventSystem.cs` + `BaseGameEvent.cs` + `DroughtEvent.cs` — wzorzec dla `RaidEvent` (OnStart spawn wrogów + wojownicy out; OnEnd cleanup; EVT-06 lock)
  - `Assets/Scripts/UI/RaidButtonHandler.cs` — DZIŚ spawnuje wrogów na przeciwną krawędź (test Phase 2); **przerobić na trigger prawdziwego `RaidEvent`**
  - `Assets/Scripts/Units/Enemy.cs` + `Unit.cs` — AI wroga (cel Cytadela + polowanie na obrońcę); combat z Phase 3 (auto-engage, melee)
  - `Assets/Scripts/Pathfinding/Pathfinder.cs` — droga do Cytadeli / do flagi
  - `Assets/Scripts/Buildings/Building.cs` (Cytadela `Health` z Phase 3 = cel) + `BuildingSystem.cs` (ghost-placement do reużycia dla flagi) + panel Koszar (Phase 4)

</canonical_refs>

<code_context>
## Existing Code Insights
- **`GameEventSystem` Strategy + `DroughtEvent`** — `RaidEvent : BaseGameEvent` 1:1 wzorzec; OnStart = spawn wrogów (budżet) + wyjście wojowników; OnTick = ew. fale; OnEnd = powrót wojowników. EVT-06 lock już w StartEvent.
- **`RaidButtonHandler`** — gotowy przycisk + spawn-na-krawędzi; przerobić cel z „przeciwna krawędź" na „Cytadela" i opakować w RaidEvent.
- **Walka (Phase 3)** — auto-engage melee + `IDamageable` (Cytadela ma `Health`); AI dokłada warstwę „dokąd iść" nad istniejącą walką.
- **Pathfinder (Phase 2)** — ścieżka do Cytadeli i do flagi.
- **Koszary + panel + building-selection + ghost-placement (Phase 4)** — flaga rally rozszerza panel Koszar; placement flagi reużywa ghost-mechanizm.

### Build / Test
- Manualny play-mode. Test: „Wywołaj najazd" → wrogowie z krawędzi idą do Cytadeli i ją biją (HP maleje); wojownicy wychodzą i bronią; klik Koszary → flaga → postaw na mapie → drużyna idzie tam, po drodze bije wrogów (agro priorytet) i wraca do flagi; prawy-klik flaga → powrót do default; wszyscy wrogowie martwi → wojownicy wracają, raid koniec; HP Cytadeli 0 → wykryta przegrana (ekran Phase 7).

</code_context>

<specifics>
## Specific Ideas
- **Flaga rally per Koszary** = lekki system rozkazów (RTS-lite): wiele Koszar = wiele drużyn, każda kierowana osobno. Agro na napotkanego wroga ZAWSZE priorytetowo, potem powrót do celu. To rdzeń „czucia" obrony w Phase 5.
- **Budżet raidu (X=suma HP, Y=dmg/min)** rosnący z czasem gry = sposób na sterowanie losowością trudności — projektować spawn pod to (gotowe pod mix typów z Phase 8).
- Na teraz **manualny trigger** (jak Susza) — auto-losowy włączymy później razem z budżetem/typami.

</specifics>

<deferred>
## Deferred Ideas
- **Auto-losowy trigger raidu + rosnące limity X/Y + mix typów** → później (z Phase 8: EnemyData/typy). W Phase 5 manualny + 1 typ + prosty budżet.
- **Behavior cywili (hide/defend, defend gdy ostatni wojownik padł)** → Phase 6 (tu tylko detekcja).
- **UI raidu (countdown, liczniki) + pasek HP Cytadeli + Game Over screen** → Phase 7.
- **Typy wrogów / ranged** → Phase 8 / 9.
- **Patrol/zaawansowane rozkazy ponad rally-flagę** → ewent. v2.

</deferred>

---

*Phase: 05-ai-wroga-event-najazdu*
*Context gathered: 2026-05-29*
