# Phase 1: Jednostki + Refactor Event Frameworka - Context

**Gathered:** 2026-05-28
**Status:** Ready for planning

<domain>
## Phase Boundary

Wprowadzić **fizyczną warstwę jednostek** (cywil/wojownik/wróg jako GameObjects z pozycją na grid, kolorowymi kwadratami jako sprite'ami, płynnym ruchem między komórkami) oraz **zrefaktorować `GameEventSystem`** na wymienny framework Strategy (BaseGameEvent + DroughtEvent jako pierwsze subklasy). Existing Susza działa identycznie po refaktoryzacji (regression-free). Debug spawn: 1 runtime przycisk + editor menu.

**Phase 1 covers requirements:** UNIT-01, UNIT-02, UNIT-03, UNIT-04, UNIT-05, EVT-01, EVT-02

**Phase 1 does NOT cover:** pathfinding (Phase 2), combat (Phase 3), Koszary (Phase 4), Raid event runtime spawn beyond visual demo (Phase 5), AI wrogów (Phase 5), enemy types (Phase 8), ranged (Phase 9), day/night (Phase 10+), trening (Phase 12).

</domain>

<decisions>
## Implementation Decisions

### Movement Style
- **D-01:** Linear lerp 0.6 sekundy per komórka grid (jeden kierunek, brak diagonali; lub diagonal w prostej linii ale to detal). Domyślne `moveSpeed = 1f/0.6f` (komórki na sekundę).
- **D-02:** Implementacja przez Coroutine lub Update-based interpolation — Claude's discretion. Recommendation: Update-based dla łatwego pause/resume i interakcji z DayNightCycle/Raid state (sleeping units pauzują ruch).

### Event Framework Refactor
- **D-03:** Pattern: **Strategy** — abstract `BaseGameEvent` z `OnStart()/OnTick(deltaTime)/OnEnd()` lifecycle, plus opcjonalne `string DisplayName`, `Type EventType`. Każdy event jako osobna klasa: `DroughtEvent : BaseGameEvent` (pierwsze, migracja z hardcoded), `RaidEvent : BaseGameEvent` (dodawane w Phase 5).
- **D-04:** `GameEventSystem` trzyma listę/Dictionary aktywnych eventów (np. `Dictionary<Type, BaseGameEvent> activeEvents`). API: `StartEvent<T>()`, `EndEvent<T>()`, `IsActive<T>()`, `GetActive<T>()`. Susza-specific behavior w `ProductionBuilding` (sprawdzanie czy produkcja ma stanąć) zamienia `currentEventName == "Susza"` na `GameEventSystem.Instance.IsActive<DroughtEvent>()`.
- **D-05:** EVT-06 ("tylko jedno zdarzenie aktywne naraz") wymuszone w `GameEventSystem.StartEvent<T>()` — jeśli istnieje już aktywny event, nowy zostaje zablokowany z logiem.

### Susza Compatibility
- **D-06:** Susza działa **1:1 identycznie** po refaktoryzacji: duration = 120 sekund hardcoded w `DroughtEvent` (jako pole `[SerializeField] float duration = 120f;` ale defaultem 120). Pauza produkcji Pole Zboża i Zbieracze (resource = "zboze" lub "jagody") — ta sama logika, przeniesiona do `DroughtEvent.OnStart()/OnEnd()` callbacks albo flag sprawdzane przez ProductionBuilding.
- **D-07:** Przycisk UI "Wywołaj suszę" w GameScene **bez zmian** — nadal triggeruje Suszę, ale podpięty pod nowe API `GameEventSystem.Instance.StartEvent<DroughtEvent>()`.
- **D-08:** Logi i HUD timer (`EventTimerDisplay`) działają tak samo — adapter pattern jeśli potrzebne (komponent czyta z `GetActive<BaseGameEvent>()` zamiast `currentEventName` stringa).

### Debug Spawn UX
- **D-09:** Hybrydowo:
  - **Runtime (in-game HUD)**: 1 nowy przycisk **"Wywołaj raid"** obok istniejącego "Wywołaj suszę". Klik = spawn N (np. 3-5, hardcoded w Phase 1) wrogich kwadratów na losowej krawędzi mapy. W Phase 1 wrogowie po spawnie wykonują `MoveTo(losowa komórka)` (test pathfindingu w Phase 2 zastąpi randomizację). Brak AI, brak walki — pure spawn + ruch demo.
  - **Editor only (Unity Menu)**: `Tools > Citadel > Spawn Civilian at Mouse`, `Tools > Citadel > Spawn Warrior at Mouse`, `Tools > Citadel > Spawn Enemy at Mouse` — działają tylko w play mode, spawnują 1 jednostkę odpowiedniego typu w komórce pod kursorem myszy. Idealnie wykorzystują `MenuItem` attribute (jak `BuildingDataCreator` w `Assets/Scripts/Buildings/Editor/`).
- **D-10:** Editor menu items mogą używać `EditorWindow.mouseOverWindow` + `Camera.main.ScreenToWorldPoint` żeby pobrać aktualną komórkę pod myszą. Alternatywa: prompt o gridX/gridY w EditorUtility.DisplayDialog. Implementation detail dla planner.

### Claude's Discretion
Planner i implementator mają swobodę w:
- **Folder structure**: prawdopodobnie `Assets/Scripts/Units/` (Unit.cs, UnitMovement.cs) + `Assets/Scripts/Events/` (BaseGameEvent.cs, DroughtEvent.cs, GameEventSystem.cs refactor)
- **Klasa abstrakcji Unit**: jedna abstract `Unit` z polami HP/damage/owner + Civilian/Warrior/Enemy subklasy, **lub** jedna konkretna `Unit` + `UnitData` ScriptableObject (analogicznie do BuildingData → Building). Recommendation: SO-pattern lepiej skaluje pod Phase 8 (EnemyData), ale dla Phase 1 może być wystarczy abstract — planner wybierze.
- **Sprite generation**: małe PNG kwadraty w `Assets/Resources/UnitSprites/` (Civilian.png/Warrior.png/Enemy.png) **lub** runtime-generated Texture2D + Sprite.Create. PNG prościej do późniejszej zamiany na finalną grafikę.
- **Unit position tracking**: `Dictionary<Vector2Int, Unit>` w GridManager **lub** osobny `UnitTracker` singleton z bool[,] + lookup. Performance: dla 50×50 i ~45 jednostek różnica marginalna.
- **Lerp implementation**: Coroutine z `yield return null` per frame, Update-based z trackowaniem `float t`, lub Mathf.Lerp interpolation. Każde działa.
- **Sorting order jednostki vs budynki**: SpriteRenderer.sortingOrder oparty na gridY (units `+10`, buildings baseline) — szczegół rendering.

</decisions>

<specifics>
## Specific Ideas

**Referencyjny pattern z istniejącego kodu — `BuildingData` (ScriptableObject):**
Analogiczny pattern dla `EnemyData` (Phase 8) i prawdopodobnie `UnitStatsData` lub `WarriorLevelData` (Phase 12). Phase 1 nie wymaga tego pattern, ale architektura Unit class powinna być przygotowana do łatwego dodania SO-driven stats w Phase 8.

**Wzorzec UX z `BuildingSystem.cs`:**
Ghost preview + LMB to place + RMB to remove. **Nie kopiujemy do Unit** w Phase 1 — debug spawn to inne workflow (1 click button + auto place na krawędzi lub editor menu). Ale wzorzec jest cenny dla przyszłych mechanik (np. "wybierz wojownika i wskaż gdzie ma iść" — manual control).

**Wzorzec singletonu z `GameEventSystem.Instance`:**
Trzymamy. `GameEventSystem` po refaktoryzacji wciąż singleton, tylko zmieniamy internę.

**Lokalizacja Polish/English:**
Spójnie z istniejącym kodem — `Cywil/Wojownik/Wróg` jako polskie nazwy w UI/logach, ale identyfikatory C# (`Unit`, `Civilian`, `Warrior`, `Enemy`, `BaseGameEvent`, `DroughtEvent`) po angielsku.

</specifics>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project artifacts
- `.planning/PROJECT.md` — pełny kontekst milestone'a Defense Loop, decyzje Key Decisions, scope Out of Scope
- `.planning/REQUIREMENTS.md` §"Units (Phase 1)" §"Event Framework (Phases 1, 5)" — pełne REQ-IDs (UNIT-01..05, EVT-01, EVT-02) z opisami
- `.planning/ROADMAP.md` §"Phase 1: Jednostki + Refactor Event Frameworka" — success criteria (5 kryteriów dokładnie)
- `.planning/STATE.md` §"Accumulated Context" — locked decisions

### Existing code (brownfield baseline at commit 12c2f4a)
- `Assets/Scripts/Events/GameEventSystem.cs` — current hardcoded implementation do refactoru (Susza singleton, OnEventStarted/Ended/Tick events, StartDrought() metoda)
- `Assets/Scripts/Production/ProductionBuilding.cs` §27-42 (event check) — string compare `currentEventName == "Susza"` do zamiany na `IsActive<DroughtEvent>()`
- `Assets/Scripts/UI/EventTimerDisplay.cs` — czyta GameEventSystem.Instance dla HUD timera (sprawdzić jak adapter się podepnie)
- `Assets/Scripts/Grid/GridManager.cs` — istniejący tracking `bool[,] occupiedCells` (dla budynków), izometryczna konwersja GridToWorld/WorldToGrid/ScreenToGrid, pole `cellSize`, `gridWidth=50`, `gridHeight=50`
- `Assets/Scripts/Buildings/Building.cs` + `BuildingData.cs` — wzorzec ScriptableObject + MonoBehaviour do skopiowania jako pattern dla potencjalnego `UnitData`
- `Assets/Scripts/Buildings/Editor/BuildingDataCreator.cs` — przykład Editor MenuItem (dla referencji jak zrobić Spawn Civilian/Warrior/Enemy editor menu)
- `Assets/Scenes/GameScene.unity` — scena z przyciskiem "Wywołaj suszę" w UI (do zachowania funkcjonalności + dodać przycisk "Wywołaj raid")

### Project docs (background)
- `docs/Projekt_TGII_Zespol10_Etap1.pdf` — pierwotna wizja projektu (raidy/typy wrogów/dzień-noc/trening NIE były w pierwotnym scope)
- `docs/Projekt_TGII_Zespol10_Etap3.pdf` — raport prototypu (stan baseline)

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- **GridManager.GridToWorld(x, y)** — izometryczna konwersja grid → world, gotowa do użycia dla pozycjonowania Unit sprite
- **GridManager.WorldToGrid(worldPos)** — odwrotnie, gotowa dla detekcji "na której komórce stoi jednostka"
- **GridManager.ScreenToGrid(screenPos)** — gotowa dla editor menu spawn-at-mouse
- **BuildingData (ScriptableObject)** pattern — analogiczny do potencjalnego `UnitData` w przyszłych fazach
- **GameEventSystem.Instance** singleton — zostaje, refactor wewnętrzny
- **Camera.main.ScreenToWorldPoint** + `GridManager.WorldToGrid` chain — gotowy do editor menu

### Established Patterns
- **Singleton managers**: każdy manager ma `Instance` static property + Awake() check. Wzorzec dla nowych: `UnitTracker.Instance` jeśli oddzielny, lub rozszerzenie GridManager.
- **MonoBehaviour-driven game loop**: Update() per komponent. Movement jednostki = Update-based interpolation pasuje.
- **ScriptableObject dla danych statycznych**: `BuildingData` jest pattern. Phase 8 wprowadzi `EnemyData`. W Phase 1 prawdopodobnie nie potrzebne (zaczynamy prosto), ale ważne że architektura Unit ma być **rozszerzalna** w tę stronę.
- **Polski w UI, English w identyfikatorach C#**: kontynuujemy.

### Integration Points
- **`GameEventSystem` refactor** musi nie złamać:
  - `ProductionBuilding.Update()` — sprawdzanie eventu (zmiana z string compare na typed check)
  - `EventTimerDisplay` — HUD timer, czyta GameEventSystem.Instance
  - `GameLog` — logi "Susza rozpoczęta!" / "Susza zakończona!" (zachować strings dla UX)
  - Przycisk "Wywołaj suszę" w `GameScene.unity` UI — może mieć Button OnClick wpięty pod `GameEventSystem.Instance.StartDrought()`. Refactor: zmieniamy metodę lub bindujemy do `StartEvent<DroughtEvent>()`.
- **Unit ↔ Grid integration**: jednostka pozycjonowana przez `transform.position = GridManager.Instance.GridToWorld(x, y)`. Tracking grid-occupancy: nowy mechanism (Dictionary<Vector2Int, Unit> lub Tracker).
- **Sorting order**: nowe Unit GameObjects muszą być nad budynkami, prawdopodobnie `sortingOrder = 1000 + gridY` (lub podobne).

### Build / Test Considerations
- Manualnie testowane w Unity Editor (play mode), brak automated tests
- Każda faza commit'owana atomically; po Phase 1 commit "feat: phase 1 - units + event framework refactor" lub podobne

</code_context>

<deferred>
## Deferred Ideas

Ideas które wyszły z dyskusji ale wykraczają poza Phase 1 — zostały już uwzględnione w PROJECT.md (Active Requirements) i ROADMAP.md (faze 8-13). Tu lista dla referencji:

- **Wojownicy jako mieszkańcy Koszar (nie spawn-na-recruit)** → Phase 4 (DEF-02/03 zaktualizowane w REQUIREMENTS.md)
- **Trening wojowników za chleb + klikalne Koszary** → Phase 12 (TRAIN-01..04)
- **Cykl dzień/noc + ciemny tint nocą** → Phase 10 (DAYNIGHT-01..04)
- **Codzienne routine: wszyscy śpią nocą, produkcja staje, rano wracają** → Phase 11 (WORKFLOW-01..05)
- **3 typy wrogów: Wilk + Łucznik najemnik + Miecznik najemnik** → Phase 8 (ENEMY-V2-01..04)
- **Ranged combat dla łuczników (instant hit, visual line, range 4 komórki)** → Phase 9 (RANGE-01..03, przeniesione z v2 do v1)
- **Mieszany skład wrogów w raidzie (randomizowane wagi)** → Phase 8 (ENEMY-V2-03)
- **Susza bez time limit, kończy się gdy raid pokonany** → poza scope tego milestone'a, do v2 osobnego event redesign'u
- **Upgrade Koszar (Tier 2/3 → lepsze zbroje wojowników)** → **OUT OF SCOPE v1**, milestone "Building Tiers" v2 (TIER-01..03)
- **Trening cywili / specjalizowane jednostki gracza (łucznicy gracza)** → OUT OF SCOPE v1
- **Patrolowanie wojowników po mapie** → OUT OF SCOPE v1
- **Morale bonus za obronę** → OUT OF SCOPE v1

</deferred>

---

*Phase: 01-jednostki-refactor-event-frameworka*
