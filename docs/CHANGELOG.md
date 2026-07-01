# Changelog — Milestone „Defense Loop"

**Zakres:** baseline `12c2f4a` (prototyp Etap 3) → HEAD (2026-05-30)
**Skala:** 259 commitów · **47 nowych skryptów C#** · **9 zmienionych** istniejących · **+8274 / −195 linii** (56 plików .cs) · 3 nowe assety ScriptableObject
**Surowy diff 9 zmienionych plików:** `docs/CHANGELOG-DIFFS.md`

Milestone dodał pełną warstwę gameplay'u „obrony osady" na bazie prototypu (grid + budowanie + zasoby + populacja + Susza). Poniżej zmiany pogrupowane systemami; przy każdej fazie, co powstało i co zostało ruszone w istniejącym kodzie.

---

## 📦 NOWE pliki (47 skryptów) — wg systemu

### Jednostki (fundament) — Phase 1
- `Units/Unit.cs` — abstrakcyjna baza jednostki: pozycja na gridzie, HP/damage/attackInterval, ruch (lerp + podążanie ścieżką), walka melee (8-adjacency), śmierć, sub-cell offset, `GoTo/ReturnHome/OnArrived`, `SetVisible` (chowanie przy wejściu do budynku), pasek HP.
- `Units/Civilian.cs` / `Warrior.cs` / `Enemy.cs` — konkretne typy (szary/niebieski/czerwony); staty per typ; Civilian = pełny osadnik (Dom/praca/stan, hide/defend, enter/leave building).
- `Units/UnitSpawner.cs` — runtime factory jednostek (generowany sprite; per-typ kształt+kolor+label dla wrogów).
- `Units/DebugSpawnInput.cs` — hot-keys 1/2/3 (spawn pod myszą), debug.
- `Units/Editor/UnitSpawnerMenu.cs` — editor menu Spawn at Mouse.

### Event framework (refactor Strategy) — Phase 1
- `Events/BaseGameEvent.cs` — abstrakcyjny event (OnStart/OnTick/OnEnd, Duration, Finish seam).
- `Events/DroughtEvent.cs` — Susza przeniesiona z hardcoded na Strategy (120s, regression-free).

### Pathfinding — Phase 2
- `Pathfinding/Pathfinder.cs` — A\* 8-kierunkowy (octile heuristic), blokada ścinania rogów, nearest-reachable fallback, wydajny dla 30+ jednostek.

### UI raidu — Phase 1/5/7
- `UI/RaidButtonHandler.cs` — przycisk „Wywołaj najazd" (runtime).
- `Units/UnitRegistry.cs` — rejestr żywych jednostek (wrogowie/obrońcy, liczniki).
- `UI/BuildingSelector.cs` — klik w budynek = zaznaczenie (panel).
- `UI/BuildingPanelController.cs` — panel budynku: przypisz/odepnij pracowników, Rekrutuj, Flaga, Trenuj.

### Walka + HP — Phase 3
- `Combat/IDamageable.cs` — kontrakt obrażeń (CurrentHP/MaxHP/TakeDamage/OnHealthChanged) wspólny dla jednostek i Cytadeli.
- `Combat/Health.cs` — komponent HP dla Cytadeli (150).
- `UI/UnitHealthBar.cs` — reużywalny world-space pasek HP (jednostki + Cytadela); chowa się z jednostką.

### Osadnicy + Koszary + zarządzanie pracą — Phase 4
- `Buildings/WorkerRole.cs` — enum roli (Worker/Warrior).
- `Buildings/WorkerSlots.cs` — ręczne przypisywanie pracowników (0..max), aktywacja po dojściu, poziom Koszar (trening), rekrutacja wojowników, reconciliation śmierci.
- `UI/PopulationRolesDisplay.cs` — licznik populacji z rolami (wolni / wojownicy / pracownicy / ranni).

### Fizyczni osadnicy + ruch dom↔praca + sub-cell — Phase 4.2 (fundament)
- `Core/SettlerRegistry.cs` — spina licznikowy model populacji z fizycznymi cywilami: spawn per dom, reconcile, ruch przy przypisaniu, rutyna noc/świt, auto-zakwaterowanie (bezdomni→Dom po postawieniu), kara morale za bezdomnych nocą, „wejście do budynku" (ukrycie).

### Leczenie + Szpital — Phase 4.1
- `Core/HealingManager.cs` — ranni nie giną na stałe; leczą się w dniach (dom 2 dni / Szpital 1 dzień), transfer progresu, powrót do puli.
- `Buildings/HospitalBuilding.cs` — Szpital (2 łóżka + 1 pracownik).
- `UI/HealingDisplay.cs` — HUD „W leczeniu".

### Raid + AI wroga + flaga rally — Phase 5
- `Events/RaidEvent.cs` — najazd: spawn wrogów z krawędzi wg budżetu HP, atak Cytadeli, deploy/return wojowników, koniec gdy wrogowie martwi, detekcja Game Over.
- `Events/RaidConfig.cs` — knoby raidu (budżet HP/dmg, mix typów, warning, licznik raidów).
- `Events/CitadelTarget.cs` — cache Cytadeli jako celu (ring, adjacency).
- `Units/EnemyAI.cs` — AI wroga: marsz do Cytadeli ↔ polowanie na obrońcę (~3) ↔ atak; gałąź ranged (łucznik).
- `Units/WarriorAI.cs` — AI wojownika-obrońcy: domyślna obrona + cel flagi rally.
- `Units/RallyController.cs` — per-Koszary flaga zbiórki.
- `Units/FlagPlacement.cs` — stawianie/kasowanie flagi (ghost, prawy-klik).

