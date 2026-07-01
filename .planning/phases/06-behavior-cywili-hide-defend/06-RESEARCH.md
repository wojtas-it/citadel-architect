# Phase 6 — RESEARCH: Behavior Cywili (Hide / Defend)

> Status: RESEARCH (architektura rozwiązania). Wejście: `06-CONTEXT.md` (D-01..D-05).
> Zakres: **TYLKO planowanie**. Żaden kod gry (`Assets/**`) nie jest modyfikowany w tej fazie.
> Buduje na **FOUNDATION 04.2** (fizyczni osadnicy + `GoTo`/`ReturnHome` + `SettlerRegistry`) i **Phase 5** (RaidEvent + WarriorAI + UnitRegistry living-warrior count). Obie są **prerekwizytami egzekucji** (patrz §11 Dependencies).
> Unity **6000.0.58f1** (Unity 6). Tech: MonoBehaviour, bez ECS/DOTS.

---

## 0. TL;DR — decyzje rozstrzygnięte

1. **Trigger = state-machine sterowany przez RaidEvent + licznik żywych wojowników (`UnitRegistry`).** Nowy lekki MonoBehaviour `CivilianRaidController` (singleton) subskrybuje `RaidEvent` start/end (przez `GameEventSystem`) i co tick raidu odpytuje „ilu żywych wojowników na mapie". Stany: `Idle → Hiding (≥1 wojownik) | Defending (0 wojowników)`; w trakcie raidu `Hiding → Defending` gdy **ostatni wojownik padnie** (DEF-06). Po raidzie `→ Returning → Idle`.
2. **HIDE = mechanizm 04.2 (D-05).** Hide nie jest nowym systemem ruchu: dla każdego żywego cywila wołamy `Civilian.HideFromRaid()` (= `ReturnHome()`, intent `Hiding`) — gotowy interfejs z 04.2 §4.4. Produkcja pauzuje przez **nowy warunek raidu** w `ProductionBuilding` (analogicznie do `IsNight`/`DroughtEvent`).
3. **DEFEND = spawn fizycznych obrońców na stanowisku pracy + WarriorAI bez gałęzi rally (D-01).** Cywil-obrońca to ten sam `Civilian` GameObject (już fizyczny dzięki 04.2) z dołączonym `WarriorAI` (z 05-02) działającym w trybie **DefaultDefend** (target = najbliższy `Enemy`, inaczej Citadel-ring anchor). Rally NIGDY nie jest mu nadawane — `RallyCell` hook zwraca `null` (cywil nie subskrybuje `RallyController` z 05-03). Niższe staty (DEF-07): override w `Civilian` (np. 20HP/3dmg vs wojownik 50/10), konfigurowalne, balans Phase 13.
4. **WSZYSCY cywile bronią (D-03).** Iterujemy po pełnej liście żywych osadników (`SettlerRegistry` lista cywili, fallback `UnitRegistry.Defenders` filtrowane `is Civilian`). Brak podzbioru / progu.
5. **POWRÓT po raidzie (D-04).** `RaidEvent.OnEnd` → dla każdego ocalałego cywila-obrońcy: zdejmij `WarriorAI`, `ReturnHome()` na poprzednią pozycję pracy (origin zapamiętany przez 04.2 `GoTo(rememberOrigin)` przy wyjściu na obronę); po arrival → `ActivateOne()` na slocie (produkcja wznawia). Cywile schowani: `EndHide()` → `GoTo(workplace)` → reaktywacja.
6. **POLEGLI cywile → ranni (Phase 4.1).** Brak nowej pracy: śmierć cywila-obrońcy już przechodzi przez `Unit.Die()` → `OnUnitDied(DeathRole=Worker)` → `PopulationManager.RegisterInjured` → szpital (4.1). Phase 6 tylko zapewnia, że martwy cywil despawnuje i znika z list (`OnDisable` → `UnitRegistry.Unregister` + 04.2 Registry usuwa), tak by `RaidEvent.OnEnd` nie próbował go zawrócić (null-check).
7. **Edge „raid startuje w trakcie ruchu dom↔praca" (open CONTEXT).** Bazujemy na 04.2: `GoTo` przerywa bieżący ruch (ustawia nowy `finalTarget`). Hide/Defend nadpisuje aktualny intent niezależnie od tego gdzie cywil jest — re-path z bieżącej komórki działa (PATH-02 z 04.2). Rekomendacja: trigger liczy „żywych cywili" z Registry (nie z pozycji), więc cywil w drodze i tak dostanie komendę.

---

## 1. Stan istniejącego kodu — co Phase 6 reużywa (zweryfikowane w worktree)

> Uwaga: pliki `.cs` w repo są w „stub" formie (np. `RaidEvent.SpawnWave()` placeholder, `ProductionBuilding` z `// ... production logic`, `Unit` z `// ... rest of implementation`). To dowód, że 04.2 i Phase 5 są **zaplanowane lecz nie w pełni wykonane** w tym worktree. Phase 6 PLAN zakłada że ich API (poniżej) **istnieje po egzekucji 04.2 + 05** — i flaguje to jako twarda zależność (§11).

