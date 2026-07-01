# Roadmap: Citadel Architect — Defense Loop Milestone

**Created:** 2026-05-28
**Last updated:** 2026-05-28 (expanded from Raid System to Defense Loop)
**Milestone goal:** Dodać pełną warstwę gameplay'u "obrony osady" — fizyczne jednostki, raid z 3 typami wrogów, ranged combat, cykl dnia/nocy z daily routine, trening wojowników — na bazie istniejącego prototypu (baseline `12c2f4a`).
**Granularity:** standard expanded (13 phases)
**Coverage:** 65/65 v1 requirements ✓

## Strategy

Filozofia: każda faza produkuje **widoczny, testowalny outcome w Unity Editor**. User testuje interaktywnie po każdej fazie i daje feedback. Refactor event system'u łączony z pierwszą widoczną zmianą (jednostkami) — żadna faza nie jest "tylko internal refactor bez visible change".

**Pętla gameplay'u Defense Loop:**
1. Dzień → produkcja działa, cywile przy budynkach, wojownicy w Koszarach
2. Raid (auto lub przyciskiem) → wojownicy wychodzą bronić, cywile się chowają
3. Po raidzie → kontynuacja, ewentualny trening wojowników (chleb → +1 lvl)
4. Noc → wszyscy śpią, produkcja staje, raid możliwy ale wojownicy się budzą bronić

Krytyczna kolejność dependencies (1-7 = core raid loop, 8-9 = dywersyfikacja, 10-11 = czas, 12 = progresja, 13 = polish):
```
1 (Units+Events) → 2 (Pathfinding) → 3 (Combat) → 4 (Koszary) → 5 (Raid+AI) → 6 (Hide/Defend) → 7 (UI+GameOver)
                                          ↓
                                      8 (Enemy Types) → 9 (Ranged)
                                                            ↓
                                      10 (Day/Night) → 11 (Routine) → 12 (Training)
                                                                          ↓
                                                                     13 (Balance Test)
```

## Phases

- [x] **Phase 1: Jednostki + Refactor Event Frameworka** - Fizyczne GameObjects (cywil/wojownik/wróg) z płynnym ruchem na grid + extensible event system (Susza nadal działa)
- [x] **Phase 2: Pathfinding** - BFS/A* na izometrycznej siatce 50×50, jednostki omijają budynki
- [x] **Phase 3: System Walki + HP Cytadeli** - HP/damage/melee attack/śmierć dla jednostek; Cytadela ma HP
- [x] **Phase 4: Koszary + Rekrutacja + Zarządzanie osadnikami** - Ręczne przypisywanie pracowników (produkcja skaluje z liczbą), licznik populacji z rolami, Koszary + rekrutacja; hook śmierć→ranny [KOD GOTOWY — scena/UI + play-test po stronie usera]
- [x] **Phase 4.1: Leczenie i Odradzanie + Szpital** - Ranni nie giną na stałe: leczą się i wracają do puli (dom 2 dni / Szpital 1 dzień, 2 łóżka + 1 pracownik, transfer progresu) [KOD GOTOWY — scena/asset + play-test po stronie usera]
- [x] **Phase 5: AI Wroga + Event Najazdu** - Wrogowie spawnują z krawędzi, idą do Cytadeli, walczą z obrońcami; wojownicy bronią + **system flag rally**; raid manualny (auto-losowy z budżetem HP/dmg później)
- [x] **Phase 6: Behavior Cywili (Hide/Defend)** - Cywile chowają się jeśli są wojownicy; wychodzą bronić jeśli nie ma
- [x] **Phase 7: UI Raidu + Game Over** - HUD raidu, pasek HP Cytadeli, Game Over screen
- [x] **Phase 8: Enemy Types — Wilki + Najemnicy** - EnemyData ScriptableObject, 3 typy (Wilk/Łucznik najemnik/Miecznik najemnik), losowy mix w raidzie
- [x] **Phase 9: Ranged Combat (Łucznicy)** - Atak z dystansu dla łuczników, raycast hit, visual line
- [x] **Phase 10: Day/Night Cycle** - Cykl 3min dzień + 1.5min noc, ciemny tint nocą, timer w HUD (+ slice WORKFLOW-04: produkcja stoi w nocy)
- [x] **Phase 11: Daily Workforce Routine** - Cywile/wojownicy idą do domów nocą, produkcja staje, rano wracają do pracy
- [x] **Phase 12: Training & Levels** - Klik na Koszary "Trenuj" → konsumuje chleb → wojownicy +1 lvl (1→2→3), boost HP/damage
- [x] **Phase 13: Balance & Integration Test** - Mock scenarios, balansowanie statów, edge cases, FPS check

