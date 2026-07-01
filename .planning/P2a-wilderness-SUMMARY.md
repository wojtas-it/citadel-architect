# Phase P2a: Mapa 100x100 + dzicz (lasy/gory) - Summary

Mapa powiekszona do 100x100 z warstwa dziczy (WildernessTerrain): zewnetrzny pierscien
~8 komorek losowo podzielony na lasy (przejezdne, niebudowalne) i gory (nieprzejezdne,
niebudowalne). Gory blokuja pathfinding przez istniejacy mechanizm occupancy, dzicz jest
niebudowalna, a publiczne API udostepnia komorki spawnu dla pozniejszego kroku RaidEvent.

## Commits (worktree, NIE merge'owane)

- 6e00940  feat(P2a): grid 100x100 default + bootstrap WildernessTerrain
- 3380681  feat(P2a): WildernessTerrain - outer ring forest/mountain + spawn API
- d4247df  feat(P2a): reject building on wilderness (forest/mountain)

## Per-file changes

### Assets/Scripts/Grid/GridManager.cs (EDIT, targeted ASCII)
- Domyslne `gridWidth`/`gridHeight` zmienione z 50 na **100** (UWAGA: scena nadpisuje przez
  Inspector - patrz UNITY STEPS ponizej).
- Nowy SerializeField `generateWilderness = true` (sekcja [Header("Wilderness (P2a)")]).
- W `Start()` PO utworzeniu `occupiedCells` i po `camController.SetBounds(...)`: bootstrap
  warstwy dziczy - `GetComponent<WildernessTerrain>()` lub `AddComponent<WildernessTerrain>()`,
  nastepnie `wild.Generate(this)`. Kolejnosc jest wazna: occupiedCells musi istniec zanim gory
  oznacza komorki jako zajete.
- `camController.SetBounds(gridWidth*cellSize, gridHeight*cellSize)` BEZ ZMIAN - sam skaluje sie
  z gridWidth, wiec panning pokrywa wieksza mape 100x100 automatycznie.

### Assets/Scripts/Grid/WildernessTerrain.cs (NEW, UTF-8, ASCII-only)
- Nowy komponent MonoBehaviour + singleton `Instance`.
- `enum TerrainType { None, Forest, Mountain }` (None = interior/buildable).
- `Generate(GridManager)`:
  - Pierscien dziczy = zewnetrzne `borderThickness` komorek (clamp do min(w,h)/2).
  - Kazda komorka dziczy losowo: las (`Random.value < forestRatio`) albo gora.
  - GORA -> `grid.SetCellOccupied(x,y,true)` (nieprzejezdna; Pathfinder routuje wokol przez
    IsCellOccupied) + niebudowalna.
  - LAS -> przejezdny (wrogowie moga przez niego isc), ale niebudowalny.
  - Render placeholderow przez `GridToWorld(x,y)`.
- Render: runtime sprite 1x1 (Texture2D + Sprite.Create, FilterMode.Point, tex.Apply) cache'owany
  i tintowany per-kafel (las=zielony, gora=szary). `sortingOrder = tileSortingOrder (-5)` - nisko,
  by jednostki (1000+) i budynki (0) rysowaly sie NAD terenem. Wzorzec mirroruje
  UnitHealthBar/UnitSpawner/GridDebugDisplay.
- Opcjonalny seed (`useSeed` + `randomSeed`) z zachowaniem/przywroceniem `Random.state`, by nie
  zaburzac innego losowania w grze (raid edge, jitter).

### Assets/Scripts/Buildings/BuildingSystem.cs (EDIT, targeted ASCII)
- Nowy helper `FootprintOnWilderness(startX, startY, size)` - true jesli jakakolwiek komorka
  footprintu lezy na dziczy. Null-safe (gdy WildernessTerrain.Instance == null -> nic nie blokuje).
- `PlaceBuilding()`: po sprawdzeniu zajetosci obszaru -> jesli footprint na dziczy: `Debug.Log("Nie
  mozna budowac na dziczy")` + return.
- `PlaceCitadel()`: ta sama walidacja (dedykowana sciezka poczatkowej Cytadeli).
- `UpdateGhostBuilding()`: ghost preview = czerwony nad dzicza (`canPlace = false`).

### Pathfinder.cs - BEZ ZMIAN (celowo)
Gory blokuja pathfinding przez ISTNIEJACY mechanizm: `Pathfinder.FindPath` czyta
`grid.IsCellOccupied(x,y)`, a `WildernessTerrain.Generate` oznacza gory przez
`SetCellOccupied(true)`. A* automatycznie routuje wokol gor. Lasy zostaja przejezdne. Zadnego
hooka w Pathfinderze nie trzeba bylo dodawac.

## Public API WildernessTerrain (dla pozniejszego kroku RaidEvent spawn)

```csharp
static WildernessTerrain Instance { get; }      // singleton
bool IsWilderness(Vector2Int cell)              // las LUB gora
bool IsWilderness(int x, int y)                 // overload
bool IsMountain(Vector2Int cell)                // nieprzejezdna, niebudowalna
bool IsForest(Vector2Int cell)                  // przejezdna, niebudowalna
List<Vector2Int> GetSpawnCells()                // wewnetrzna krawedz dziczy
bool IsGenerated { get; }                        // czy warstwa zbudowana
void Generate(GridManager gridManager)          // wola GridManager.Start (zwykle nie recznie)
```

