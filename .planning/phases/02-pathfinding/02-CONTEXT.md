# Phase 2: Pathfinding - Context

**Gathered:** 2026-05-29
**Status:** Ready for planning

<domain>
## Phase Boundary

Wprowadzić **pathfinding na izometrycznej siatce 50×50** — jednostki znajdują ścieżkę między dwiema komórkami, omijając budynki, i pokonują ją płynnie (lerp per-komórkę z Phase 1). Re-pathing przy zmianie grid'a, bezpieczna obsługa braku ścieżki, wydajność dla 30+ jednostek jednocześnie.

**Phase 2 covers requirements:** PATH-01, PATH-02, PATH-03, PATH-04

**Phase 2 does NOT cover:** combat/HP (Phase 3), niszczenie budynków przez wrogów (Phase 5), AI celowania w Cytadelę/obrońców (Phase 5), dochodzenie pracowników do budynków pracy / daily routine (Phase 11), unit-vs-unit avoidance (poza scope), sub-cell collision z dokładnymi teksturami (osobny milestone graphics).

</domain>

<decisions>
## Implementation Decisions

### Kierunki ruchu i ścieżka
- **D-01:** **8-kierunkowy pathfinding** (ruch ortogonalny + po przekątnej) z **blokadą ścinania rogów** — jednostka NIE prześlizgnie się diagonalnie przez róg między dwoma budynkami stojącymi na sąsiednich komórkach. Daje gładsze, naturalniejsze trasy niż 4-kierunkowy.
- **D-02:** Jednostka porusza się po ścieżce **komórka-po-komórce**, każdy krok lerpowany jak w Phase 1 (`secondsPerCell`, bazowo 1.2s). Czas trwania kroku po przekątnej (1.2s czy 1.2×√2s ≈ 1.7s dla realizmu) — Claude's discretion.

### Przeszkody
- **D-03:** Pathfinding omija **TYLKO budynki** (`GridManager.IsCellOccupied`). Inne jednostki **NIE są przeszkodami** — mogą się na siebie nakładać (kontynuacja decyzji z Phase 1). Brak unit-vs-unit avoidance w tym milestone.
- **D-04:** Budynek zajmuje pełne komórki (`gridSize`, zwykle 1×1 lub 3×3 dla Cytadeli) jako blokada. Sub-cell collision (przejście obok budynku gdy jego sprite nie wypełnia całej komórki) **ODŁOŻONE** — patrz Deferred. Póki tekstury są placeholderowe, budynek = pełna blokada komórek.

### Re-pathing (PATH-02)
- **D-05:** Re-path **przy KAŻDEJ zmianie grid'a** (postawienie LUB usunięcie dowolnego budynku gdziekolwiek na mapie) — każda będąca w ruchu jednostka przelicza ścieżkę z aktualnej pozycji do swojego celu. **Uzasadnienie wydajności (PATH-04):** zmiany grid'a to rzadkie, dyskretne zdarzenia gracza (nie per-frame), więc nawet 30+ jednostek przeliczających naraz to jednorazowy spike przy kliknięciu budowania/usuwania — akceptowalne. Wymaga zdarzenia "grid zmieniony" (np. `GridManager.OnGridChanged` / event w `BuildingSystem`), na które jednostki reagują.
- **D-05a:** Re-path także przy starcie ruchu (`MoveTo` liczy ścieżkę raz, nie idzie w linii prostej jak w Phase 1).

### Brak ścieżki (PATH-03)
- **D-06:** Gdy brak pełnej ścieżki do celu (cel otoczony budynkami / nieosiągalny) → jednostka idzie do **najbliższej osiągalnej komórki** względem celu i tam się zatrzymuje + **log warning** (po polsku, np. `{TypeName}: brak ścieżki do (x,y) — zatrzymano przy najbliższej dostępnej komórce`). **Nie zawiesza gry, nie rzuca wyjątku.** Pathfinder zwraca ścieżkę do najbliższego osiągalnego punktu (np. komórka o najniższej heurystyce do celu spośród odwiedzonych).
- **D-06a:** "Wróg niszczy budynek stojący na drodze" — to docelowa mechanika raidu, ale **należy do Phase 5** (wymaga HP budynków + obrażeń z Phase 3 + AI wroga celującego w przeszkodę). W Phase 2 obowiązuje bezpieczny fallback D-06.