## Phase Details

### Phase 1: Jednostki + Refactor Event Frameworka
**Goal**: Wprowadzić warstwę fizycznych jednostek (GameObjects) na grid'zie z płynnym ruchem oraz zrefaktorować `GameEventSystem` na wymienny framework Strategy. Susza działa bez regresji.
**Depends on**: Nothing (first phase, builds on baseline)
**Requirements**: UNIT-01, UNIT-02, UNIT-03, UNIT-04, UNIT-05, EVT-01, EVT-02
**Success Criteria** (what must be TRUE):
  1. W trybie debug można wyspawnować cywila (szary kwadrat), wojownika (niebieski kwadrat) i wroga (czerwony kwadrat) na dowolnej komórce grid'a — wszystkie widoczne jako GameObjects. Spawn przez: 1 przycisk runtime "Wywołaj raid" (spawn N wrogów na krawędzi, bez AI) + editor menu `Tools > Citadel > Spawn Civilian/Warrior/Enemy at Mouse` (jeden typ na klik)
  2. Po wywołaniu metody `MoveTo(targetCell)` jednostka przesuwa się płynnie (linear lerp, 0.6s/cell) między komórkami, nie skokowo
  3. Jednostka zajmuje jedną komórkę grid'a i nie nakłada się z budynkami (osobny tracking dla unit-occupied cells, np. `Dictionary<Vector2Int, Unit>` w GridManager lub UnitTracker)
  4. Stary przycisk "Wywołaj suszę" nadal działa identycznie po refaktoryzacji — produkcja Pola/Jagód pauzuje na 120s, log w GameLog, timer w HUD (regression-free)
  5. `GameEventSystem` ma framework Strategy: abstract `BaseGameEvent` z `OnStart()/OnTick(dt)/OnEnd()`; `DroughtEvent : BaseGameEvent` przeniesione z hardcoded. ProductionBuilding sprawdza event przez `IsEventActive<DroughtEvent>()` (lub odpowiednik) zamiast string compare
**Plans**: 7 plans
Plans:
- [x] 01-01-grid-manager-instance-PLAN.md — GridManager.Instance static + unit occupancy dict + 4 helper methods (Wave 0 prerequisite)
- [x] 01-02-event-strategy-refactor-PLAN.md — BaseGameEvent abstract + DroughtEvent concrete + GameEventSystem Strategy refactor with legacy facade
- [x] 01-03-unit-system-PLAN.md — Unit hierarchy (abstract + Civilian/Warrior/Enemy) + UnitSpawner with runtime sprite gen (Wave 1 complete)
- [x] 01-04-production-callsite-typed-PLAN.md — ProductionBuilding swap string compare → IsActive<DroughtEvent>()
- [x] 01-05-debug-spawn-ui-PLAN.md — Editor MenuItems + runtime cloned RaidButton + DebugSpawnInput hot-keys 1/2/3
- [x] 01-06a-manual-checklist-artifact-PLAN.md — 01-MANUAL-CHECKLIST.md artifact + per-task validation map (autonomous markdown writes; split from original 06 per BLOCKER-1)
- [x] 01-06b-human-verify-checkpoint-PLAN.md — Human-verify play-mode gate (depends on 06a; non-autonomous checkpoint; split from original 06 per BLOCKER-1)

