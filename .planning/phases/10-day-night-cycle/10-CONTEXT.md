# Phase 10: Day/Night Cycle - Context

**Gathered:** 2026-05-29
**Status:** Ready for planning

<domain>
## Phase Boundary

Wprowadzić **system pory dnia** — `DayNightCycle` (3 min dzień + 1.5 min noc, konfigurowalne), automatyczne przełączanie stanu, **ciemny tint nocą** (overlay) oraz **HUD** z ikoną słońce/księżyc + countdown do następnej pory. Cykl działa od startu gry i jest raid-agnostyczny.

**Phase 10 covers requirements:** DAYNIGHT-01, DAYNIGHT-02, DAYNIGHT-03, DAYNIGHT-04

**Phase 10 does NOT cover (czysto wizualne w tej fazie):** wpływ nocy na gameplay — produkcja staje / jednostki śpią / chodzenie do domów → **Phase 11** (WORKFLOW-01..05); raid w nocy budzący wojowników → **Phase 11**; faktyczny auto-spawn raidu (DAYNIGHT-04 „raid może startować nocą" jest realnie testowalny dopiero gdy raid istnieje) → **Phase 5**; finalna grafika cyklu (gradient, gwiazdy, prawdziwe sprite'y słońca/księżyca) → **v2 (GFX-04)**. W Phase 10 noc to TYLKO tint + HUD; nic nie pauzuje ani nie zasypia.

**Uwaga wykonawcza:** to **jedyna faza tej fali pisząca do `GameScene.unity`** (overlay nocy + elementy HUD) — dlatego jest osobnym strumieniem (Filip / scene-writer), a Phase 3 zostaje off-scene. Kod (DayNightCycle/DayNightDisplay) można napisać niezależnie; autorowanie overlay+HUD w scenie to krok ręczny w Unity Editor.

</domain>

<decisions>
## Implementation Decisions

### Tint nocy (DAYNIGHT-02)
- **D-01:** Pełnoekranowy **ciemnoniebieski UI overlay** (Image pod Canvas, alpha ~0.4) z **płynnym fade in/out (~2-3s)** o zmierzchu i świcie. Niezależny od kamery/renderera (prosty, przewidywalny). Wartość alpha + czas fade jako SerializeField (tuning w Phase 13).

### HUD pory dnia (DAYNIGHT-03)
- **D-02:** **Osobny komponent `DayNightDisplay`** (wzorzec istniejącego `ClockDisplay`) — ikona słońce/księżyc + countdown sekund do następnej pory (np. „☾ 47s"). **NIE edytujemy `HUDController.cs`** (jest w Windows-1250 — ryzyko mojibake); HUD dnia/nocy żyje jako własny mały komponent czytający `DayNightCycle.Instance` w `Update()`.

### Zegar + licznik dni
- **D-03:** `DayNightCycle` ma **własny akumulator czasu** (niezależny od `GameClock`), startuje od początku gry. Wzorzec Update-based jak `GameClock` (`t += Time.deltaTime` gdy działa) — przy ESC/pauzie `Time.timeScale=0` `deltaTime=0`, więc cykl **naturalnie pauzuje** (spójne z GameManager Playing↔Paused). Liczy **numer dnia** („Dzień 1/2/3…") — przyda się pod eskalację raidów (Phase 5 / ENEMY-04) i Phase 13.

### Testowalność / debug
- **D-04:** **Debug-hotkey** natychmiast przeskakujący dzień↔noc + `dayDuration` (=180) / `nightDuration` (=90) jako `SerializeField` (skracalne np. do 10s do szybkiego testu). Pełny cykl 4.5 min jest za długi do iteracji — to musi być testowalne szybko.

### Claude's Discretion (architektura)
- **D-05:** `DayNightCycle` jako **singleton `DayNightCycle.Instance`** (analogicznie do `GameClock.Instance`), z publicznym `bool IsNight`, czasem-do-następnej-pory i **eventem/callbackiem `OnPhaseChanged`** (subskrybenci z Phase 11: `ProductionBuilding` sprawdzi `IsNight`, jednostki zasną). State machine day↔night. Overlay i elementy HUD dodawane do `GameScene.unity` (scene-writer) — forma (prefab instancjonowany w runtime vs autorowany w scenie) do decyzji plannera; rekomendacja: maksimum przez kod/prefab, minimum ręcznej edycji sceny.
- **D-06:** Raid-agnostyczność (DAYNIGHT-04) = system po prostu **nie wiąże się** z porą przy (przyszłym) spawnie raidu; w Phase 10 nie ma jeszcze raidu (Phase 5), więc nic do zrobienia poza nie-blokowaniem. Cytadela zawsze aktywna (nie śpi).

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project artifacts
- `.planning/ROADMAP.md` §"Phase 10: Day/Night Cycle" — goal + 5 success criteria (DayNightCycle dayDuration=180/nightDuration=90 SerializeField; auto day→noc→day; ciemny overlay alpha~0.4 + fade; HUD słońce/księżyc + countdown; raid w obu porach)
- `.planning/REQUIREMENTS.md` §"Day/Night Cycle" — DAYNIGHT-01/02/03/04
- `.planning/PROJECT.md` §Key Decisions (cykl dzień 3min / noc 1.5min, ciemny tint nocą), §Constraints
- `.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md` — wzorzec singletonu managera, Update-based loop

### Existing code (branch master)
- `Assets/Scripts/Core/GameClock.cs` — **wzorzec dla `DayNightCycle`**: `Instance` singleton, `gameTime += Time.deltaTime` w `Update()` gdy `isRunning`, `GetFormattedTime()`. DayNightCycle = analogiczny manager z własnym timerem + state day/night + IsNight + licznik dni.
- `Assets/Scripts/UI/ClockDisplay.cs` — **wzorzec dla `DayNightDisplay`**: mały komponent z `[SerializeField] TextMeshProUGUI`, czyta `GameClock.Instance` w `Update()`. Skopiować wzorzec, czytać `DayNightCycle.Instance` (ikona + countdown).
- `Assets/Scripts/UI/HUDController.cs` — **NIE edytować** (Windows-1250, mojibake w kodzie). HUD dnia/nocy jako osobny komponent.
- `Assets/Scripts/Core/GameManager.cs` — stany gry Playing↔Paused (ESC, `Time.timeScale`). DayNightCycle ma respektować pauzę (naturalnie przez `Time.deltaTime`).
- `Assets/Scenes/GameScene.unity` — **kanoniczna scena buildu** (TYLKO ta, nie `Assets/GameScene.unity`): tu dodać overlay (UI Image pod Canvas) + elementy HUD (ikona + countdown). Phase 10 = scene-writer.

### No external specs
Brak zewnętrznych ADR/spec — wymagania w pełni ujęte w decyzjach powyżej + ROADMAP/REQUIREMENTS.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- **`GameClock`** — gotowy wzorzec Update-based managera czasu z singletonem; `DayNightCycle` go kopiuje (własny timer, nie sync — D-03).
- **`ClockDisplay`** — gotowy wzorzec małego komponentu HUD czytającego manager → TMP; `DayNightDisplay` go kopiuje (ikona + countdown — D-02).
- **Canvas w `GameScene.unity`** — istniejący HUD (resource/pop/morale texts, przyciski) — miejsce na ikonę pory dnia; overlay jako pełnoekranowy Image pod tym samym Canvas (lub osobny sorting).

### Established Patterns
- **Singleton managers** (`GameClock.Instance`, `GameManager.Instance`) — `DayNightCycle.Instance` analogiczny.
- **Update-based time** — `t += Time.deltaTime`; pauza przez `Time.timeScale=0` (ESC) działa automatycznie.
- **Mały komponent-display per HUD element** (ClockDisplay) — zamiast pakować wszystko w HUDController (który jest Win-1250).
- **Polski w UI, English w identyfikatorach C#.**

### Integration Points
- **Nowy `DayNightCycle.cs`** (`Assets/Scripts/Core/`) — manager: timer, state, IsNight, dzień #, OnPhaseChanged.
- **Nowy `DayNightDisplay.cs`** (`Assets/Scripts/UI/`) — ikona + countdown z `DayNightCycle.Instance`.
- **Overlay** — UI Image (ciemnoniebieski, alpha sterowana fade) w `GameScene.unity`; sterowany przez DayNightCycle (kod ustawia alpha) — forma do decyzji plannera.
- **Forward (NIE w Phase 10):** `ProductionBuilding`/jednostki będą czytać `DayNightCycle.Instance.IsNight` w Phase 11 — projektować API pod to (publiczne IsNight + event).

### Build / Test Considerations
- Brak automated tests — manualny play-mode. Debug-hotkey + skracalne czasy (D-04) konieczne, bo cykl 4.5 min za długi.
- Część w scenie (overlay + HUD GameObjects + wiring DayNightDisplay) wymaga Unity Editor — krok ręczny (Filip), udokumentowany w manual checklist. Kod (DayNightCycle/DayNightDisplay) niezależny od sceny.

</code_context>

<specifics>
## Specific Ideas

- **Osobny `DayNightDisplay` zamiast HUDController** — świadomie, by ominąć Windows-1250 mojibake w HUDController.cs.
- **Licznik dni** — pod eskalację raidów (Phase 5/ENEMY-04) i scenariusze testowe (Phase 13).
- **API pod Phase 11** — publiczne `IsNight` + `OnPhaseChanged`, żeby produkcja/jednostki mogły się podpiąć bez przeróbki.
- **Phase 10 = scene-writer tej fali** — cała turbulencja `GameScene.unity` siedzi tu (overlay + HUD), Phase 3 zostaje off-scene.

</specifics>

<deferred>
## Deferred Ideas

- **Produkcja staje w nocy / jednostki śpią / chodzą do domów / rano wracają** → **Phase 11** (WORKFLOW-01..05; `ProductionBuilding` czyta `IsNight`).
- **Raid w nocy budzi wojowników** → **Phase 11**.
- **Realny test „raid może startować nocą" (DAYNIGHT-04)** → wymaga raidu z **Phase 5**; w Phase 10 tylko nie-blokujemy.
- **Finalna grafika cyklu** (gradient nieba, gwiazdy, prawdziwe sprite'y słońca/księżyca, animacje) → **v2 GFX (GFX-04)**.

</deferred>

---

*Phase: 10-day-night-cycle*
*Context gathered: 2026-05-29*
