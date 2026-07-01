# Plan 11-01 — Night-raid wake exception + unit state-priority reconciliation (WORKFLOW-05 residual)

**Phase:** 11 — Daily Workforce Routine (RESIDUAL / zwinięta)
**Plan:** 11-01 (jedyny plan fazy)
**Spec:** `11-CONTEXT.md` D-01/D-02/D-03 · `11-RESEARCH.md` §4/§5
**Requirements:** **WORKFLOW-05 wyjątek** (raid-noc budzi wojowników; świt-podczas-raidu nie wyciąga do pracy; koniec-raidu-w-nocy → sen). WORKFLOW-01..04 oraz świt-routine = ABSORBED (patrz §„Już zrobione").
**Depends on (twarde, wykonawcze):** 04.2 (GoTo/ReturnHome/OnArrived/State + SettlerRegistry night/dawn routine), 05-02 (warrior deploy/return w RaidEvent.OnStart/OnEnd), Phase 6 (cywile hide/defend). Opcjonalnie 05-03 (rally). **Exec Phase 11 dopiero po ich merge.**

---

## Cel

Domknąć jedyną niepokrytą część WORKFLOW-05: **raid > noc dla wojowników** i czysta rekoncyliacja priorytetów stanów (sleep vs hide vs defend vs rally), tak by noc i raid nie nadpisywały się nawzajem. Najmniejsza możliwa powierzchnia zmian: kilka gałęzi `IsNight`/`RaidActive` na bazie istniejących API + test integracyjny. **Zaczynamy od AUDYTU** — część kodu może już działać za darmo (deploy 05-02 niezależny od pory).

---

## Już zrobione w upstream (NIE reimplementować)

| Element | Gdzie | Phase 11 robi |
|---|---|---|
| WORKFLOW-01 (cywile noc→dom) | 04.2-06 | nic — weryfikuje |
| WORKFLOW-02 (wojownicy noc→Koszary, na grid'zie) | 04.2 stub + 05-02 return | nic — weryfikuje |
| WORKFLOW-03 (sleep state cywili) | 04.2-06 | doprecyzowuje kogo dotyczy (nie wojowników w raidzie) |
| WORKFLOW-04 (produkcja stoi w nocy) | **Phase 10 slice — DONE, zmergowane** | nic |
| WORKFLOW-05 część „świt→praca" | 04.2-06 dawn routine | dokłada gałąź „skip gdy raid" |
| Warrior deploy/return | 05-02 (`RaidEvent.OnStart/OnEnd`) | dokłada gałąź IsNight w OnEnd dla cywili |
| Cywile hide/defend | Phase 6 | weryfikuje że defend nie jest bramkowany nocą |

---

## Tasks

### T0 — AUDYT integracji noc↔raid (rozstrzyga rozmiar reszty) [CODE-READ / HUMAN-VERIFY]
Przed pisaniem kodu ustal, co już działa na zmergowanych 04.2+05-02+06:
- Czy `05-02` deploy w `RaidEvent.OnStart` spawnuje/aktywuje wojowników **niezależnie od `IsNight`**? (oczekiwane: tak — działa na liczniku `assignedWorkers`.)
- Czy `04.2-06` dawn-routine (`OnPhaseChanged==Day`) wyciąga cywili do pracy **bez** sprawdzenia `RaidActive`? (oczekiwane: tak → potrzebny guard.)
- Czy `05-02`/Phase 6 raid-end (`OnEnd`) odsyła cywili-obrońców na **pracę** bez sprawdzenia `IsNight`? (oczekiwane: tak → potrzebny guard.)
- Czy trigger Phase 6 „defend gdy 0 wojowników" ma warunek `!IsNight`? (oczekiwane: nie → OK; jeśli tak → bug.)
- **Acceptance:** krótka notatka (w SUMMARY przy execu) z odpowiedziami TAK/NIE; lista realnie potrzebnych gałęzi (T1-T3 mogą się zredukować).

### T1 — Wojownik: RAID > NOC (deploy/aktywacja mimo nocy) [CODE, warunkowy wg T0]
- Zagwarantować, że nocny start raidu deployuje wojowników i **żaden nocny `ReturnHome`/sleep nie dotyczy wojowników na grid'zie dopóki `RaidActive`**.
- Implementacja minimalna: w nocnym handlerze rutyny (`SettlerRegistry`/`Warrior.ReturnHome` ścieżka) dodać warunek `if (RaidEvent active) return;` dla wojowników będących obrońcami. Jeśli T0 wykaże, że wojownicy poza raidem i tak nie są na grid'zie (są licznikiem) — ten task to **no-op + komentarz** (deploy 05-02 załatwia wszystko).
- **Acceptance (WORKFLOW-05 wyjątek):** wymuś noc → wywołaj raid → wojownicy pojawiają się obok Koszar i atakują wrogów (nie śpią). Potwierdzone wizualnie (niebieskie kwadraty na grid'zie w nocy podczas raidu).

### T2 — Świt podczas trwającego raidu: nie wyciągaj jednostek do pracy [CODE]
- W `SettlerRegistry` dawn-handler (`OnPhaseChanged == Day`): `if (RaidEvent active) { skip go-to-work; }` — cywile pozostają schowani (Hiding) lub broniący (Defending); wojownicy pozostają w obronie.
- **Acceptance:** rozpocznij raid w nocy, pozwól cyklowi przejść w dzień podczas raidu → cywile NIE wychodzą do pracy, produkcja nie wznawia, wojownicy nadal bronią. Po `OnEnd` (dzień) → normalny powrót do pracy.

### T3 — Koniec raidu: gałąź IsNight dla powrotu cywili-obrońców [CODE]
- W raid-end handler (`RaidEvent.OnEnd`, ścieżka powrotu Phase 6 cywili-obrońców): 
  `if (DayNightCycle.Instance.IsNight) cywil.ReturnHome()  // sen` 
  `else cywil.GoTo(Workplace, GoingToWork)  // praca (Phase 6 default)`
- Wojownicy: 05-02 return do Koszar działa w obu wypadkach (Koszary = sen) — bez zmian, ewentualnie potwierdzić.
- **Acceptance:** zakończ raid w nocy (zabij wszystkich wrogów nocą) → ocalali cywile idą do **domów** (nie na stanowiska), produkcja stoi (noc); wojownicy wracają do Koszar; wszyscy w stanie sleep. Zakończ raid w dzień → cywile wracają do pracy, produkcja wznawia.

### T4 — Rekoncyliacja priorytetów stanów (jeden spójny porządek) [CODE / DOC-IN-CODE]
- Zapewnić, że drabina priorytetów z `11-RESEARCH §5.1` jest egzekwowana jednoznacznie (żaden trigger niższego priorytetu nie nadpisuje wyższego):
  - Wojownik: melee > rally > default-defend > (raid>noc) > sleep.
  - Cywil: injured > defend > hide > night-sleep > work-routine.
- Jeśli logika stanu jest rozproszona po 04.2/05/06 — dodać **pojedynczy punkt rozstrzygania** (np. helper `bool ShouldFollowDayNightRoutine(unit)` zwracający false gdy `RaidActive` i unit jest obrońcą/schowany) ALBO udokumentować i zweryfikować, że istniejące guardy już dają ten porządek. Nie dodawać nowego enuma stanu.
- **Acceptance:** brak „migotania" stanu (jednostka nie oscyluje praca↔dom↔obrona w jednej klatce); w logu/inspectorze stan jednostki zgadza się z macierzą `11-RESEARCH §5.2` dla każdej kombinacji (pora × raid × rola).

### T5 — Test integracyjny noc↔raid (BAL-02 slice) [HUMAN]
- Manualny play-test pełnego scenariusza (pokrywa się z BAL-02 „raid w nocy"); patrz „Acceptance criteria" niżej. Jeśli wszystko z T1-T4 to no-op (audyt T0 wykazał pełne pokrycie) — Phase 11 redukuje się do tego testu (D-03).
- **Acceptance:** checklist z „Acceptance criteria" przechodzi bez crashu, FPS ≥ 30.

---

## Acceptance criteria (faza, mapuje macierz 11-RESEARCH §5.2)

1. **Raid w nocy budzi wojowników (WORKFLOW-05 wyjątek):** wymuszona noc + raid → wojownicy z Koszar bronią na grid'zie (nie śpią); cywile pozostają w domach (≥1 wojownik) lub bronią (0 wojowników).
2. **Świt podczas raidu:** przejście noc→dzień w trakcie raidu NIE wyciąga cywili do pracy ani nie usypia wojowników; produkcja pozostaje wstrzymana do końca raidu.
3. **Koniec raidu w nocy → sen:** po wybiciu wrogów nocą wszyscy wracają do domów/Koszar w stan sleep; produkcja stoi; brak jednostek błądzących na grid'zie.
4. **Koniec raidu w dzień → praca:** po wybiciu wrogów w dzień cywile wracają na stanowiska, produkcja wznawia, wojownicy do Koszar.
5. **Defend w nocy:** jeśli ostatni wojownik padnie nocą → cywile wychodzą bronić mimo nocy (defend > sleep).
6. **Spójność stanów:** żadna jednostka nie jest jednocześnie „śpiąca i atakująca"; stan zgodny z macierzą; liczniki populacji spójne przez cały cykl (RISK-01 dziedziczone z 04.2).
7. **Perf:** FPS ≥ 30 przy ~30-50 osadnikach + raid podczas przejścia faz (staggering 04.2 + skip-dawn redukuje burst).

---

## CODE vs HUMAN

- **CODE:** T1-T4 (wszystkie **małe, warunkowe** — finalny rozmiar ustala T0; w najlepszym wypadku 2-3 gałęzie `IsNight`/`RaidActive` + helper porządkujący). Brak nowych managerów, brak nowej pętli Update, brak nowego enuma.
- **HUMAN:** T0 (współ-audyt), T5 (play-test). Setup: Dom(y) + Koszary + ≥1 wojownik + cywile na produkcji; klawisz `N` do wymuszenia nocy; przycisk „Wywołaj najazd". Tuning — żaden nowy (dziedziczy z 04.2/10).

---

## Ryzyka / uwagi

- **R-1 (HIGH) — zależność wykonawcza:** Phase 11 niewykonalna przed merge 04.2 + 05-02 + 06. Na obecnym branchu te fazy są tylko ZAPLANOWANE (kod `Unit`/`Civilian` to baseline). Exec dopiero po nich.
- **R-2 (MED) — podwójne sterowanie jednostką:** jeśli i dawn-routine, i raid-handler dotkną tej samej jednostki w tej samej klatce → migotanie. Mitig: T4 jednoznaczny porządek (raid>noc) + guard skip-dawn.
- **R-3 (LOW) — rally a koniec-raidu-w-nocy:** wojownik pod flagą gdy raid kończy się nocą → return musi wyczyścić rally (RaidActive=false → rally nieistotne; pokryte drabiną §5.1). Potwierdzić jeśli 05-03 zmergowane.
- **R-4 (LOW) — może być no-op:** realne jest, że audyt T0 wykaże pełne pokrycie i kod = 0/minimalny (D-03). To akceptowalny wynik; wartość Phase 11 = jawny test WORKFLOW-05 + udokumentowana drabina priorytetów.

---

*Plan: 11-01 (jedyny plan Phase 11; RESIDUAL po 04.2/05/06)*
*Created: 2026-05-30*