### Cel pathfindingu
- **D-07:** Pathfinding ma **dopuszczać komórkę-budynek jako cel** (destination może leżeć na zajętej komórce), żeby nie zamykać drogi pod Phase 11 (pracownik dochodzi do swojego budynku pracy). W Phase 2 jednostki testowo chodzą do dowolnych pustych komórek; pełna logika "pracownik wchodzi do zastawionego budynku" → Phase 11.

### Claude's Discretion
Planner i implementator mają swobodę w:
- **Algorytm:** BFS vs A* — rekomendacja **A\*** z heurystyką octile/Chebyshev (pasuje do 8-way), ale BFS też wystarczy dla 50×50. Wybór po analizie wydajności (PATH-04).
- **Folder/pliki:** prawdopodobnie `Assets/Scripts/Pathfinding/Pathfinder.cs` (statyczna klasa lub serwis) + rozszerzenie `Unit.cs` o podążanie ścieżką.
- **Reprezentacja ścieżki:** `List<Vector2Int>` lub `Queue<Vector2Int>`; przeliczanie całości vs przyrostowo.
- **Czas kroku po przekątnej:** stały `secondsPerCell` czy ×√2.
- **Mechanizm zdarzenia zmiany grid'a:** C# `event Action` w GridManager/BuildingSystem, czy dirty-flag pollowany w Update.
- **Throttling/cache:** czy debounce'ować re-path przy seryjnych zmianach, czy cache'ować węzły. Tylko jeśli profiling pokaże potrzebę (PATH-04).
- **Heurystyka "najbliższa osiągalna komórka"** dla D-06.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project artifacts
- `.planning/ROADMAP.md` §"Phase 2: Pathfinding" — goal + 4 success criteria (krawędź→krawędź omijając budynki, re-path mid-move, brak ścieżki, 30+ jednostek @ FPS≥30)
- `.planning/REQUIREMENTS.md` §"Pathfinding" — PATH-01..04 z opisami
- `.planning/PROJECT.md` §Constraints — 50×50 grid, ~20-30 wrogów + 5-15 cywili/wojowników, Unity MonoBehaviour (bez ECS/DOTS)
- `.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md` — decyzje ruchu D-01/D-02 (lerp per-cell)

### Existing code (po Phase 1, commit aktualny na branchu master)
- `Assets/Scripts/Grid/GridManager.cs` — `IsCellOccupied(x,y)` (predykat walkability = blokada budynku), `GridToWorld/WorldToGrid/ScreenToGrid`, `GetGridWidth/GetGridHeight` (50×50), `Instance`, `unitOccupancy` dict
- `Assets/Scripts/Units/Unit.cs` — **kluczowy do przebudowy:** obecny `MoveTo(Vector2Int)` robi pojedynczy lerp w linii prostej (Phase 1); Phase 2 zmienia to na podążanie po ścieżce (lista komórek), lerp krok-po-kroku w `Update()`. `secondsPerCell=1.2f`, `UpdateSortingOrder()`.
- `Assets/Scripts/Buildings/BuildingSystem.cs` — `PlaceBuilding()`/`RemoveBuilding()` wołają `SetCellsOccupied(...)`; tu trzeba podpiąć zdarzenie "grid zmieniony" dla re-pathingu (D-05)
- `Assets/Scripts/UI/RaidButtonHandler.cs` — test harness; obecnie spawnuje wrogów i woła `MoveTo(losowa komórka wewnętrzna)`. **Phase 2:** zmienić cel na losową komórkę na przeciwnej krawędzi (ROADMAP kryt. 1) by testować długie trasy omijające budynki.
- `Assets/Scripts/Units/DebugSpawnInput.cs` — hot-keje 1/2/3, przydatne do ręcznego testowania pathfindingu

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- **`GridManager.IsCellOccupied(x,y)`** — gotowy predykat blokady (budynki) = funkcja walkability dla pathfindera
- **`GridManager.GridToWorld(x,y)`** — pozycjonowanie jednostki na kolejnych komórkach ścieżki
- **`GridManager.GetGridWidth/Height`** — granice siatki 50×50 dla pathfindera
- **`Unit.MoveTo` + `Update()` lerp** (Phase 1) — baza ruchu; rozszerzyć o iterację po liście komórek ścieżki
- **`Vector2Int`** — już używany jako klucz `unitOccupancy`, naturalny typ węzła ścieżki