### Phase 2: Pathfinding
**Goal**: Jednostki potrafią znaleźć ścieżkę między dwoma komórkami grid'a, omijając budynki i inne przeszkody. Wydajność wystarczająca dla >30 jednostek jednocześnie.
**Depends on**: Phase 1 (potrzebuje jednostek z pozycją na grid)
**Requirements**: PATH-01, PATH-02, PATH-03, PATH-04
**Success Criteria** (what must be TRUE):
  1. Spawnowany debug enemy z jednej krawędzi mapy znajduje ścieżkę do losowej komórki na drugiej krawędzi i przechodzi tę ścieżkę, omijając wszystkie postawione budynki
  2. Gdy gracz w trakcie ruchu jednostki postawi/usunie budynek na jej ścieżce, jednostka odświeża ścieżkę i kontynuuje ruch (re-path)
  3. Gdy nie ma żadnej możliwej ścieżki do celu (cel otoczony budynkami), jednostka zatrzymuje się przy najbliższym dostępnym tile'u i loguje warning — nie zawiesza gry
  4. Spawn 30+ jednostek z różnych krawędzi do różnych celów jednocześnie nie powoduje dropu FPS poniżej 30 (test w editor)
**Plans**: 6 plans
Plans:
- [x] 02-01-pathfinder-astar-PLAN.md — Pathfinder.cs: 8-way A* (octile heuristic, integer costs), corner-cutting prevention, goal exemption, nearest-reachable fallback; no PriorityQueue, no iso math (PATH-01, PATH-03)
- [x] 02-02-gridmanager-event-PLAN.md — GridManager.OnGridChanged static event + RaiseGridChanged() emitter (PATH-02 foundation)
- [x] 02-03-unit-path-following-PLAN.md — Unit.cs refactor: cell-by-cell path following, sqrt(2) diagonals, finalTarget re-path on OnGridChanged, Polish no-path warning; preserves Phase 1 invariants (PATH-01..04)
- [x] 02-04-repath-wiring-test-harness-PLAN.md — BuildingSystem RaiseGridChanged() after SetCellsOccupied (3 sites) + RaidButtonHandler opposite-edge retarget (PATH-02, PATH-01)
- [x] 02-05-manual-checklist-artifact-PLAN.md — author 02-MANUAL-CHECKLIST.md (4 criteria) + populate 02-VALIDATION.md per-task map (autonomous writes)
- [x] 02-06-human-verify-checkpoint-PLAN.md — human-verify play-mode gate (non-autonomous; split from 05 per Phase 1 BLOCKER-1)

### Phase 3: System Walki + HP Cytadeli
**Goal**: Wprowadzić HP, damage, attack interval i melee combat. Jednostki potrafią się atakować i ginąć. Cytadela ma HP (jeszcze nie atakowalna w grze, ale system ready).
**Depends on**: Phase 1 (jednostki), Phase 2 (pathfinding ułatwia testy)
**Requirements**: COMBAT-01, COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-06, CIT-01
**Success Criteria** (what must be TRUE):
  1. Każda jednostka (cywil/wojownik/wróg) ma w inspectorze widoczne `currentHP`, `maxHP`, `damage`, `attackInterval`
  2. W teście debug: spawn wojownika obok wroga → wojownik atakuje wroga co `attackInterval` sekund, HP wroga maleje o `damage`, widoczne w inspectorze lub debug HUD
  3. Gdy HP jednostki spadnie do 0, GameObject zostaje zniszczony (Destroy), slot populacji wraca dla cywila lub przepada dla wojownika
  4. Atak działa tylko w 8 sąsiednich komórkach (melee) — jednostki nie atakują z dystansu 2+
  5. Cytadela ma `currentHP=150`, `maxHP=150` (jeszcze nie ginie, ale wartości są ustawione i czytalne)
**Plans**: TBD

