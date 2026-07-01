# Requirements: Citadel Architect — Defense Loop Milestone

**Defined:** 2026-05-28
**Last updated:** 2026-05-28 after scope expansion (raid + day/night + training + enemy types + ranged)
**Core Value:** Gracz musi reagować na presję na trzech wymiarach — ekonomicznie (produkcja), militarnie (raidy z różnymi wrogami, trening wojowników), temporalnie (cykl dnia/nocy zmusza do planowania routine).

## v1 Requirements

65 wymagań w 12 kategoriach. Każde mapuje się do fazy w roadmapie.

### Units (jednostki na siatce) — Phase 1

- [x] **UNIT-01**: Cywil to GameObject z pozycją na grid (gridX, gridY), reprezentowany sprite'm (na razie szary kwadrat)
- [x] **UNIT-02**: Wojownik to GameObject z pozycją na grid, sprite (na razie niebieski kwadrat), wyższe HP niż cywil
- [x] **UNIT-03**: Wróg to GameObject z pozycją na grid, sprite (na razie czerwony kwadrat — w Phase 8 dodajemy 3 typy z rozróżnieniem wizualnym)
- [x] **UNIT-04**: Jednostka porusza się płynnie (linear lerp 0.6s/cell domyślnie) między komórkami grid, nie skoki
- [x] **UNIT-05**: Jednostka zajmuje jedną komórkę grid (rozróżnione od `occupiedCells` budynków — osobne tracking jednostek)

### Pathfinding (znajdowanie ścieżki) — Phase 2

- [x] **PATH-01**: Algorytm pathfindingu (BFS lub A*) na izometrycznej siatce 50×50, omija komórki zajęte przez budynki
- [x] **PATH-02**: Jednostka żąda ścieżki przy starcie ruchu i odświeża gdy cel się zmieni (re-path przy postawieniu/usunięciu budynku w trakcie ruchu)
- [x] **PATH-03**: Pathfinding obsługuje brak ścieżki (jednostka się zatrzymuje, loguje warning, nie zawiesza gry)
- [x] **PATH-04**: Pathfinding wydajny — 30+ jednostek pathfindujących jednocześnie nie powoduje dropu FPS poniżej 30

### Combat (walka melee) — Phase 3

- [ ] **COMBAT-01**: Każda jednostka i Cytadela ma `currentHP` i `maxHP` (widoczne w inspectorze)
- [ ] **COMBAT-02**: Każda jednostka ma `damage` i `attackInterval` (rate of attack)
- [ ] **COMBAT-03**: Melee attack: jednostka atakuje gdy cel jest w sąsiedniej komórce (8-kierunkowa adjacency)
- [ ] **COMBAT-04**: Śmierć jednostki przy HP ≤ 0: GameObject usuwany, slot populacji wraca/przepada zależnie od typu
- [ ] **COMBAT-05**: Target selection: wróg szuka najbliższego obrońcy LUB Cytadeli (priorytet konfigurowalny — Phase 5)
- [ ] **COMBAT-06**: Obrońca (cywil/wojownik) atakuje najbliższego wroga w zasięgu

### Defense — Koszary i wojownicy (zaktualizowane) — Phase 4