### 1.1 RaidEvent (Phase 5, 05-01) — hook start/end
`Events/RaidEvent.cs : BaseGameEvent`. Lifecycle: `OnEventStart()` (`raidActive=true`, `SpawnWave()`), `OnEventEnd()` (`raidActive=false`). `EventName="Najazd"`.
- **To jest punkt zaczepienia hide/defend.** Phase 6 NIE modyfikuje arytmetyki raidu; podpina się do start/end. Dwa warianty integracji (patrz §3.2): (a) `CivilianRaidController` subskrybuje `GameEventSystem` (event-driven, preferowane jeśli `GameEventSystem` emituje OnEventStarted/Ended), albo (b) `RaidEvent.OnEventStart/End` jawnie woła `CivilianRaidController`. Wybór zależy od tego, czy `GameEventSystem` ma publiczne eventy lub `IsActive<RaidEvent>()` — **VERIFY-01**.
- `GameEventSystem.IsActive<DroughtEvent>()` istnieje (używane w `ProductionBuilding`) → analogiczny `IsActive<RaidEvent>()` najpewniej też → użyjemy go do pauzy produkcji (§4) i do guardu „jesteśmy w raidzie".

### 1.2 UnitRegistry (Phase 5) — licznik żywych wojowników (TRIGGER)
`Units/UnitRegistry.cs` (static). Listy: `Defenders` (wszystko nie-Enemy: cywile + wojownicy), `Enemies`. `CountLivingEnemies()` istnieje.
- **KRYTYCZNE: brak `CountLivingWarriors()`.** 05-02 T6 deklaruje „living-warrior count is queryable" jako hook dla Phase 6, ale obecny `UnitRegistry` rozdziela tylko Defenders/Enemies, nie Warriors. → **Phase 6 (lub 05-02) musi dostarczyć licznik żywych wojowników.** Rekomendacja: dodać `CountLivingWarriors()` = `Defenders.Count(d => d is Warrior && d != null)`. Jeśli 05-02 to dostarczy — Phase 6 tylko konsumuje (preferowane, unika duplikacji). Jeśli nie — Phase 6 dodaje (additive, low-risk). Flagujemy w PLAN jako T0 z fallbackiem. **VERIFY-02.**
- `Defenders` zawiera też cywili (każdy `Unit` nie-Enemy rejestruje się w `OnEnable`) → łatwe źródło listy cywili: `Defenders.Where(d => d is Civilian)`. To pokrywa D-03 „wszyscy".

### 1.3 Civilian + 04.2 movement API — HIDE/DEFEND/RETURN mechanizm
`Units/Civilian.cs` — obecnie HP=10/dmg=3 (stub), pusty poza `ConfigureDefaults`. **Po 04.2** ma (wg 04.2-RESEARCH §8): `Building Home`, `WorkerSlots Workplace`, `SettlerState State` (enum z `Hiding`), `OnArrived(intent)`, `ReturnHome()`, `HideFromRaid()`/`EndHide()`.
- **04.2 dostarcza dokładnie interfejs Phase 6 (04.2-RESEARCH §4.4):** „4.2 dostarcza `Civilian.HideFromRaid()` (=ReturnHome, intent Hiding) + `EndHide()`. NIE podpina pod RaidEvent (Phase 6 to robi — DEF-04/05/06)." → **Phase 6 = wpięcie tych metod w state-machine.**
- `MoveIntent` enum (04.2 §4.1) zawiera `Hiding`, `GoingToWork`, `ReturningHome`, `GoingToRally`, `Generic`. Phase 6 potrzebuje intent dla „wyjścia na obronę" — albo reuse `Generic`/`GoingToRally`, albo dodać `Defending` (rekomendacja: dodać `MoveIntent.Defending` dla czytelności OnArrived, drobne additive na enumie z 04.2). **VERIFY-03.**

### 1.4 Unit movement (04.2 §4.1) — GoTo / ReturnHome / origin / OnArrived
`Units/Unit.cs` (po 04.2): `GoTo(Vector2Int target, bool rememberOrigin, MoveIntent intent)`, `ReturnToOrigin()`, `ReturnHome()` (virtual), `OnArrived(MoveIntent)` (virtual hook). Pola `originCell`, `currentIntent`. Re-path on grid change (PATH-02) działa.
- Phase 6 wyjście na obronę = `GoTo(enemyApproachCell, rememberOrigin:true, Defending)` **lub** prościej: zostaw cywila w miejscu i pozwól `WarriorAI` przejąć ruch (WarriorAI woła `MoveTo` samo). **Rekomendacja:** dla defend NIE wołamy `GoTo` ręcznie — dołączamy `WarriorAI` które samo prowadzi do najbliższego wroga (jak u wojownika 05-02 T3). `rememberOrigin` realizujemy zapisując pozycję pracy PRZED atachem AI (pole `defendOrigin` na cywilu, lub reuse 04.2 `originCell` ustawione w momencie zdjęcia ze stanowiska). Patrz §5.2.

