# Phase 11 — RESEARCH: Daily Workforce Routine (RESIDUAL / zwinięta)

> Status: RESEARCH (planning only). Wejście: `11-CONTEXT.md` (D-01..D-03).
> Zakres: TYLKO planowanie. Żaden kod gry (`Assets/**`) nie jest modyfikowany w tej fazie planistycznej.
> Grounded na: `04.2-*` (fundament ruch/noc), `05-02` (warrior deploy/return), `06-CONTEXT` (cywile hide/defend), `REQUIREMENTS.md` (WORKFLOW-01..05), oraz na realnym kodzie w worktree (`DayNightCycle.cs`, `RaidEvent.cs` z 05-01, `Unit.cs`/`Civilian.cs` baseline).

---

## 0. TL;DR — co Phase 11 NAPRAWDĘ dodaje

Phase 11 to **cienki domyk integracji noc↔raid**. Po 04.2 + Phase 5 (05-02) + Phase 6 zostaje **jeden** realny brak funkcjonalny:

> **WORKFLOW-05 wyjątek:** gdy **raid startuje (lub trwa) w nocy**, wojownicy **muszą zignorować stan „śpij/AtHome"** i wyjść bronić (deploy jak 05-02); cywile **zostają w domach** (są już tam — to ich nocny stan; pokrywa się z hide z Phase 6); po zakończeniu raidu, **jeśli nadal noc**, wszyscy wracają spać.

Plus **rekoncyliacja priorytetu stanów jednostki** (sleep vs hide vs defend vs rally) w jeden spójny, jednoznaczny porządek — żeby noc i raid nie „walczyły" o sterowanie tą samą jednostką (np. dawn-routine nie wyciągał uśpionego wojownika do pracy w trakcie nocnego raidu, a koniec raidu nie zostawiał jednostek na grid'zie w nocy).

**Werdykt zakresu (D-03):** Phase 11 to **mały plan kodowy + integracja**, NIE czysty test. Powód: kluczowy hak „raid budzi śpiących wojowników" **nie jest własnością żadnej z faz 04.2/05/06** — każda z nich świadomie deleguje go gdzie indziej (patrz §3 macierz delegacji). Bez Phase 11 ten hak jest sierotą. Reszta (WORKFLOW-01..04, hide cywili, deploy/return) jest pokryta i Phase 11 ją tylko **weryfikuje**, nie reimplementuje.

**KRYTYCZNA ZALEŻNOŚĆ:** Na branchu `worktree-agent-…` (i master) **04.2, 05-02, 05-03, Phase 6 są ZAPLANOWANE, ale jeszcze NIE wykonane** (zweryfikowane: `Unit.cs`/`Civilian.cs` to wciąż baseline Phase 1-3 bez `GoTo/ReturnHome/OnArrived/State`; tylko 05-01 zmergowane). **Phase 11 NIE może być wykonana, dopóki 04.2 + 05-02 + 06 nie wylądują.** To twarda zależność wykonawcza (nie planistyczna) — patrz §7.

---

## 1. Stan kodu — co JEST naprawdę (zweryfikowane)