### Established Patterns
- Singleton managers (`GridManager.Instance`) — pathfinder może być statyczną klasą lub serwisem wołanym przez `GridManager.Instance`
- Update-based ruch (nie Coroutine) — kontynuacja, ścieżka pokonywana krok-po-kroku w `Update()`
- Polski w logach/UI, English w identyfikatorach C#

### Integration Points
- **`Unit.MoveTo`** — przebudowa z linii prostej na: (1) policz ścieżkę pathfinderem, (2) zapisz listę komórek, (3) lerpuj kolejne komórki w `Update()`
- **Zdarzenie zmiany grid'a** — `BuildingSystem.PlaceBuilding/RemoveBuilding` → emit event → jednostki w ruchu re-path (D-05). Trzeba dodać event (np. `GridManager.OnGridChanged`) i subskrypcję w `Unit`
- **`RaidButtonHandler`** — dostosować cel testowy do "przeciwna krawędź" (test długich tras)

### Build / Test Considerations
- Brak automated tests — testy manualne w Unity Editor (play mode), zgodnie z konwencją projektu
- PATH-04 (30+ jednostek @ FPS≥30) testowany ręcznie: spawn wielu wrogów raidem, obserwacja Stats/FPS w Editorze
- Re-path triggered przez dyskretne akcje gracza (budowanie/usuwanie) — nie per-frame, więc spike jednorazowy

</code_context>

<specifics>
## Specific Ideas

- **Test długiej trasy:** wrogowie z raidu powinni pathować z krawędzi do losowej komórki na **przeciwnej krawędzi** (ROADMAP kryt. 1), żeby trasa przecinała mapę i musiała omijać postawione budynki — lepszy test niż losowa komórka wewnętrzna z Phase 1.
- **Blokada ścinania rogów (D-01):** istotny szczegół wizualny/logiczny — jednostka nie powinna "przecinać" rogu dwóch stykających się budynków po przekątnej.
- **Najbliższa osiągalna komórka (D-06):** typowy wzorzec to zapamiętać podczas przeszukiwania węzeł o najmniejszej heurystyce do celu i do niego poprowadzić ścieżkę gdy cel nieosiągalny.

</specifics>

<deferred>
## Deferred Ideas

- **Sub-cell collision** — jednostka przechodzi *obok* budynku w obrębie komórki gdy sprite budynku nie wypełnia całego 1×1. Wymaga dokładnych izometrycznych tekstur → osobny milestone "graphics". Póki placeholdery: budynek = pełna blokada komórki.
- **Wróg niszczy budynek blokujący drogę** → **Phase 5** (AI najazdu). Wymaga HP budynków + systemu obrażeń (**Phase 3**) i AI wroga celującego w przeszkodę.
- **Pracownicy dochodzą/przechodzą do własnych budynków pracy nawet gdy zastawione przez inne budynki** → **Phase 11** (daily workforce routine) + **Phase 4** (Koszary, przypisanie pracowników). W Phase 2 pathfinding tylko dopuszcza komórkę-budynek jako cel (D-07), nie implementuje logiki pracownika.
- **Unit-vs-unit avoidance / rozpychanie tłoku** — jednostki traktują się nawzajem jako przeszkody. Poza scope tego milestone (kontynuacja Phase 1: nakładają się).
- **Celowanie wrogów w Cytadelę / najbliższego obrońcę** → **Phase 5** (AI). W Phase 2 cele są losowe (test harness).

</deferred>

---

*Phase: 02-pathfinding*
*Context gathered: 2026-05-29*
