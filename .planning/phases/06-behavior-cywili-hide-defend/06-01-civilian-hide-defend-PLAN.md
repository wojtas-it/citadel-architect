# 06-01 — Civilian Hide / Defend Behavior (RaidController + WarriorAI reuse)

**Phase:** 6 — Behavior Cywili (Hide/Defend)
**Plan:** 06-01 (single plan — cohesive behavior layer on top of 04.2 + Phase 5)
**Spec:** `06-CONTEXT.md` D-01..D-05 · `06-RESEARCH.md` (state-machine §2, integration §3, pauza §4, defender §5, return §6)
**Requirements:** **DEF-04, DEF-05, DEF-06, DEF-07**
**Depends on:**
- **FOUNDATION 04.2** (fizyczni cywile + `GoTo`/`ReturnHome`/`OnArrived`/`originCell` + `Civilian.HideFromRaid()`/`EndHide()` + `MoveIntent` + `ProductionBuilding.ActiveWorkers`). 04.2-RESEARCH §4.4 explicite zostawia hook dla Phase 6.
- **Phase 5 / 05-02** (`RaidEvent` start/end · `UnitRegistry` Enemies/Defenders + living-warrior count [05-02 T6] · `WarriorAI` DefaultDefend reuse bez rally · 05-01 shared „nearest/anchor" helper).
- (soft) **Phase 4.1** (szpital — polegli→ranni). Działa bez (śmierć permanentna), CONTEXT D-04 zakłada 4.1.

## Goal
Cywile reagują na raid jako spójna warstwa zachowań: **chowają się** (→ domy, produkcja pauzuje) gdy żyje ≥1 wojownik; **wychodzą bronić** (niższe staty, ta sama AI bez flagi rally) gdy 0 wojowników; przełączają się hide→defend gdy **ostatni wojownik padnie w trakcie**; po raidzie **wracają fizycznie** na stanowiska (produkcja wznawia), a polegli trafiają do puli „ranni" (4.1). Cały ruch reużywa 04.2; cała walka reużywa WarriorAI z Phase 5.

## Bookkeeping / inwarianty (muszą się trzymać)
- **Phase 6 NIE dotyka arytmetyki populacji.** Śmierć cywila → wyłącznie istniejąca ścieżka `Unit.Die()`→`OnUnitDied`→`RegisterInjured` (4.1). Hide/Defend/Return = czysty lifecycle ruchu + AI (zero math na `PopulationManager`/`WorkerSlots.assignedWorkers`).
- **Produkcja pauzuje przez cały raid**, wznawia gdy `IsActive<RaidEvent>()==false` i cywile wrócili (`ActiveWorkers>0`, 04.2).
- **Trigger liczony z `UnitRegistry`** (nie z pozycji jednostek) — martwi/żywi automatycznie reflektowani.
- Controller **idempotentny**: podwójny raid-end / overlap (EVT-06 z Phase 5 i tak blokuje overlap) nie psuje stanu.

---

## Tasks

### T0 — Verify dependency API + living-warrior count [CODE / verify]
- Potwierdź obecność (po 04.2 + 05-02): `Civilian.HideFromRaid()`/`EndHide()`, `Unit.GoTo(target,rememberOrigin,intent)`/`ReturnHome()`/`OnArrived(intent)`/`originCell`, `MoveIntent`, `ProductionBuilding.ActiveWorkers`, `RaidEvent` start/end, `UnitRegistry.Enemies`/`Defenders`, `WarriorAI` (DefaultDefend), `GameEventSystem.IsActive<RaidEvent>()` (VERIFY-01/05).
- **Living-warrior count:** użyj licznika z 05-02 T6 jeśli istnieje; **inaczej dodaj** `UnitRegistry.CountLivingWarriors()` = `Defenders` policzone po `d is Warrior && d != null` (additive, wzorzec istniejącego `CountLivingEnemies`). (VERIFY-02)
- **Acceptance:** wszystkie zależne symbole istnieją lub mają zdefiniowany fallback; `CountLivingWarriors()` zwraca poprawną liczbę żywych wojowników (test: 2 wojowniki → 2; 1 ginie → 1).

### T1 — `CivilianRaidController` state-machine + raid hooks [CODE]
- Nowy `Units/CivilianRaidController.cs` (singleton MonoBehaviour w scenie). Stan `enum {Idle,Hiding,Defending,Returning}`.
- Hook start/end: **wariant A** (subskrypcja `GameEventSystem` OnEventStarted/Ended filtr `is RaidEvent`) jeśli dostępne; **fallback wariant B** (`RaidEvent.OnEventStart/End` woła `CivilianRaidController.Instance?.OnRaidStart()/OnRaidEnd()` — 2 linie w `RaidEvent`). (VERIFY-01, RESEARCH §3.2)
- `OnRaidStart()`: `if CountLivingWarriors()>=1 → EnterHiding() else EnterDefending()`.
- Źródło listy cywili (D-03 „wszyscy"): `SettlerRegistry` iterator jeśli publiczny (VERIFY-08), inaczej `UnitRegistry.Defenders.Where(d => d is Civilian && d != null)`.
- **Acceptance (DEF-04 trigger):** raid start z ≥1 wojownikiem → controller w stanie Hiding; raid start z 0 wojowników → stan Defending. Brak NRE gdy 0 cywili.

### T2 — HIDE: wszyscy cywile do domów + pauza produkcji [CODE]
- `EnterHiding()`: dla każdego żywego cywila `civilian.HideFromRaid()` (=04.2 `ReturnHome`, intent Hiding). State=Hiding.
- **Pauza produkcji (DEF-04):** w `ProductionBuilding.Update()` dodaj guard symetryczny do Suszy: `if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>()) return;` (RESEARCH §4, VERIFY-05).
- **Acceptance (DEF-04 / scenariusz A):** ≥1 wojownik + raid → wszyscy cywile fizycznie idą do swoich domów (04.2 ruch), żaden producent nie generuje zasobów przez cały raid.

### T3 — DEFEND: cywile-obrońcy (niższe staty + WarriorAI bez rally) [CODE]
- **Staty DEF-07:** cywil ma niskie staty bojowe na stałe (placeholder np. 20HP/3dmg) — override w `Civilian.ConfigureDefaults()` lub pola; wojownik 50/10 bez zmian. (OPEN-1/OPEN-5 default: stałe staty)
- `EnterDefending()` → dla każdego żywego cywila `MakeDefender(c)`:
  1. zapamiętaj origin pracy (`defendOrigin` = workplace stand cell / bieżąca komórka; reuse 04.2 `originCell` via `GoTo(rememberOrigin:true)` lub pole),
  2. przerwij Hiding/ruch, State=Defending,
  3. `AddComponent<WarriorAI>()` w trybie DefaultDefend; **NIE rejestruj w `RallyController`** (05-03) → `RallyCell==null` → AI idzie do najbliższego `Enemy` / Citadel ring (D-01, „ta sama AI bez flagi rally").
- **Fallback** jeśli `WarriorAI` hardcoduje typ `Warrior`/home Koszary (VERIFY-04): cienki `CivilianDefenderAI` delegujący do shared „nearest/anchor" helper z 05-01 (wciąż „ta sama AI", bez rally).
- **Acceptance (DEF-05/DEF-07 / scenariusz B):** 0 wojowników + raid → wszyscy cywile ruszają na najbliższych wrogów (lub Citadel ring), walczą melee (Phase 3), mają niższe HP/dmg niż wojownik; nikt nie dostaje flagi rally.

### T4 — DEF-06: przełączenie hide→defend gdy ostatni wojownik padnie [CODE]
- W `CivilianRaidController.Update()` (throttled ~0.25-0.5 s, **nie co frame** — NFR; VERIFY-07): tylko gdy raid aktywny i `state==Hiding`: jeśli `prevWarriors>=1 && CountLivingWarriors()==0` → `EnterDefending()` (każdy schowany cywil `EndHide()` przerywa hide, potem `MakeDefender`). Aktualizuj `prevWarriors`.
- **Acceptance (DEF-06 / scenariusz C):** start z ≥1 wojownikiem (cywile hide) → zabij ostatniego wojownika w trakcie raidu → w ≤0.5 s wszyscy cywile przerywają drogę do domu i ruszają bronić (niższe staty).

### T5 — Powrót po raidzie + reaktywacja produkcji [CODE]
- `OnRaidEnd()`:
  - `state==Hiding` → `EndHideAll()`: każdy schowany cywil `EndHide()` → `GoTo(workplace, GoingToWork)`; po `OnArrived(GoingToWork)` → `Workplace.ActivateOne()` (04.2). Wolni → Dom/idle.
  - `state==Defending` → `ReturnDefendersAll()`: dla każdego ŻYJĄCEGO cywila-obrońcy (null-check!) `Destroy(WarriorAI)`, `GoTo(defendOrigin, GoingToWork)`/`ReturnHome()`; po arrival `ActivateOne()` jeśli miał pracę.
  - State=Returning → Idle po wydaniu komend.
- Produkcja wznawia automatycznie (`IsActive<RaidEvent>()` false + `ActiveWorkers>0`).
- **Acceptance (D-04):** po pokonaniu wszystkich wrogów ocalali cywile fizycznie wracają na poprzednie stanowiska (lub Dom jeśli wolni), produkcja wznawia; schowani również wracają do pracy.

### T6 — Polegli cywile → ranni (integracja 4.1, weryfikacja bez nowego kodu) [CODE / verify]
- Potwierdź że śmierć cywila-obrońcy idzie wyłącznie ścieżką `Unit.Die()`→`OnUnitDied(DeathRole)`→`RegisterInjured` (4.1) — **Phase 6 nie dodaje math**. Zapewnij: martwy cywil wyrejestrowany (`OnDisable`→`UnitRegistry.Unregister`), `ReturnDefendersAll` null-checkuje, trigger liczy z Registry. (VERIFY-06, RESEARCH §6)
- **Acceptance:** cywil-obrońca ginie w trakcie raidu → `injuredCount`+1 (jeśli szpital ma miejsce; inaczej permanentna śmierć — 4.1 D-05), znika z mapy i z list, NIE jest zawracany w OnEnd; brak double-count na populacji.

### T7 — Edge cases + idempotencja [CODE]
- Pokryj (RESEARCH §7): raid start gdy cywil w drodze (komenda nadpisuje ruch); 0 cywili (no-op); cywil ginie w drodze powrotnej (null-check); cywil bez Workplace broni i wraca do Domu; raid end gdy cywil mid-melee (dokończ krok, potem GoTo). Controller idempotentny (guard `state`, reconcile z Registry po OnEnd).
- **Acceptance:** każdy edge z §7 nie powoduje NRE ani zawieszonego stanu; po raidzie controller zawsze wraca do Idle z poprawną liczbą żywych cywili.

---

## CODE vs HUMAN

**CODE (C#, Assets/**):**
- NOWY `Units/CivilianRaidController.cs` (T1, T2, T4, T5, T7) — state-machine, hooki, hide/defend/return-all, monitor DEF-06.
- `Units/UnitRegistry.cs` — `CountLivingWarriors()` (T0, jeśli 05-02 nie dał).
- `Units/Civilian.cs` — niższe staty DEF-07 + `MakeDefender`/`EndDefend` + `defendOrigin` + ewent. override `OnArrived` (T3).
- `Production/ProductionBuilding.cs` — guard `IsActive<RaidEvent>()` (T2).
- (opcjonalnie) `Events/RaidEvent.cs` — 2 linie wołające controller (T1 wariant B).
- (opcjonalnie) `Units/WarriorAI` drobny refactor LUB nowy cienki `Units/CivilianDefenderAI.cs` (T3 fallback, tylko jeśli VERIFY-04 wymaga).
- (opcjonalnie) `MoveIntent.Defending` na enumie 04.2 (T3, jeśli VERIFY-03 wymaga).

**HUMAN (Unity Editor — scena, robi tester, POZA tym worktree):**
- Wstawić `CivilianRaidController` GameObject do `GameScene` (obok PopulationManager/GameEventSystem).
- Scena testowa: ≥1 Dom (House.asset istnieje), ≥1 producent z przypisanymi cywilami; dla scenariusza A — Koszary + zrekrutowany wojownik; dla B — bez wojownika.
- Tuning w Inspectorze: staty cywila-obrońcy (HP/dmg), throttle triggera, opc. `settlersPerFrame`.
- Play-test scenariuszy A/B/C. **Brak nowych assetów** (cywil = istniejący szary kwadrat z 04.2; WarriorAI = runtime AddComponent).

---

## Acceptance (faza, mapowane na DEF)
- **DEF-04** — ≥1 żywy wojownik + raid → wszyscy cywile do domów (04.2 ruch), produkcja pauzuje na czas raidu. (T1,T2)
- **DEF-05** — 0 wojowników + raid → wszyscy cywile wychodzą bronić, niższe staty, ta sama AI bez rally. (T1,T3)
- **DEF-06** — ostatni wojownik ginie w trakcie → cywile z hide przechodzą w defend w ≤0.5 s. (T4)
- **DEF-07** — cywil-obrońca ma niższe HP/dmg niż wojownik, WarriorAI bez flagi rally. (T3)
- **D-04 (CONTEXT)** — po raidzie ocalali wracają fizycznie + produkcja wznawia; polegli → ranni (4.1). (T5,T6)

## Risks (this plan)
- **HIGH — egzekucja przed 04.2/05-02.** Wszystkie reuse-API muszą istnieć. Mitig: T0 verify + fallbacki; egzekucja Phase 6 PO 04.2 i 05-02.
- **MED — WarriorAI hardcoduje `Warrior`.** Mitig: VERIFY-04, fallback `CivilianDefenderAI` (T3).
- **MED — double-handling śmierci vs powrotu.** Mitig: null-check + liczenie z Registry; śmierć tylko ścieżką 4.1 (T6).
- **LOW — pauza produkcji za szeroka / burst pathfindingu na start.** Akceptowalne na małej skali; per-budynek/staggering w odwodzie (OPEN-4/OPEN-6).

## Open questions (defaulty — potwierdzić przed egzekucją)
- OPEN-1 staty obrońcy → 20HP/3dmg (Phase 13 balans).
- OPEN-5 stałe niskie staty vs podmiana HP → stałe (prościej).
- OPEN-6 pauza produkcji globalna na czas raidu → tak (potwierdzić).
- OPEN-2/3/4/7 — patrz RESEARCH §13 (defaulty zdefiniowane).

---

*Phase: 06-behavior-cywili-hide-defend · PLAN 06-01 · 2026-05-30 · po 04.2 + Phase 5 (05-02)*
