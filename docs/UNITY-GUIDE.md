# Citadel Architect — Przewodnik Unity (setup + testy)

> **Żywy dokument.** Claude dopisuje sekcje w miarę jak fazy lądują w `master`.
> Rób sekcje **po kolei**. Każda ma: ⚙️ SETUP (co kliknąć w Unity) + 🧪 TESTY (co sprawdzić).
> Status na górze mówi, które sekcje są już gotowe do zrobienia, a które czekają na merge.

**Ostatnia aktualizacja:** 2026-05-30

---

## 📊 Status faz (kod w `master`)

| Faza | Kod | Twoja robota w Unity | Status |
|------|-----|----------------------|--------|
| 1 Jednostki | ✅ | — | gotowe + przetestowane |
| 2 Pathfinding | ✅ | — | gotowe + przetestowane |
| 3 Walka + HP Cytadeli | ✅ | — | gotowe + przetestowane |
| 4 Osadnicy + Koszary | ✅ | ✅ zrobione | gotowe (B1 deferred) |
| 4.1 Leczenie + Szpital | ✅ | ✅ zrobione | gotowe |
| 10 Dzień/Noc | ✅ | ✅ zrobione | gotowe |
| **5 (05-01) Raid-spine** | ✅ **w master** | ⬇️ **SEKCJA A** | gotowe do testu |
| **4.2 Fizyczni osadnicy** | ✅ **w master** | ⬇️ **SEKCJA B** | gotowe do testu |
| **5 (05-02) Wojownicy bronią** | ✅ **w master** | ⬇️ **SEKCJA C** | gotowe do testu |
| **5 (05-03) Flaga rally** | ✅ **w master** | ⬇️ **SEKCJA D** | gotowe do testu |
| **8 Typy wrogów + auto-raid** | ✅ **w master** | ⬇️ **SEKCJA E** (wymaga assetów!) | gotowe do setupu |
| **12 Trening** | ✅ **w master** | ⬇️ **SEKCJA F** | gotowe do setupu |
| **6 Cywile hide/defend** | ✅ **w master** | ⬇️ **SEKCJA G** | gotowe do testu |
| **9 Ranged łucznicy** | ✅ **w master** | ⬇️ **SEKCJA H** | gotowe do testu |
| **7 UI raidu + Game Over** | ✅ **w master** | ⬇️ **SEKCJA I** (UI-heavy setup) | gotowe do setupu |
| **11 Routine (residual)** | ✅ **w master** | ⬇️ **SEKCJA J** | gotowe do testu |
| **13 Balans + integracja** | ✅ **w master** | ⬇️ **SEKCJA K** (finał) | gotowe do testu |

> 🎉 **MILESTONE CODE-COMPLETE** — wszystkie 14 faz w `master`. Pozostała robota to Twój setup w scenie + play-test (sekcje A-K). Audyt: 64 skrypty, wszystkie `.meta`, zero merge-konfliktów.
| 6 Cywile hide/defend | ⏳ | sekcja | czeka |
| 8 Typy wrogów + auto-raid | 🔄 planowanie | sekcja | czeka |
| 12 Trening | 🔄 planowanie | sekcja | czeka |
| 7 UI raidu + Game Over | ⏳ | sekcja | czeka |
| 9 Ranged | ⏳ | sekcja | czeka |
| 11 Routine (residual) | ⏳ | sekcja | czeka |
| 13 Balans + integracja | ⏳ | sekcja | czeka |

> **Legenda:** ✅ zrobione · 🔄 w toku (agent) · ⏳ czeka na poprzednie · ⬇️ instrukcja niżej

---

## 🔑 Zasady ogólne (przypomnienie)