**GetSpawnCells()** = komorki LASU na wewnetrznej krawedzi dziczy (majace przynajmniej jednego
ortogonalnego 4-sasiada bedacego interiorem). To z nich pozniejszy RaidEvent ma spawnowac wrogow
("wynurzaja sie z dziczy"). Gory sa pomijane (nieprzejezdne) - zwracane sa tylko przejezdne lasy.

### Jak RaidEvent ma to wykorzystac (NASTEPNY, OSOBNY krok - tu NIE ruszany)
RaidEvent.SpawnWave aktualnie spawnuje z losowej krawedzi mapy (RandomCellOnEdge). W kroku
integracji nalezy zamiast tego pobrac `WildernessTerrain.Instance.GetSpawnCells()` i losowac
komorke startowa z tej listy (z null-checkiem na Instance/empty list -> fallback do starego
zachowania). Zaden plik z tego P2a nie wymaga zmian przy tej integracji.

## Tunables (SerializeField na komponencie WildernessTerrain)

- `borderThickness = 8`  - grubosc pierscienia dziczy (komorki). Clamp do min(w,h)/2.
- `forestRatio = 0.6`    - udzial lasu (reszta gory). 0.6 = ~60% las / 40% gory.
- `useSeed = false` / `randomSeed = 12345` - powtarzalny rozklad (testy/debug).
- `tileSortingOrder = -5` - glebokosc placeholderow terenu (nizej niz budynki/jednostki).
- `forestColor` / `mountainColor` - kolory placeholderow.

Na GridManager: `generateWilderness = true` (wlacza auto-bootstrap dziczy).

## UNITY STEPS FOR USER (manualne, w edytorze)

1. **Ustaw rozmiar mapy 100x100 (KONIECZNE):** w scenie zaznacz obiekt z komponentem
   `GridManager` w Inspectorze i ustaw **Grid Settings -> Width = 100, Height = 100**. Domyslne
   wartosci w kodzie to juz 100, ale Inspector (zserializowana scena, dzis 50/30) NADPISUJE kod -
   bez tej zmiany mapa zostanie mala.
2. **(Opcjonalnie) Strojenie dziczy:** po pierwszym uruchomieniu na obiekcie GridManager pojawi
   sie automatycznie dodany komponent `WildernessTerrain` - mozna na nim zmienic borderThickness,
   forestRatio, kolory, seed. Nic nie trzeba dodawac recznie (auto-bootstrap z `generateWilderness`).
3. **(Opcjonalnie) Kamera:** SetBounds skaluje sie sam z gridWidth, ale sprawdz minZoom/maxZoom na
   CameraController, by wygodnie ogladac cala mape 100x100.

### Jak zweryfikowac (Play mode)
- **Render dziczy:** po wejsciu w Play na obrzezu mapy (~8 komorek) widac zielone (las) i szare
  (gora) kafle iso. W Console log: "WildernessTerrain: wygenerowano dzicz (border=8) - lasy=...,
  gory=...". Jednostki i budynki rysuja sie NAD terenem (sortingOrder kafli = -5).
- **Niebudowalna dzicz:** najedz ghostem budynku na las/gore - ghost jest CZERWONY; klik nie stawia
  i w Console pojawia sie "Nie mozna budowac na dziczy". Wnetrze mapy buduje normalnie (zielony ghost).
- **Gory blokuja pathing:** wyslij jednostke tak, by trasa "chciala" przejsc przez pasmo gor -
  A* obejdzie gory (gory = IsCellOccupied). Przez lasy jednostki przechodza normalnie.

## Deviations from Plan

None - plan executed exactly as written. Task 4 (gory blokuja pathfinding) zostal spelniony bez
edycji Pathfinder.cs poprzez reuzycie istniejacego mechanizmu occupancy (SetCellOccupied /
IsCellOccupied), zgodnie z preferencja "prefer reusing the existing occupancy/blocked mechanism".

## Known Stubs

- Placeholderowe kafle terenu (zielone/szare kwadraty) sa CELOWE - finalna grafika izometryczna
  to osobny pozniejszy milestone (zgodnie z CLAUDE.md: "na razie kwadraty jako sprite, finalna
  grafika izometryczna potem").
- Integracja RaidEvent ze spawnem z `GetSpawnCells()` jest CELOWO poza zakresem (osobny pozniejszy
  krok) - API jest gotowe i udokumentowane powyzej.

## Compile sanity

- GridManager.cs    braces 33/33, parens 108/108
- WildernessTerrain.cs braces 26/26, parens 131/131, ASCII-only (0 non-ascii bajtow)
- BuildingSystem.cs braces 105/105, parens 293/293, dodane linie ASCII-only
- Edycje targeted (anchorowane na istniejacych bajtach) - encoding plikow zachowany.

## Self-Check: PASSED
- Assets/Scripts/Grid/WildernessTerrain.cs       - FOUND
- Assets/Scripts/Grid/WildernessTerrain.cs.meta  - FOUND
- commit 6e00940 / 3380681 / d4247df             - FOUND