- [ ] **DEF-01**: Nowy budynek "Koszary" jako `BuildingData` (cost: drewno + kamień, gridSize konfigurowalny np. 2×2)
- [ ] **DEF-02**: Koszary mają funkcję "Rekrutuj wojownika" — klik konsumuje 1 slot populacji + zasoby; wojownik **przypisany do Koszar** (nie spawnowany na grid), analogicznie do Zbieraczy w Polu Zboża
- [ ] **DEF-03**: Wojownik przypisany do Koszar "siedzi" w środku dopóki nie ma raidu (widoczny jako licznik nad budynkiem np. "Wojownicy: 3" lub w panelu)
- [ ] **DEF-04**: Podczas raidu cywile przypisani do budynków produkcyjnych chowają się (budynek pauzuje produkcję, cywil jest "in building" — nie na grid)
- [ ] **DEF-05**: Cywile chowają się TYLKO jeśli na mapie żyje ≥1 wojownik (rozumiane jako: ≥1 wojownik przypisany do dowolnej Koszary, który w tym momencie broni na grid'zie)
- [ ] **DEF-06**: Cywile wychodzą bronić (spawnują się jako GameObject z grid pos = budynek macierzysty) gdy: (a) brak żyjących wojowników w momencie startu raidu, LUB (b) ostatni wojownik padł podczas raidu
- [ ] **DEF-07**: Cywil-obrońca ma niższe HP i damage od wojownika (np. wojownik 50HP/10dmg, cywil 20HP/3dmg)

### Enemy AI — raid event — Phase 5

- [ ] **ENEMY-01**: Wrogowie spawnują na losowej krawędzi mapy (góra/dół/lewo/prawo)
- [ ] **ENEMY-02**: AI wroga: domyślny cel = Cytadela, idzie pathfindingiem do niej
- [ ] **ENEMY-03**: AI wroga: jeśli obrońca jest w pobliżu (np. 3 komórki), priorytetuje walkę nad ruchem
- [ ] **ENEMY-04**: Liczba wrogów per raid skaluje się z czasem gry (np. raid 1 = 3 wrogów, raid 2 = 5, etc.)
- [ ] **ENEMY-05**: Wrogowie idą falami lub jednorazowym spawnem (do ustalenia balans w Phase 13)

### Citadel (cytadela jako cel) — Phases 3, 5, 7

- [ ] **CIT-01**: Cytadela ma `currentHP` i `maxHP` (np. 150/150 — final w Phase 13)
- [ ] **CIT-02**: Wróg w sąsiedniej komórce Cytadeli atakuje ją (Cytadela = melee target)
- [ ] **CIT-03**: HP Cytadeli widoczne na HUD podczas raidu (pasek nad budynkiem)
- [ ] **CIT-04**: Cytadela HP ≤ 0 → triggeruje Game Over (przegrana)

### Event Framework (refactor) — Phases 1, 5

- [x] **EVT-01**: Refactor `GameEventSystem` na framework Strategy: `BaseGameEvent` abstract + `DroughtEvent`/`RaidEvent` subclassy
- [x] **EVT-02**: Istniejąca Susza działa identycznie po refaktoryzacji (regression-free: 120s, te same logi, ten sam przycisk, weryfikowane manualnie)
- [ ] **EVT-03**: Nowy typ zdarzenia "Najazd" / "Raid" w frameworku
- [ ] **EVT-04**: Przycisk UI "Wywołaj najazd" (analogicznie do istniejącego "Wywołaj suszę") triggeruje raid manualnie
- [ ] **EVT-05**: Automatyczny losowy spawn raidu z eskalacją (pierwszy raid 60-120s po starcie, kolejne częstsze)
- [ ] **EVT-06**: Tylko jedno zdarzenie aktywne naraz (raid blokuje suszę i vice versa)

### UI (interfejs raidu i game over) — Phase 7

- [ ] **UI-01**: Notyfikacja na HUD przed startem raidu (np. "NADCIĄGA NAJAZD! 10s" countdown)
- [ ] **UI-02**: Podczas raidu HUD pokazuje: liczbę żyjących wrogów, liczbę żyjących wojowników (live update)
- [ ] **UI-03**: Pasek HP nad Cytadelą widoczny podczas raidu
- [ ] **UI-04**: Logi w `GameLog`: "Najazd rozpoczęty!", "Wojownik zginął", "Cytadela zagrożona!", "Najazd odparty!"
- [ ] **UI-05**: Game Over screen z opcją "Restart scenariusza" i "Powrót do menu"
- [ ] **UI-06**: Przycisk rekrutacji wojownika w panelu/HUD (po wybraniu Koszar)

### Enemy Types — dywersyfikacja wrogów — Phase 8

- [ ] **ENEMY-V2-01**: `EnemyData` ScriptableObject (analogicznie do `BuildingData`) — definicja per-typu statów: HP, damage, speed (czas/cell), attackInterval, attackRange, isRanged (bool), kolor sprite'a
- [ ] **ENEMY-V2-02**: Trzy typy wrogów zdefiniowane jako `EnemyData` assets:
  - **Wilk**: HP=15, damage=3, speed=0.4s/cell, attackInterval=1s, range=1 (melee), kolor=ciemnoszary
  - **Łucznik najemnik**: HP=20, damage=5, speed=0.6s/cell, attackInterval=2s, range=4, kolor=zielonkawy
  - **Miecznik najemnik**: HP=35, damage=8, speed=0.8s/cell, attackInterval=1.5s, range=1 (melee), kolor=ciemnoczerwony
- [ ] **ENEMY-V2-03**: Każdy raid spawnuje losowy mix typów wrogów (procentowe wagi konfigurowalne — np. raid 1 = 60% wilki + 30% łucznicy + 10% miecznicy)
- [ ] **ENEMY-V2-04**: Wizualne rozróżnienie typów na sprite'cie (kolor + opcjonalna literka "W"/"Ł"/"M" do czasu finalnej grafiki)

### Ranged Combat (łucznicy) — Phase 9 (przeniesione z v2 do v1)

- [ ] **RANGE-01**: Atak ranged dla łucznika: instant hit (raycast/distance check), wystarczy że cel jest w `attackRange` komórek (manhattan distance)
- [ ] **RANGE-02**: Visual: linia/strzała narysowana między łucznikiem a celem przez ~0.3s po każdym strzale (LineRenderer)
- [ ] **RANGE-03**: Target selection łucznika: najbliższy obrońca w zasięgu LUB Cytadela (jeśli żaden obrońca nie w range — wystrzeliwuje w stronę Cytadeli)

### Day/Night Cycle — Phase 10

- [ ] **DAYNIGHT-01**: System `DayNightCycle` (komponent/manager) z cyklem 3 minuty dzień + 1.5 minuty noc (długości jako pola SerializeField — konfigurowalne)
- [ ] **DAYNIGHT-02**: Wizualny tint ekranu nocą (np. ciemny niebieski overlay z alfą ~0.4, lub global color modifier)
- [ ] **DAYNIGHT-03**: HUD pokazuje ikonkę cyklu (słońce/księżyc) + countdown do następnej fazy
- [ ] **DAYNIGHT-04**: Raid może się rozpocząć w obu fazach (dzień i noc); spawn wrogów nie odróżnia pory

### Daily Workforce Routine — Phase 11

- [ ] **WORKFLOW-01**: Przy zachodzie słońca cywile przypisani do budynków produkcyjnych idą do swoich Domów Mieszkalnych (najbliższy Dom przypisany — przy spawnie ich tam kojarzymy) pathfindingiem
- [ ] **WORKFLOW-02**: Przy zachodzie wojownicy przypisani do Koszar wracają do swoich Koszar (jeśli byli na grid'zie z innego powodu)
- [ ] **WORKFLOW-03**: Wszystkie jednostki w nocy są w stanie "sleeping" — nie ruszają się, nie atakują, są niewidoczne (siedzą w budynkach)
- [ ] **WORKFLOW-04**: Produkcja w `ProductionBuilding` pauzuje podczas nocy (analogicznie do pauzy podczas Suszy/Raidu — sprawdza `DayNightCycle.Instance.IsNight`)
- [ ] **WORKFLOW-05**: Rano (świt) wszystkie jednostki wracają do swoich budynków pracy: cywile → przypisany budynek produkcyjny, wojownicy → Koszary. Wyjątek: gdy raid jest aktywny, wojownicy ignorują "go to sleep" i bronią

### Training & Levels — Phase 12

- [ ] **TRAIN-01**: Przycisk "Trenuj wojowników" w panelu Koszar (obok "Rekrutuj")
- [ ] **TRAIN-02**: Każdy klik "Trenuj" konsumuje 1 chleb z magazynu (`ResourceManager.RemoveResource("chleb", 1)`); wszyscy wojownicy przypisani do tych Koszar awansują o 1 poziom (max 3)
- [ ] **TRAIN-03**: Poziomy wojowników 1-3:
  - Level 1 (baseline): HP=50, damage=10
  - Level 2 (+20%): HP=60, damage=12
  - Level 3 (+50%): HP=75, damage=15
- [ ] **TRAIN-04**: Visual: literka/numer poziomu na sprite'cie wojownika (np. "L2", "L3"); przycisk Trenuj disabled gdy brak chleba lub wszystkie wojowniki na max poziomie

### Balance & Integration Test — Phase 13

- [ ] **BAL-01**: Wszystkie kluczowe wartości statów (HP, damage, speed, attackInterval, range, koszty rekrutacji, długość cykli, koszty treningu, eskalacja raidów) wystawione jako pola SerializeField w inspectorze odpowiednich komponentów/ScriptableObjects — gotowe do iteracyjnego balansowania
- [ ] **BAL-02**: Test scenarios przepuszczone bez crashu i FPS ≥ 30:
  - Raid podczas dnia, z 3 wojownikami lvl 1, mieszane typy wrogów
  - Raid podczas nocy (wszyscy śpią, wojownicy budzą się obronić)
  - Raid bez wojowników (cywile defend)
  - Raid z wojownikami lvl 3 (test stat boost)
  - Edge: raid + Susza nie mogą być aktywne razem (lock check)

## v2 Requirements

Odsunięte do kolejnych milestone'ów.

### Scenarios
- **SCN-01**: `ScenarioManager` z eskalującymi celami i terminami
- **SCN-02**: 3 scenariusze: Tutorial, Pierwsza zima, Scenariusz 3
- **SCN-03**: Raid jako element scenariusza (różne fale w różnych scenariuszach)

### Graphics
- **GFX-01**: Finalne sprite'y izometryczne dla cywili/wojowników/wrogów (zamiana kwadratów)
- **GFX-02**: Animacje walki, śmierci, ruchu
- **GFX-03**: Sprite Koszar
- **GFX-04**: Visual cykl dnia/nocy (gradient, gwiazdy, słońce/księżyc faktyczne sprite'y)

### Building Tiers (M4 — odłożone)
- **TIER-01**: Upgrade Koszar (3 poziomy = lepsze zbroje/bronie dla wojowników z tych Koszar)
- **TIER-02**: Generalizable upgrade system na wszystkich budynkach (Pole Zboża tier 2 = większa produkcja, etc.)
- **TIER-03**: UI upgrade w panelu budynku

### More Events
- **EVT-V2-01**: Pożar (uszkadza losowy budynek)
- **EVT-V2-02**: Plaga szkodników (redukcja zboża)
- **EVT-V2-03**: Surowa zima (zwiększone zapotrzebowanie, spowolnienie produkcji)
- **EVT-V2-04**: Zalanie kopalni
- **EVT-V2-05**: Dobry połów (pozytywne)

### Building Roster Expansion
- **BLD-V2-01**: Rozbudowa do 20 typów budynków (Młyn, Piekarnia, etc.)
- **BLD-V2-02**: Pozostałe 3 łańcuchy produkcyjne

### Advanced Features
- **ADV-01**: Save/Load
- **ADV-02**: Multiplayer
- **ADV-03**: Ranged units dla obrońców (łucznik gracza, wieża strażnicza)
- **ADV-04**: Specjalizowane jednostki wroga (troll, bandyta z pochodnią, kawaleria)
- **ADV-05**: Patrolowanie wojowników po mapie (waypoint system)
- **ADV-06**: Wojownik specjalizowany (osobno piechota/kawaleria/elite)
- **ADV-07**: Morale bonus od obrony (po wygranej raidzie morale rośnie)

## Out of Scope

Wykluczone explicit dla tego milestone'a (mogą wrócić w v2).

| Feature | Reason |
|---------|--------|
| Złamana/uszkodzona Cytadela odbudowywalna | Decyzja: Cytadela pada = game over. Czysta mechanika, motywuje obronę. |
| Building upgrades (Koszary tier 2/3) | Przesunięte do v2 (TIER-XX) — user explicit M4 odpada z v1 |
| Multiplayer / sieć | Single-player only |
| Save/Load | Poza scope projektu zaliczeniowego |
| Atakowanie dowolnego budynku przez wrogów | Wrogowie atakują tylko Cytadelę i obrońców |
| Złożone formacje wrogów / strategie grupowe | Każdy wróg = pojedyncze AI, brak coordynacji |
| NavMesh Unity dla pathfindingu | Własne BFS/A* wystarczy dla 50×50 |
| ECS / DOTS | Klasyczny MonoBehaviour zgodny z istniejącym kodem |
| Animacje pełne / mocap | Kwadraty placeholdery, animacje do v2 |
| Patrolowanie wojowników po mapie | Wojownik stoi przy Koszarach albo broni, brak waypoint patrol |
| Multiple zdarzenia jednocześnie | EVT-06: jedno na raz dla prostoty |
| Pora dnia wpływa na efektywność produkcji ponad pauzowanie nocą | Binarne (działa/nie działa), brak modyfikatorów |
| Trening cywili lub łuczników po stronie gracza | Tylko wojownicy podlegają treningowi w v1 |
| Wojownicy specjalizowani (piechota vs kawaleria) | Jeden typ wojownika z 3 poziomami w v1 |
| Defensywne wieże/budowle | Wszystko zostaje na unitach, brak tower defense statycznych |

## Traceability

| Requirement | Phase | Status |
|-------------|-------|--------|
| UNIT-01 | Phase 1 | Complete |
| UNIT-02 | Phase 1 | Complete |
| UNIT-03 | Phase 1 | Complete |
| UNIT-04 | Phase 1 | Complete |
| UNIT-05 | Phase 1 | Complete |
| PATH-01 | Phase 2 | Complete |
| PATH-02 | Phase 2 | Complete |
| PATH-03 | Phase 2 | Complete |
| PATH-04 | Phase 2 | Complete |
| COMBAT-01 | Phase 3 | Pending |
| COMBAT-02 | Phase 3 | Pending |
| COMBAT-03 | Phase 3 | Pending |
| COMBAT-04 | Phase 3 | Pending |
| COMBAT-05 | Phase 5 | Pending |
| COMBAT-06 | Phase 3 | Pending |
| ENEMY-01 | Phase 5 | Pending |
| ENEMY-02 | Phase 5 | Pending |
| ENEMY-03 | Phase 5 | Pending |
| ENEMY-04 | Phase 5 | Pending |
| ENEMY-05 | Phase 5 | Pending |
| DEF-01 | Phase 4 | Pending |
| DEF-02 | Phase 4 | Pending |
| DEF-03 | Phase 4 | Pending |
| DEF-04 | Phase 6 | Pending |
| DEF-05 | Phase 6 | Pending |
| DEF-06 | Phase 6 | Pending |
| DEF-07 | Phase 6 | Pending |
| EVT-01 | Phase 1 | Complete |
| EVT-02 | Phase 1 | Complete |
| EVT-03 | Phase 5 | Pending |
| EVT-04 | Phase 5 | Pending |
| EVT-05 | Phase 5 | Pending |
| EVT-06 | Phase 5 | Pending |
| CIT-01 | Phase 3 | Pending |
| CIT-02 | Phase 5 | Pending |
| CIT-03 | Phase 7 | Pending |
| CIT-04 | Phase 7 | Pending |
| UI-01 | Phase 7 | Pending |
| UI-02 | Phase 7 | Pending |
| UI-03 | Phase 7 | Pending |
| UI-04 | Phase 7 | Pending |
| UI-05 | Phase 7 | Pending |
| UI-06 | Phase 4 | Pending |
| ENEMY-V2-01 | Phase 8 | Pending |
| ENEMY-V2-02 | Phase 8 | Pending |
| ENEMY-V2-03 | Phase 8 | Pending |
| ENEMY-V2-04 | Phase 8 | Pending |
| RANGE-01 | Phase 9 | Pending |
| RANGE-02 | Phase 9 | Pending |
| RANGE-03 | Phase 9 | Pending |
| DAYNIGHT-01 | Phase 10 | Pending |
| DAYNIGHT-02 | Phase 10 | Pending |
| DAYNIGHT-03 | Phase 10 | Pending |
| DAYNIGHT-04 | Phase 10 | Pending |
| WORKFLOW-01 | Phase 11 | Pending |
| WORKFLOW-02 | Phase 11 | Pending |
| WORKFLOW-03 | Phase 11 | Pending |
| WORKFLOW-04 | Phase 11 | Pending |
| WORKFLOW-05 | Phase 11 | Pending |
| TRAIN-01 | Phase 12 | Pending |
| TRAIN-02 | Phase 12 | Pending |
| TRAIN-03 | Phase 12 | Pending |
| TRAIN-04 | Phase 12 | Pending |
| BAL-01 | Phase 13 | Pending |
| BAL-02 | Phase 13 | Pending |

**Coverage:**
- v1 requirements: 65 total (+ nowe z 2026-05-29 — patrz niżej)
- Mapped to phases: 65
- Unmapped: 0 ✓

## Scope Changes & Status — 2026-05-29

**Ukończone (kod + play-test/scena):** UNIT-*, PATH-*, EVT-01/02 (Phase 1-2); **COMBAT-01/02/03/06, CIT-01** (Phase 3 ✓ play-test); **DAYNIGHT-01..04** (Phase 10 ✓). **Kod gotowy, czeka na scenę/UI + play-test:** Phase 4 (DEF-01/02/03, UI-06 + nowe niżej), Phase 4.1 (nowe niżej). **WORKFLOW-04** (produkcja stoi w nocy) — slice zrobiony wcześnie przy Phase 10; reszta Phase 11 później.

**Zmienione wymagania (po dyskusji z userem):**
- **COMBAT-04** — śmierć **NIE jest permanentna**. Jednostka przy HP≤0 → `Destroy` + osadnik oznaczony „ranny" (Phase 4 hook), leczy się i **wraca do puli** (Phase 4.1). (było: slot wojownika przepada na stałe)
- **ENEMY-04** — liczba/skład wrogów = **losowy BUDŻET z limitami** (suma HP ≤ X, dmg/min ≤ Y; X/Y rosną z czasem gry) zamiast sztywnego „raid N = M wrogów".
- **EVT-05** — auto-losowy trigger **odłożony**; na teraz tylko manualny przycisk „Wywołaj najazd" (auto + budżet wejdą z typami wrogów, Phase 8).

**Nowe wymagania v1:**
- **WORKMAN-01** (Phase 4): ręczne przypisywanie pracowników do budynków (0..`maxWorkers`); produkcja skaluje z liczbą przypisanych (`interval / workers`).
- **POPUI-01** (Phase 4): licznik populacji = wolni/total + rozbicie na role (wojownicy / pracownicy / wolni / ranni).
- **HEAL-01** (Phase 4.1): ranni leczą się w czasie liczonym w dniach (`DayNightCycle`) i wracają do wolnej puli; w domu = 2 dni.
- **HOSPITAL-01** (Phase 4.1): nowy budynek **Szpital** — leczy 2× szybciej (1 dzień), 2 łóżka pacjentów + 1 slot pracownika; transfer % progresu dom↔szpital.
- **RALLY-01** (Phase 5): system **flag rally** — klik Koszary → flaga → kierowanie drużyną wojowników na mapie; napotkany wróg = agro priorytetowo, potem powrót do flagi; prawy-klik / nowa flaga anuluje → domyślna obrona Cytadeli.

**Zmiana granicy:** „brak manualnej kontroli jednostek" / „Patrolowanie wojowników (OUT)" → **flaga rally (kierowanie wojownikami) WCHODZI do v1**.

**Nowa faza:** **Phase 4.1 — Leczenie i Odradzanie + Szpital** (wstawiona po Phase 4).

---
*Requirements defined: 2026-05-28*
*Last updated: 2026-05-29 — Phase 3+10 ukończone; Phase 4+4.1 kod; zmiany COMBAT-04/ENEMY-04/EVT-05; nowe WORKMAN/POPUI/HEAL/HOSPITAL/RALLY; nowa Phase 4.1; flaga rally w scope*
