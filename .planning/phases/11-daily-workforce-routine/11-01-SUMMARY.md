# Plan 11-01 — SUMMARY (Night-raid wake exception + unit state-priority)

**Phase:** 11 — Daily Workforce Routine (RESIDUAL / zwinięta)
**Plan:** 11-01 (jedyny plan fazy)
**Branch:** `feature/phase-11-exec` (base: `2230eb0`, master z 04.2 + Phase 5/6/7/8/9/12 zmergowane)
**Executed:** 2026-05-30
**Outcome:** 2 małe additive guardy (T2/T3, pokrywają T4); T1 = no-op (już za darmo z 05-02). Reszta = HUMAN play-test.

---

## T0 — AUDYT integracji noc↔raid (rozstrzygnął rozmiar reszty)

> **KLUCZOWA AKTUALIZACJA vs RESEARCH:** Research (§1, §7, „KRYTYCZNA ZALEŻNOŚĆ") zakładał, że 04.2/05-02/06
> NIE są jeszcze zmergowane. **To już nieaktualne** — na bazie `2230eb0` WSZYSTKIE są zmergowane
> (04.2, Phase 5 deploy/rally, Phase 6 cywile, 7, 8, 9, 12). Audyt prowadzony na realnym, kompletnym kodzie.

Pytania audytowe i odpowiedzi (grep + read; brak kompilacji Unity — patrz „CODE vs HUMAN"):

| # | Pytanie | Odpowiedź | Dowód |
|---|---|---|---|
| Q1 | Czy `RaidEvent.DeployDefenders` (OnStart) spawnuje wojowników **niezależnie od `IsNight`**? | **TAK — za darmo.** | `RaidEvent.cs:103` `DeployDefenders()` w `OnStart` bez warunku pory; `DeployDefenders` (cs:287) czyta licznik `slots.assignedWorkers` i spawnuje fizyczne `Warrior` + `WarriorAI`. `WarriorAI.Decide()` / combat bez `IsNight`. Wojownicy = licznik w pokoju, materializowani świeżo na starcie raidu → „budzenie" jest iluzoryczne i działa o każdej porze. |
| Q2 | Czy dawn-routine (`OnPhaseChanged==Day`) wyciąga cywili do pracy **bez** sprawdzenia raidu? | **TAK → BUG (T2).** | `SettlerRegistry.HandlePhaseChanged` gałąź Day enqueuowała każdego cywila z `Workplace` do pracy; brak guardu `IsActive<RaidEvent>()`. (Gałąź Night skipowała tylko `Hiding`, NIE `Defending`.) |
| Q3 | Czy raid-end (`OnRaidEnd`) odsyła schowanych/obrońców na **pracę** bez `IsNight`? | **TAK → BUG (T3).** | `CivilianRaidController.OnRaidEnd` → `EndHideAll()`→`Civilian.EndHide()` i `ReturnDefendersAll()`→`Civilian.EndDefend()` kierowały na Workplace bezwarunkowo; brak gałęzi `IsNight`. |
| Q4 | Czy trigger Phase 6 „defend gdy 0 wojowników" ma warunek `!IsNight`? | **NIE → OK.** | `CivilianRaidController` DEF-06 monitor (`Update`) i `EnterDefending()` bez warunku pory. Defend > sleep działa o każdej porze (zgodne z 11-RESEARCH §5.3). Zero kodu. |

**Werdykt T0:** Dwie realne luki (T2, T3). T1 (wake warriors) i T4 (priorytet stanów) ABSORBED — T1 przez 05-02 deploy, T4 wynika z guardów T2/T3 + istniejącego skip-`Hiding` w nocy. Phase 11 = **2 punkty edycji, ~3 gałęzie**, zero nowych managerów / enumów / pętli Update. Zgodne z D-03 (cienki zakres) i R-4 (near-no-op).

---

## Co zrobione (CODE) — uporządkowane commity

1. **`a6a665c` feat(11): raid przebija rutyne noc/swit dla cywili (WORKFLOW-05 T2/T4)**
   `SettlerRegistry.HandlePhaseChanged`: na początku, gdy `IsActive<RaidEvent>()` → `return` (pomiń CAŁĄ rutynę zmiany fazy). Rozwiązuje T2 (świt-w-raidzie nie wyciąga do pracy) **oraz** subtelny dual (zmierzch-w-raidzie nie odsyłał BRONIĄCYCH do domu `ReturnHome`, zdejmując ich z pola walki). Jeden spójny punkt „raid przebija rutynę dnia" dla cywili (T4, drabina 11-RESEARCH §5.1).

2. **`1bc45f4` feat(11): koniec raidu w nocy -> cywile spia (WORKFLOW-05 dual, T3)**
   `Civilian.EndHide()` + `Civilian.EndDefend()`: gałąź `DayNightCycle.Instance.IsNight`.
   - `EndHide` (schowany, już przy Domu): noc → stan sen (`AtHome`/`Free`/`Homeless`, bez ruchu); dzień → do pracy (bez zmian).
   - `EndDefend` (obrońca FIZYCZNIE na polu): noc → `ReturnHome()` (idzie spać do Domu); dzień → na stanowisko (Phase 6 default).
   Produkcja stoi w nocy (`ProductionBuilding.IsNight`), więc powrót do pracy następuje dopiero o świcie przez dawn-routine.

### EXACT file list (kod)
- `Assets/Scripts/Core/SettlerRegistry.cs` — guard raid w `HandlePhaseChanged` (commit 1, +14).
- `Assets/Scripts/Units/Civilian.cs` — gałąź `IsNight` w `EndHide` + `EndDefend` (commit 2, +22/-2).

### Pliki NIE dotknięte (świadomie — prefer guards over editing)
- `Events/RaidEvent.cs` — deploy/return już poprawne (T1 no-op). NIE edytowane.
- `Units/Warrior.cs`, `Units/WarriorAI.cs`, `Units/CivilianDefenderAI.cs` — defend/return o każdej porze. NIE edytowane.
- `Units/CivilianRaidController.cs` — pozostaje czystym orchestratorem; gałąź IsNight wstrzyknięta w atomowe ops `Civilian` (znają Workplace/Home). NIE edytowane.
- `Core/DayNightCycle.cs`, `Events/GameEventSystem.cs` — tylko czytane (API: `IsNight`, `IsActive<RaidEvent>()`).
- Brak zmian w scenach (`.unity`), STATE/ROADMAP/REQUIREMENTS.

### Dokumenty (docs)
- `.planning/phases/11-daily-workforce-routine/11-01-SUMMARY.md` (ten plik).
- `.planning/phases/11-daily-workforce-routine/11-MANUAL-CHECKLIST.md` (play-test HUMAN).

---

## Drabina priorytetów stanów (T4 — udokumentowana, egzekwowana przez istniejące guardy)

Phase 11 NIE dodaje enuma ani `ResolveState()`. Porządek z 11-RESEARCH §5.1 jest egzekwowany przez serię guardów, które teraz są spójne:

**CYWIL:** injured (4.1) > defend (Phase 6, o każdej porze — Q4) > hide (Phase 6) > **[raid aktywny ⇒ rutyna noc/świt POMINIĘTA — commit 1]** > night-sleep (04.2) > work-routine (04.2). Po raidzie: gałąź `IsNight` (commit 2) wybiera sen vs praca.

**WOJOWNIK:** melee-freeze (Phase 3) > rally (05-03) > default-defend (05-02) > **[raid > noc: wojownik = świeży GO na czas raidu, deploy/return niezależne od pory — 05-02, T1 no-op]** > sleep (= w Koszarach jako licznik). Brak fizycznego śpiącego wojownika, którego noc mogłaby odesłać w trakcie raidu.

Brak punktu, w którym dwa systemy sterują tą samą jednostką w tej samej klatce: dopóki `RaidActive`, day/night routine NIE rusza cywili (commit 1); raid-end rozstrzyga jednorazowo przez `IsNight` (commit 2). R-2 (migotanie / podwójne sterowanie) zamknięte.

---

## CODE-done vs HUMAN

- **CODE (done):** T1 (no-op + udokumentowane), T2 (guard dawn/dusk), T3 (gałąź IsNight raid-end), T4 (spójność przez guardy — udokumentowana, bez nowego kodu stanu).
- **HUMAN (wymagane):** T5 play-test w Unity Editorze (kompilacja + zachowanie). Środowisko bez Unity/dotnet — kod weryfikowany przez grep/read, NIE oznaczony jako „verified". Lista scenariuszy w `11-MANUAL-CHECKLIST.md`.

---

## Ryzyka / uwagi (zaktualizowane)

- **R-1 (zależność wykonawcza) — ZAMKNIĘTE:** wszystkie zależności (04.2/05/06) zmergowane na bazie. Exec wykonalny i wykonany.
- **R-2 (podwójne sterowanie) — ZAMKNIĘTE:** guard raid-skip-routine (commit 1) + jednorazowe IsNight w raid-end (commit 2).
- **R-3 (rally a koniec-raidu-w-nocy) — OK:** `RaidEvent.OnEnd` woła `ReturnDefenders()` + `FlagPlacement.ClearAll()`; wojownik return = `BeginReturn` → Koszary → Dematerialize (sen), niezależnie od rally. Cywile nie noszą rally. Bez zmian.
- **R-4 (no-op) — częściowo trafione:** T1 faktycznie no-op; T2/T3 to realne bugfixy. Wartość Phase 11 = jawny WORKFLOW-05 + spójna drabina + 2 guardy.

*Plan: 11-01 (jedyny plan Phase 11; RESIDUAL po 04.2/05/06)*
