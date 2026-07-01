# Citadel Architect

## What This Is

Citadel Architect to izometryczny (2:1) city-builder w Unity (C#), gdzie gracz zarządza nowo powstałą kolonią — buduje budynki na siatce, łańcuchy produkcyjne i reaguje na losowe zdarzenia. Projekt zaliczeniowy "Tworzenie gier II" (zespół: Filip Wojtasiński 37747, Piotr Mól 36395). Obecny prototyp z Etapu III (commit `12c2f4a`) pokrywa ~75-80% Sprintów 1-2: grid, budowanie, zasoby, populacja, 1 zdarzenie (Susza). **Ten milestone — "Defense Loop" — dodaje pełną warstwę gameplay'u: fizyczne jednostki na grid'zie, system najazdów z wieloma typami wrogów (wilki + 2 typy najemników), walkę melee + ranged, Koszary z treningiem wojowników, cykl dzień/noc z codzienną rutyną mieszkańców i game-over scenario.**

## Core Value

Gracz musi reagować na presję na **trzech wymiarach jednocześnie**:
1. **Ekonomicznie** — łańcuchy produkcyjne, zasoby
2. **Militarnie** — raidy z różnymi typami wrogów, trening wojowników, obrona Cytadeli
3. **Temporalnie** — cykl dnia/nocy zmusza do planowania kiedy produkować, kiedy się bronić, kiedy spać

Bez Defense Loop gra jest pasywnym economy management; z nim pojawia się dynamika "ile czasu na ekonomię vs ile na obronę", napięcie podczas raidów oraz strategia treningu.

## Current State (v1.0 — shipped 2026-06-10)

✅ **Pierwsza kompletna grywalna wersja** (tag `v1.0`, master `94661a8`). Cel rozgrywki: **przetrwać 365 dni**
w wybranym scenariuszu pod podwójną presją (militarną i przetrwania). Dostarczone ponad pierwotny Defense Loop:
framework gry (czas/prędkość/pauza, mapa 100×100 + dzicz, pory roku + zima/morale, cele dynamiczne, zdarzenia
losowe, scenariusze + menu, **zapis/wczytywanie** per scenariusz, naprawa Cytadeli) oraz **sprite'y 8-kierunkowe
+ animacje jednostek** (Filip). Liczby (balans) to placeholdery do strojenia.

**Pełny przegląd mechanik / klawiszy / architektury: `docs/PRZEGLAD-GRY.md`** (źródło prawdy).
Możliwe dalej: balans, więcej treści (typy wrogów/budynki), finalna grafika izometryczna (osobny milestone).

## Requirements

### Validated

<!-- Inferred from existing code at baseline 12c2f4a -->

- ✓ Izometryczna siatka 2:1 (50×50) z kolizjami i konwersją screen↔grid — `GridManager`
- ✓ System budowania z ScriptableObject `BuildingData` + komponentami `Building`/`ProductionBuilding`, ghost preview, prawy klik usuwa, zwrot 50% surowców — `BuildingSystem`
- ✓ 6 typów budynków: Cytadela (niezniszczalna przez gracza, gridSize konfigurowalny), Dom (+5 max pop), Pole Zboża, Tartak, Kamieniołom, Zbieracze
- ✓ 6 zasobów (drewno, kamień, zboże, mąka, chleb, jagody) z globalnym magazynem — `ResourceManager`
- ✓ Abstrakcyjny system populacji (currentPopulation / maxPopulation / usedPopulation) + morale 0-100 — `PopulationManager`
- ✓ Stany gry: PlacingCitadel → Playing ↔ Paused (ESC) — `GameManager`
- ✓ Centralny zegar gry — `GameClock`
- ✓ Framework zdarzeń z 1 zdarzeniem "Susza" (hardcoded, 120s, wstrzymuje produkcję pola/jagód) — `GameEventSystem`
- ✓ HUD: zasoby/populacja/morale/zegar/log/timer zdarzeń — `HUDController`, `ClockDisplay`, `EventTimerDisplay`, `GameLog`
- ✓ 3 sceny zintegrowane: MainMenu → ScenarioSelect → GameScene
- ✓ Dynamiczne przypisywanie pracowników do budynków produkcyjnych

<!-- Validated in Phase 1: Jednostki + Refactor Event Frameworka (2026-05-29) -->
- ✓ Cywil/Wojownik/Wróg jako GameObject z pozycją grid + płynny lerp (per-cell, base 1.2s/cell) — `Unit`/`Civilian`/`Warrior`/`Enemy` (Phase 1)
- ✓ Sprite jako kolorowy kwadrat (szary/niebieski/czerwony, runtime-generated) — `UnitSpawner` (Phase 1)
- ✓ Osobny tracking pozycji jednostek (`Dictionary<Vector2Int, Unit>` w `GridManager`, rozróżniony od `occupiedCells`) (Phase 1)
- ✓ Debug spawn: runtime "Wywołaj raid" + editor menu Tools > Citadel + hot-keys 1/2/3 — `RaidButtonHandler`/`UnitSpawnerMenu`/`DebugSpawnInput` (Phase 1)
- ✓ `GameEventSystem` zrefaktorowany na Strategy: `BaseGameEvent` + `DroughtEvent`, `Dictionary<Type, BaseGameEvent>`, `StartEvent<T>/IsActive<T>` — Susza regression-free (Phase 1)

<!-- Validated in Phase 2: Pathfinding (2026-05-29) -->
- ✓ A* pathfinding 8-kierunkowy na logicznej siatce 50×50, omija budynki, blokada ścinania rogów — `Pathfinding/Pathfinder.cs` (Phase 2)
- ✓ Jednostki podążają ścieżką komórka-po-komórce (√2 dla przekątnych), re-path na zmianę grid'a — `Unit.cs` (Phase 2)
- ✓ Re-path event: `GridManager.OnGridChanged` emitowany po `SetCellsOccupied` (postaw/usuń/cytadela) — `GridManager`/`BuildingSystem` (Phase 2)
- ✓ Brak ścieżki → najbliższa osiągalna komórka + polski warning, brak zawieszenia — `Pathfinder`/`Unit` (Phase 2)
- ✓ Wydajność: 30+ jednostek pathfindujących @ FPS ≥ 30 (re-path tylko na dyskretne zmiany grid'a, nie per-frame) (Phase 2)

### Active

<!-- Scope tego milestone'a: Defense Loop -->

**Jednostki + Refactor event framework (Phase 1):** ✓ COMPLETE — patrz sekcja Validated (2026-05-29)

**Pathfinding (Phase 2):** ✓ COMPLETE — patrz sekcja Validated (2026-05-29)

**Walka melee (Phase 3):**
- [ ] HP/damage/attackInterval na jednostkach i Cytadeli
- [ ] Melee atak w 8 sąsiednich komórkach
- [ ] Śmierć jednostki przy HP ≤ 0 (Destroy, slot pop wraca/przepada)
- [ ] Target selection: najbliższy wróg w zasięgu

**Koszary jako budynek pracy (Phase 4, zmienione z oryginalnego scope):**
- [ ] Nowy budynek "Koszary" (BuildingData, cost: drewno+kamień)
- [ ] Wojownicy = mieszkańcy **przypisani do Koszar** (analogicznie do Zbieraczy przy Polu Zboża). Siedzą wewnątrz dopóki nie ma raidu.
- [ ] UI przycisk "Rekrutuj wojownika" w panelu Koszar (konsumuje slot populacji + zasoby; wojownik przypisany, nie spawnowany na grid)
- [ ] Stan wojownika: idle (w Koszarach), defending (na grid podczas raidu), sleeping (Koszary nocą)

**AI wrogów + raid event (Phase 5):**
- [ ] Wrogowie spawnują z losowej krawędzi mapy
- [ ] AI: priorytet Cytadela, walka po drodze z obrońcami w pobliżu (3 komórek)
- [ ] Hybrid trigger: przycisk "Wywołaj najazd" + automatyczny losowy
- [ ] Eskalacja: liczba wrogów rośnie z numerem raidu
- [ ] Cytadela atakowalna (HP maleje)
- [ ] Tylko jedno zdarzenie aktywne naraz (raid blokuje suszę, vice versa)

**Behavior cywili podczas raidu (Phase 6):**
- [ ] Cywile chowają się w budynkach pracy jeśli ≥1 wojownik na mapie (pauza produkcji)
- [ ] Cywile wychodzą bronić jeśli brak wojowników (jako prowizoryczni defendery z niższym HP/damage)
- [ ] Wychodzą również gdy ostatni wojownik padnie podczas raidu

**UI raidu + game over (Phase 7):**
- [ ] Notyfikacja przed startem raidu ("NADCIĄGA NAJAZD! 10s")
- [ ] HUD: liczba żyjących wrogów, liczba żyjących wojowników
- [ ] Pasek HP nad Cytadelą podczas raidu
- [ ] GameLog dla raidu (start, śmierć, koniec)
- [ ] Game Over screen przy HP Cytadeli = 0
- [ ] Restart sceny / powrót do menu

**Enemy types — Wilki + Najemnicy (Phase 8):**
- [ ] `EnemyData` ScriptableObject (analogicznie do BuildingData) — definicja per-typu staty (HP, damage, speed, range, attackInterval)
- [ ] 3 typy wrogów: **Wilk** (HP=15, damage=3, speed=0.4s/cell, melee, fast), **Łucznik najemnik** (HP=20, damage=5, speed=0.6s/cell, ranged 4 komórki), **Miecznik najemnik** (HP=35, damage=8, speed=0.8s/cell, melee, tank)
- [ ] Każdy raid spawnuje **losowy mix** typów (np. raid 1 = 2 wilki + 1 łucznik; raid 2 = 3 wilki + 1 łucznik + 1 miecznik)
- [ ] Wizualne rozróżnienie typów (kolory/odcienie kwadratów lub literki na sprite'cie do czasu finalnej grafiki)

**Ranged combat (Phase 9, przeniesione z v2 do v1):**
- [ ] Atak ranged dla łucznika: instant hit (raycast-style), zasięg 4 komórki (manhattan)
- [ ] Visual: linia/strzała widoczna ~0.3s po każdym strzale
- [ ] Attack interval 2s dla łucznika
- [ ] Cele: najbliższy obrońca w zasięgu lub Cytadela (jeśli żaden obrońca nie w range)

**Day/Night cycle (Phase 10):**
- [ ] `DayNightCycle` system (komponent lub manager) — cykl **3 minuty dzień + 1.5 minuty noc** (konfigurowalne pole)
- [ ] Ciemny tint ekranu nocą (overlay alpha lub global color modifier)
- [ ] Timer/ikonka cyklu na HUD (słońce/księżyc + countdown)
- [ ] Raid może wystąpić w obu fazach (auto-raid spawn nie odróżnia dnia/nocy)
- [ ] Cytadela = zawsze aktywna (nie śpi, nie pauzuje)

**Daily Workforce Routine (Phase 11):**
- [ ] Cywile przy zachodzie słońca idą do domów (przypisane Domy Mieszkalne — z których czerpią max populację) pathfindingiem
- [ ] Wojownicy przy zachodzie idą do swoich Koszar (= ich dom)
- [ ] Wszystkie jednostki "śpią" nocą (idle w budynku, brak ruchu, brak ataku)
- [ ] Produkcja staje w nocy (wszystkie ProductionBuilding pauzują)
- [ ] Rano wszyscy wracają do swoich budynków pracy (cywile → Pole/Tartak/Kamieniołom/Zbieracze, wojownicy → Koszary)
- [ ] Wyjątek: gdy raid jest aktywny, wojownicy ignorują "go to sleep" i bronią (sprawdzić integrację z Phase 6 behaviour)

**Training & Levels (Phase 12):**
- [ ] Przycisk "Trenuj wojowników" w panelu Koszar (obok "Rekrutuj")
- [ ] Każdy klik konsumuje **1 chleb** z magazynu (ResourceManager.RemoveResource("chleb", 1))
- [ ] Wszyscy wojownicy w tych Koszarach zwiększają poziom o 1 (jeden klik = jeden poziom dla wszystkich naraz)
- [ ] Poziomy 1-3: lvl 1 = baseline (HP=50, dmg=10), lvl 2 = +20% (HP=60, dmg=12), lvl 3 = +50% (HP=75, dmg=15)
- [ ] Visual: literka/numer poziomu na sprite'cie wojownika
- [ ] Trening nie działa jeśli brak chleba (przycisk disabled lub log warning)

**Integration & Balance Test (Phase 13):**
- [ ] Mock raid scenarios: ranek/popołudnie/noc raid, mieszane typy wrogów
- [ ] Balansowanie liczb (HP wojownika vs damage łucznika, koszt rekrutacji vs zasoby przed raidem)
- [ ] Test scenarios: raid bez wojowników (cywile defend) vs raid z wojownikami lvl 1 vs raid z lvl 3
- [ ] Edge case: raid podczas nocy + wszyscy śpią → wojownicy wstają, cywile w domach
- [ ] Logi i metryki do debug (czas przeżycia, liczba zabitych wrogów per raid)

### Out of Scope

<!-- Boundaries tego milestone'a — celowo wykluczone -->

- **Building upgrades (np. Koszary tier 2/3 z lepszą zbroją)** — przesunięte do v2, osobny milestone "Building Tiers"
- **Złamana/uszkodzona Cytadela odbudowywalna** — Decyzja: Cytadela pada = game over
- **Wieloetapowe scenariusze z eskalacją celów** — `ScenarioManager` to osobny milestone (v2)
- **Pozostałe zdarzenia (Pożar, Plaga, Zima, Zalanie, Dobry połów)** — Drought + Raid w v1, reszta w innym milestone
- **Rozbudowa do 20 typów budynków** — Koszary w v1, reszta w osobnym milestone
- **Finalna grafika izometryczna postaci** — kwadraty placeholdery; grafika w osobnym milestone GFX
- **Save/Load** — poza scope projektu zaliczeniowego
- **Multiplayer / sieć** — single-player only
- **3 scenariusze (Tutorial / Pierwsza zima / Scenariusz 3)** — w innym milestone
- **Atakowanie dowolnego budynku przez wrogów** — wrogowie atakują tylko Cytadelę i obrońców
- **Złożone formacje wrogów / strategie grupowe** — pojedyncze AI per wróg
- **NavMesh Unity dla pathfindingu** — własne BFS/A* wystarczy
- **ECS / DOTS** — klasyczny MonoBehaviour
- **Animacje pełne / mocap** — kwadraty są placeholderami
- **Patrolowanie wojowników po mapie** — stoją przy Koszarach
- **Trening innych typów jednostek (cywile, łucznicy gracza)** — tylko wojownicy w tym milestone
- **Wojownicy specjalizowani (osobno kawaleria/piechota)** — jeden typ wojownika z 3 poziomami
- **Pora dnia wpływająca na efektywność produkcji ponad pauzowanie nocą** — binarne (działa/nie działa)
- **Rośnięcie morale od defensywy** — morale zostaje w obecnej formie

## Context

**Stack techniczny:**
- Unity (C#), izometria 2:1 jak Age of Empires
- Singleton pattern dla wszystkich managerów (`GameManager.Instance`, etc.)
- ScriptableObjects dla danych statycznych (`BuildingData`, nowo: `EnemyData`, prawdopodobnie też `UnitStatsData` dla różnych poziomów wojownika)
- MonoBehaviour dla obiektów scen
- Własny BFS/A* pathfinding (bez Unity NavMesh)
- Ruch jednostki = lerp 0.6s/cell (linear interpolation)

**Stan kodu (baseline 12c2f4a):**
- `Assets/Scripts/`: Buildings/, Core/, Events/, Grid/, Production/, UI/
- Wszystkie managery to singletony przez `Instance`
- Populacja **wyłącznie liczbowa** — żaden cywil jako GameObject. Wymaga nowej warstwy fizycznych jednostek.
- `GameEventSystem` prymitywny: hardcoded `StartDrought()`. Refactor na Strategy w Phase 1.
- Cytadela `canBeDestroyed=false` w `BuildingData` — to oznacza "gracz nie może usunąć". W raidzie wróg może ją niszczyć (HP system).
- `GameScene.unity` ma przycisk "Wywołaj suszę" — wzorzec UX dla "Wywołaj najazd".

**Dokumentacja projektu:**
- `docs/Projekt_TGII_Zespol10_Etap1.pdf` — wizja projektu (raidy/typy wrogów/dzień-noc/trening NIE były w pierwotnym scope, to świadome rozszerzenie)
- `docs/Dokumentacja_TGII_Zespol10_Etap2.pdf` — etap 2
- `docs/Projekt_TGII_Zespol10_Etap3.pdf` — raport prototypu (stan baseline)

**Workflow developerski:**
- Lokalne repo git (baseline `12c2f4a`)
- User chce testować każdą fazę interaktywnie w Unity, dawać feedback przed kolejną
- GSD interactive mode → potwierdzanie planu i deviation
- Język komunikacji: polski; identyfikatory w kodzie: mieszane PL/EN
- Praca non-stop bez konkretnego deadline'u, ale priorytety realistyczne (nie wszystkie features naraz)

**Zespół i kontekst akademicki:**
- 2 osoby (Filip + Piotr), projekt zaliczeniowy "Tworzenie gier II" 2025/2026
- Sprint 3 oryginalnie 8-25 maja (2026); milestone Defense Loop to **rozszerzony zakres** Sprint 3-4 i potencjalnie sesji

## Constraints

- **Tech stack**: Unity 2D + C# — bez ECS/DOTS, klasyczny MonoBehaviour. Wynika z istniejącego kodu i ograniczeń kursu.
- **Compatibility**: nowy kod musi działać z istniejącymi singletonami (`ResourceManager.Instance`, `PopulationManager.Instance`, `GameEventSystem.Instance`, `GameManager.Instance`, `GameClock.Instance`)
- **Performance**: 50×50 grid, do ~30 wrogów + ~15 obrońców jednocześnie podczas raidu. Pathfinding cache, FPS ≥ 30.
- **Graphics**: kwadraty jako sprite jednostek (placeholder + ewentualne litery/numery dla typów wrogów i poziomów wojowników). Finalne sprite'y poza scope tego milestone.
- **Game balance**: konkretne liczby (HP/damage/speed, koszty rekrutacji, długość cykli) ustalimy iteracyjnie w Phase 13 i podczas testów po każdej fazie.
- **Save state**: brak. Jedna sesja gry = jedna rozgrywka. Restart sceny przy game over.

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Fizyczne jednostki (GameObject) zamiast abstrakcji | User chce widzieć walkę, grid 2D pasuje do AoE-stylu | — Pending |
| Wojownik = mieszkaniec przypisany do Koszar (nie spawn-na-rekrutacji) | User vision: analogicznie do Zbieraczy w Polu Zboża. Spójne z istniejącym modelem przypisywania pracowników. | — Pending |
| Trening za chleb (1 chleb = 1 poziom dla całej Koszary) | User vision: prosty cost model, motywuje produkcję chleba (która wymaga Pola+Młyna+Piekarni — łańcuch produkcyjny) | — Pending |
| Levels wojowników 1-3 (1=base, 2=+20%, 3=+50%) | Krótki ladder daje wybór bez infinite grind, +50% to znaczący skok | — Pending |
| Koszary = nowy budynek (modular) | Decyzja "ekonomia vs obrona" jasna dla gracza | — Pending |
| Spawn raidu hybrid: manualny + auto-losowy | Przycisk = testowanie; auto = real gameplay; wzorzec spójny z Suszą | — Pending |
| Cytadela pada → Game Over | Czysta mechanika, motywuje obronę | — Pending |
| Behavior cywili: hide z wojownikami, defend bez nich | User explicit; spójne z modelem "pracownik w budynku" | — Pending |
| 3 typy wrogów (Wilk/Łucznik/Miecznik) | Rozróżnienie roli (fast/ranged/tank) = klasyczny trójkąt strategiczny | — Pending |
| Łucznik = ranged 4 komórki, instant hit | Prostsze niż projectile/arc; visual line = "kreska po wystrzale" | — Pending |
| Cykl dzień 3min / noc 1.5min | 4.5 min total → multiple cycles na sesję; noc krótsza bo mniej gameplay'u | — Pending |
| W nocy produkcja staje, wszyscy śpią | User analogia do raidu (cywile chowają się); minimalistyczna implementacja | — Pending |
| Refactor `GameEventSystem` na Strategy (BaseGameEvent + subclassy) | Susza obecna hardcoded; Strategy = modular per event, łatwe dodawanie | — Pending |
| Własny pathfinding (BFS/A*) na grid'zie zamiast Unity NavMesh | NavMesh dla 2D iso overkill, BFS wystarczy dla 50×50 i ~45 jednostek | — Pending |
| Defense Loop = 1 milestone (raid + day/night + training łączone) | User explicit; spójna pętla gameplay'u, łatwiej dla 2-osobowego zespołu śledzić jeden goal | — Pending |
| Komunikacja PL, identyfikatory mixed PL/EN | Spójne z istniejącym kodem (Cytadela/Susza po PL) | — Pending |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/gsd:transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/gsd:complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---
*Last updated: 2026-06-10 — v1.0 SHIPPED (tag v1.0, master 94661a8): Defense Loop + framework gry (P1-P7) + cele/zdarzenia + zapis/wczytywanie + sprite'y/animacje jednostek. Source of truth: docs/PRZEGLAD-GRY.md.*