| Plik | Stan na tym branchu | Znaczenie dla Phase 11 |
|---|---|---|
| `Core/DayNightCycle.cs` | ✅ Istnieje (Phase 10). `enum Phase{Day,Night}`, `event Action<Phase> OnPhaseChanged`, `IsNight`, `DayNumber`, `SkipToNextPhase()` (klawisz `N`). Odpala `OnPhaseChanged` w `Start()` (initial sync) i przy `TogglePhase()`. | **Gotowy trigger** noc/świt. Phase 11 czyta `IsNight` w momencie startu/końca raidu. Brak nowej pracy tutaj. |
| `Events/RaidEvent.cs` | ✅ Istnieje (05-01). `: BaseGameEvent`, hooki `OnStart/OnTick/OnEnd`, spawn wrogów (budżet HP-cap), flaga raid-active, end-detection (wszyscy wrogowie martwi). | **Punkt zaczepienia** dla „raid w nocy budzi wojowników". `OnStart`/`OnEnd` to miejsca, w których Phase 11 (lub 05-02 z poprawką noc) gałęzi po `IsNight`. |
| `Units/Unit.cs` | ⚠️ **Baseline Phase 1-3** — `gridX/gridY`, ruch (lerp+path), combat hooki. **NIE ma** `GoTo/ReturnToOrigin/ReturnHome/OnArrived/MoveIntent` (dodaje 04.2-02). Komentarz w kodzie explicite: „OnArrived(intent) hook does NOT exist yet — added in Phase 4.2." | Phase 11 **zakłada** API ruchu z 04.2. Bez 04.2 nie ma czego rozszerzać. |
| `Units/Civilian.cs` | ⚠️ **Baseline** — szary kwadrat, `maxHP=10/dmg=3`. **NIE ma** `Home/Workplace/State/HideFromRaid` (dodaje 04.2). | j.w. — stan AtHome/Hiding pochodzi z 04.2. |
| `Units/Warrior.cs` | ⚠️ Baseline (`blue`, 50/10, `DeathRole=Warrior`). `ReturnHome()` stub dodaje 04.2; deploy/return = 05-02. | Phase 11 dotyka tylko warunku „kiedy wojownik deployuje vs śpi". |
| `Units/EnemyAI.cs` | ✅ Istnieje (05-01) — wzorzec throttled AI. | Wzorzec dla WarriorAI (05-02); Phase 11 nie dotyka. |
| `Core/SettlerRegistry.cs` | ❌ Nie istnieje — tworzy 04.2-01. Subskrybuje `DayNightCycle.OnPhaseChanged` (04.2-06) → night/dawn routine + staggering. | **Centralny punkt** rutyny noc/świt. Phase 11 dodaje tu (lub w RaidEvent) gałąź „w nocy + raid → nie wyciągaj śpiących do pracy / nie usypiaj broniących". |
| `Units/WarriorAI.cs` | ❌ Nie istnieje — tworzy 05-02. | Phase 11 dodaje (lub weryfikuje) warunek deploy mimo nocy. |

> Uwaga: pliki `.cs` mają mieszane CRLF/CR + BOM (artefakt edytora 04.2-RESEARCH RISK-09). Nie blokuje kompilacji; nie naprawiamy w Phase 11.

---

## 2. Co jest ABSORBOWANE vs RESIDUAL — mapowanie WORKFLOW-01..05

