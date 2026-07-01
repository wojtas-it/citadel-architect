# MILESTONE AUTORUN — tracker orkiestracji (Claude autonomous)

## ✅ POTWIERDZONE PRZEZ USERA (play-test 2026-05-30):
- Cały KOD 14 faz kompiluje się (0 błędów).
- Raid: wrogowie z krawędzi → Cytadela → atak → "Cytadela zniszczona" → koniec. Auto-deploy wojowników w trakcie.
- DZIAŁA: rekrutacja, budowanie (Cytadela/Dom/Koszary), dzień/noc + timer, "NAJAZD!" napis.
- DZIAŁA (pełny model osadników): morale spada (bezdomni nocą), noc→ludzie do domów, rano→wracają do pracy/Koszar, podczas raidu bronią, cywile wchodzą/znikają w budynkach (praca/rekrut/dom), pasek HP chowa się z nimi, Cytadela≠dom (start: bezdomni przy Cytadeli).

## 🔴 LIVE STATUS — FAZA TESTÓW W UNITY (aktualizowane na bieżąco — przeżywa compact)
**Gdzie jesteśmy (2026-05-30):** Cały kod 14 faz zmergowany na `master`. Unity KOMPILUJE SIĘ (0 błędów po fixie `FlagPlacement.IsValidCell`→bounds-check). User testuje w play-mode.