### Phase 4: Koszary + Rekrutacja Wojowników
**Goal**: Dodać nowy budynek "Koszary" z funkcją rekrutacji — wojownik to mieszkaniec **przypisany do Koszar** (analogicznie do Zbieraczy w Polu Zboża), nie spawnowany na grid od razu. Wojownik "siedzi" w Koszarach dopóki nie ma raidu.
**Depends on**: Phase 3 (wojownik musi mieć HP/damage żeby rekrutacja miała sens)
**Requirements**: DEF-01, DEF-02, DEF-03, UI-06
**Success Criteria** (what must be TRUE):
  1. W menu budowania widoczny jest nowy budynek "Koszary" z konfigurowalnym kosztem (np. 30 drewna + 20 kamienia) i gridSize ustalonym w `BuildingData`
  2. Po wybraniu postawionych Koszar (klik) w HUD pojawia się przycisk "Rekrutuj wojownika" pokazujący koszt (zasoby + 1 populacja)
  3. Klik "Rekrutuj" przy spełnionych warunkach (≥1 wolny cywil + dość zasobów) → zasoby spadają, populacja `usedPopulation` rośnie, wojownik **przypisany do Koszar** (nie spawn na grid); nad budynkiem licznik pokazuje "Wojownicy: N"
  4. Klik "Rekrutuj" gdy brak zasobów lub populacji → przycisk disabled lub log "Brak zasobów/populacji", nic nie spawnuje
  5. Wojownik przypisany do Koszar nie jest widoczny na grid w trakcie pokoju (siedzi wewnątrz). Wychodzi tylko podczas raidu (logika obrony w Phase 5/6, w Phase 4 weryfikujemy tylko rekrutację i licznik)
**Plans**: TBD
**UI hint**: yes

### Phase 5: AI Wroga + Event Najazdu
**Goal**: Wrogowie spawnują z krawędzi mapy podczas raidu, idą pathfindingiem do Cytadeli i atakują napotkanych obrońców po drodze. Raid można wywołać przyciskiem (jak Susza) lub spawnuje się losowo z eskalacją. Cytadela jest atakowalna. Podczas raidu wojownicy z Koszar wychodzą bronić.
**Depends on**: Phase 1 (event framework gotowy), Phase 2 (pathfinding), Phase 3 (walka), Phase 4 (Koszary z wojownikami)
**Requirements**: ENEMY-01, ENEMY-02, ENEMY-03, ENEMY-04, ENEMY-05, COMBAT-05, CIT-02, EVT-03, EVT-04, EVT-05, EVT-06
**Success Criteria** (what must be TRUE):
  1. Klik przycisku "Wywołaj najazd" (analogiczny do "Wywołaj suszę") → po krótkim warningu (np. 10s) wrogowie (czerwone kwadraty, w Phase 8 dywersyfikowane) spawnują się na losowej krawędzi mapy
  2. Wrogowie pathfindingiem idą do Cytadeli (default target) i atakują ją (HP Cytadeli maleje widocznie w inspectorze lub debug HUD)
  3. W momencie startu raidu wojownicy przypisani do Koszar **wychodzą z budynku** na grid (spawnują się jako GameObject obok Koszar) i ruszają w stronę najbliższego wroga lub Cytadeli (defensywa). Po zakończeniu raidu wracają do Koszar.
  4. Jeśli wojownik jest w promieniu ~3 komórek od wroga, wróg priorytetuje walkę nad ruchem (target selection: najbliższy obrońca LUB Cytadela)
  5. Pierwszy raid uruchamia się automatycznie 60-120s po starcie gry (nie tylko manualnie), kolejne częstsze, liczba wrogów rośnie z numerem raidu (raid 1 = 3 wrogów, raid 2 = 5, etc.)
  6. Tylko jedno zdarzenie aktywne naraz — próba odpalenia raidu podczas trwającej Suszy (lub vice versa) zostaje zablokowana z odpowiednim logiem
**Plans**: TBD

