# Citadel Architect — Przegląd gry (stan na 2026-06-10)

Dokument referencyjny dla zespołu (Filip + Piotr). Opisuje **wszystkie mechaniki, klawisze debug i stan
implementacji** po integracji na `master` (commit `25a7e11`). `master == piotr/dev` (zawiera P1–P7 + cele/
zdarzenia + zapis/wczytywanie + sprite'y/animacje jednostek).

> **Uwaga o liczbach:** wartości liczbowe (efekty zdarzeń, nagrody/kary, tempa, koszty) to **placeholdery**
> do strojenia. Większość to `[SerializeField]` w odpowiednim managerze (do zmiany w Inspectorze) lub stałe
> w kodzie. Sekcja każdej mechaniki podaje gdzie szukać.

---

## 1. Czym jest gra i cel rozgrywki

Izometryczny (2:1) city-builder w Unity (C#, klasyczny MonoBehaviour). Gracz zarządza kolonią: stawia
budynki na siatce, prowadzi łańcuchy produkcyjne i **broni Cytadeli przed najazdami**.

**Cel pojedynczej rozgrywki:** PRZETRWAĆ do finału (domyślnie **365 dni = 1 rok**). Po drodze pojawiają się
**cele-zadania** (z karami za niewykonanie) i **zdarzenia losowe**. Presja jest dwojaka — **ekonomiczna**
(produkcja, zima, morale) i **militarna** (raidy).

**Dwa niezależne warunki PRZEGRANEJ (OR):**
- HP **Cytadeli spada do 0**, lub
- **Morale spada do 0**.

**ZWYCIĘSTWO:** dotrwanie do dnia docelowego (`targetDays`, domyślnie 365). Scenariusz „piaskownica"
(Prototyp) = brak limitu (gra bez końca).

---

## 2. Czas, pory dnia, prędkość

| Element | Wartość | Gdzie |
|---|---|---|
| Długość dnia | **150 s** | `DayNightCycle.dayDuration` |
| Długość nocy | **30 s** | `DayNightCycle.nightDuration` |
| Licznik dni | „Dzień X / 365" (góra-środek) | `DayProgressHUD` |
| Prędkość gry | **x1 / x2 / x4** (prawy górny róg) | `GameSpeedController` (Time.timeScale) |
| Pauza | przycisk **II** → ekran „PAUZA" + „Wznów" + „Zapisz grę" | `GameSpeedController` |

- Noc: **produkcja stoi**, osadnicy wracają do domów (chyba że trwa raid).
- Czas zatrzymuje się naturalnie przy pauzie (Time.timeScale=0) — wszystkie systemy używają `Time.deltaTime`.

---

## 3. Rok i pory roku (oś sezonowa — P3)

- Rok = **4 pory × 91 dni** (`SeasonManager.daysPerSeason = 91`).
- Kolejność: **Wiosna → Lato → Jesień → Zima** (cyklicznie). Sezon wyliczany z numeru dnia + pory startowej.
- Pora startowa zależy od scenariusza (patrz §15).
- HUD: „Pora roku: …" (góra-środek; zima na niebiesko) — `SurvivalHUD`.

**Zima (`SurvivalManager`, tick co świt):**
- Każdy osadnik **je 1 chleb/dzień** (`breadPerSettlerPerDay`). Deficyt → **spadek morale proporcjonalny**
  do braku (max `winterMaxDailyMoraleLoss = 15`/dzień przy zerze chleba).
- Trzymaj zapas chleba na zimę → brak kary.

**Pasywna odbudowa morale (każda pora):** gdy wszyscy zakwaterowani i najedzeni → **+2 morale/dzień**
(`passiveRecoveryPerDay`).

---

## 4. Zasoby i łańcuchy produkcyjne

Zasoby (`ResourceManager`): **drewno, kamień, zboże, mąka, chleb, jagody, piwo**.

**Łańcuchy (budynek z wejściem → wyjściem, `ProductionBuilding`):**
- **Piekarnia:** zboże → **chleb** (interval ~12 s; chleb robi się wolniej niż przybywa zboże).
- **Browar:** jagody → **piwo** (interval ~14 s).

Surowce podstawowe zbierają budynki produkcyjne (Tartak=drewno, Kamieniołom=kamień, Pole Zboża=zboże,
Zbieracze=jagody) — produkcja skaluje się z liczbą **aktywnych** pracowników.

HUD surowców: lewy górny róg (`HUDController` — drewno/kamień/zboże/mąka/chleb/jagody + populacja + morale).
**Piwo** dokładane osobnym labelem (`SurvivalHUD`, lewy górny róg — bo HUDController jest nietykany, kodowanie
Win-1250). *Jeśli piwo nachodzi na inne surowce → dostroić `anchoredPosition` w `SurvivalHUD`.*

---

## 5. Budynki

Stawianie: wybór z menu → ghost (zielony=można, czerwony=nie) → LPM stawia, PPM anuluje (oprócz Cytadeli).
Nie można budować na dziczy (las/góra). Koszty: drewno/kamień. Zwrot 50% przy rozbiórce.

| Budynek | Rola | Uwagi |
|---|---|---|
| **Cytadela** | serce kolonii; ma HP, jest celem raidu | obowiązkowy 1. budynek, nie do rozbiórki, PPM nie anuluje stawiania |
| **Dom** | populacja + mieszkania dla osadników | model: 1.–2. Dom = +0, każdy kolejny = +5 populacji |
| **Tartak / Kamieniołom / Pole Zboża / Zbieracze** | produkcja surowców | wymagają pracowników |
| **Piekarnia** | zboże → chleb | łańcuch |
| **Browar** | jagody → piwo | łańcuch (2×2, drewno15/kamień10, 2 pracowników) |
| **Karczma** | event „Świętuj" → boost morale | 2×2, drewno20/kamień15, bez pracowników (patrz §8) |
| **Koszary** | rekrutacja wojowników + trening (poziomy) | wojownicy wystawiani podczas raidu |
| **Szpital** | leczenie rannych (2× szybciej) | 2 łóżka pacjentów + 1 pracownik (patrz §10) |

---

## 6. Populacja, osadnicy, pracownicy, role

- **Populacja** (`PopulationManager`): `currentPopulation` (wolni), `usedPopulation` (przypisani),
  `maxPopulation` (z budynków + bonus zdarzeń). Liczniki ról: Wojownicy / Robotnicy / Ranni.
- **Fizyczni osadnicy** (`SettlerRegistry`): cywile na siatce, odtwarzani automatycznie pod liczniki
  populacji (spawn/despawn). O świcie idą do pracy, o zmierzchu do domów.
- **Przypisanie pracownika** (panel budynku, `WorkerSlots.AssignOne/UnassignOne`): konsumuje wolną
  populację; produkcja rusza po dojściu osadnika (lub natychmiast, jeśli brak warstwy fizycznej).
- **Bezdomni** (osadnik bez Domu): o zmierzchu **−2 morale za każdego** (`SettlerRegistry.homelessMoralePenalty`).
  Postaw Dom → bezdomni od razu się zakwaterują.

---

## 7. Morale (0–100)

Globalne, `PopulationManager.morale`. **0 = przegrana.**

**Spadki:** zima bez chleba; bezdomni o zmierzchu; niewykonane cele; negatywne zdarzenia (Pożar, Plaga,
Zaraza, Śnieżyca).
**Wzrosty:** pasywna odbudowa (+2/dzień gdy wszyscy pod dachem i najedzeni); ukończone cele;
pozytywne zdarzenia (Kupiec/Przybysze nie dają morale, ale Łagodna pogoda +8); **Karczma „Świętuj"**.

---

## 8. Karczma — „Świętuj" (P3)

Kliknij Karczmę → panel z przyciskiem **„Świętuj"**: koszt **5 chleba + 3 piwa** → **+20 morale**,
cooldown **3 dni** (`KarczmaPanel`). Wymusza ekonomię piwa (Browar) jako wsparcie morale.

---

## 9. Najazdy / raidy (obrona)

- **Harmonogram** (`RaidScheduler`): brak raidu w pierwszych dniach (grace ~3 dni), potem co kilka dni,
  odstęp maleje z czasem. Tylko 1 zdarzenie aktywne naraz (raid blokuje inne eventy i odwrotnie).
- **Spawn:** wrogowie wychodzą **z dziczy** (las/góra na obrzeżu mapy; `WildernessTerrain`), rozproszeni.
- **Budżet siły** rośnie z numerem dnia (`RaidConfig`: bazowy HP 60 + 20/dzień). Mix typów wrogów rośnie
  z numerem raidu.
- **Obrona:** wojownicy z Koszar wystawiają się fizycznie na czas raidu (wracają po raidzie); cywile chowają
  się lub bronią. Można ustawić flagę zbiórki (rally) dla Koszar.
- **Cytadela** ma pasek HP (pojawia się na czas raidu). HP=0 → przegrana.
- **Mapa:** 100×100 + obrzeże dziczy (grubość 8). Góry blokują ścieżki.

**Sprite'y/animacje jednostek (Filip):** jednostki mają 8-kierunkowe sprite'y + animacje chodzenia/ataku
(`UnitVisualSet` + `Assets/Resources/UnitVisuals/*` + `Assets/Characters/*`). Typy wizualne: Villager,
Warrior, Archer, Swordsman, Wolf.

---

## 10. Naprawa Cytadeli (P7)

Kliknij Cytadelę → panel z **+Drewno / +Kamień** (`CitadelRepair`): każda jednostka surowca = +1 HP
(proporcjonalnie). **Zablokowane podczas raidu.** `Health.Heal` nie wskrzesza Cytadeli z 0 HP.

---

## 11. Leczenie rannych (HealingManager)

Gdy osadnik/wojownik zostaje **pokonany** w raidzie → staje się **rannym** (`PopulationManager.RegisterInjured`):
**nie ma ciała na mapie i nic nie robi**, dopóki się nie wyleczy. Po wyleczeniu wraca do wolnej puli.

**Tempo leczenia zależy od miejsca:**
| Miejsce | Tempo | Czas do pełni |
|---|---|---|
| Szpital (z pracownikiem) | `hospitalRatePerDay = 1.0`/dzień | ~1 dzień (2× szybciej) |
| Wolne łóżko w Domu | `homeRatePerDay = 0.5`/dzień | ~2 dni |
| **Bezdomny** (brak wolnego łóżka) | `0.5 × homelessRateMultiplier(0.5)` = 0.25/dzień | ~4 dni (2× wolniej) |

Szpital: 2 łóżka pacjentów + 1 slot pracownika; bez pracownika leczy tylko w tempie domowym. Wolne łóżka
liczone z `Building.HousingFree` (Domy). HUD: „Ranni w leczeniu: N • szpital X/Y • bezdomni M (2x wolniej)"
(`HealingDisplay`).

---

## 12. Cele dynamiczne (P4)

`ObjectiveManager` (panel **CELE** z lewej, `ObjectiveHUD`). Cele pojawiają się **losowo** (pierwszy ~dzień 5,
odstęp 12–22 dni, max 3 naraz), każdy ma **deadline** (8–16 dni) i wagę 1–3.

**Typy:** zasobowy („Zgromadź X drewna"), populacyjny („Osiągnij X osadników"), militarny („Miej X
wojowników"), budowlany („Wybuduj: Dom/Tartak/Zbieracze/Piekarnia/Browar/Koszary").

- **Sukces w terminie:** **+morale (5×waga)** + zasoby (drewno 15×waga, kamień 10×waga).
- **Niewykonanie (po deadline):** **−morale (6×waga)** — proporcjonalnie do wagi.

---

## 13. Zdarzenia losowe (P4)

`RandomEventScheduler` odpala je losowo (co ~90–220 s czasu gry, od dnia 3, gdy wolny slot eventu), filtrując
po sezonie. Każde pokazuje **baner** (`NotificationBanner`, góra-środek), a zdarzenia czasowe — **pasek
odliczania** „Nazwa: Xs" (`ActiveEventHUD`).

| Zdarzenie | Typ | Efekt | Czas |
|---|---|---|---|
| **Pożar** | − | −30 drewna, −5 morale | natychmiast |
| **Plaga szczurów** | − | −25 zboża, −15 chleba | natychmiast |
| **Śnieżyca** (tylko zima) | − | −10 morale, −10 chleba | ~30 s |
| **Zaraza** | − | **cała produkcja (i zbiory) stoi**, −12 morale | ~45 s |
| **Dzikie zwierzęta** | − | lekki raid wilków (skala 0.4 budżetu) | do pokonania |
| **Urodzaj** (poza zimą) | + | +40 zboża, +25 jagód | natychmiast |
| **Kupiec** | + | +20 drewna, +20 kamienia | natychmiast |
| **Przybysze** | + | +3 populacji | natychmiast |
| **Łagodna pogoda** | + | +8 morale | natychmiast |

> **Susza** (istniała wcześniej) pauzuje **tylko zbiory** (zboże/jagody). **Zaraza** pauzuje **wszystko**.
> Susza/najazd ręczny dostępne przyciskami tylko w scenariuszu Prototyp.

---

## 14. Powiadomienia i HUD-y (self-bootstrap, własne Canvasy)

- `NotificationBanner` — toast u góry (Good/zielony, Bad/czerwony, Info/żółty), reużyty przez cele i zdarzenia.
- `ActiveEventHUD` — pasek aktywnego zdarzenia czasowego z odliczaniem.
- `ObjectiveHUD` — panel CELE (lewa).
- `SurvivalHUD` — pora roku (góra-środek) + piwo (lewy górny).
- `DayProgressHUD` — „Dzień X / 365" (góra-środek).
- Ekrany końca: `VictoryScreen` („WYGRAŁEŚ!"), `GameOverOverlay` („PRZEGRAŁEŚ!" — przy HP Cytadeli 0 LUB morale 0).

---

## 15. Scenariusze + menu

Menu główne (`MainMenuUI`, scena **MainMenu**) buduje się w kodzie — **4 karty scenariuszy**. Menu jest
**persistent i odbudowuje się przy każdym wejściu** (także po grze) — zawsze widać nasze 4 scenariusze
(stary ekran jest zakrywany).

| Scenariusz | Raid × | Start (drewno/kamień/zboże/chleb) | Pora startowa | Cel |
|---|---|---|---|---|
| **Spokojna Dolina** | 0.6 | 100/80/60/20 | Wiosna | 365 dni |
| **Surowa Zima** | 1.0 | 60/40/30/10 | **Zima** | 365 dni |
| **Oblężenie** | 1.6 | 40/25/20/0 | Jesień | 365 dni |
| **Prototyp** (piaskownica) | 1.0 | 50/30/20/0 | Wiosna | bez limitu + przyciski debug (susza/najazd) |

`ScenarioApplier` seeduje grę przy wejściu na GameScene (cel dni, intensywność raidów, zasoby, pora startowa).

---

## 16. Zapis / wczytywanie (P6)

- **Slot per scenariusz:** `save_{scenarioId}.json` w `Application.persistentDataPath`. Nowa gra na innym
  scenariuszu **nie kasuje** zapisów pozostałych.
- **Autozapis o świcie** (poza raidem, gdy gra trwa) + **ręczny** (przycisk „Zapisz grę" w pauzie; zablokowany
  podczas raidu).
- **Menu:** „Wznów" (aktywne gdy jest zapis wybranego scenariusza) wczytuje stan; „Nowa gra" przy istniejącym
  zapisie pyta o **potwierdzenie nadpisania**.
- **Zakres zapisu:** zasoby, dzień (→ sezon), cel dni, budynki (typ+pozycja+pracownicy+HP+poziom Koszar),
  populacja+morale, cele, kadencja raidów. Jednostki najazdu **nietrwałe** (zapis tylko między raidami).
  Wczytanie wznawia o świcie zapisanego dnia.

---

## 17. Klawisze debug (tylko w grze; pełna lista: `docs/DEBUG-KEYS.md`)

| Klawisz | Akcja |
|---|---|
| **1 / 2 / 3** | spawn pod kursorem: Cywil / Wojownik / Wróg |
| **N** | przeskocz porę dnia (dzień ↔ noc; świt = +1 dzień) |
| **V** | wymuś ZWYCIĘSTWO |
| **K** | wymuś PRZEGRANĄ (HP Cytadeli → 0) |
| **O** | wymuś nowy CEL dynamiczny |
| **P** | wymuś losowe ZDARZENIE (pomija gdy slot zajęty) |
| **Z** | skok do dnia przed zimą (test zimy); potem **N×2** → zima o świcie |

---

## 18. Architektura / wzorce (dla Filipa)

- **Self-bootstrap PERSISTENT** + `SceneManager.sceneLoaded`: większość managerów/HUD-ów tworzy się sama
  (`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` + DontDestroyOnLoad), więc **nie wymagają wpinania w
  scenę**. WAŻNE: `AfterSceneLoad` odpala **raz** (w MainMenu) — dlatego wszystko re-arm'uje się na każdym
  `sceneLoaded` (inaczej znika po powrocie do menu / przy GameScene).
- **Brak ECS/DOTS** — klasyczny MonoBehaviour. Brak `.asmdef` (jedna domyślna assembly).
- **Singletony:** `ResourceManager`, `PopulationManager`, `GameEventSystem`, `DayNightCycle`, `GridManager`,
  `SeasonManager`, `WinConditionManager`, `RaidConfig`, `HealingManager`, `SettlerRegistry`, `ScenarioManager`.
- **Zdarzenia** (Strategy): `BaseGameEvent` + `GameEventSystem.StartEvent<T>()`; 1 aktywne naraz (raid/susza/
  zdarzenia P4 dzielą slot).
- **Kodowanie:** `HUDController.cs` jest Windows-1250 — **NIE edytować** (ryzyko mojibake). Nowe pliki = UTF-8
  (polskie znaki OK w stringach UI).
- **Unity 6 API:** używać `FindObjectsByType(FindObjectsSortMode.None)` / `FindFirstObjectByType`
  (stare `FindObjectsOfType`/`FindObjectOfType` są deprecated).

---

## 19. Stan implementacji

**Gotowe i na masterze (`25a7e11`):**
- P1 — czas/pory dnia, prędkość x1/x2/x4, pauza, warunek zwycięstwa (365 dni), ekran Victory.
- P2 — mapa 100×100 + dzicz + spawn wrogów z dziczy.
- P3 — pory roku, zimowa konsumpcja chleba → morale, pasywna odbudowa, Karczma, łańcuch piwa (Browar),
  przegrana przy morale 0.
- P4 — cele dynamiczne + zdarzenia losowe + baner powiadomień + pasek aktywnego zdarzenia.
- P5 — scenariusze (4) + menu główne.
- P6 — zapis/wczytywanie (slot per scenariusz, autozapis + ręczny, Wznów/Nowa gra).
- P7 — naprawa Cytadeli.
- Leczenie rannych (dom/szpital/bezdomny), naprawione warunki przegranej, menu po grze.
- **Filip:** sprite'y 8-kierunkowe + animacje chodzenia/ataku jednostek.

**Do strojenia (placeholdery):** efekty zdarzeń, nagrody/kary celów, tempa leczenia, intensywność raidów,
zimowa konsumpcja, częstotliwość celów/zdarzeń, pozycja labela piwa.

**Możliwe dalej:** balans, więcej treści (typy wrogów/budynki), **finalna grafika izometryczna** (osobny
milestone — tła/kafle/budynki), pełniejsze testy E2E.

---

## 20. Gdzie czego szukać (mapa plików)

| Obszar | Plik(i) |
|---|---|
| Czas/pory dnia | `Core/DayNightCycle.cs`, `UI/DayProgressHUD.cs` |
| Prędkość/pauza/zapis-button | `Core/GameSpeedController.cs` |
| Pory roku | `Core/SeasonManager.cs`, `UI/SurvivalHUD.cs` |
| Zima/odbudowa morale | `Core/SurvivalManager.cs` |
| Zasoby | `Core/ResourceManager.cs` |
| Produkcja/łańcuchy | `Production/ProductionBuilding.cs`, `Buildings/Editor/{Browar,Karczma,Piekarnia}Setup.cs` |
| Budynki/stawianie | `Buildings/BuildingSystem.cs`, `Buildings/Building.cs`, `Buildings/BuildingData.cs` |
| Populacja/osadnicy | `Core/PopulationManager.cs`, `Core/SettlerRegistry.cs`, `Buildings/WorkerSlots.cs` |
| Morale/Karczma | `UI/KarczmaPanel.cs` |
| Raidy | `Events/{RaidEvent,RaidConfig,RaidScheduler}.cs`, `Grid/WildernessTerrain.cs` |
| Cytadela HP/naprawa | `Combat/Health.cs`, `UI/CitadelHealthBar.cs`, `UI/CitadelRepair.cs` |
| Leczenie | `Core/HealingManager.cs`, `Buildings/HospitalBuilding.cs`, `UI/HealingDisplay.cs` |
| Cele | `Core/ObjectiveManager.cs`, `Core/Objective.cs`, `UI/ObjectiveHUD.cs` |
| Zdarzenia | `Events/GameEventSystem.cs`, `Events/BaseGameEvent.cs`, `Events/*Event.cs`, `Events/RandomEventScheduler.cs` |
| Powiadomienia | `UI/NotificationBanner.cs`, `UI/ActiveEventHUD.cs` |
| Zwycięstwo/przegrana | `Core/WinConditionManager.cs`, `UI/VictoryScreen.cs`, `UI/GameOverOverlay.cs` |
| Scenariusze/menu | `Scenarios/{ScenarioData,ScenarioCatalog,ScenarioManager,ScenarioApplier}.cs`, `UI/MainMenuUI.cs` |
| Zapis/wczytywanie | `Core/{SaveData,SaveSystem,SaveLoadManager}.cs` |
| Jednostki/sprite'y (Filip) | `Units/{Unit,EnemyAI,UnitSpawner,UnitVisualSet}.cs`, `Resources/UnitVisuals/*` |
| Debug | `Units/DebugWinLoseInput.cs`, `Units/DebugP4Input.cs`, `docs/DEBUG-KEYS.md` |
