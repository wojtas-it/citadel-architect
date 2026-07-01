# Phase 11 — MANUAL CHECKLIST (HUMAN play-test, Unity Editor)

> Środowisko agenta nie ma Unity/dotnet — kod zweryfikowany grep/read, NIE skompilowany. **Najpierw potwierdź,
> że projekt kompiluje się bez błędów** (Unity Console czysty po wczytaniu), potem przejdź scenariusze.
> Mapuje „Acceptance criteria" z 11-01 PLAN + macierz 11-RESEARCH §5.2.

## Setup sceny (jednorazowo)
- [ ] W scenie istnieją: `DayNightCycle`, `GameEventSystem`, `PopulationManager`, `SettlerRegistry`,
      `CivilianRaidController`, `GridManager`, `UnitSpawner`. (Powinny już być z Phase 4.2/5/6/10.)
- [ ] Postaw: Cytadela (z `Health`), >=1 Dom (housing), >=1 budynek produkcyjny (np. Tartak), Koszary.
- [ ] Zrekrutuj >=1 wojownika do Koszar (licznik `assignedWorkers` > 0).
- [ ] Przypisz >=1 cywila do produkcji (idzie na stanowisko, produkcja rusza w dzień).
- [ ] (Skróć do testów) `DayNightCycle.dayDuration`/`nightDuration` ~10-15s; klawisz `N` wymusza zmianę pory.
- [ ] Przygotuj sposób wywołania raidu (przycisk „Wywołaj najazd" / RaidButtonHandler) i/lub RaidScheduler.

## Kompilacja
- [ ] Unity Console: brak błędów kompilacji po wczytaniu (SettlerRegistry.cs, Civilian.cs).

---

## Scenariusz 1 — Raid w NOCY budzi wojowników (WORKFLOW-05 wyjątek) [PLAN AC#1, T1]
- [ ] Wymuś noc (`N`) — cywile idą do domów, produkcja staje, overlay nocy.
- [ ] Wywołaj raid. **Oczekiwane:** wojownicy (niebieskie kwadraty) pojawiają się obok Koszar i atakują wrogów
      MIMO nocy (nie śpią). Log: „RaidEvent: wystawiono N wojownikow z Koszar".
- [ ] Cywile (>=1 żywy wojownik) **pozostają w domach** (Hiding), NIE wychodzą.

## Scenariusz 2 — ŚWIT podczas trwającego raidu [PLAN AC#2, T2]
- [ ] Rozpocznij raid w nocy (jak wyżej). Zanim wrogowie zginą, wymuś świt (`N`, noc->dzień).
- [ ] **Oczekiwane:** cywile NIE wychodzą do pracy (zostają schowani/broniący); produkcja NIE wznawia;
      wojownicy nadal bronią. Log (jeśli verboseLog): „SettlerRegistry: zmiana fazy w trakcie RAIDU -> pomijam rutyne".
- [ ] Brak migotania (jednostka nie oscyluje praca<->dom w jednej klatce).

## Scenariusz 3 — Koniec raidu w NOCY -> sen [PLAN AC#3, T3]
- [ ] Doprowadź do końca raidu W NOCY (zabij wszystkich wrogów, gdy overlay nocy aktywny).
- [ ] **Oczekiwane (cywile chowani):** wracają/zostają w Domach w stanie sen (AtHome/Free), NIE idą na stanowiska.
- [ ] **Oczekiwane (jeśli był defend):** ocalali obrońcy idą do DOMÓW (ReturnHome), NIE na stanowiska pracy.
- [ ] Produkcja STOI (noc). Wojownicy wracają do Koszar i znikają (dematerializacja = sen).
- [ ] Brak jednostek błądzących/zamrożonych na grid'zie po raidzie.
- [ ] Po świcie (`N`): cywile normalnie wychodzą do pracy, produkcja wznawia.

## Scenariusz 4 — Koniec raidu w DZIEŃ -> praca [PLAN AC#4]
- [ ] Wywołaj i zakończ raid w DZIEŃ.
- [ ] **Oczekiwane:** cywile wracają na stanowiska, produkcja wznawia; wojownicy do Koszar.

## Scenariusz 5 — Defend w NOCY (defend > sleep) [PLAN AC#5, Q4]
- [ ] Ustaw 0 żywych wojowników (nie rekrutuj / pozwól im paść) i wywołaj raid W NOCY
      — lub w trakcie nocnego raidu doprowadź do śmierci ostatniego wojownika (DEF-06).
- [ ] **Oczekiwane:** cywile WYCHODZĄ bronić MIMO nocy (defend ma priorytet nad snem).

## Scenariusz 6 — Spójność stanów + liczniki [PLAN AC#6]
- [ ] Przez cały cykl: żadna jednostka nie jest jednocześnie „śpiąca i atakująca".
- [ ] Liczniki populacji (PopulationRolesDisplay) spójne po raidzie (martwi -> injured pipeline; ocalali wrócili).
- [ ] Stan cywila w inspectorze (`Civilian.State`) zgadza się z macierzą 11-RESEARCH §5.2 dla (pora x raid x rola).

## Scenariusz 7 — Perf [PLAN AC#7]
- [ ] FPS >= 30 przy ~30-50 osadnikach + raid podczas przejścia faz (skip-dawn-w-raidzie redukuje burst).

---

### Jeśli coś się nie zgadza
- Świt-w-raidzie wyciąga do pracy -> guard w `SettlerRegistry.HandlePhaseChanged` nie odpalił:
  sprawdź czy `GameEventSystem.Instance` i `IsActive<RaidEvent>()` zwracają prawdę w trakcie raidu.
- Koniec-raidu-w-nocy idzie do pracy -> `DayNightCycle.Instance.IsNight` nie był true w `EndHide`/`EndDefend`:
  potwierdź, że faza = Night (nie tylko fade overlay) w momencie końca raidu.