- **Po każdym `git pull`/zmianie kodu** → wróć do Unity, poczekaj aż się przekompiluje, **zerknij na Console** (czerwone błędy → wklej mi).
- **Lewy klik** w budynek = zaznacz (panel). **Lewy klik** w pusty = odznacz. Wybór z menu = tryb stawiania. **Prawy klik** = anuluj stawianie / usuń budynek.
- **Hot-keys debug:** `1` = Cywil, `2` = Wojownik, `3` = Wróg (spawn pod myszą). `N` = przeskocz porę dnia.
- **Skracaj czasy** do testów: `DayNightCycle.dayDuration/nightDuration` ~10s; `HealingManager.dayLengthSeconds` ~10s.
- Budynki produkcyjne **nie produkują same** — trzeba ręcznie przypisać pracowników (klik budynek → panel → `+`).

---

# SEKCJA A — Phase 5 (05-01): Raid-spine 🔴 DO ZROBIENIA TERAZ

**Co to daje:** prawdziwy najazd — klik „Wywołaj najazd" → wrogowie spawnują z krawędzi, idą pathfindingiem do Cytadeli i ją atakują (HP Cytadeli maleje); po drodze polują na pobliskich obrońców. Raid kończy się gdy wszyscy wrogowie zginą. *(Wojownicy z Koszar wychodzący bronić = dopiero 05-02; tu obrońców testujesz debug-spawnem.)*

