# Phase 3: System Walki + HP Cytadeli - Context

**Gathered:** 2026-05-29
**Status:** Ready for planning

<domain>
## Phase Boundary

Wprowadzić **mechanikę walki melee** dla jednostek: `damage` + `attackInterval` (HP/`currentHP`/`maxHP` już istnieją na `Unit` z Phase 1), atak w 8 sąsiednich komórkach, śmierć przy HP≤0 (Destroy), oraz obrońca atakujący najbliższego wroga w zasięgu. Cytadela dostaje pola HP (150/150) — czytalne, jeszcze nie atakowane. Faza dostarcza **testowalny sandbox**: debug-spawn obrońcy obok wroga → autonomiczna walka → śmierć, wszystko widoczne (pasek HP + GameLog).

**Phase 3 covers requirements:** COMBAT-01, COMBAT-02, COMBAT-03, COMBAT-04, COMBAT-06, CIT-01

**Phase 3 does NOT cover:** AI wroga / target selection wróg→Cytadela|obrońca (COMBAT-05) → Phase 5; faktyczny atak wroga na Cytadelę (CIT-02) → Phase 5; Game Over przy HP Cytadeli=0 (CIT-04) → Phase 7; pasek HP Cytadeli na HUD (CIT-03) → Phase 7; powiązanie śmierci z populacją (slot wraca/przepada) → Phase 4; ranged combat → Phase 9; staty per-typ wroga (EnemyData SO) → Phase 8; skalowanie statów przez poziomy → Phase 12; manualna kontrola jednostek przez gracza → poza scope całego milestone'u.

</domain>

<decisions>
## Implementation Decisions

### Wizualizacja walki (testowalność)
- **D-01:** Każda jednostka dostaje **mini world-space pasek HP nad sobą** (current/max, kurczy się przy trafieniu) **+ wpisy w `GameLog`** per atak i per śmierć, po polsku (np. „Wojownik zaatakował Wroga (-10 HP)", „Wróg zginął"). To najczytelniejsze do testów melee na placeholderowych kwadratach. Pasek HP ma być **reużywalnym wzorcem** — w Phase 7 ten sam mechanizm ląduje nad Cytadelą (CIT-03). Forma implementacji (world-space Canvas z TMP/Image vs prosty SpriteRenderer/quad) = **Claude's discretion** (rekomendacja: lekki, bez per-frame alokacji).

### Śmierć i populacja (COMBAT-04)
- **D-02:** HP≤0 → `Destroy(gameObject)` + wpis w `GameLog`. W Phase 3 jednostki są **debug-spawnowane** (rekrutacja/przypisanie do populacji dochodzi dopiero w Phase 4), więc powiązanie „cywil zwraca slot populacji / wojownik traci slot" **NIE jest wpinane teraz** — to robi Phase 4, gdy istnieje rekrutacja i przypisanie do Koszar. Świadomie **bez nawet pustego hooka** — czysty Destroy+log; Phase 4 doda integrację z `PopulationManager`. Trzyma Phase 3 samodzielną i testowalną bez warstwy populacji.