**Co DZIAŁA (potwierdzone przez usera w logach):** raid (przycisk → wrogowie z krawędzi → pathfinding do Cytadeli → atak, HP maleje → „Cytadela zniszczona!" → koniec); rekrutacja wojowników; budowanie (Cytadela/Koszary/Dom); dzień/noc (zmierzch/świt + licznik dni); EnemyAI atak Cytadeli; budżet raidu.

**ZGŁOSZONE PROBLEMY + status:**
1. **Cywile nie spawnują/nie widać** → FIX zrobiony (commit d25c58e): `SettlerRegistry` subskrybował w OnEnable zanim managery dostały Awake (init-order) → teraz subskrypcja+reconcile w `Start()`. User musi mieć `SettlerRegistry` GameObject w scenie. DO PRZETESTOWANIA po refresh.
2. **Wojownicy nie wychodzą z Koszar** → przyczyna: w logu user zrekrutował ich PO starcie raidu (deploy ruszył z count=0). FIX: auto-deploy przy rekrutacji w trakcie raidu — agent `feature/recruit-during-raid` (w toku). Rekrutacja PRZED raidem już działała.
3. **Populacja start 10 zamiast 5 / model Domów** → user model: Cytadela=10 (przywrócone), Domy dają **(N-2)*5** (pierwsze 2 Domy = 0, każdy kolejny +5, min 0). Agent `feature/house-population-model` (do odpalenia). NIE robić Cytadela=5.
4. **Spam TMP `☀/☾/✅` „character not found"** → FIX zrobiony (commit d25c58e): `DayNightDisplay` używa „Dzień/Noc" zamiast glifów. (Emoji w `Debug.Log` BuildingSystem — nieszkodliwe, tylko konsola. Emoji ✅ w GameLog/LogText — kosmetyczne, do ew. sprzątnięcia.)

**Auto-setup:** `Tools > Citadel > Setup Defense Loop` zmergowany (`DefenseLoopSetup.cs`) — 1 klik tworzy assety EnemyData + managery + UI. README: `docs/AUTOSETUP-README.md`.

**Dokumenty dla usera:** `docs/UNITY-GUIDE.md` (sekcje A-K setup+testy per faza), `docs/UNITY-SETUP-MASTER.md` (grupy 0-7 co dodać), `docs/AUTOSETUP-README.md`.

**Czeka:** changelog dla Filipa (pełny diff od Phase 1) — TYLKO po finalnym „wszystko OK" usera.

**ZMERGOWANE FIXY (2026-05-30 wieczór):** glify TMP (d25c58e), cywile init-order (d25c58e), auto-deploy w trakcie raidu (DeployOneFrom), Cytadela=10, Domy (N-2)*5 (SyncHousePopulation, c8c04c2), EnemyData assety Wilk/Łucznik/Miecznik dodane do repo. User ODPALIŁ auto-setup → assety+managery+UI w scenie (zadziałało).
**Agent w toku:** homeless-rehome-morale (respi przy Cytadeli + auto-rehome po postawieniu Domu + kara morale w nocy). UWAGA przy merge: poprawić wzór na `-(homeless/N)*5` (user) zamiast -2/osobę.
**RUNDA FIXÓW 2 (2026-05-30 noc):**
- timer dnia/nocy nie pokazywał → FIX (1c92f4c): DayNightDisplay przywrócone pole `countdownText` (rewrite je rozłączył) — USER MUSI podpiąć TMP w polu countdownText jeśli puste.
- raid pokazywał "SUSZA 167s (brak produkcji!)" → FIX (9c34f48): EventTimerDisplay rozróżnia Najazd("NAJAZD!")/Susza; nie hardkoduje SUSZA.
- cywile NIE wchodzą do budynków (stoją na 1 komórce / nie znikają przy rekrutacji wojownika / przy pracy) → agent `feature/settlers-enter-buildings` (w toku): model "wejdź=ukryj SpriteRenderer+InsideBuilding, NIE Destroy"; 3 flows (Dom/Koszary/produkcja); fix OnWorkerAssigned by Warrior też wysyłał+chował cywila.
- przy raidzie wyglądało jak 10 cywili + 5 wojowników bo zrekrutowani cywile nie zniknęli → ten sam agent (rekrut chowa cywila do Koszar).

**DO PRZETESTOWANIA po refresh:** timer dnia/nocy (podepnij countdownText), raid pokazuje "NAJAZD!", cywile wchodzą/znikają w budynkach (po merge enter-buildings).

**✅ NAPRAWIONE (a42b1e9 enter-buildings + Building.cs housing-fix):** cywile wchodzą/znikają w budynkach (praca/rekrut/dom); Cytadela NIE jest domem (HousingCapacity gated nazwą "Dom", Cytadela=0 miejsc). Po refresh: 10 cywili startuje BEZDOMNYCH przy Cytadeli → Dom→idą i znikają; przypisz/rekrutuj→podchodzą i znikają; noc→wszyscy do domów. DO PRZETESTOWANIA.

**(HISTORYCZNE) ROOT-CAUSE:** CYTADELA BYŁA TRAKTOWANA JAK DOM —
`Building.HousingCapacity => populationProvided`, Cytadela ma populationProvided=10 → HousingCapacity=10 →
wszystkie 10 cywili "zamieszkało" w Cytadeli (log: "spawn cywila dom=BuildingPrefab(Clone)" ×10).
SKUTKI: (1) nie idą do Domu gdy stawiasz (RehomeHomeless rusza tylko Home==null, a oni nie są bezdomni);
(2) w nocy wszyscy do 1 komórki Cytadeli (3,3) → spam "komórka zajęta, nadpisuję"; (3) brak wchodzenia/znikania.
**FIX DO ZROBIENIA (po merge enter-buildings, NIE teraz — agent trzyma Building.cs/SettlerRegistry):**
ROZDZIELIĆ housing od populationProvided. Dodać `BuildingData.housingCapacity` (Dom=5, Cytadela=0, reszta=0)
LUB `HousingCapacity` liczyć tylko dla buildingName=="Dom". Cytadela: 10 POPULACJI, 0 MIEJSC mieszkalnych.
Po tym: 10 cywili startuje jako BEZDOMNI przy Cytadeli → postawisz Dom → idą do niego (auto-rehome) i znikają.
+ recruit do Koszar wysyła+chowa cywila (OnWorkerAssigned pomija role==Warrior — naprawia agent enter-buildings).
+ pojemność budynku pokazywać po kliknięciu (panel "X/Y").
**FIX kompilacji (ddf5d04):** merge 3-way zdublował blok modelu Domów w BuildingSystem.cs (CS0102 x4) → usunięto duplikat. LEKCJA: po każdym merge dotykającym wspólnego pliku grepnąć duplikaty deklaracji (np. `grep -c "private int appliedHousePopulation"`).

**NOWE wymagania usera (2026-05-30, model osadników/domów):**
- Start: 10 ludzi z Cytadeli **respi się PRZY Cytadeli** (nie środek mapy) i stoi widoczne.
- Postawienie **Domu → bezdomni AUTOMATYCZNIE idą** do niego (auto-rehoming gdy pojawia się wolne mieszkanie; trigger: GridManager.OnGridChanged).
- Można stawiać inne budynki i **przypisywać osadników do pracy** (już działa).
- **Noc bez spania w domu (bezdomny) = spadek MORALE** — powód by budować Domy przed nocą. Kara morale per bezdomny o zmierzchu (PopulationManager.ChangeMorale).
- Model Domów (DOPRECYZOWANE): **POJEMNOŚĆ = 5 miejsc/Dom ZAWSZE** (ile ludzi Dom zmieści). **PRZYROST populacji = (N-2)*5** (ile NOWYCH przybywa; pierwsze 2 Domy = 0 nowych). To DWIE różne rzeczy: Cytadela=10 ludzi/0 miejsc → Dom1 (5 miejsc, +0 ludzi) mieści 5 startowych, Dom2 (10 miejsc, +0) mieści resztę, Dom3 (15 miejsc, +5 ludzi) itd.
- Kara morale (DOPRECYZOWANE przez usera): **total = -(bezdomni / N) * 5** za noc, gdzie N = obecna populacja. Czyli 1 bezdomny = -5/N; wszyscy bezdomni = -5 (znormalizowane do max 5). NIE „-2 za osobę". ⚠️ agent homeless-rehome-morale dostał stary wzór (-2/osobę) — POPRAWIĆ przy merge na `-(homeless/pop)*5`. Pojemność Domu: 5 (SerializeField).
- Auto-setup: `Tools>Citadel>Setup Defense Loop` JUŻ na master (DefenseLoopSetup.cs). User uruchamia PO fixach (cywile/wojownicy/populacja).
---

**Cel:** dokończyć cały milestone Defense Loop bez decyzji usera (wszystkie decyzje w `NN-CONTEXT.md`).
**Tryb:** agenci-worktree, artefakty GSD (RESEARCH/PLAN/SUMMARY/MANUAL-CHECKLIST), Claude integruje+mergeuje.
**Reguły:** agenci NIE ruszają `.unity`/STATE/ROADMAP/REQUIREMENTS; kod sekwencyjnie po łańcuchu (shared core files); planowanie równolegle (doc-only). Po każdym merge: dopisz sekcję do `docs/UNITY-GUIDE.md`.
**Started:** 2026-05-30

## Stan faz (kod w master)
- ✅ 1,2,3,4,4.1,10 — done (+ play-test usera)
- ✅ 5/05-01 raid-spine — kod w master (czeka na play-test usera, Sekcja A guide)
- 🔄 4.2 fundament — EXEC w toku (gate dla 05-02/6/11)
- ✅ 8 typy wrogów — PLAN gotowy + zmergowany
- ✅ 12 trening — PLAN gotowy + zmergowany

## Plany gotowe (zmergowane, czekają na exec)
- 8  (feature/phase-08-plan → merged) — 2 plany: 08-01 EnemyData+visuals, 08-02 mix+budget+autotrigger
- 12 (feature/phase-12-plan → merged)

## UWAGA exec (z planu 08 — realny kod 05-01 ≠ stary brief):
- EnemyAI to działający mózg (NIE stuby) — 08 DODAJE Configure/secondsPerCell setter/attackRange/isRanged, nie "wypełnia stuby".
- Miecznik 30/7 (CONTEXT/user) — REQUIREMENTS mówi 35/8 (stale). Exec: 30/7.
- DayNightCycle: brak OnNewDay (jest DayNumber + OnPhaseChanged flip-to-Day).
- RaidConfig: pole perDayHpBudget; dmgPerMinBudget=0 reserved → 08 dodaje dual-budget.

## Kolejka PLANOWANIA (doc-only, parallel)
- [x] 6  — cywile hide/defend  (plan ZMERGOWANY) — exec po 04.2+05-02
- [x] 7  — UI raidu + Game Over (plan ZMERGOWANY) — exec po 6; UWAGA: użyć IsActive<RaidEvent>() (NIE `ev is RaidEvent`); sprawdzić czy MainMenu scene istnieje (OQ-7)
- [x] 9  — ranged łucznicy      (plan ZMERGOWANY) — exec po 8; UWAGA: ranged = NOWY tick w EnemyAI (NIE Unit.CombatTick); Chebyshev (NIE manhattan); isRanged z Phase 8
- [x] 11 — residual routine     (plan ZMERGOWANY) — cienki: audit T0 + integracja; NIE-exec do 04.2+05-02+6
- [x] 13 — balans + integracja  (plan ZMERGOWANY) — exec ostatnie; B1 juz fixed (verify-only)

## UWAGA exec (z planu 13):
- Podklasy Civilian/Warrior/Enemy NADPISUJĄ staty w Awake() → BAL-01: uczynić inspector-tunable (usunąć/zwarunkować Awake-override).
- DayNightCycle: dodać public getter długości dnia (HealingManager.dayLengthSeconds duplikuje).
- B1 JUŻ naprawiony (center-anchor) — w 13 tylko weryfikacja (EC-1).
- RaidConfig to MonoBehaviour singleton (NIE SO); auto-raid timing = Phase 8 (08-02).

## >>> WSZYSTKIE PLANY ZMERGOWANE (6,7,8,9,11,12,13 + 04.2/05). Czekam na 4.2 exec completion → rusza łańcuch. <<<

## Kolejka EXEC (sekwencyjnie, po zależnościach)
### MERGE STRATEGY (zweryfikowane): `git merge --no-ff <feature-branch>` DZIAŁA czysto mimo dirty-scene
### w working-tree — bo branche agentów NIGDY nie dotykają `.unity`. Git mergeuje tylko committed .cs/docs,
### a niezapisane zmiany sceny usera zostają nietknięte. Po merge: grep "OK no scene".
### >>> KRYTYCZNE: MERGE DOPIERO PO NOTYFIKACJI UKOŃCZENIA AGENTA. <<<
### Pułapka (zdarzyła się w 4.2): agent commituje w trakcie; jak zmergujesz wcześnie, łapiesz niekompletny
### stan (np. fix commity 10/11 dodane PO merge). Po każdym merge: `git diff --stat master <branch> -- Assets/Scripts`
### MUSI być PUSTE. Jak nie — `git checkout <branch> -- <pliki>` finalne wersje + commit.
### Gdy downstream-faza ruszała z niekompletnego master a edytuje wspólny plik (np. WorkerSlots): nałóż TYLKO
### jej dodatek na kompletny plik, nie bierz całego pliku.

1. [x] 4.2 exec  DONE → merged na master (8cae93b, scena nietknięta). Frozen API: Unit.GoTo/ReturnHome/OnArrived, WorkerSlots.ActiveWorkers/ActivateOne/instantActivate=false, SettlerRegistry (OnPhaseChanged night/dawn). ProductionBuilding: night-pause + ActiveWorkers OK.
2. [x] 05-02 exec DONE → merged (6e3645a). Git 3-way czysto złożył 4.2+05-02 (master=nadzbiór; weryfikacja per-symbol OK). RallyCell seam w WarriorAI dla 05-03.
3. [x] 05-03 exec DONE → merged (afca816). Flaga rally: RallyController + FlagPlacement + WarriorAI rally branch + Flaga button. PHASE 5 KOMPLETNA.
4. [x] 8 exec DONE → merged (Phase 5 RaidEvent intact). HUMAN: stworzyć 3 EnemyData .asset (Wilk/Łucznik/Miecznik 30/7) + RaidConfig.mixSchedule + RaidScheduler. KOLOR: wszystkie CZERWONE, różne KSZTAŁTY (user D-03).
5. [x] 12 exec DONE → merged (2dd8a35). Trening: KoszaryTraining (pasek+noc-pauza+eskal.koszt {3,6}), WorkerSlots.level, Warrior.RecomputeStats(level), WarriorLabel L1-3. HUMAN: Trenuj button+pasek w panelu.
6. [x] 6 exec DONE → merged (6c0311c). CivilianRaidController + CivilianDefenderAI (bez flagi). HUMAN: drop CivilianRaidController GameObject. UWAGA: agent dorobił Civilian.HideFromRaid/EndHide (4.2 ich nie miało mimo planu).
7. [x] 9 exec DONE → merged. RangedAttack + EnemyAI ranged branch (Chebyshev, LineRenderer). Unit.CombatTick/RaidEvent nietknięte. HUMAN: archer EnemyData isRanged + shotLineMaterial.
8. [x] 7 exec DONE → merged. 5 komponentów UI (CitadelHealthBar/RaidCounter/RaidWarning/RaidLogReporter/GameOverPanel). HUDController nietknięty. MainMenu istnieje. HUMAN: dużo scene-authoring (panele UI).
9. [x] 11 exec DONE → merged (9c4cb71). Audit T0: night-wake już free (05-02); 2 guardy: raid pomija rutynę, raid-end-noc=sen. Civilian.EndHide/EndDefend IsNight branch.
10. [x] 13 exec DONE → merged (8c2eb15). Day-length SoT, B1 verified-by-code, compile-gate CLEAN (64 .cs, wszystkie .meta, 0 merge-markers, CitadelTarget kompletny). Master integration checklist S1-S6+EC.

## >>> MILESTONE CODE-COMPLETE (2026-05-30). Wszystkie 14 faz zmergowane na master. <<<
## Pozostała robota = TYLKO scena/asset/play-test usera (docs/UNITY-GUIDE.md sekcje A-K).

### Najważniejsze do-zrobienia przez usera (z raportów agentów):
- **EnemyData assety** (Wilk/Łucznik/Miecznik) NIE istnieją w repo — bez nich raid używa pojedynczego fallbacku. Stworzyć wg Sekcji E (kod SO gotowy).
- **Scena**: pełne wiring komponentów (Sekcje A-J) — to była zawsze część human/scene per CONTEXT.
- **Spec drift**: auto-raid (RaidScheduler) jest DAY-based (grace 3 dni), nie "60-120s" jak w starych REQUIREMENTS — celowe, do akceptacji.
- Pierwsza kompilacja w Unity = prawdziwy gate (agenci nie mieli dotnet) — ewentualne błędy wklej, poprawię.

## Known issues do domknięcia w 13
- B1: 2×2 budynek nachodzi połowicznie na Cytadelę (anchor footprint) — JUŻ naprawione (center-anchor); Phase 13 = verify EC-1.
- CitadelTarget.cs (Phase 5) — flagged przez agenta 06 jako możliwy stub do sprawdzenia kompilacji w Unity → Phase 13 compile gate.
- Civilian.HideFromRaid/EndHide dorobione w Phase 6 (nie w 4.2) — spójność OK, ale zweryfikować integrację ruchu 4.2↔6 w play-teście.

## Log integracji (merge commits)
- (dopisywane w miarę)