### Phase 6: Behavior Cywili (Hide/Defend)
**Goal**: Cywile reagują na raid zgodnie z designem: chowają się w budynkach jeśli na mapie żyje ≥1 wojownik (pauza produkcji); wychodzą bronić jeśli brak wojowników lub padł ostatni podczas raidu (z niższym HP/damage niż wojownik).
**Depends on**: Phase 5 (raid event musi istnieć), Phase 4 (wojownik typ musi istnieć żeby sprawdzać "czy są wojownicy")
**Requirements**: DEF-04, DEF-05, DEF-06, DEF-07
**Success Criteria** (what must be TRUE):
  1. Test scenario A: na mapie jest ≥1 wojownik (przypisany do Koszar i wyszły bronić), raid startuje → cywile przypisani do budynków produkcyjnych "chowają się" (zostają w budynku, nie spawnują na grid), produkcja tych budynków pauzuje aż raid się skończy
  2. Test scenario B: na mapie brak wojowników (0 koszar/rekrutacji LUB wszyscy wojownicy zginęli przed startem), raid startuje → cywile spawnują się jako GameObject (szare kwadraty) z pos = budynek macierzysty i idą walczyć z wrogami
  3. Cywil-obrońca w inspectorze ma niższe HP i niższy damage od wojownika (np. wojownik 50HP/10dmg, cywil 20HP/3dmg) — wartości konfigurowalne
  4. Test scenario C: raid startuje z wojownikami → cywile się chowają; w trakcie raidu ostatni wojownik ginie → cywile w tym momencie wychodzą z budynków na grid jako obrońcy
  5. Po zakończeniu raidu (wszyscy wrogowie martwi) cywile-obrońcy wracają do budynków (despawn z grid, slot pracownika wraca), produkcja wznawia się
**Plans**: TBD

### Phase 7: UI Raidu + Game Over
**Goal**: Dopiąć pełną pętlę raidu UX: notyfikacja przed startem, liczniki wrogów/wojowników w HUD, pasek HP nad Cytadelą, GameLog z eventami raidu, Game Over screen przy HP Cytadeli = 0, opcja restartu/menu.
**Depends on**: Phase 5 (raid + walka Cytadeli), Phase 6 (pełna logika obrony)
**Requirements**: CIT-03, CIT-04, UI-01, UI-02, UI-03, UI-04, UI-05
**Success Criteria** (what must be TRUE):
  1. Tuż przed startem raidu (manualnym lub auto) na HUD pojawia się notyfikacja "NADCIĄGA NAJAZD! 10s" (countdown), znika gdy raid faktycznie startuje
  2. Podczas raidu HUD pokazuje liczbę żyjących wrogów i liczbę żyjących wojowników (live, aktualizacja gdy ktoś ginie)
  3. Pasek HP nad Cytadelą widoczny tylko podczas raidu (lub gdy HP < maxHP), pokazuje wizualnie current/max
  4. GameLog dostaje wpisy: "Najazd rozpoczęty!" (start), "Wojownik zginął" (każda śmierć), "Cytadela zagrożona!" (gdy HP <50%), "Najazd odparty!" (koniec, wszyscy wrogowie martwi)
  5. HP Cytadeli spada do 0 → fullscreen Game Over panel z przyciskami "Restart scenariusza" (reload scene) i "Powrót do menu" (load MainMenu)
**Plans**: TBD
**UI hint**: yes

### Phase 8: Enemy Types — Wilki + Najemnicy
**Goal**: Dywersyfikacja wrogów. `EnemyData` ScriptableObject definiuje per-typu staty (HP, damage, speed, range, attackInterval). 3 typy wrogów: Wilk, Łucznik najemnik, Miecznik najemnik. Każdy raid spawnuje losowy mix typów (procentowe wagi konfigurowalne).
**Depends on**: Phase 5 (raid spawn pipeline istnieje, dodajemy dywersyfikację)
**Requirements**: ENEMY-V2-01, ENEMY-V2-02, ENEMY-V2-03, ENEMY-V2-04
**Success Criteria** (what must be TRUE):
  1. `EnemyData` ScriptableObject istnieje z polami: `enemyName`, `currentHP`/`maxHP`, `damage`, `speed` (sec/cell), `attackInterval`, `attackRange` (komórki), `isRanged` (bool), `color` (Color)
  2. 3 assety `EnemyData` utworzone: Wolf (HP=15, dmg=3, speed=0.4, range=1, melee, ciemnoszary), Mercenary_Archer (HP=20, dmg=5, speed=0.6, range=4, RANGED, zielonkawy), Mercenary_Swordsman (HP=35, dmg=8, speed=0.8, range=1, melee, ciemnoczerwony)
  3. Wywołanie raidu spawnuje losowy mix typów wg wag konfigurowalnych w `EnemyData` per raid # (np. raid 1 = 60% wilki/30% łucznicy/10% miecznicy; raid 5 = 30%/40%/30%)
  4. Każdy spawned enemy ma kolor odpowiadający typowi (widoczne wizualnie 3 różne odcienie), opcjonalnie litera "W"/"Ł"/"M" na sprite'cie do czasu finalnej grafiki
  5. Wszystkie staty z `EnemyData` są używane runtime (wilk faktycznie szybszy, łucznik ma wyższy attackInterval, etc.) — widoczne w gameplay'u