| Req | Treść | Gdzie zrealizowane | Status dla Phase 11 |
|---|---|---|---|
| **WORKFLOW-01** | Zachód słońca → cywile z budynków produkcyjnych idą do Domów (pathfinding). | **04.2-06** (`SettlerRegistry` subskrybuje `OnPhaseChanged`; Night → każdy cywil `ReturnHome()`). | ✅ ABSORBED w 04.2. Phase 11 = tylko weryfikacja. |
| **WORKFLOW-02** | Zachód → wojownicy wracają do Koszar (jeśli byli na grid'zie). | **04.2** daje `Warrior.ReturnHome()` (Koszary). Pełny deploy/return = **05-02**. 04.2 nie spawnuje wojowników (siedzą w Koszarach jako licznik), więc „noc→Koszary" dotyczy tylko wojowników już na grid'zie. | ✅ ABSORBED (04.2 stub + 05-02 return). **Styk z residual:** jeśli wojownik jest na grid'zie z powodu raidu, noc **NIE** może go odesłać do Koszar (to jest wyjątek WORKFLOW-05). → Phase 11. |
| **WORKFLOW-03** | W nocy wszystkie jednostki „sleeping" — nie ruszają się, nie atakują, niewidoczne. | **04.2-06** (cywile State=AtHome przy domu, nie produkują). „Niewidoczni" = OPEN-10 (default: widoczni pod domem). | ✅ ABSORBED (logika sleep). **Styk z residual:** „nie atakują/nie ruszają" obowiązuje cywili w nocy; wojownicy podczas nocnego raidu są **wyjątkiem** (atakują). → Phase 11 doprecyzowuje, kogo „sleeping" obejmuje. |
| **WORKFLOW-04** | Produkcja pauzuje w nocy (`DayNightCycle.IsNight`). | **Phase 10 slice** — `ProductionBuilding.Update()` sprawdza `IsNight`. **JUŻ GOTOWE i zmergowane.** | ✅ DONE (przed Phase 11, niezależnie). Phase 11 = 0 pracy. |
| **WORKFLOW-05** | Świt → wszyscy wracają do pracy (cywile→budynek, wojownicy→Koszary). **WYJĄTEK: gdy raid aktywny, wojownicy ignorują „go to sleep" i bronią.** | Część „świt→praca" = **04.2-06** (Dawn → `GoTo(Workplace)`). Część „wyjątek raid" = **NIKT** (patrz §3). | ⚠️ **CZĘŚCIOWO ABSORBED.** Część świt-routine w 04.2; **wyjątek raid-noc = RESIDUAL Phase 11.** |

**Wniosek:** jedyny niepokryty fragment funkcjonalny to **wyjątek z WORKFLOW-05** + jego dual (koniec raidu w nocy → powrót do snu) + spójna rekoncyliacja priorytetów. To rdzeń Phase 11.

---

## 3. Macierz delegacji — dlaczego „raid budzi wojowników" jest sierotą

Każda faza upstreamu świadomie deleguje ten hak gdzie indziej:

- **04.2-06 PLAN** (linia ~27): *„WORKFLOW-02 (wojownicy noc→Koszary): 4.2 daje `Warrior.ReturnHome()` stub; pełne deploy/return wojowników = 05-02. 4.2 nie spawnuje wojowników."* → 04.2 NIE robi nocnego deploy.
- **04.2-06 PLAN** (linia ~29): *„Interakcja z raid-hide (Phase 6): night routine i hide używają tej samej `ReturnHome` — Phase 6 musi dać hide priorytet nad dawn."* → 04.2 świadomie zostawia priorytet hide-vs-dawn Phase 6, ale **nie** wspomina o wake-warriors.
- **05-02 PLAN**: deploy następuje w `RaidEvent.OnStart`, return w `OnEnd`. **Nie ma żadnej gałęzi `IsNight`** — 05-02 zakłada, że wojownicy są „w Koszarach jako licznik" i deployują niezależnie od pory. ALE: jeśli 04.2 night-routine ustawił wojowników w stanie AtHome/sleeping, a 05-02 deploy działa na liczniku `assignedWorkers` (nie na fizycznych śpiących wojownikach), to **deploy w nocy spawnuje świeże Warrior GO obok Koszar** — czyli technicznie „budzi". **To może już działać** — ale nikt tego nie zweryfikował ani nie zagwarantował, i powstaje pytanie o dual (koniec raidu w nocy → return + sen).
- **06-CONTEXT** (D-02): cywile HIDE gdy ≥1 żywy wojownik; DEFEND gdy 0. Hide = `ReturnHome` (ten sam ruch co noc). **Phase 6 mówi o triggerze raid, nie o pörze dnia** — nie rozstrzyga „co gdy raid w nocy".

→ **Konkluzja:** „raid w nocy budzi wojowników + porządkuje stany" jest jawnie **poza** zakresem 04.2/05/06. To uzasadnia istnienie Phase 11 jako (cienkiego) planu kodowego, nie tylko testu.

---

## 4. Hak „raid w nocy budzi wojowników" — analiza techniczna

### 4.1 Co faktycznie się dzieje (model rezydentów z 04.2)

Z 04.2-RESEARCH (§2-4): wojownicy to **licznik** `WorkerSlots(role=Warrior).assignedWorkers` w Koszarach — fizycznie nie chodzą po grid'zie poza raidem. 05-02 `deploy at raid start` **spawnuje** `assignedWorkers` świeżych `Warrior` GO obok Koszar (`RaidEvent.OnStart`), niezależnie od pory dnia. Cywile to **fizyczni** osadnicy (chodzą dom↔praca), więc w nocy są już AtHome.

Implikacja: **„budzenie wojowników" w sensie wybudzania śpiących fizycznych jednostek jest częściowo iluzoryczne** — wojownicy nie śpią jako GO; deploy tworzy ich od nowa. WORKFLOW-02 stub (`Warrior.ReturnHome()`) dotyczy tylko wojowników, którzy *byli* na grid'zie (np. z poprzedniego raidu kończącego się w nocy, lub z flagi rally) i których noc próbowałaby odesłać do Koszar.

### 4.2 Dwie realne luki, które Phase 11 zamyka

1. **Świt podczas trwającego raidu (dawn-routine vs deploy):** Jeśli raid zaczął się w nocy i trwa do świtu, 04.2-06 dawn-routine zrobi `GoTo(Workplace)` dla **cywili** — ale cywile w trakcie raidu mają być **schowani** (hide, Phase 6), nie iść do pracy. 04.2-06 explicite mówi „Phase 6 musi dać hide priorytet nad dawn" — ale to jest priorytet **cywila**. Phase 11 musi zagwarantować, że **dawn-routine nie nadpisuje stanu raidowego** ani cywili (hide), ani wojowników (defend). To jest **gałąź `if (RaidActive) skip dawn-go-to-work`** w `SettlerRegistry` / dawn handler.

2. **Koniec raidu w nocy (return vs sen):** 05-02 `OnEnd` każe ocalałym wojownikom `MoveTo(home-Koszary ring)` i despawn. Cywile-obrońcy (Phase 6 D-04) wracają na pozycje pracy. ALE jeśli raid skończył się **w nocy**, to: wojownicy → Koszary (OK, to ich „dom" = sen), ale **cywile-obrońcy NIE powinni wracać do pracy** (jest noc, produkcja stoi) — powinni iść **spać do domów**, nie na stanowiska pracy. To jest **gałąź `if (IsNight) return-to-home else return-to-work`** w raid-end handler.

### 4.3 Gdzie wstrzyknąć (rekomendacja)

Najmniejsza powierzchnia zmian: **dwie gałęzie `IsNight` w istniejących handlerach** + jedna w dawn-routine. Nie nowy manager.

```
RaidEvent.OnStart:   (05-02 deploy już tu jest)
    deploy warriors   // już niezależne od pory — wystarczy POTWIERDZIĆ że działa w nocy
    [Phase 11] cywile: hide (Phase 6) — bez zmian; w nocy już są w domach (no-op spójny)

RaidEvent.OnEnd:     (05-02 return już tu jest)
    warriors -> Koszary (despawn)            // OK w dzień i noc
    [Phase 11] cywile-obrońcy return:
        if (DayNightCycle.Instance.IsNight) ReturnHome()   // do snu
        else GoTo(Workplace, GoingToWork)                  // do pracy (Phase 6 default)

SettlerRegistry dawn handler (04.2-06):
    [Phase 11] if (RaidEvent active) -> SKIP go-to-work (cywile zostają schowani)
               else -> normalny dawn routine
```

Wszystko to **3 małe warunki** na bazie istniejących API (`IsNight`, `RaidEvent` active flag, `GoTo/ReturnHome` z 04.2). Stąd „cienki domyk".

---

## 5. Rekoncyliacja priorytetu stanów (D-02) — jeden spójny stan-machine

04.2 wprowadza enum stanu cywila (z 04.2-RESEARCH §8): `AtHome, GoingToWork, Working, ReturningHome, Free, Homeless, Injured, Hiding`. Phase 6 dodaje stan obronny cywila. 05-02/05-03 dodają wojownikowi: default-defend, rally. Phase 11 nie tworzy nowego enuma — **definiuje porządek rozstrzygania**, gdy wiele triggerów konkuruje o tę samą jednostkę.

### 5.1 Drabina priorytetów (od najwyższego)

**Dla WOJOWNIKA (na grid'zie podczas raidu):**
```
1. Engaged-in-melee  (Phase 3 freeze — nie przerywać walki ruchem)   [najwyższy]
2. Rally             (05-03 flaga — gracz steruje)                    > default-defend
3. Default-defend    (05-02 — najbliższy wróg / ring Cytadeli)
4. (RAID > NOC)       raid aktywny ⇒ wojownik IGNORUJE „śpij/ReturnHome-na-noc"   ← Phase 11 D-01
5. Night/sleep        (04.2 — tylko gdy BRAK raidu)
6. Idle w Koszarach   (brak raidu, brak nocy → licznik)
```
Reguła naczelna: **dla wojownika RAID przebija NOC.** Dopóki `RaidActive`, żaden nocny `ReturnHome` nie dotyczy wojowników na grid'zie. Po `OnEnd`: jeśli noc → wojownik wraca do Koszar (sen); jeśli dzień → wraca do Koszar (idle/licznik) — w obu wypadkach 05-02 return wystarcza (Koszary = dom = sen).

**Dla CYWILA:**
```
1. Injured           (Phase 4.1 — w szpitalu/domu, poza grą)         [najwyższy]
2. Defend            (Phase 6 — TYLKO gdy 0 żywych wojowników / ostatni padł)
3. Hide              (Phase 6 — raid aktywny i ≥1 żywy wojownik ⇒ do domu)
4. Night/sleep       (04.2 — noc ⇒ do domu)   [hide i sleep zbiegają się: oba = AtHome]
5. Work routine      (04.2 — dzień + brak raidu ⇒ dom↔praca)
```
Reguła naczelna: **dla cywila RAID (hide/defend) przebija rutynę dnia/nocy.** Hide i night-sleep to **ten sam stan fizyczny** (AtHome), więc raid-w-nocy dla cywila to no-op ruchowy (już w domu) — ale **flaga stanu** musi być `Hiding`/`Defending` (nie `AtHome`), żeby dawn-routine go nie wyciągnął do pracy i żeby przejście defend (gdy padnie ostatni wojownik) zadziałało nawet w nocy.

### 5.2 Macierz: (pora dnia) × (raid) × (rola) → stan/akcja

| Pora | Raid? | Wojownicy | Cywile |
|---|---|---|---|
| Dzień | Nie | Koszary (licznik/idle) | Praca (lub dom jeśli wolni) |
| Dzień | Tak | Deploy → defend/rally | Hide (jeśli ≥1 wojownik) / Defend (jeśli 0) |
| Noc | Nie | Koszary = sen | Dom = sen |
| **Noc** | **Tak** | **Deploy → defend/rally (RAID>NOC)** ← rdzeń | **Hide w domu (już śpią); Defend jeśli 0 wojowników** |
| Świt (przejście) | Trwa | Pozostają w obronie (NIE wracają do snu) | Pozostają schowani (NIE idą do pracy) ← gałąź skip-dawn |
| Koniec raidu | — w nocy | → Koszary (sen) | → Dom (sen) ← gałąź IsNight w OnEnd |
| Koniec raidu | — w dzień | → Koszary | → Praca (Phase 6 default) |

Ta macierz JEST specyfikacją akceptacyjną Phase 11 (mapuje się 1:1 na testy w §planie).

### 5.3 Edge: defend wyzwolony w nocy

Phase 6 D-02: „ostatni wojownik ginie w trakcie raidu → cywile wychodzą bronić." Jeśli to nastąpi **w nocy**, cywile muszą wyjść z domów na grid mimo nocy (defend > sleep). To działa automatycznie, jeśli detekcja Phase 6 „0 żywych wojowników" nie jest bramkowana porą dnia. **Phase 11 weryfikuje** (nie implementuje): trigger defend Phase 6 nie ma warunku `!IsNight`. Jeśli ma — to bug do zgłoszenia/poprawki w ramach Phase 11.

---

## 6. Unity 6 / perf notes

- **Brak nowej pętli Update.** Phase 11 dodaje warunki w istniejących handlerach event-driven (`OnPhaseChanged`, `RaidEvent.OnStart/OnEnd`) — zero kosztu per-frame.
- `FindObjectsByType<T>(FindObjectsSortMode.None)` jeśli Phase 11 musi iterować Koszary/cywili przy raid-end (zamiast obsolete `FindObjectsOfType`). Preferuj `UnitRegistry`/`SettlerRegistry` (już trzymają listy żywych) zamiast skanu sceny.
- **Staggering już istnieje** (04.2-06 `settlersPerFrame`) — gałąź skip-dawn-podczas-raidu wręcz **zmniejsza** burst (mniej `GoTo` na świcie podczas raidu). Brak nowego ryzyka perf.
- Static registry + disabled domain reload → czyszczone w `[RuntimeInitializeOnLoadMethod]` (wzorzec Phase 5); Phase 11 nie dodaje nowego stanu statycznego.
- Potwierdzić wersję Unity w `ProjectSettings/ProjectVersion.txt` przy execu (spójne z 04.2/05 research).

---

## 7. Zależności (twarde)

```
WORKFLOW-04 (prod-stop-noc)  ──[Phase 10 slice]── DONE
        │
04.2 (fizyczni osadnicy, GoTo/ReturnHome/OnArrived/State, night/dawn routine, SettlerRegistry)
        │  WORKFLOW-01/02-stub/03/05-świt ABSORBED
        ▼
05-02 (warrior deploy/return w RaidEvent.OnStart/OnEnd)
06   (cywile hide/defend; hide priorytet nad dawn)
        │
        ▼
Phase 11 (RESIDUAL: raid>noc dla wojowników; IsNight gałąź w OnEnd; skip-dawn podczas raidu; rekoncyliacja stanów)
        │  WORKFLOW-05 wyjątek
        ▼
Phase 13 (BAL-02: test „raid w nocy — wszyscy śpią, wojownicy budzą się")
```

**Phase 11 NIE jest wykonywalna przed 04.2 + 05-02 + 06.** Na obecnym branchu żadna z nich nie jest zmergowana (zweryfikowane na kodzie). To zależność **wykonawcza** — planowanie Phase 11 może (i powinno) iść teraz, ale exec czeka.

Opcjonalna zależność: **05-03 (rally)** — jeśli wojownik jest pod flagą gdy raid kończy się w nocy, return-to-Koszary (sen) musi wyczyścić rally. To pokrywa drabina §5.1 (RaidActive=false → rally nieistotne → return). Niewymagane dla rdzenia Phase 11.

---

## 8. Open questions (defaulty → do usera przed/przy execu)

- **OPEN-11-1 — Czy „budzenie wojowników w nocy" jest już za darmo z 05-02 deploy?** Default: **TAK, prawdopodobnie** (deploy działa na liczniku, spawnuje GO niezależnie od pory). Phase 11 to **weryfikuje** najpierw; jeśli 05-02 deploy faktycznie nie bramkuje `IsNight`, residual kodu spada do ~2 gałęzi (OnEnd IsNight + skip-dawn). Jeśli z jakiegoś powodu 04.2/05-02 *blokuje* deploy/akcję w nocy → Phase 11 dokłada wybudzanie. **Najpierw audyt, potem kod.**
- **OPEN-11-2 — Koniec raidu w nocy: cywile-obrońcy → dom czy szpital-jeśli-ranni?** Default: ocalali → dom (sen); ranni → Phase 4.1 pipeline (bez zmian). Wojownicy → Koszary.
- **OPEN-11-3 — Świt podczas raidu: dawn-routine cywili całkowicie pominięty, czy tylko dla schowanych?** Default: **pomiń go-to-work dla WSZYSTKICH cywili dopóki `RaidActive`** (najprostsze, spójne). Po `OnEnd` normalny routing (dom jeśli noc, praca jeśli dzień).
- **OPEN-11-4 — „Niewidoczni w nocy" (WORKFLOW-03)?** Dziedziczy OPEN-10 z 04.2 (default: widoczni pod domem). Phase 11 nie zmienia — tylko odnotowuje, że nocni wojownicy-obrońcy są widoczni (bo na grid'zie walczą).
- **OPEN-11-5 — Czy Phase 11 ma sens jako osobna faza, czy zwinąć do 05-02/06?** Default: **zostaw osobno** (1 plan), bo hak jest cross-cutting (dotyka day/night + raid + cywili + wojowników) i potrzebuje własnego testu integracyjnego. Alternatywa: dosypać 2 gałęzie do 05-02/06 przy ich execu i zostawić Phase 11 = czysty test (część Phase 13). **Rekomendacja: 1 chudy plan kodowo-testowy tutaj** dla jawności WORKFLOW-05.
- **OPEN-11-6 — Defend-w-nocy (ostatni wojownik padł nocą):** potwierdzić, że trigger Phase 6 nie ma warunku `!IsNight`. Default: nie ma (cywile bronią o każdej porze).

---

## 9. CODE vs HUMAN

- **CODE (mały, warunkowy — patrz OPEN-11-1):**
  - Gałąź `IsNight` w raid-end handler (cywile-obrońcy: noc→dom, dzień→praca). [05-02/06 styk]
  - Gałąź „skip dawn go-to-work gdy `RaidActive`" w `SettlerRegistry` dawn handler. [04.2-06 styk]
  - (Warunkowo) jawne „raid budzi" tylko jeśli audyt wykaże, że deploy/akcja jest bramkowana nocą.
  - (Doc-in-code) rekoncyliacja stanów = ewentualnie pojedyncza metoda `ResolveState()`/komentarz porządkujący priorytety, jeśli kod stanu jest rozproszony — lub czysto weryfikacja, jeśli drabina §5 już wynika z istniejących guardów.
- **HUMAN (Unity Editor, play-test):**
  - Scenariusz: postaw Dom(y) + Koszary, zrekrutuj ≥1 wojownika, przypisz cywili do produkcji.
  - Wymuś noc (`N`), wywołaj raid → obserwuj: wojownicy bronią, cywile w domach, produkcja stoi.
  - Pozwól raidowi przejść przez świt → cywile NIE idą do pracy, wojownicy NIE wracają spać.
  - Zakończ raid w nocy → wszyscy śpią; FPS ≥ 30.
  - Tuning: nic nowego (dziedziczy `dayDuration/nightDuration`, `secondsPerCell`, `settlersPerFrame` z 04.2/10).

---

*Phase: 11-daily-workforce-routine (RESIDUAL po 04.2 + Phase 5/6)*
*Research: 2026-05-30*
