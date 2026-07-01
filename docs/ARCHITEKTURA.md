# 🏗️ Przewodnik po kodzie Citadel Architect

## 1. Stack technologiczny

| Warstwa | Technologia | Uwagi |
|---|---|---|
| Silnik | **Unity 6000.2.7f2** | 2D, projekt zaliczeniowy |
| Język | **C#** | klasyczny **MonoBehaviour** — **bez ECS/DOTS** |
| Rendering | **URP 17.2** (Universal Render Pipeline) | 2D sprites + sortingOrder do głębi izo |
| UI | **uGUI** (`Canvas`) + **TextMeshPro** (TMP, część `com.unity.ugui` 2.0) | całe HUD-y budowane **w kodzie** |
| Dane statyczne | **ScriptableObject** | `BuildingData`, `EnemyData`, `UnitVisualSet` |
| Zapis | **JsonUtility + System.IO.File** | JSON w `Application.persistentDataPath` |
| Input | **Legacy Input Manager** (`Input.GetKeyDown`, `Input.mousePosition`) | mimo że pakiet Input System jest zainstalowany — projekt używa starego API (tryb „Both") |
| Pathfinding | **własny A\*** | NIE Unity NavMesh |
| Assembly | **jedna** (`Assembly-CSharp`) | brak `.asmdef` → wszystkie 107 skryptów widzą się nawzajem bez `using` namespace'ów (poza `Scenarios`) |

**Co z tego wynika dla nauki:** prawie wszystko to singletony + komponenty MonoBehaviour gadające przez **eventy C#**. Nie ma magii frameworków — czytasz `Update()` i eventy.

---

## 2. Struktura folderów (`Assets/Scripts/`)

| Folder | Odpowiedzialność | Kluczowe pliki |
|---|---|---|
| **Core/** | managery stanu globalnego | `ResourceManager`, `PopulationManager`, `DayNightCycle`, `GridManager`*(w Grid/)*, `SeasonManager`, `SurvivalManager`, `WinConditionManager`, `HealingManager`, `SettlerRegistry`, `GameManager`, `SaveLoadManager`/`SaveSystem`/`SaveData`, `ObjectiveManager`/`Objective` |
| **Grid/** | siatka izometryczna | `GridManager` (grid↔świat, okupacja), `WildernessTerrain` (dzicz), `GridDebugDisplay` |
| **Buildings/** | budynki | `BuildingSystem` (stawianie), `Building`, `BuildingData` (SO), `WorkerSlots`, `HospitalBuilding`, `KoszaryTraining`, `Editor/*Setup.cs` (twórcy assetów) |
| **Production/** | produkcja | `ProductionBuilding` |
| **Events/** | zdarzenia (Strategy) | `GameEventSystem`, `BaseGameEvent`, `DroughtEvent`, `RaidEvent`, `RaidConfig`, `RaidScheduler`, `RandomEventScheduler`, `*Event.cs` (P4: Fire/Plague/Blizzard…) |
| **Units/** | jednostki + AI | `Unit`, `Civilian`, `Warrior`, `Enemy`, `EnemyAI`, `WarriorAI`, `CivilianDefenderAI`, `UnitSpawner`, `UnitRegistry`, `UnitVisualSet` (sprite'y Filipa), `FlagPlacement`, `DebugSpawnInput`, `DebugWinLoseInput`, `DebugP4Input` |
| **Combat/** | obrażenia | `Health` (HP Cytadeli, `IDamageable`) |
| **Pathfinding/** | A* | `Pathfinder` |
| **Scenarios/** | scenariusze | `ScenarioData`, `ScenarioCatalog`, `ScenarioManager`, `ScenarioApplier` (jedyny `namespace CitadelArchitect.Scenarios`) |
| **UI/** | HUD-y i ekrany | `HUDController` (główny, scene-wired), `MainMenuUI`, `GameOverOverlay`, `VictoryScreen`, `GameSpeedController`, `DayProgressHUD`, `SurvivalHUD`, `ObjectiveHUD`, `NotificationBanner`, `ActiveEventHUD`, `KarczmaPanel`, `CitadelRepair`, `CitadelHealthBar`, `BuildingPanelController`, `BuildingSelector`, `HealingDisplay`, `EventTimerDisplay` |
| **Editor/** | narzędzia edytora | `ApplyGameConfig`, `ApplyP3Config` (chirurgiczne settery sceny z weryfikacją OK/FAIL) |

---

## 3. Wzorce architektoniczne (to jest „kręgosłup" gry)

### A) Singleton manager — `Instance`
Każdy globalny system to MonoBehaviour z `public static X Instance`. Wzorzec w `Awake()`:
```csharp
void Awake() { if (Instance == null) Instance = this; else Destroy(gameObject); }
```
Reszta kodu woła np. `ResourceManager.Instance.AddResource("drewno", 5)`. Tak komunikują się systemy — bez wstrzykiwania zależności.

### B) Self-bootstrap PERSISTENT (najważniejszy wzorzec w tym projekcie)
Większość managerów/HUD-ów **tworzy się sama** — nie trzeba ich wieszać na scenie:
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
static void Bootstrap() {
    if (Instance != null) return;
    var go = new GameObject("XManager");
    DontDestroyOnLoad(go);                 // przeżywa zmianę sceny
    Instance = go.AddComponent<XManager>();
}
```
**Krytyczna pułapka (gryzła nas 2×):** `AfterSceneLoad` odpala się **RAZ** — przy pierwszej scenie (MainMenu). Dlatego manager **subskrybuje `SceneManager.sceneLoaded`** i re-inicjalizuje się/odbudowuje UI przy KAŻDYM wejściu do GameScene. Wzorzec referencyjny: `Core/SurvivalManager.cs`, `Core/GameSpeedController.cs`, `UI/SurvivalHUD.cs`. Bez tego HUD pojawiłby się raz i znikał po powrocie z menu.

### C) Event-driven (C# `event`)
Systemy nie pollują się nawzajem — emitują eventy:
| Event | Gdzie | Kto słucha |
|---|---|---|
| `ResourceManager.OnResourceChanged` | po zmianie zasobów | HUDController, SurvivalHUD |
| `DayNightCycle.OnPhaseChanged(Phase)` | świt/zmierzch | SurvivalManager, SettlerRegistry, RaidScheduler, ObjectiveManager, SaveLoadManager, SeasonManager |
| `PopulationManager.OnPopulationChanged` | zmiana populacji | SettlerRegistry (reconcile cywili) |
| `GridManager.OnGridChanged` (**static**) | postaw/usuń budynek | Unit (re-path), SettlerRegistry (zakwaterowanie) |
| `WinConditionManager.OnVictory` (static) | dzień ≥ cel | VictoryScreen |
| `RaidEvent.OnCitadelDestroyed` (static) | HP Cytadeli=0 w raidzie | GameOverOverlay |

### D) Strategy — system zdarzeń
`Events/BaseGameEvent.cs` to abstrakcja (`OnStart/OnTick/OnEnd`, `Duration`, `Finish()`). `GameEventSystem` trzyma `Dictionary<Type, BaseGameEvent>` i odpala `StartEvent<T>()`. **Tylko 1 zdarzenie naraz** (Susza, Raid, P4-zdarzenia dzielą slot). Dodanie nowego zdarzenia = nowa klasa `: BaseGameEvent` (zobacz moje `Events/FireEvent.cs` jako najprostszy przykład).

### E) Data-driven — ScriptableObject
`BuildingData` (SO) definiuje budynek (koszt, rozmiar, czy produkuje, input→output, maxWorkers, maxHP…). `BuildingSystem` jest generyczny — czyta `BuildingData`. Dodanie budynku = nowy asset SO (twórcy w `Buildings/Editor/*Setup.cs`), zero zmian w logice. Tak samo `EnemyData` (typy wrogów) i `UnitVisualSet` (sprite'y).

### F) Rozdział: model logiczny vs warstwa fizyczna
**Bardzo ważne do zrozumienia populacji.** `PopulationManager` to **tylko liczby** (`currentPopulation`, `usedPopulation`, `morale`). `SettlerRegistry` to **fizyczne cywile** (GameObject na siatce). Binding jednokierunkowy: zmiana liczników → `OnPopulationChanged` → `SettlerRegistry.Reconcile()` spawnuje/despawnuje cywili, by pasowali do liczb. Dlatego po wczytaniu gry osadnicy „pojawiają się sami".

---

## 4. Jak i GDZIE dzieją się konkretne rzeczy

### ▸ Uruchomienie / scena
Sceny (Build Settings): `MainMenu`(0) → `GameScene`(2). `MainMenuUI` buduje menu, ustawia `ScenarioManager.Selected`, ładuje GameScene. W GameScene `ScenarioApplier` seeduje grę z wybranego scenariusza (`Scenarios/ScenarioApplier.cs` → `Apply()`). Managery self-bootstrapują się i wpinają w `sceneLoaded`.

### ▸ Siatka izometryczna — `Grid/GridManager.cs`
- `GridToWorld(x,y)` — siatka logiczna (kwadratowa) → świat izometryczny 2:1. **Iso jest tylko w renderze** — pathfinding/logika myślą kwadratowo.
- `ScreenToGrid(mousePos)` — kursor → komórka.
- Okupacja: `bool[,] occupiedCells` (budynki) + `Dictionary<Vector2Int,Unit>` (jednostki) — osobno.

### ▸ Budowanie — `Buildings/BuildingSystem.cs`
Flow: `Update()` czyta mysz → `PlaceBuilding()`:
1. `ScreenToGrid` → komórka, liczy origin = środek − rozmiar/2.
2. Sprawdza okupację (`GridManager.AreCellsOccupied`), dzicz (`WildernessTerrain`), koszt (`ResourceManager`).
3. `Instantiate(buildingPrefab)` → `Building.Initialize(x,y,data)`.
4. `Building.Initialize` dokłada komponenty wg `BuildingData`: `Health` (gdy maxHP>0), `WorkerSlots` (gdy maxWorkers>0), `KoszaryTraining` (gdy isBarracks).
5. Jeśli `isProducer` → `BuildingSystem` dokłada `ProductionBuilding`. Jeśli `isHealer` → `HospitalBuilding`.
6. `GridManager.SetCellsOccupied(...)` + `RaiseGridChanged()` (re-path jednostek).
> Moja metoda `ReconstructBuilding(name,x,y)` (P6) odtwarza budynek programowo tą samą logiką przy wczytywaniu.

### ▸ Produkcja — `Production/ProductionBuilding.cs`
`Update()` (kolejność guardów ważna):
1. noc (`DayNightCycle.IsNight`) → stop.
2. raid (`GameEventSystem.IsActive<RaidEvent>()`) → stop.
3. **Zaraza** (`IsActive<PlagueEvent>()`) → stop wszystkiego.
4. **Susza** (`IsActive<DroughtEvent>()`) → stop tylko `zboze`/`jagody`.
5. `WorkerSlots.ActiveWorkers` skaluje tempo; `Produce()` zdejmuje input (łańcuch np. zboże→chleb) i dodaje output do `ResourceManager`.

### ▸ Populacja i osadnicy — `Core/PopulationManager.cs` + `Core/SettlerRegistry.cs`
Przypisanie pracownika: `WorkerSlots.AssignOne()` → `PopulationManager.UsePopulation(1)` (current−−, used++) → `OnPopulationChanged` → `SettlerRegistry` wysyła fizycznego cywila do budynku; po dojściu `WorkerSlots.ActivateOne()` aktywuje produkcję. O zmierzchu/świcie `SettlerRegistry.HandlePhaseChanged` kieruje cywili do domów/pracy (kolejka „staggered" po kilka/klatkę).

### ▸ Czas i pory roku — `Core/DayNightCycle.cs` + `Core/SeasonManager.cs`
`DayNightCycle.Update()` ma **własny akumulator** `phaseTimer += Time.deltaTime`; gdy przekroczy `dayDuration`/`nightDuration` → `FlipPhase()` → `OnPhaseChanged`. Świt zwiększa `dayNumber`. **Pauza działa za darmo**, bo przy `Time.timeScale=0` `Time.deltaTime==0`. `SeasonManager.Update()` wylicza sezon z `DayNumber`: `(startSeason + (DayNumber-1)/91) % 4`.

### ▸ Zdarzenia + raid + walka
- **Harmonogram raidu:** `Events/RaidScheduler.cs` (na świt sprawdza czy czas; odkłada gdy slot zajęty) → `GameEventSystem.StartEvent<RaidEvent>()`.
- **`Events/RaidEvent.cs` (`OnStart`):** liczy budżet HP z dnia (`RaidConfig`), spawnuje wrogów **z dziczy** (`WildernessTerrain.GetSpawnCells`) przez `UnitSpawner.Spawn<Enemy>`, każdy dostaje `EnemyAI` celujący w Cytadelę; wystawia wojowników z Koszar (`DeployDefenders`). `OnTick` kończy raid na kill-all (`UnitRegistry.EnemyCount==0`) lub HP Cytadeli=0.
- **Walka:** Cytadela ma `Combat/Health.cs` (`IDamageable`); jednostki implementują `IDamageable` same. `Units/UnitRegistry.cs` trzyma liczniki żywych (AI nie woła `FindObjectsOfType` co klatkę). AI: `EnemyAI`/`WarriorAI`/`CivilianDefenderAI`.
- **Przegrana/wygrana:** `UI/GameOverOverlay.cs` (poll: HP Cytadeli≤0 **lub** morale≤0 → ekran) i `UI/VictoryScreen.cs` (event `OnVictory` z `WinConditionManager`).
- **Wilki (P4):** `RandomEventScheduler` ustawia `RaidConfig.SetNextRaidScale(0.4)` i odpala zwykły `RaidEvent` (mniejszy budżet).

### ▸ Cele dynamiczne (P4) — `Core/ObjectiveManager.cs`
Na świt: rozlicza aktywne cele (sukces→nagroda, po deadline→kara morale), czasem spawnuje nowy. `Core/Objective.cs` to plain-data (serializowalne pod zapis). HUD: `UI/ObjectiveHUD.cs`.

### ▸ Zapis/wczytywanie (P6) — `Core/SaveLoadManager.cs`
- **Zapis:** `Capture()` zbiera stan (zasoby, dzień, budynki+pracownicy+HP, populacja/morale, cele, kadencja raidów) → `SaveSystem.Save()` → JSON (`SaveData.cs` to DTO). Autozapis na świt + ręczny w pauzie.
- **Wczytanie (handshake):** menu ustawia `PendingLoadScenarioId` → LoadScene → po gotowości sceny i `ScenarioApplier.AppliedThisScene` → `ApplyLoad()` nadpisuje stan (odtwarza budynki przez `BuildingSystem.ReconstructBuilding`, przypisuje pracowników, `DayNightCycle.SetDayNumber`).

### ▸ UI / HUD — dwa style
- **`UI/HUDController.cs`** — główny HUD (zasoby/populacja/morale), **wpięty w scenę** (pola `[SerializeField] TMP`), kodowanie **Windows-1250 → NIE edytować**.
- **Reszta HUD-ów** — self-bootstrap, budują **własny `Canvas` w kodzie** (sortingOrder ~31000, ekrany końca 32000). To dlatego nie trzeba ich wieszać ręcznie.

---

## 5. Konwencje i pułapki (must-know zanim coś zmienisz)

1. **Kodowanie:** `HUDController.cs` jest Win-1250 → **nie ruszać** (mojibake). Nowe pliki = UTF-8 (polskie znaki OK). Dlatego piwo/sezon mają osobny `SurvivalHUD`, a nie są dopisane do HUDController.
2. **AfterSceneLoad odpala raz** → managery muszą używać persistent + `sceneLoaded` (patrz §3B).
3. **Unity 6 API:** `FindObjectsByType(FindObjectsSortMode.None)` / `FindFirstObjectByType` zamiast przestarzałych `FindObjectsOfType`/`FindObjectOfType`.
4. **1 zdarzenie naraz** (slot w `GameEventSystem`) — raid blokuje Suszę i odwrotnie.
5. **`Time.deltaTime`** używany wszędzie → pauza i prędkość x2/x4 działają automatycznie.
6. **Scena to domena gracza** — zmiany layoutu robisz w Unity; kod zwykle ich nie commituje (stąd self-bootstrap zamiast wpinania w scenę).

---

## 6. Od czego zacząć czytać (ścieżka nauki)

1. `Core/GridManager.cs` — fundament (siatka, świat, okupacja).
2. `Buildings/BuildingSystem.cs` + `Buildings/BuildingData.cs` — jak powstaje budynek.
3. `Production/ProductionBuilding.cs` + `Buildings/WorkerSlots.cs` — produkcja i pracownicy.
4. `Core/PopulationManager.cs` + `Core/SettlerRegistry.cs` — model vs fizyka.
5. `Core/DayNightCycle.cs` — rytm gry + wzorzec eventów.
6. `Events/BaseGameEvent.cs` → `GameEventSystem.cs` → `RaidEvent.cs` — Strategy + raid.
7. `Core/SaveLoadManager.cs` — jak cały stan jest spinany w jedno.

Plus **`docs/PRZEGLAD-GRY.md`** §20 ma mapę „która mechanika → który plik".