### Auto-walka (COMBAT-03, COMBAT-06)
- **D-03:** Walka **w pełni autonomiczna**. Co `attackInterval` jednostka skanuje 8 sąsiednich komórek (`GridManager.GetUnitAt`); jeśli stoi tam **wrogi** cel — zadaje `damage` i **zatrzymuje bieżący ruch na czas walki** (nie kontynuuje pathfindingu dopóki sąsiad-wróg żyje). Brak rozkazów gracza. To rdzeń pod AI raidu (Phase 5) i obronę cywili (Phase 6).
- **D-03a (Claude's discretion):** wybór celu gdy wielu wrogów w zwarciu (najbliższy / najsłabszy / pierwszy znaleziony) oraz dokładny mechanizm „stop ruchu na walkę" (flaga `isFighting` przerywająca lerp vs wstrzymanie wznowienia po dojściu do komórki) — decyduje planner/implementator. Atak działa TYLKO w 8-adjacency (melee); brak ataku z dystansu 2+.

### Scenariusz testowy + HP Cytadeli (CIT-01)
- **D-04:** Phase 3 demonstruje **sandbox jednostek** przez istniejące debug-spawny (hot-keys 1/2/3 z `DebugSpawnInput` + przycisk „Wywołaj raid" z `RaidButtonHandler`): postaw obrońcę obok wroga → walczą wg D-03 → jeden ginie wg D-02 → widoczne przez D-01 (pasek HP + GameLog).
- **D-05:** Cytadela dostaje `currentHP=150`, `maxHP=150` jako **czytalne pola** (CIT-01), ale w Phase 3 **NIE jest atakowana ani uderzana debugowo** — atak wroga na Cytadelę (CIT-02) i Game Over (CIT-04) należą do Phase 5/7. Ściśle w scope: tylko wartości + odczyt w inspectorze.

### Model wróg/sojusznik + lokalizacja statów (Claude's discretion)
- **D-06:** Friend/foe **po typie klasy**: `Enemy` = wrogi; `Civilian`/`Warrior` = obrońcy. Jawne pole/enum `Faction` opcjonalne (planner decyduje — po typie wystarczy w v1). „Najbliższy w zasięgu" = sąsiedztwo Chebyshev/8-adjacency dla melee.
- **D-07:** `damage` + `attackInterval` dodane jako `[SerializeField]` na `Unit` (analogicznie do istniejących `maxHP/currentHP`), ustawiane per-podklasa w `Awake()`. Liczby to **placeholdery** — finalny balans w Phase 13 (BAL-01). Sugerowane punkty wyjścia (do potwierdzenia w Phase 13): Wojownik 50HP/10dmg, Cywil 10HP/3dmg, Wróg 20HP/—, attackInterval ~1s.
- **D-08 (Claude's discretion):** rozważyć lekki **wspólny kontrakt obrażeń** (`IDamageable` lub komponent `Health`) dzielony przez jednostki i Cytadelę — **rekomendowane**, bo ujednolica ścieżkę „zadaj/przyjmij obrażenia" i skaluje pod Phase 5 (wróg uderza Cytadelę) oraz Phase 9 (ranged). HP Cytadeli może żyć na `Building`/nowym komponencie + ewentualnie polu `maxHP` w `BuildingData`. Kształt = research/planner.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Project artifacts
- `.planning/ROADMAP.md` §"Phase 3: System Walki + HP Cytadeli" — goal + 5 success criteria (HP/damage/attackInterval w inspectorze; walka co attackInterval; śmierć Destroy+slot; melee 8-adjacency; Cytadela 150/150)
- `.planning/REQUIREMENTS.md` §"Combat (Phase 3)" — COMBAT-01/02/03/04/06 + §"Citadel" CIT-01 (oraz CIT-02/03/04 jako granice — NIE w tej fazie)
- `.planning/PROJECT.md` §Constraints (50×50, ~30 wrogów + ~15 obrońców, FPS≥30, MonoBehaviour bez ECS), §Key Decisions
- `.planning/phases/01-jednostki-refactor-event-frameworka/01-CONTEXT.md` — architektura `Unit` (abstract + subklasy), ruch Update-based lerp, HP-w-Awake decyzja
- `.planning/phases/02-pathfinding/02-CONTEXT.md` — `Unit.MoveTo`/`Update()` path-following (walka dokłada się do TEJ pętli Update; D-03 musi współgrać z ruchem i re-path)

### Existing code (po Phase 2, branch master)
- `Assets/Scripts/Units/Unit.cs` — abstract base; **`maxHP`/`currentHP` już są** (`[SerializeField]`), pętla `Update()` z lerp + `UpdateSortingOrder()`. Phase 3 DOKŁADA: `damage`, `attackInterval`, skan sąsiadów + atak, śmierć. Subskrypcja `OnGridChanged` już jest.
- `Assets/Scripts/Units/Civilian.cs` / `Warrior.cs` / `Enemy.cs` — `Awake()` ustawia HP per-typ (Cywil 10, Wojownik 50, Wróg 20). Phase 3 dokłada `damage`/`attackInterval` w tym samym `Awake()`.
- `Assets/Scripts/Grid/GridManager.cs` — `GetUnitAt(Vector2Int)`, `IsCellOccupiedByUnit`, `unitOccupancy` dict — gotowe do wyszukiwania celu w 8 sąsiednich komórkach (Plan 01-01 wprost zaprojektował GetUnitAt „for Phase 3 combat targeting").
- `Assets/Scripts/Buildings/Building.cs` + `Assets/Scripts/Buildings/BuildingData.cs` — miejsce na HP Cytadeli (`canBeDestroyed` flag; Cytadela = `canBeDestroyed=false`). Asset Cytadeli w `Assets/Scripts/Buildings/Data/` (lub odpowiedni katalog).
- `Assets/Scripts/UI/GameLog.cs` — wpisy logów walki/śmierci (po polsku).
- `Assets/Scripts/UI/HUDController.cs` — referencja HUD (pasek HP Cytadeli to Phase 7, nie teraz).
- `Assets/Scripts/UI/RaidButtonHandler.cs` + `Assets/Scripts/Units/DebugSpawnInput.cs` — harness debug-spawn do sandbox-testu Phase 3 (hot-keys 1/2/3, „Wywołaj raid").

### No external specs
Brak zewnętrznych ADR/spec — wymagania w pełni ujęte w decyzjach powyżej + ROADMAP/REQUIREMENTS.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- **`GridManager.GetUnitAt(cell)`** — O(1) lookup jednostki w komórce; rdzeń skanu 8-adjacency (D-03). Zaprojektowane pod Phase 3 już w Plan 01-01.
- **`Unit.Update()` lerp loop** (Phase 1/2) — walka dokłada się do istniejącej pętli (tick attackInterval), nie tworzymy osobnego Update; D-03 musi grać z ruchem + re-path (Phase 2).
- **`GameLog`** — istniejący kanał logów po polsku dla feedbacku walki/śmierci (D-01).
- **`DebugSpawnInput` + `RaidButtonHandler`** — gotowy harness do ustawiania jednostek obok siebie w teście (D-04).
- **`BuildingData.canBeDestroyed`** — istniejące rozróżnienie; Cytadela `false`. HP dokładamy bez łamania tego (D-05/D-08).

### Established Patterns
- **Update-based per-frame logic** (nie Coroutine) — kontynuacja; przeżywa `timeScale=0`, pauzuje na disable (ważne pod Phase 6/11). Tick walki w Update z akumulatorem czasu (`>= attackInterval`).
- **Staty jako `[SerializeField]` ustawiane w `Awake()` per-podklasa** — wzorzec z Phase 1 (HP); `damage`/`attackInterval` idą tak samo. Balans liczb → Phase 13.
- **Abstract `Unit` + Civilian/Warrior/Enemy** — wspólna logika walki w bazie, różnice statów w subklasach. (SO-driven staty wrogów = Phase 8 EnemyData; Phase 3 zostaje na polach.)
- **Polski w UI/logach, English w identyfikatorach C#.**

### Integration Points
- **`Unit.Update()`** — dodać tick walki (skan 8 sąsiadów co attackInterval, zadanie damage, „stop ruchu na walkę"), współgrający z lerp + `HandleGridChanged` re-path.
- **`Unit` śmierć** — `Destroy(gameObject)` przy HP≤0 + GameLog; `OnDestroy` już wyrejestrowuje z `unitOccupancy`. Populacja → Phase 4 (brak wpięcia teraz).
- **Cytadela HP** — pola na `Building`/nowym komponencie (+ ew. `BuildingData.maxHP`); tylko odczyt w Phase 3.
- **Pasek HP** — nowy lekki komponent nad jednostką, reużywalny pod Cytadelę (Phase 7).

### Build / Test Considerations
- Brak automated tests — manualny play-mode w Unity (konwencja projektu). Sandbox-test wg D-04 (spawn obrońca+wróg obok → walka → śmierć).
- Performance: walka to skan kilku komórek co attackInterval (nie per-frame heavy); cel ~30 wrogów + ~15 obrońców @ FPS≥30 — uważać na alokacje w pętli skanu.

</code_context>

<specifics>
## Specific Ideas

- **Pasek HP = inwestycja na przyszłość:** ten sam wzorzec nakładki HP zostanie wykorzystany nad Cytadelą w Phase 7 (CIT-03) — projektować reużywalnie.
- **Friend/foe po typie klasy** (Enemy vs Civilian/Warrior) — proste i wystarczające w v1; jawny `Faction` opcjonalny.
- **Liczby statów = placeholdery** — nie strojić w Phase 3; iteracyjny balans w Phase 13 (BAL-01). Wartości jako SerializeField, gotowe do tuningu bez recompile.

</specifics>

<deferred>
## Deferred Ideas

- **Powiązanie śmierci z populacją** (cywil zwraca slot / wojownik traci) → **Phase 4** (gdy istnieje rekrutacja + przypisanie do Koszar).
- **Atak wroga na Cytadelę (CIT-02) + target selection wroga (COMBAT-05)** → **Phase 5** (AI najazdu).
- **Game Over przy HP Cytadeli = 0 (CIT-04)** + **pasek HP Cytadeli na HUD (CIT-03)** → **Phase 7**.
- **Ranged combat (łucznicy, instant hit, linia)** → **Phase 9**.
- **Staty per-typ wroga jako `EnemyData` SO** → **Phase 8** (Phase 3 trzyma staty na polach klas).
- **Skalowanie HP/damage przez poziomy wojownika** → **Phase 12** (training).
- **Manualna kontrola jednostek przez gracza (wskaż-i-idź / micro)** → poza scope całego milestone'u.

</deferred>

---

*Phase: 03-system-walki-hp-cytadeli*
*Context gathered: 2026-05-29*