### Behavior cywili — Phase 6
- `Units/CivilianRaidController.cs` — stan hide/defend całej osady podczas raidu.
- `Units/CivilianDefenderAI.cs` — cywil-obrońca (AI wojownika BEZ flagi, niższe staty).

### Typy wrogów + auto-raid — Phase 8
- `Units/EnemyData.cs` — ScriptableObject staty per typ (Wilk/Łucznik/Miecznik).
- `Units/EnemyLabel.cs` — world-space napis nad wrogiem (typ).
- `Events/RaidScheduler.cs` — auto-trigger raidu (grace dni, eskalacja).

### Ranged — Phase 9
- `Combat/RangedAttack.cs` — strzał z dystansu (instant hit + LineRenderer).

### Dzień/Noc — Phase 10
- `Core/DayNightCycle.cs` — cykl 3min/1.5min, IsNight, licznik dni, overlay nocy, hotkey skip.
- `UI/DayNightDisplay.cs` — HUD pora dnia + countdown.

### Trening — Phase 12
- `Buildings/KoszaryTraining.cs` — trening wojowników (pasek postępu, eskalujący koszt chleba, pauza nocą).
- `Units/WarriorLabel.cs` — napis poziomu L1/L2/L3 nad wojownikiem.

### UI raidu + Game Over — Phase 7
- `UI/CitadelHealthBar.cs` — pasek HP nad Cytadelą.
- `UI/RaidCounterDisplay.cs` — liczniki Wrogowie/Obrońcy.
- `UI/RaidWarningDisplay.cs` — ostrzeżenie „NADCIĄGA NAJAZD!".
- `UI/RaidLogReporter.cs` — wpisy raidu w GameLog.
- `UI/GameOverPanel.cs` — ekran Game Over (restart / menu).

### Narzędzia
- `Editor/DefenseLoopSetup.cs` — `Tools > Citadel > Setup Defense Loop` (jednoklik: tworzy assety EnemyData + managery + UI).

### Nowe assety (ScriptableObject)
- `Units/Data/Wilk.asset`, `Lucznik.asset`, `Miecznik.asset` — 3 typy wrogów (czerwone, różne kształty; łucznik ranged).
- *(Koszary.asset / Hospital.asset — tworzone w scenie przez usera/auto-setup)*

---

## ✏️ ZMIENIONE istniejące pliki (9) — co i dlaczego
*(pełny diff wszystkich 9: `docs/CHANGELOG-DIFFS.md`)*

| Plik | +/− | Zmiana |
|------|-----|--------|
| `Events/GameEventSystem.cs` | +114 | Refactor na Strategy: `StartEvent<T>/IsActive<T>/GetActive<T>`, słownik aktywnych eventów, EVT-06 (jedno zdarzenie naraz), legacy `StartDrought()` zachowane dla przycisku w scenie. |
| `Grid/GridManager.cs` | +45 | `Instance` singleton + `Dictionary<Vector2Int,Unit>` (occupancy jednostek), `GetUnitAt`, `OnGridChanged` event (re-path + auto-rehome), helpery bounds/world. |
| `Production/ProductionBuilding.cs` | ~68 | Auto-assign → **ręczne przypisanie** (skalowanie produkcji liczbą pracowników), pauza noc/Susza/raid, produkcja od DOJŚCIA pracownika. |
| `Core/PopulationManager.cs` | +73 | Liczniki ról (wojownicy/pracownicy/wolni/ranni), `RegisterInjured/ReturnHealed`, hook śmierci → ranny. |
| `Buildings/BuildingSystem.cs` | ~228 | Center-anchor footprintu (fix B1), prawy-klik anuluje stawianie, emit OnGridChanged, model populacji Domów `(N-2)*5`. |
| `Buildings/Building.cs` | +106 | Attach `Health`(maxHP>0) / `WorkerSlots`(maxWorkers>0); housing **tylko dla „Dom"** (Cytadela≠dom); entrance/stand cells. |
| `Buildings/BuildingData.cs` | +23 | Nowe pola: `maxWorkers`, `isBarracks`, `isHealer`, `maxHP`, koszty rekrutacji. |
| `UI/EventTimerDisplay.cs` | ~65 | Rozróżnia Susza/Najazd (raid = „NAJAZD!" zamiast błędnego „SUSZA"). |
| `Buildings/Editor/BuildingDataCreator.cs` | ~15 | Usunięte legacy pole `workersRequired`. |

*(`Pathfinding/Pathfinder.cs`, `Units/*`, `Combat/*`, `Core/SettlerRegistry.cs` itd. = NOWE pliki — patrz wyżej. `UI/HUDController.cs` celowo NIE ruszany — Win-1250; cały nowy HUD jako osobne komponenty.)*

---

## 🎮 Co milestone dodał do gry (z perspektywy gracza)
Fizyczni osadnicy chodzący dom↔praca (rano do pracy, noc do domów, bezdomni tracą morale) · ręczne przypisywanie pracowników skalujące produkcję · Koszary z rekrutacją i treningiem wojowników · Szpital leczący rannych · **najazdy** (3 typy wrogów, budżet rosnący z czasem, auto-trigger) · wrogowie atakujący Cytadelę · wojownicy broniący + **sterowanie flagą rally** · cywile chowający się / broniący · łucznicy strzelający z dystansu · cykl dzień/noc · pełne UI raidu + ekran Game Over.

---

*Wygenerowano 2026-05-30. Stan potwierdzony przez play-test: rdzeń (budowanie, raid, osadnicy, dzień/noc, walka) działa.*