### 1.5 WarriorAI (Phase 5, 05-02 T3) — reuse BEZ rally
`Units/WarriorAI` (z 05-02): MonoBehaviour dołączany do wojownika. DefaultDefend: target = najbliższy `Enemy` (z `UnitRegistry.Enemies`), brak → `MoveTo(Citadel ring anchor)` & idle. Throttled, `IsEngagedInMelee`-gated. **05-02 T3 explicite:** „Rally branch is 05-03; expose a `RallyCell` read hook now that returns null until 05-03 wires `RallyController`."
- **To jest dokładnie to czego chce D-01:** ta sama AI, gałąź rally daje `null` gdy nie ma `RallyController` / nie subskrybujesz. **Cywil-obrońca:** dołącz `WarriorAI`, NIE rejestruj go w `RallyController` (z 05-03) → `RallyCell==null` → AI leci DefaultDefend (najbliższy wróg / Citadel ring). Zero zmian w samym `WarriorAI`. **VERIFY-04** (potwierdzić w 05-02/05-03 że WarriorAI działa na dowolnym `Unit`, nie hardcoduje typu `Warrior`; jeśli hardcoduje — drobny refactor na `Unit` lub osobny `CivilianDefenderAI` cienki wrapper).

### 1.6 ProductionBuilding — pauza
`Production/ProductionBuilding.cs : Update()` — pauzuje gdy `IsNight`, gdy `IsActive<DroughtEvent>()`, gdy `slots.assignedWorkers<=0`. Po 04.2 czyta `ActiveWorkers`.
- **Phase 6 pauza produkcji podczas hide:** dodać jeden warunek `if (GameEventSystem.Instance.IsActive<RaidEvent>()) return;` — symetryczny do Suszy. To pauzuje WSZYSTKĄ produkcję na czas raidu (zarówno gdy cywile schowani jak i gdy bronią — i tak nie pracują). Prostsze i poprawne niż per-budynek „czy mój pracownik jest schowany". **Rekomendacja: pauza globalna na czas raidu** (DEF-04 „produkcja pauzuje"). Po raidzie `IsActive<RaidEvent>()==false` → wznawia automatycznie (po powrocie cywili `ActiveWorkers` i tak wraca). **VERIFY-05.**

### 1.7 PopulationManager + Phase 4.1 (injured)
`Core/PopulationManager.cs` — `RegisterInjured(role)` (śmierć), `ReturnHealed()` (4.1). `Unit.OnUnitDied += RegisterInjured`. Cywil ma `DeathRole=Worker` (lub Unassigned — **VERIFY-06** jaki DeathRole ma wolny/pracujący cywil w 04.2). Phase 6 nie dotyka tej arytmetyki — śmierć cywila-obrońcy = ścieżka 4.1 bez zmian (§6).

---

## 2. State-machine triggera (rdzeń Phase 6 — DEF-04/05/06)

### 2.1 Stany i przejścia
```
        raid start                  raid end (wszyscy wrogowie martwi)
 Idle ───────────────► (eval)  ────────────────────────────────────► Returning ──► Idle
                          │
        ≥1 żywy wojownik  │  0 żywych wojowników
              ▼           ▼
           HIDING       DEFENDING
              │  ostatni wojownik padł (w trakcie raidu)
              └──────────────────► DEFENDING   (DEF-06)
```
- **Idle**: brak raidu. Cywile pracują/śpią normalnie (04.2 rządzi).
- **HIDING** (DEF-04): wejście → wszyscy żywi cywile `HideFromRaid()` (→ Dom). Produkcja pauzuje (§4). Pozostajemy w Hiding dopóki `LivingWarriors ≥ 1` i raid trwa.
- **DEFENDING** (DEF-05): wejście → wszyscy żywi cywile stają się obrońcami (§5). Produkcja pauzuje. Pozostajemy do końca raidu (nie wracamy do Hiding nawet gdyby pojawił się nowy wojownik — wojowników nie da się dorekrutować w trakcie raidu; ale gdyby — patrz OPEN-2).
- **DEFEND z HIDE (DEF-06)**: monitor w tick raidu: gdy `prevLivingWarriors≥1` i `LivingWarriors==0` → przejście `Hiding→Defending`: dla każdego schowanego cywila `EndHide()` (przerwij hide) + uczyń obrońcą.
- **Returning**: raid end → ocalali obrońcy `ReturnHome()`/reaktywacja; schowani `EndHide()`→`GoTo(workplace)`. Po ustabilizowaniu → Idle.