**Plans**: TBD

### Phase 9: Ranged Combat (Łucznicy)
**Goal**: Łucznicy atakują z dystansu zamiast wchodzić w melee. Hit instantowy (raycast/distance check), visual line po każdym strzale. Łucznicy preferują podejść w zasięg (np. 3 komórki) i strzelać stamtąd, niż wchodzić bezpośrednio na cel.
**Depends on**: Phase 8 (EnemyData z `isRanged` flag), Phase 3 (combat system)
**Requirements**: RANGE-01, RANGE-02, RANGE-03
**Success Criteria** (what must be TRUE):
  1. Łucznik (`isRanged=true`) w zasięgu (`attackRange=4` komórek manhattan) od obrońcy lub Cytadeli → strzela (HP celu maleje o `damage`, instant hit)
  2. Visual: linia (LineRenderer) między łucznikiem a celem widoczna ~0.3s po każdym strzale, potem znika
  3. Łucznik nie strzela jeśli żaden cel nie w `attackRange` (target selection: najbliższy obrońca w zasięgu, jeśli brak — Cytadela w zasięgu)
  4. Łucznik w trybie ruchu szuka pozycji "in range" zamiast bezpośrednio na cel — gdy podejdzie na `attackRange`, zatrzymuje się i strzela (vs miecznik który idzie wprost)
  5. Test: spawn 2 łuczników na krawędzi, 1 wojownik obronny, łucznicy podchodzą na ~3-4 komórki i strzelają, wojownik dostaje damage, sygnał wizualny widoczny
**Plans**: TBD

### Phase 10: Day/Night Cycle
**Goal**: Wprowadzić cykl czasu (3 min dzień + 1.5 min noc). Wizualnie nocą ciemny tint na ekranie + HUD pokazuje słońce/księżyc i countdown do następnej fazy.
**Depends on**: Phase 1 (jednostki — w nocy będą śpiące w Phase 11, ale tutaj tylko system czasu)
**Requirements**: DAYNIGHT-01, DAYNIGHT-02, DAYNIGHT-03, DAYNIGHT-04
**Success Criteria** (what must be TRUE):
  1. `DayNightCycle` manager (komponent na GameObject w GameScene) z polami `dayDuration=180f`, `nightDuration=90f` (sec, konfigurowalne w inspectorze)
  2. Stan cyklu zmienia się automatycznie: dzień → noc → dzień → ... z respektowaniem dt
  3. Wizualnie nocą: ciemny niebieski overlay (alpha ~0.4) lub Camera color modifier; gdy świt — overlay fade out
  4. HUD ma ikonkę słońca (dzień) / księżyca (noc) + countdown w sekundach do następnej fazy
  5. Raid może się wystartować zarówno w dzień jak w noc (auto-raid spawn nie odróżnia pory) — testowane manualnie przyciskiem
**Plans**: TBD