### ⚙️ SETUP
1. Otwórz `Assets/Scenes/GameScene.unity`, poczekaj na kompilację, sprawdź Console (0 błędów).
2. Znajdź na scenie GameObject z komponentami debug (ten, gdzie wcześniej dodałeś `RaidButtonHandler` + `DebugSpawnInput`).
3. Dodaj komponent **`RaidConfig`** na dowolny stały GameObject (np. ten z managerami albo nowy „RaidConfig"). Zostaw domyślne wartości (to knoby budżetu/ostrzeżenia — balans później).
4. Upewnij się, że przycisk **„Wywołaj najazd"** istnieje (z Phase 1 `RaidButtonHandler`) — teraz odpala prawdziwy `RaidEvent` zamiast starego testu pathfindingu.
5. Zapisz scenę (Ctrl+S).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| A1 | Postaw **Cytadelę**, wejdź w Play, kliknij **„Wywołaj najazd"** | Po krótkim ostrzeżeniu wrogowie (czerwone kwadraty) spawnują się z JEDNEJ losowej krawędzi |
| A2 | Obserwuj wrogów | Idą pathfindingiem do Cytadeli, omijają budynki |
| A3 | Klik Cytadelę, patrz `Health` w Inspectorze | Gdy wróg dojdzie i jest obok — **HP Cytadeli maleje** |
| A4 | Hot-key `2` (Wojownik) postaw na drodze wrogów | Wrogowie **przerywają marsz** i atakują pobliskiego wojownika (priorytet w ~3 komórkach), po jego śmierci **wracają** do Cytadeli |
| A5 | Zabij wszystkich wrogów (debug-spawn wojowników obok) | Raid się **kończy** (log „Najazd…"/OnEnd), można odpalić kolejny |
| A6 | Naciśnij `N` kilka razy (kolejne dni), potem „Wywołaj najazd" | Budżet rośnie z numerem dnia → **więcej/mocniejszych** wrogów |
| A7 | Podczas raidu kliknij „Wywołaj suszę" (i odwrotnie) | **Zablokowane** — log „Zdarzenie już aktywne!" (EVT-06) |
| A8 | Odpal samą Suszę | Nadal działa 120s (regresja Phase 1 OK) |
| A9 | (opcjonalnie) doprowadź HP Cytadeli do 0 | Log „Cytadela zniszczona!" (ekran Game Over to Phase 7 — jeszcze go nie ma) |

> ⚠️ W 05-01 wojownicy z Koszar **jeszcze nie wychodzą sami** — to 05-02. Tu obrońców do testu A4 stawiasz hot-keyem `2`.

---

# SEKCJA B — Phase 4.2: Fizyczni osadnicy 🟢 DO ZROBIENIA

**Co to daje:** pracownicy/cywile to teraz **widoczne ludziki** chodzące dom↔praca: przy przypisaniu wychodzą z domu i fizycznie idą do budynku (produkcja rusza **po dojściu**, nie od razu); nocą wracają do domów (produkcja stoi), rano wracają do pracy; jednostki nie nakładają się 1:1 (sub-cell offset). Fundament pod wojowników (05-02) i cywili (Phase 6). *(wchłania większość Phase 11)*

### ⚙️ SETUP
1. Odśwież Unity (kompilacja, Console 0 błędów).
2. Pusty GameObject **`SettlerRegistry`** → Add Component **`SettlerRegistry`**. Pola: `Settlers Per Frame` = 5 (default), **`Homeless Fallback Cell`** = np. `(25, 25)` (gdzie stają bezdomni osadnicy — ustaw centralnie/widocznie).
3. Postaw **1-2 Domy** (każdy daje miejsca = `populationProvided`, Dom=5). Osadnicy ponad pojemność domów → „Homeless" stoją w fallback cell (to OK, nie bug).
4. *(opcjonalnie)* prędkość chodzenia = `Unit.secondsPerCell`; sub-cell jitter jest automatyczny.

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| B-1 | Przypisz pracownika (klik budynek → `+`) | Szary ludzik **fizycznie idzie** z domu do budynku; produkcja rusza **po dojściu** (nie od razu) |
| B-2 | Odepnij (`−`) | Ludzik **wraca** w stronę domu; slot dezaktywuje się od razu |
| B-3 | Tempo produkcji | 1 pracownik = baza; 2 = ~2× (liczą się tylko ci, co **doszli**) |
| B-4 | Zmierzch (poczekaj na noc / `N`) | Wszyscy osadnicy **idą do domów**; produkcja staje |
| B-5 | Świt | Osadnicy **wracają do pracy**; produkcja wznawia |
| B-6 | Dużo jednostek w jednym miejscu | **Nie nakładają się** idealnie — lekki offset sub-cell |
| B-7 | Regresja Phase 4 | Przypisz/odepnij dalej poprawnie aktualizuje liczniki ról; brak desyncu |

> 💡 `instantActivate=false` (nowy default): produkcja czeka aż pracownik dojdzie. Jak ludzik nie może dojść (otoczony) → zatrzymuje się łagodnie (fallback Phase 2). Leczenie (4.1) bez zmian.
> ⚠️ Sekcja A (raid-spine) i B (osadnicy) możesz testować niezależnie. Kolejne sekcje (wojownicy w raidzie, flaga, typy wrogów…) dopiszę gdy kod wyląduje.

---

# SEKCJA C — Phase 5 (05-02): Wojownicy bronią 🟢 DO ZROBIENIA

**Co to daje:** podczas raidu wojownicy przypisani do Koszar **wychodzą fizycznie** bronić, walczą z wrogami / trzymają pierścień wokół Cytadeli, a po raidzie **wracają do Koszar i znikają**. Śmierć wojownika poprawnie spada z licznika Koszar + rośnie „Ranni" (bez podwójnego liczenia). *(Kierowanie flagą = Sekcja D, wkrótce.)*

### ⚙️ SETUP
- Brak nowego setupu — używa Koszar (Sekcja Phase 4) + RaidConfig (Sekcja A) + SettlerRegistry (Sekcja B). Tylko **odśwież Unity** (nowy `WarriorAI.cs`; Console 0 błędów).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| C-1 | Zrekrutuj 2-3 wojowników, kliknij „Wywołaj najazd" | Wojownicy (niebieskie) **pojawiają się obok Koszar**; licznik „Wojownicy: N" bez zmian |
| C-2 | Obserwuj | Idą do najbliższego wroga, walczą melee; bez wrogów w pobliżu → ustawiają się wokół Cytadeli |
| C-3 | Pokonaj wszystkich wrogów | Wojownicy **wracają do Koszar i znikają**; licznik niezmieniony (jeśli nikt nie zginął) |
| C-4 | Doprowadź do śmierci wojownika | „Wojownicy: N" spada o poległych; „Ranni: K" rośnie o tyle samo; `usedPopulation` spada — **bez podwójnego liczenia** |
| C-5 | Po wyleczeniu (Phase 4.1) | Polegli wracają do puli, można ich znów rekrutować |
| C-6 | Sub-cell | Wojownicy/wrogowie nie nakładają się 1:1 |

> ⚠️ Wymaga: Koszary z wojownikami + Cytadela + raid. To pełny test pętli obrony (bez flagi — ta w Sekcji D).

# SEKCJA D — Phase 5 (05-03): Flaga rally 🟢 DO ZROBIENIA

**Co to daje:** kierowanie wojownikami w boju — klik Koszary → przycisk **Flaga** → stawiasz flagę na mapie → wojownicy **tej** Koszary maszerują tam; napotkany wróg po drodze = walka, potem powrót do flagi; prawy klik na fladze = odwołanie (powrót do domyślnej obrony). Wiele Koszar = wiele niezależnych drużyn.

### ⚙️ SETUP
1. Odśwież Unity (nowe `RallyController.cs`, `FlagPlacement.cs`; Console 0 błędów).
2. Dodaj komponent **`FlagPlacement`** na dowolny stały GameObject (singleton; np. nowy „RallySystem"). Opcjonalnie przypisz `flagSprite` (inaczej magenta placeholder).
3. W panelu Koszar (z Sekcji Phase 4): zduplikuj przycisk **„Rekrutuj"**, zmień napis na **„Flaga"**, przypisz do nowego pola **`BuildingPanelController.flagButton`** (onClick wiąże się w kodzie — nie ustawiaj ręcznie).
4. *(`RallyController` dodaje się sam do Koszar w runtime — bez ręcznego attach.)*

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| D-1 | Raid + ≥2 wojowników, klik Koszary → „Flaga" → klik komórkę | Flaga się stawia; wojownicy tej Koszary **maszerują do flagi** |
| D-2 | Postaw flagę za wrogami | Wojownik po drodze **bije wroga** (w promieniu 6), potem **wraca do marszu** na flagę |
| D-3 | Postaw drugą flagę dla tej Koszary | Wojownicy **przekierowują** na nową |
| D-4 | Prawy klik na fladze (lub Koszarach) | Flaga znika, wojownicy wracają do **domyślnej obrony** (najbliższy wróg / Cytadela) |
| D-5 | Prawy klik na **budynku** (nie fladze) | Budynek dalej **się usuwa** (arbitraż nie zepsuł rozbiórki) |
| D-6 | 2 Koszary, 2 flagi | Każda drużyna słucha **swojej** flagi |
| D-7 | Koniec raidu | Wszystkie flagi **znikają** |

> 🎉 To domyka **całą Phase 5** — pełna pętla: raid → wrogowie do Cytadeli → wojownicy bronią → flaga steruje → koniec. Sekcje A+B+C+D razem to grywalny core obrony.

# SEKCJA E — Phase 8: Typy wrogów + auto-raid 🟡 WYMAGA SETUPU (assety)

**Co to daje:** 3 typy wrogów (Wilk szybki / Łucznik / Miecznik-tank) z osobnymi statami z `EnemyData` SO; raid spawnuje **losowy mix** wg wag rosnących z dniami; **budżet** raidu (suma HP / dmg-na-minutę) rośnie z numerem dnia; **auto-raid** po kilku dniach grace. *(Strzał łucznika z dystansu = Sekcja G/Phase 9.)*

### ⚙️ SETUP — to MUSISZ zrobić, inaczej raid użyje fallbacku
1. Odśwież Unity (nowe `EnemyData.cs`, `EnemyLabel.cs`, `RaidScheduler.cs`; Console 0 błędów).
2. **Stwórz 3 assety** EnemyData: Project → PPM → Create → **Citadel → Enemy Data**. Wartości:

| Pole | Wilk | Łucznik | Miecznik (tank) |
|------|------|---------|------|
| enemyName | Wilk | Łucznik | Miecznik |
| maxHP | 15 | 20 | **30** |
| damage | 3 | 5 | **7** |
| secondsPerCell | 0.4 | 0.6 | 0.8 |
| attackInterval | 1 | 2 | 1.5 |
| attackRange | 1 | 4 | 1 |
| isRanged | ☐ | ☑ | ☐ |
| **color** | **czerwony** | **czerwony** | **czerwony** (wszystkie czerwone — D-03) |
| shape | (inny kształt) | (inny kształt) | (inny kształt) |
| label | wilk | łucznik | tank |

3. Na obiekcie z **`RaidConfig`** (z Sekcji A): wypełnij **`mixSchedule`** (wagi typów per raid# — np. raid 1: dużo wilków; późniejsze: + łucznicy/tanki), ustaw **`fallbackType`** (np. Wilk) + pola budżetu (domyślne OK).
4. Dodaj GameObject z komponentem **`RaidScheduler`** (auto-raid; grace ~3 dni).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| E-1 | „Wywołaj najazd" | Spawnują się **czerwone wrogowie różnych kształtów** + napis nad każdym (wilk/łucznik/tank) |
| E-2 | Obserwuj | Wilk wyraźnie **szybszy**, tank **wolniejszy + więcej HP** |
| E-3 | `N` kilka dni → raid | Budżet rośnie → **więcej/cięższych** wrogów |
| E-4 | Poczekaj od startu (~dzień 4, skróć dni) | **Auto-raid** startuje sam; manualny przycisk dalej działa |
| E-5 | Raid podczas Suszy | Odroczony (EVT-06) |

> ⚠️ Bez stworzenia assetów + wpisania `mixSchedule` raid użyje pojedynczego fallbacku (HP=20) — zadziała, ale bez dywersyfikacji. Łucznik na razie biega w melee (strzelanie = Sekcja G/Phase 9).

# SEKCJA F — Phase 12: Trening wojowników 🟡 WYMAGA SETUPU (panel UI)

**Co to daje:** klik Koszary → **Trenuj** → płacisz chleb → **pasek postępu** (~10s, pauzuje nocą) → poziom Koszar +1 (max 3). Wojownicy tych Koszar mają wyższe HP/dmg (L1→50/10, L2→60/12, L3→75/15) + label L1/L2/L3. Koszt **rośnie** (3 → 6 chleba). Poziom = cecha Koszar (świeżo zrekrutowani/wyleczeni dostają aktualny).

### ⚙️ SETUP (w panelu Koszar z Sekcji Phase 4)
1. Odśwież Unity (nowe `KoszaryTraining.cs`, `WarriorLabel.cs`; Console 0 błędów).
2. W panelu Koszar dodaj: przycisk **„Trenuj"** (obok Rekrutuj/Flaga) → pole `trainButton`; **Image (Type=Filled)** pasek postępu → `trainingProgressBar`; **TMP** koszt/poziom → `trainingInfoText`. (onClick wiąże się w kodzie.)
3. *(Label L1-3)* — dodaj `WarriorLabel` na prefab wojownika, lub zostaw (opcjonalne dla testu).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| F-1 | Wybierz Koszary | panel pokazuje „Trenuj" + „Koszt: 3 chleba" |
| F-2 | Miej ≥3 chleba, klik Trenuj | chleb −3, **pasek wypełnia się ~10s** |
| F-3 | W trakcie naciśnij `N` (noc) | pasek **staje**; świt → wznawia od zapisanego % |
| F-4 | Po ukończeniu | „Poziom 2", wojownicy mają wyższe HP/dmg, label L2 |
| F-5 | 2. trening | koszt **6 chleba** (eskalacja) |
| F-6 | Poziom 3 | przycisk **disabled** („Maks. poziom") |
| F-7 | Brak chleba | disabled / log „Brak chleba na trening" |
| F-8 | Raid po treningu | wojownicy deployują **silniejsi** (poziom z Koszar) |

# SEKCJA G — Phase 6: Cywile hide/defend 🟢 DO ZROBIENIA

**Co to daje:** podczas raidu cywile reagują — gdy żyje ≥1 wojownik **chowają się** (idą do domów, produkcja stoi); gdy **brak wojowników** (lub ostatni padnie) **wychodzą bronić** (słabsi: 20HP/3dmg, bez flagi). Po raidzie wracają do pracy; polegli → „Ranni" (leczenie z Phase 4.1).

### ⚙️ SETUP
1. Odśwież Unity (nowe `CivilianRaidController.cs`, `CivilianDefenderAI.cs`; Console 0 błędów).
2. Dodaj pusty GameObject **`CivilianRaidController`** → Add Component `CivilianRaidController` (singleton; bez dodatkowego wiringu).

### 🧪 TESTY (potrzebne: Dom z cywilami, budynek produkcyjny, ewentualnie Koszary)
| # | Scenariusz | Oczekiwane |
|---|-----------|------------|
| G-1 (A) | **≥1 wojownik** w Koszarach + raid | Cywile **idą do domów** (chowają się); produkcja **staje** na czas raidu |
| G-2 (B) | **0 wojowników** (brak Koszar/rekrutacji) + raid | Cywile **wychodzą walczyć** (słabsi, bez flagi) z najbliższym wrogiem |
| G-3 (C) | Raid z wojownikami → **ostatni wojownik ginie** | Cywile w tym momencie **wychodzą bronić** |
| G-4 | Koniec raidu | Cywile-obrońcy **wracają do pracy**; produkcja wznawia |
| G-5 | Cywil-obrońca ginie | „Ranni" rośnie; po wyleczeniu (Phase 4.1) wraca do puli |

> ⚠️ Wymaga `CivilianRaidController` w scenie. Sekcje A-G razem = pełna pętla osady pod presją (ekonomia + dzień/noc + raid + wojownicy + flaga + cywile).

# SEKCJA H — Phase 9: Ranged łucznicy 🟢 DO ZROBIENIA

**Co to daje:** wrogowie-łucznicy (typ z Phase 8, `isRanged`) **strzelają z dystansu** zamiast wchodzić w zwarcie — podchodzą na ~4 komórki, zatrzymują się i strzelają (instant hit + **linia LineRenderer ~0.3s**); cel = najbliższy obrońca w zasięgu, inaczej Cytadela. Miecznik/wilk dalej szarżują w melee.

### ⚙️ SETUP
1. Odśwież Unity (nowy `RangedAttack.cs`; Console 0 błędów).
2. **Wymaga assetu Łucznika z Sekcji E** (`isRanged=true`, `attackRange≈4`, `attackInterval≈2`) w `RaidConfig.mixSchedule` (żeby raid go losował).
3. *(opcjonalnie)* przypisz `shotLineMaterial` na EnemyAI/RangedAttack (inaczej fallback `Sprites/Default`); opcjonalny `impactPrefab` (particle trafienia).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| H-1 | Raid z łucznikami (typ z Sekcji E) | Łucznik **podchodzi na ~4 komórki i zatrzymuje się** (nie wchodzi w zwarcie) |
| H-2 | Łucznik strzela | **Linia ~0.3s** między łucznikiem a celem; HP celu (obrońca/Cytadela) maleje |
| H-3 | Brak obrońcy w zasięgu | Łucznik strzela w **Cytadelę** (gdy w zasięgu) |
| H-4 | Miecznik/wilk obok | Dalej **szarżują w melee** (kontrast — bez zmian) |
| H-5 | Cel ginie | Łucznik **przecelowuje** na następny (brak błędu) |

> ⚠️ Linia różowa = brak materiału → przypisz `shotLineMaterial` lub zostaw fallback. Ranged ma tylko wróg (gracz nie — to v2).

# SEKCJA I — Phase 7: UI raidu + Game Over 🟡 WYMAGA SETUPU (UI-heavy)

**Co to daje:** pełen UX raidu — pasek HP nad Cytadelą, liczniki Wrogowie/Obrońcy, ostrzeżenie „NADCIĄGA NAJAZD! Xs", wpisy w GameLog, oraz ekran **Game Over** (Restart / Powrót do menu) przy HP Cytadeli = 0. Wszystko jako **osobne komponenty** (HUDController nietknięty).

### ⚙️ SETUP (5 komponentów — podpinasz w scenie; pełne kroki: `07-MANUAL-CHECKLIST.md`)
1. Odśwież Unity (5 nowych `.cs`; Console 0 błędów).
2. **CitadelHealthBar** → na GameObject Cytadeli (Health auto-find, offset ~(0,1.5,0)).
3. **RaidCounterDisplay** → TMP w HUD „Wrogowie: N | Obrońcy: M" + pole `root`.
4. **RaidWarningDisplay** → duży wyśrodkowany TMP + `root` (countdown).
5. **RaidLogReporter** → dowolny manager GO; pole `citadelHealth`.
6. **GameOverPanel** → fullscreen Canvas (ciemne tło + tekst + 2 przyciski „Restart scenariusza"/„Powrót do menu"); podepnij `panelRoot`, `sceneLoader`, onClick → `OnClickRestart`/`OnClickMenu`. `menuSceneName="MainMenu"` (już w Build Settings).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| I-1 | Raid start | Wyśrodkowane „NADCIĄGA NAJAZD! Xs" odlicza → znika przy spawnie |
| I-2 | Podczas raidu | Liczniki Wrogowie/Obrońcy live; znikają po raidzie |
| I-3 | Cytadela bita | Pasek HP nad Cytadelą maleje |
| I-4 | GameLog | „Najazd rozpoczęty!", „Cytadela zagrożona!" (<50%), „Najazd odparty!" |
| I-5 | HP Cytadeli = 0 | **Game Over** panel, gra zamrożona; Restart przeładowuje, Menu → MainMenu |
| I-6 | regresja | HUDController (zasoby/pop/morale) działa jak wcześniej |

# SEKCJA J — Phase 11: Rutyna nocna (residual) 🟢 DO ZROBIENIA

**Co to daje:** domknięcie integracji noc↔raid. Raid **wygrywa** z rutyną dnia/nocy: wojownicy wychodzą bronić nawet w nocy, cywile NIE idą do pracy o świcie w trakcie raidu, a gdy raid kończy się **w nocy** — wszyscy idą **spać** (nie do pracy). *(Większość rutyny dom↔praca była już w Sekcji B/4.2 — to tylko cienkie sklejenie.)*

### ⚙️ SETUP
- Brak nowego — używa istniejących systemów (DayNightCycle, SettlerRegistry, RaidEvent, CivilianRaidController). Tylko **odśwież Unity** (Console 0 błędów).

### 🧪 TESTY
| # | Co zrobić | Oczekiwane |
|---|-----------|------------|
| J-1 | Raid **w nocy** (z wojownikami) | Wojownicy wychodzą/bronią (nie śpią); cywile zostają w domach |
| J-2 | Świt **w trakcie** raidu | Cywile **NIE** idą do pracy; produkcja dalej stoi; wojownicy bronią |
| J-3 | Raid kończy się **w nocy** | Wszyscy idą **spać** (cywile do domów, wojownicy do Koszar) — nie do pracy |
| J-4 | Raid kończy się **w dzień** | Cywile **wracają do pracy**; produkcja wznawia |
| J-5 | Raid w nocy, **0 wojowników** | Cywile wychodzą bronić mimo nocy |

# SEKCJA K — Phase 13: Balans + Integracja 🟢 FINAŁ

**Co to daje:** wszystkie staty są tunable (SerializeField / EnemyData / poziomy), day-length ma jedno źródło prawdy, B1 (placement 2×2) naprawione. Tu robisz **wielki test integracyjny** całej gry naraz + stroisz liczby.

### ⚙️ SETUP
- Nic nowego — to faza testowa. Wymaga, żeby wcześniejsze sekcje (zwłaszcza **E** — assety EnemyData) były zrobione.

### 🧪 SCENARIUSZE INTEGRACYJNE (pełne kroki: `13-MANUAL-CHECKLIST.md`)
| # | Scenariusz | Sprawdzasz |
|---|-----------|-----------|
| S1 | Raid w dzień, 3 wojowników L1, mieszani wrogowie | pełna pętla działa, FPS≥30 |
| S2 | Raid w nocy | wojownicy budzą się/bronią, cywile śpią w domach |
| S3 | Raid bez wojowników | cywile bronią (słabsi) |
| S4 | Raid z wojownikami L3 | widoczna różnica vs S1 (trening działa) |
| S5 | Auto-raid (grace ~3 dni) | sam startuje + eskaluje budżetem |
| S6 | Raid podczas Suszy | zablokowany (EVT-06) |
| EC-1 | 2×2 budynek na Cytadelę | czerwony ghost + odrzucone (B1) |
| EC-3 | 30+ jednostek | FPS≥30 |
| EC-4 | Wiele assign/raid/leczenie | liczniki == fizyczne jednostki (brak desyncu) |

### Strojenie (knoby — tabela w `13-MANUAL-CHECKLIST.md`)
EnemyData (per typ), Warrior `baseMaxHP/baseDamage`+`levelMultiplier`, Civilian HP/dmg, DayNightCycle dur., RaidConfig budżet/mix, RaidScheduler grace/interval, HealingManager rates, KoszaryTraining `trainDuration`/`trainCostPerLevel`. Wszystko bez recompile.

---

# ✅ MILESTONE „Defense Loop" — KOMPLETNY (kod)

**Wszystkie 14 faz zmergowane na `master`.** Kolejność robienia w Unity (każda sekcja = setup + testy powyżej):
**A** raid-spine → **B** osadnicy → **C** wojownicy → **D** flaga → **E** typy wrogów *(assety!)* → **F** trening → **G** cywile → **H** ranged → **I** UI+GameOver → **J** rutyna nocna → **K** balans/integracja.

**Najpierw zrób (blokujące):** ⚠️ **kompilacja** (odśwież Unity, wklej mi błędy jeśli są — agenci nie mieli dotnet) → potem **Sekcja E assety EnemyData** (bez nich raid = pojedynczy fallback) → reszta wiring scen.

**Nieoczywiste decyzje (do akceptacji):** auto-raid jest **dniowy** (grace 3 dni), nie „60-120s"; Miecznik **30/7** (nie 35/8); flaga rally + fizyczni osadnicy + Szpital to rozszerzenia ponad pierwotny plan (Twoja wizja).

---

## 🗺️ Co dalej (kolejność lądowania) — ✅ WSZYSTKO ZMERGOWANE

1. **Teraz:** Sekcja A (raid-spine) — możesz testować.
2. **Wkrótce:** 4.2 fundament (Sekcja B) → potem 05-02 (wojownicy wychodzą + flaga rally), 05-03.
3. **Równolegle planowane:** 8 (typy wrogów + auto-raid), 12 (trening).
4. **Potem:** 6 (cywile), 7 (UI raidu + Game Over), 9 (ranged), 11 (residual), 13 (balans).

Każda sekcja dostanie tu swoje ⚙️ SETUP + 🧪 TESTY zanim ją odpalę do testów. Jak coś nie gra — wklej Console/opis, poprawiam.