### 2.2 Gdzie liczyć trigger (kiedy ewaluować)
- **Wejściowa ewaluacja** w momencie raid start (event hook).
- **DEF-06 monitor** = lekki polling w `Update()`/coroutine `CivilianRaidController` TYLKO gdy raid aktywny: porównaj `UnitRegistry.CountLivingWarriors()` z poprzednim tickiem. Throttle (np. co 0.25–0.5 s, nie co frame — zgodne z NFR „nie co frame"). Alternatywa event-driven: wojownik przy śmierci emituje `OnUnitDied`; controller liczy spadek do 0. **Rekomendacja: polling throttled** (prostsze, odporne na kolejność despawnu; spójne ze wzorcem EnemyAI z 05-01 który też throttluje). **VERIFY-07.**

### 2.3 Pseudokod controllera
```csharp
// CivilianRaidController (MonoBehaviour singleton, w scenie)
enum CivState { Idle, Hiding, Defending, Returning }
CivState state = Idle;
int prevWarriors;

void OnRaidStart() {
    prevWarriors = UnitRegistry.CountLivingWarriors();
    if (prevWarriors >= 1) EnterHiding();   // DEF-04
    else                   EnterDefending(); // DEF-05
}

void Update() {                              // throttled, only while raid active
    if (!RaidActive()) return;
    int w = UnitRegistry.CountLivingWarriors();
    if (state == Hiding && prevWarriors >= 1 && w == 0)
        EnterDefending();                    // DEF-06
    prevWarriors = w;
}

void OnRaidEnd() {
    if (state == Hiding)    EndHideAll();        // → wracają do pracy
    if (state == Defending) ReturnDefendersAll(); // ocalali wracają; polegli już w 4.1
    state = Idle;
}

void EnterHiding()    { foreach c in Civilians: c.HideFromRaid(); state = Hiding; }
void EnterDefending() { foreach c in Civilians: MakeDefender(c);  state = Defending; }
```

---

## 3. Integracja z RaidEvent (start/end)

### 3.1 Lista cywili (D-03 „wszyscy")
Źródło żywych cywili: **`SettlerRegistry`** (04.2) jeśli wystawia listę osadników; inaczej `UnitRegistry.Defenders.Where(d => d is Civilian && d != null)`. Rekomendacja: użyć `UnitRegistry.Defenders` (Phase 5 gwarantuje że istnieje i zawiera cywili) z filtrem `is Civilian` — to NIE wymaga `SettlerRegistry` jako twardej zależności i działa nawet gdy cywil jest w drodze. **VERIFY-08** (czy 04.2 `SettlerRegistry` ma publiczny iterator; jeśli tak preferuj go — trzyma tylko osadników z Home/Workplace).

### 3.2 Hook start/end — dwa warianty
- **Wariant A (event-driven, preferowany):** `GameEventSystem` emituje `OnEventStarted(BaseGameEvent)`/`OnEventEnded(BaseGameEvent)`; `CivilianRaidController` subskrybuje i filtruje `evt is RaidEvent`. Czyste, brak zmian w `RaidEvent`.
- **Wariant B (fallback):** dodać w `RaidEvent.OnEventStart()`/`OnEventEnd()` jawne `CivilianRaidController.Instance?.OnRaidStart()/OnRaidEnd()`. Wymaga drobnej edycji `RaidEvent` (1 linia każda). Dozwolone (Phase 6 może dotykać `RaidEvent` — CONTEXT canonical refs wskazują „start/end → trigger").
- **Decyzja w execu** zależy od kształtu `GameEventSystem` (VERIFY-01). PLAN zakłada wariant A z fallbackiem B.

---

## 4. Pauza produkcji podczas hide (DEF-04)

- **Mechanizm:** dodać do `ProductionBuilding.Update()` jeden guard symetryczny do Suszy:
  `if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>()) return;`
- **Efekt:** cała produkcja stoi przez cały raid (DEF-04). Po raidzie `IsActive<RaidEvent>()==false` → produkcja może ruszyć; rzeczywiste wznowienie i tak czeka aż cywile wrócą i `ActiveWorkers>0` (04.2).
- **Dlaczego globalnie a nie per-cywil:** podczas raidu ŻADEN cywil nie pracuje (albo schowany albo broni). Globalny guard jest prostszy, deterministyczny, zero desync z `ActiveWorkers`. Zgodne z istniejącym wzorcem (Susza pauzuje globalnie wszystkich producentów). **VERIFY-05** potwierdza że `IsActive<RaidEvent>()` istnieje (analogicznie do Drought).
- **Alternatywa odrzucona:** flaga „mój pracownik schowany" per `WorkerSlots` — więcej stanu, ryzyko desync, brak korzyści (raid i tak wstrzymuje wszystkich).

---

## 5. Cywil-obrońca: spawn na stanowisku + WarriorAI bez rally (DEF-05/07, D-01)

### 5.1 „Spawn na workplace" — cywil JEST już fizyczny (04.2)
W 04.2 cywil to istniejący `Civilian` GameObject (przy domu/pracy). **Nie spawnujemy nowych jednostek** — robimy z istniejących cywili obrońców in-place. To różni się od wojowników (05-02), którzy materializują się z licznika Koszar. CONTEXT „defend spawns physical civilians at workplace using 04.2" = cywil rusza Z miejsca pracy (tam stoi), więc fizyczny start obrony = jego bieżąca pozycja. Edge: cywil w domu/w drodze → startuje skąd jest (akceptowalne; OPEN-3).
- Gdyby 04.2 trzymało wolnych/idących cywili jako niespawnowanych (czysto licznikowych) — wtedy Phase 6 musi ich zmaterializować. **VERIFY-09** (czy WSZYSCY cywile to GameObjecty po 04.2, czy część jest tylko liczbą). 04.2-RESEARCH §2.2 sugeruje że Registry spawnuje fizyczne ludziki dla całej populacji → zakładamy „wszyscy fizyczni"; PLAN ma fallback (materializacja brakujących przez `UnitSpawner.Spawn<Civilian>` na wolnej komórce przy Cytadeli).

### 5.2 MakeDefender(civilian) — krok po kroku
```
1. Zapamiętaj origin pracy: defendOrigin = (Workplace stand cell) lub bieżąca komórka.
   (reuse 04.2 originCell przez GoTo(..., rememberOrigin:true) jeśli ruszamy; lub pole na Civilian)
2. Ustaw State = Defending; przerwij ewentualny Hiding/ruch.
3. Podmień staty na bojowe DEF-07 (jeśli nie ustawione na stałe): currentHP/maxHP/damage.
   Rekomendacja: cywil ma stałe staty bojowe (20HP/3dmg) — nie ma „trybu cywilnego HP".
   (cywil i tak ginie tak samo; brak potrzeby przełączania) → prościej.
4. AddComponent<WarriorAI>() w trybie DefaultDefend; NIE rejestruj w RallyController → RallyCell==null.
5. WarriorAI samo prowadzi do najbliższego Enemy (UnitRegistry.Enemies) / Citadel ring.
```
- **Reuse bez gałęzi rally:** kluczowe że cywil NIE dostaje flagi (D-01, CONTEXT). Realizacja: nie subskrybuje `RallyController` (05-03). WarriorAI `RallyCell` hook zwraca null → DefaultDefend. Zero zmian w WarriorAI (jeśli VERIFY-04 OK).
- **Niższe staty (DEF-07):** override w `Civilian.ConfigureDefaults()` (np. 20/3) lub osobne pola `defenderHP/defenderDamage`. Rekomendacja: cywil ma po prostu niskie staty na stałe (placeholder, balans Phase 13). Wojownik 50/10 pozostaje.

### 5.3 Czy nowy komponent czy reuse WarriorAI?
- **Preferencja: reuse `WarriorAI`** dosłownie (D-01 „ta sama AI"). Warunek: WarriorAI nie zakłada `GetComponent<Warrior>()` ani `home Koszary` w gałęzi DefaultDefend (VERIFY-04). 05-02 T3 pisze AI generycznie („nearest target / else anchor") → powinno działać.
- **Fallback jeśli WarriorAI hardcoduje Warrior:** cienki `CivilianDefenderAI` który deleguje do tej samej shared helper z 05-01 („nearest target within radius / else anchor"). To wciąż „ta sama AI" (wspólny helper), bez gałęzi rally. PLAN ma oba warianty; preferuje reuse.

---

## 6. Powrót po raidzie + polegli → ranni (D-04)

### 6.1 Ocalali obrońcy wracają (D-04)
`RaidEvent.OnEnd` → `ReturnDefendersAll()`:
- Dla każdego żyjącego cywila-obrońcy: `Destroy(WarriorAI)` (przestań walczyć), `State=ReturningHome`, `GoTo(defendOrigin, intent=GoingToWork)` (reuse 04.2 origin/ReturnHome). Po `OnArrived(GoingToWork)` → `Workplace.ActivateOne()` (produkcja wznawia) jeśli miał pracę; jeśli był wolny → wraca do Domu/idle.
- Schowani cywile (stan Hiding): `EndHide()` → `GoTo(workplace, GoingToWork)` → `ActivateOne()` po arrival. To jest dokładnie ścieżka 04.2 dawn→work.
- **Produkcja wznawia** automatycznie: `IsActive<RaidEvent>()==false` + `ActiveWorkers>0` po powrocie.

### 6.2 Polegli cywile → ranni (Phase 4.1) — zero nowej pracy
- Cywil-obrońca ginie → `Unit.Die()` → `OnUnitDied(DeathRole)` → `PopulationManager.RegisterInjured(role)` → trafia do szpitala (4.1 D-01). Brak szpitala/pełny → ginie permanentnie (4.1 D-03/D-05). **Phase 6 nic tu nie dodaje** poza upewnieniem że:
  - martwy cywil wyrejestrowuje się (`OnDisable`→`UnitRegistry.Unregister`) — już działa,
  - `ReturnDefendersAll()` null-checkuje (nie zawraca trupa),
  - liczba „żywych cywili" w trigger liczona z Registry (martwi automatycznie wypadają).
- Wyleczony cywil wraca przez 4.1 `ReturnHealed()` → `currentPopulation++` → (04.2 reconcile) respawn ludzika jako wolny. Poza-raidowo. Phase 6 nie ingeruje.

### 6.3 DeathRole cywila
**VERIFY-06:** jaki `DeathRole` ma cywil (Worker jeśli pracował? Unassigned jeśli wolny?). Wpływa na to, do której puli wraca po wyleczeniu (4.1 D-04 → zawsze Unassigned). Phase 6 nie zmienia DeathRole; tylko zakłada że ścieżka 4.1 działa. Jeśli cywil-obrońca który pracował powinien wrócić na slot — to NIE (4.1 D-04: wyleczony = wolny). OK, zgodne.

---

## 7. Edge cases (open CONTEXT + discretion)

| Edge | Zachowanie (rekomendacja) | Req |
|---|---|---|
| Raid start gdy cywil w drodze dom↔praca | `HideFromRaid()`/`MakeDefender` nadpisuje bieżący ruch (`GoTo` ustawia nowy `finalTarget`, re-path z bieżącej komórki). Trigger liczy z Registry, nie z pozycji. | D-05, 04.2 PATH-02 |
| 0 cywili żyje w momencie raidu | Hide/Defend no-op (pusta lista). Bez błędu. | D-03 |
| Ostatni wojownik ginie gdy część cywili w trakcie hide-ruchu | DEF-06: `EndHide()` przerywa ich ruch do domu, `MakeDefender` zawraca na wroga. | DEF-06 |
| Cywil-obrońca ginie w drodze powrotnej (po raidzie) | `ReturnDefendersAll` null-check; śmierć i tak → 4.1. Brak zawracania trupa. | D-04, 4.1 |
| Nowy wojownik pojawia się w trakcie raidu (teoretycznie) | Pozostajemy w Defending (nie wracamy do Hiding). Wojowników nie da się rekrutować w trakcie raidu (deploy tylko na start, 05-02) → w praktyce nie wystąpi. | OPEN-2 |
| Raid kończy się gdy cywile w stanie Defending mid-melee | `OnEnd` zdejmuje AI; jeśli cywil `IsEngagedInMelee` — pozwól dokończyć krok, potem `GoTo` (re-path). | D-04 |
| Cywil bez Workplace (wolny) broni i przeżył | Po raidzie `ReturnHome()` do Domu/idle (brak slotu do `ActivateOne`). | D-03/D-04 |

---

## 8. Performance / Unity 6 (NFR)

- Skala: ~5-15 cywili obrońców + 20-30 wrogów + 0-15 wojowników (CONTEXT constraints). MonoBehaviour `Update` per WarriorAI throttled (jak 05-01 EnemyAI) — OK.
- **Trigger polling (DEF-06):** throttled co ~0.25-0.5 s, NIE co frame (NFR „nie co frame"). `CountLivingWarriors()` = O(Defenders) ~kilkadziesiąt elementów — tani.
- **Masowy `HideFromRaid`/`MakeDefender` w 1 klatce** (raid start, wszyscy cywile naraz) = burst pathfindingu (Pathfinder O(n²) open-set z 04.2 §6). Skala 5-15 cywili → akceptowalne (mniejszy niż noc/świt burst który 04.2 staggeruje). Rekomendacja: jeśli >~15 cywili, reuse 04.2 staggering (kolejka N/klatkę). Dla MVP Phase 6: bezpośrednio (mała skala). **OPEN-4.**
- **Unity 6 (6000.0.58f1):** skany sceny → `FindObjectsByType<T>(FindObjectsSortMode.None)` (NIE `FindObjectsOfType`). Static `UnitRegistry` z `[RuntimeInitializeOnLoadMethod]` cleanup (domain reload off) — wzorzec Phase 5. `CivilianRaidController` jako singleton w scenie (jak inne managery).
- **CRLF/CR/BOM mix w .cs** (04.2 RISK-09) — nie naprawiamy, nie blokuje.

---

## 9. Reużycie vs nowy kod — mapa

| Element | Reuse (skąd) | Nowy w Phase 6 |
|---|---|---|
| Hide ruch | 04.2 `Civilian.HideFromRaid()`/`EndHide()` (=ReturnHome) | — (tylko wywołanie) |
| Defend ruch/walka | 05-02 `WarriorAI` DefaultDefend; 05-01 shared „nearest/anchor" helper | dołączenie AI do cywila, bez rally |
| Powrót | 04.2 `ReturnHome()`/`GoTo(origin)`/`OnArrived` | wpięcie w OnEnd |
| Trigger źródło | 05 `UnitRegistry` (`Enemies`, `Defenders`) | `CountLivingWarriors()` (jeśli 05-02 nie dał) + state-machine |
| Pauza produkcji | `ProductionBuilding` wzorzec Drought/IsNight | guard `IsActive<RaidEvent>()` |
| Polegli→ranni | 4.1 `RegisterInjured`/`ReturnHealed`; `Unit.Die` | — (nic) |
| Staty obrońcy | `Civilian.ConfigureDefaults` | niższe staty DEF-07 |
| Raid hook | 05-01 `RaidEvent` start/end, `GameEventSystem` | `CivilianRaidController` subskrypcja |

---

## 10. CODE vs HUMAN (scene) split

**CODE (C#, Assets/** — wykonywane w fazie egzekucji, nie teraz):**
- `Units/CivilianRaidController.cs` (NOWY): singleton MonoBehaviour, state-machine, subskrypcja raid start/end, hide-all / defend-all / return-all, DEF-06 monitor.
- `Units/UnitRegistry.cs`: `CountLivingWarriors()` (jeśli 05-02 nie dostarczył; T0 z fallbackiem).
- `Units/Civilian.cs`: niższe staty obrońcy (DEF-07) + `MakeDefender()`/`EndDefend()` helper + `defendOrigin` (lub reuse 04.2 originCell) + override `OnArrived` dla powrotu (jeśli 04.2 nie pokrywa intentu Defending).
- `Production/ProductionBuilding.cs`: guard `IsActive<RaidEvent>()` → pauza (DEF-04).
- (opcjonalnie) `Events/RaidEvent.cs`: 2 linie wołające controller (wariant B, jeśli brak event-driven w `GameEventSystem`).
- (opcjonalnie) `Units/WarriorAI`: drobny refactor jeśli hardcoduje typ `Warrior` (VERIFY-04); lub nowy cienki `CivilianDefenderAI` jako fallback.
- (opcjonalnie) `MoveIntent.Defending` na enumie z 04.2.

**HUMAN (Unity Editor, scena — poza tym worktree, robi tester):**
- Wstawić `CivilianRaidController` GameObject do `GameScene` (singleton manager, obok PopulationManager/GameEventSystem).
- Mieć w scenie: ≥1 Dom (House.asset istnieje, 04.2), ≥1 budynek produkcyjny z przypisanymi cywilami, opcjonalnie Koszary z wojownikami (dla scenariusza A) lub bez (scenariusz B).
- Tuning (Inspector): staty cywila-obrońcy (HP/dmg), throttle triggera, `settlersPerFrame` jeśli staggering.
- Play-test scenariusze A/B/C (§ test poniżej). Brak nowych assetów (cywil = istniejący szary kwadrat z 04.2; WarriorAI runtime AddComponent).

---

## 11. Dependencies (twarde — flagowane)

- **DEP-1 — FOUNDATION 04.2 (fizyczni osadnicy + ruch) MUSI być wykonane przed egzekucją Phase 6.** Phase 6 konsumuje: `Civilian.HideFromRaid()`/`EndHide()`, `Unit.GoTo`/`ReturnHome`/`OnArrived`/`originCell`, `MoveIntent`, fizyczne cywile, `SettlerRegistry` (opcjonalnie), `ProductionBuilding.ActiveWorkers`. Bez 04.2 brak ruchu hide/return. (04.2-RESEARCH §4.4 explicite zostawia hook dla Phase 6.)
- **DEP-2 — Phase 5, w szczególności 05-02, MUSI być wykonane.** Phase 6 konsumuje: `RaidEvent` start/end, `UnitRegistry` (Enemies/Defenders + living-warrior count z 05-02 T6), `WarriorAI` DefaultDefend (reuse bez rally), shared „nearest/anchor" helper (05-01). 05-02 T6 jest explicite „Phase 6 hook (detection only)".
- **DEP-3 — Phase 5/05-03 (RallyController) NIE jest wymagane** dla Phase 6 (cywil świadomie BEZ rally). Ale jeśli 05-03 zmieni `WarriorAI` (rejestracja w RallyController), Phase 6 musi nie rejestrować cywila → `RallyCell==null`. Sprawdzić że „brak rejestracji" daje DefaultDefend (VERIFY-04).
- **DEP-4 — Phase 4.1 (szpital/leczenie)** dla pełnej pętli „polegli→ranni→powrót". Phase 6 działa nawet bez (śmierć = permanentna), ale CONTEXT D-04 zakłada 4.1.

---

## 12. VERIFY (do egzekucji, nie pytania do usera)

- **VERIFY-01** — kształt `GameEventSystem`: czy emituje OnEventStarted/Ended (wariant A) i/lub ma `IsActive<RaidEvent>()`. Wybiera wariant hooka (§3.2) i mechanizm pauzy (§4).
- **VERIFY-02** — czy 05-02 dostarczyło `CountLivingWarriors()` (lub równoważne). Jeśli nie → Phase 6 T0 dodaje (additive).
- **VERIFY-03** — `MoveIntent` z 04.2 — czy potrzeba `Defending`, czy wystarczy istniejący intent.
- **VERIFY-04** — `WarriorAI` (05-02): czy działa na dowolnym `Unit`/`Civilian` w DefaultDefend (nie hardcoduje `Warrior`/home Koszary). Decyduje reuse vs cienki wrapper.
- **VERIFY-05** — `IsActive<RaidEvent>()` istnieje (analogicznie do `DroughtEvent`) — dla pauzy produkcji.
- **VERIFY-06** — `DeathRole` cywila (Worker vs Unassigned) — tylko potwierdzenie ścieżki 4.1, brak zmian.
- **VERIFY-07** — czy throttled polling DEF-06 wystarczy vs event-driven OnUnitDied. (Rekomendacja: polling.)
- **VERIFY-08** — czy 04.2 `SettlerRegistry` ma publiczny iterator cywili (preferowane źródło listy „wszyscy") vs `UnitRegistry.Defenders` filtr.
- **VERIFY-09** — czy WSZYSCY cywile to GameObjecty po 04.2 (w tym wolni/w drodze), czy część jest tylko licznikowa (wpływa na to czy MakeDefender musi materializować).

## 13. OPEN QUESTIONS (defaulty → potwierdzenie usera przed egzekucją)

- **OPEN-1 — Staty cywila-obrońcy.** Default: 20HP/3dmg (DEF-07 placeholder), balans Phase 13. (CONTEXT już to podaje jako przykład.)
- **OPEN-2 — Nowy wojownik w trakcie raidu → wracać do Hiding?** Default: NIE, raz w Defending zostajemy do końca raidu (w praktyce niemożliwe — brak rekrutacji w trakcie raidu).
- **OPEN-3 — Cywil w drodze / w domu / wolny gdy zaczyna bronić — skąd startuje?** Default: z bieżącej pozycji (gdziekolwiek jest). Origin do powrotu = jego workplace stand (lub Dom jeśli wolny).
- **OPEN-4 — Staggering hide/defend przy starcie raidu?** Default: bezpośrednio (skala 5-15 mała); reuse 04.2 staggering tylko jeśli perf test pokaże spike.
- **OPEN-5 — Czy cywil-obrońca podmienia HP na bojowe, czy ma stałe niskie staty?** Default: stałe niskie staty (prościej, brak trybu „cywilnego HP"). Potwierdzić.
- **OPEN-6 — Pauza produkcji: globalna na czas raidu vs per-schowany-cywil?** Default: globalna (`IsActive<RaidEvent>()`). Potwierdzić że produkcja ma stać przez CAŁY raid (też gdy cywile bronią).
- **OPEN-7 — Czy cywil-obrońca pojawia się jako nowy obiekt, czy istniejący cywil staje się obrońcą?** Default: istniejący cywil (04.2 już fizyczny). Materializacja brakujących tylko jeśli VERIFY-09 pokaże licznikowych cywili.

---

## 14. RYZYKA

- **RISK-01 (HIGH) — zależność od niewykonanych 04.2 + 05-02.** Cały Phase 6 stoi na ich API. Mitig: DEP-1/DEP-2 flagowane; PLAN T0 weryfikuje obecność API przed resztą; fallbacki (own `CountLivingWarriors`, cienki AI wrapper). **Egzekucja Phase 6 PO 04.2 i 05-02.**
- **RISK-02 (MED) — WarriorAI hardcoduje typ Warrior / home Koszary.** Mitig: VERIFY-04; fallback `CivilianDefenderAI` na shared helper. Reuse pozostaje celem (D-01).
- **RISK-03 (MED) — double-handling śmierci/powrotu.** Cywil-obrońca który ginie nie może być jednocześnie „zawrócony" w OnEnd. Mitig: null-check + liczenie z Registry; śmierć wyłącznie ścieżką 4.1 (jak 05-02 RISK double-counting).
- **RISK-04 (MED) — desync stanu controllera vs rzeczywistość** (np. raid end odpalony 2×, lub overlap eventów). Mitig: EVT-06 (z Phase 5) zapobiega overlapowi eventów; controller idempotentny (guard `state`); reconcile po OnEnd liczy z Registry.
- **RISK-05 (LOW) — pauza produkcji globalna „za szeroka"** (pauzuje też budynki bez cywili). Akceptowalne (raid = stan wyjątkowy, wszystko stoi). Jeśli niepożądane → per-budynek wariant (OPEN-6).
- **RISK-06 (LOW) — burst pathfindingu na raid start.** Skala mała; staggering w odwodzie (OPEN-4).

---

## 15. Scenariusze testowe (z CONTEXT, mapowane na DEF)

- **A (DEF-04):** ≥1 wojownik + raid → wszyscy cywile idą do domów (`HideFromRaid`), produkcja stoi. Po raidzie wracają, produkcja wznawia.
- **B (DEF-05/07):** 0 wojowników (brak Koszar/rekrutacji) + raid → wszyscy cywile wychodzą walczyć (niższe staty, WarriorAI bez rally → najbliższy wróg / Citadel ring). Ocalali wracają po raidzie.
- **C (DEF-06):** ≥1 wojownik na start (cywile hide) → ostatni wojownik ginie w trakcie → cywile w tym momencie przerywają hide i wychodzą bronić. Po raidzie ocalali wracają; polegli → ranni (szpital 4.1).

---

*Phase: 06-behavior-cywili-hide-defend · RESEARCH · 2026-05-30 · po 04.2 + Phase 5 (05-02)*