### Phase 11: Daily Workforce Routine
**Goal**: Cywile/wojownicy idą do "domów" nocą (Domy Mieszkalne dla cywili, Koszary dla wojowników), są niewidoczni i nieaktywni, produkcja staje. Rano wracają do swoich budynków pracy. Wyjątek: raid w nocy wybudza wojowników.
**Depends on**: Phase 10 (cycle), Phase 2 (pathfinding "go home"), Phase 4 (Koszary), Phase 5 (raid wybudza)
**Requirements**: WORKFLOW-01, WORKFLOW-02, WORKFLOW-03, WORKFLOW-04, WORKFLOW-05
**Success Criteria** (what must be TRUE):
  1. Przy zachodzie słońca cywile przypisani do budynków produkcyjnych idą pathfindingiem do **najbliższego Domu Mieszkalnego** (przy braku Domu — do losowego budynku) i znikają wewnątrz (despawn z grid'a, slot zachowany)
  2. Wojownicy przypisani do Koszar — jeśli aktualnie na grid'zie z innego powodu (np. po raidzie patrolują), wracają pathfindingiem do swoich Koszar i znikają wewnątrz
  3. Nocą żadna jednostka nie jest widoczna na grid'zie (są w budynkach), żadna nie atakuje, żadna nie produkuje
  4. `ProductionBuilding` sprawdza `DayNightCycle.Instance.IsNight` w `Update()` — jeśli noc, pauzuje produkcję (analogicznie do pauzy w Suszy)
  5. Przy wschodzie wszystkie jednostki wracają do swoich budynków pracy (cywile → przypisany budynek produkcyjny, wojownicy → Koszary) — widoczne na mapie przez ~kilka sekund, potem stoją idle
  6. Wyjątek raidu: gdy raid startuje w nocy, wojownicy z Koszar wybudzają się i wychodzą na grid bronić; cywile zostają w domach (chowają się jak w Phase 6)
**Plans**: TBD

### Phase 12: Training & Levels
**Goal**: Wojownicy mogą się ulepszać. Klik na Koszary → przycisk "Trenuj" konsumuje 1 chleb, wszyscy wojownicy z tych Koszar +1 level (max 3). Levels skalują HP/damage (1=base, 2=+20%, 3=+50%).
**Depends on**: Phase 4 (Koszary, wojownicy), Phase 3 (HP/damage)
**Requirements**: TRAIN-01, TRAIN-02, TRAIN-03, TRAIN-04
**Success Criteria** (what must be TRUE):
  1. Klik na postawione Koszary → panel pokazuje przycisk "Trenuj wojowników" (obok "Rekrutuj") z informacją "Koszt: 1 chleb / poziom"
  2. Klik "Trenuj" konsumuje 1 chleb z magazynu (`ResourceManager.RemoveResource("chleb", 1)`). Wszyscy wojownicy przypisani do tych Koszar mają `level` zwiększone o 1 (max 3)
  3. Poziomy wojowników skalują staty: lvl 1 (baseline 50HP/10dmg), lvl 2 (60HP/12dmg = +20%), lvl 3 (75HP/15dmg = +50%) — widoczne w inspectorze + zachowanie w walce
  4. Wizualnie: na sprite'cie wojownika numerek "L1", "L2", "L3" (lub kolorowa obwódka per poziom)
  5. Przycisk "Trenuj" disabled (lub log warning) gdy: (a) brak chleba w magazynie, LUB (b) wszyscy wojownicy w tych Koszarach na max poziomie
**Plans**: TBD

### Phase 13: Balance & Integration Test
**Goal**: Finalne balansowanie wartości, test integracji wszystkich systemów (raid + day/night + typy wrogów + ranged + trening), edge cases.
**Depends on**: All previous phases
**Requirements**: BAL-01, BAL-02
**Success Criteria** (what must be TRUE):
  1. Wszystkie kluczowe wartości wystawione jako pola SerializeField (gotowe do iteracyjnego balansowania bez recompile): staty per typ wroga (EnemyData), staty wojownika per level, długości cykli (DayNightCycle), koszty rekrutacji/treningu (BuildingData), eskalacja raidów (RaidEvent)
  2. Test scenario "raid w dzień, 3 wojowniki lvl 1, mieszane wrogi (3 wilki + 1 łucznik)": FPS ≥ 30, raid kończy się (albo wojownicy wygrywają, albo Cytadela pada — obie ścieżki testowalne)
  3. Test scenario "raid w nocy" (wszystkie jednostki śpią): wojownicy z Koszar budzą się, idą bronić; cywile zostają w domach; FPS stabilne
  4. Test scenario "raid bez wojowników" (0 Koszar): cywile spawnują się jako prowizoryczni defendery (z niższymi statami)
  5. Test scenario "raid z wojownikami lvl 3": wojownicy mają widocznie wyższe statyy, szybciej zabijają wrogów, raid kończy się wcześniej (dowód że training daje rezultaty)
  6. Edge case: próba startu raidu podczas Suszy zablokowana (EVT-06)
  7. Edge case: pierwszy auto-raid startuje 60-120s po starcie nowej gry (po postawieniu Cytadeli)
**Plans**: TBD

## Progress

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Jednostki + Refactor Event Frameworka | 7/7 | Complete | 2026-05-29 |
| 2. Pathfinding | 6/6 | Complete | 2026-05-29 |
| 3. System Walki + HP Cytadeli | done | Complete | 2026-05-29 |
| 4. Koszary + Rekrutacja + Osadnicy | kod | Code done — scena/UI + test pending | - |
| 4.1 Leczenie + Szpital | kod | Code done — scena/asset + test pending | - |
| 5. AI Wroga + Event Najazdu | context | Discussed (CONTEXT + plan TBD) | - |
| 6. Behavior Cywili (Hide/Defend) | 0/0 | Not started | - |
| 7. UI Raidu + Game Over | 0/0 | Not started | - |
| 8. Enemy Types — Wilki + Najemnicy | 0/0 | Not started | - |
| 9. Ranged Combat (Łucznicy) | 0/0 | Not started | - |
| 10. Day/Night Cycle | done | Complete | 2026-05-29 |
| 11. Daily Workforce Routine | 0/0 | Not started | - |
| 12. Training & Levels | 0/0 | Not started | - |
| 13. Balance & Integration Test | 0/0 | Not started | - |

## Dependencies Summary

```
Phase 1 (Units + Event Refactor) [fundament]
   ├── Phase 2 (Pathfinding)
   │     └── Phase 3 (Combat + Citadel HP)
   │           ├── Phase 4 (Koszary + Recruit)
   │           │     ├── Phase 5 (Enemy AI + Raid Event) [+ depends Phase 2]
   │           │     │     ├── Phase 6 (Civilian Defense)
   │           │     │     │     └── Phase 7 (Raid UI + Game Over)
   │           │     │     ├── Phase 8 (Enemy Types)
   │           │     │     │     └── Phase 9 (Ranged Combat)
   │           │     │     └── Phase 11 (Daily Routine) [+ depends Phase 10]
   │           │     └── Phase 12 (Training & Levels)
   │           └── (combat baseline for Phases 5, 9, 12)
   ├── Phase 10 (Day/Night Cycle) [parallel od Phase 1]
   │     └── Phase 11 (Daily Routine)
   └── Phase 13 (Balance Test) [needs ALL previous]
```

**Parallelizable phases** (gdy zachodzą dependencies):
- Phase 8 (Enemy Types) i Phase 10 (Day/Night Cycle) można robić równolegle po Phase 7
- Phase 11 wymaga Phase 10 ukończonego
- Phase 12 wymaga Phase 4 ukończonego (może być równolegle z Phase 8-11)
- Phase 13 czeka na wszystko

## Coverage Validation

✓ All 65 v1 requirements mapped (see REQUIREMENTS.md traceability)
✓ No orphaned requirements
✓ No duplicates across phases
✓ Each phase delivers visible, play-testable outcome in Unity Editor
✓ Defense Loop wholistic: raid + day/night + training + types + ranged = jeden spójny milestone

---
*Roadmap created: 2026-05-28*
*Expanded to 13 phases (Defense Loop): 2026-05-28*
</content>
</invoke>
