# Phase 4: Zarządzanie osadnikami (przypisywanie + populacja) + Koszary - Context

**Gathered:** 2026-05-29
**Status:** Ready for planning (planowanie wstrzymane do play-testu Phase 3)

> **Uwaga zakresowa:** ta faza została rozszerzona względem oryginalnego ROADMAP ("Koszary + Rekrutacja"). Po dyskusji user przeprojektował warstwę osadników. Część leczenia/odradzania + Szpital wydzielono do **Phase 4.1** (`.planning/phases/04.1-leczenie-odradzanie-szpital/`). Roadmap/REQUIREMENTS do sformalizowania (insert 4.1, update Phase 4 name, zmiana COMBAT-04).

<domain>
## Phase Boundary

Przeprojektować warstwę osadników na **ręczne zarządzanie** i dodać **Koszary**:
1. **Ręczne przypisywanie pracowników** do budynków produkcyjnych (0..max), produkcja **skaluje się** z liczbą przypisanych (zastępuje obecny auto-assign w `ProductionBuilding`).
2. **Przeróbka licznika populacji** — pokazywać wolnych/nieprzypisanych + total + **rozbicie na role** (np. Wojownicy / Zbieracze / Nieprzypisani). Naprawia mylące „populacja spada gdy stawiam budynek".
3. **Koszary** — nowy budynek; rekrutacja = przypisanie osadnika jako wojownika (max sloty), licznik „Wojownicy: N", wojownik siedzi wewnątrz do raidu (wychodzi w Phase 5).
4. **Hook śmierci → pula rannych** — śmierć jednostki (Destroy z Phase 3) zmniejsza aktywną populację i oznacza osadnika jako „ranny" (śledzony licznik). **Samo leczenie/powrót → Phase 4.1.**

**Phase 4 covers (zmienione):** DEF-01, DEF-02, DEF-03, UI-06 + nowe: ręczne przypisywanie, skalowanie produkcji, licznik populacji z rolami, hook śmierci.

**Phase 4 does NOT cover:** leczenie/odradzanie rannych + Szpital → **Phase 4.1** · wychodzenie wojowników bronić → Phase 5 · behavior cywili → Phase 6 · trening/poziomy → Phase 12 · spanie nocą/routine → Phase 11.

</domain>

<decisions>
## Implementation Decisions

### Ręczne przypisywanie pracowników
- **D-01:** Budynek produkcyjny NIE przypisuje już pracowników automatycznie. Gracz **ręcznie przypisuje** N osadników (0..`maxWorkers`) — przez panel po kliknięciu budynku (D-05). Konsumuje wolną populację (`PopulationManager.UsePopulation`), zwalnia przy odpięciu (`FreePopulation`). Zastępuje obecny auto-assign w `ProductionBuilding.Update()` (linie 40-60).
- **D-02:** Produkcja **skaluje się** z liczbą przypisanych: 0 = nie produkuje; więcej pracowników = szybciej (formuła: rate ∝ workers LUB interval / workers — **Claude's discretion**, placeholder, balans w Phase 13). Każdy budynek ma `maxWorkers` (`SerializeField` w `BuildingData`).

### Licznik populacji (przeróbka)
- **D-03:** HUD pokazuje **wolnych/nieprzypisanych** + **total** + **rozbicie na role** (np. „Wolni: Z | Wojownicy: X | Zbieracze: Y | …"). Obecnie `currentPopulation` maleje gdy budynek bierze pracownika — mylące. Po zmianie: jasny podział wolni vs przypisani-wg-roli. **Uwaga:** `HUDController.cs` jest w **Windows-1250** — populacyjny licznik z rolami zrobić jako osobny komponent / ostrożnie (jak DayNightDisplay), nie psując kodowania. Rola wynika z typu budynku/jednostki do której osadnik przypisany.

### Koszary + rekrutacja
- **D-04:** Koszary = nowy `BuildingData` asset (koszt drewno+kamień, gridSize ~2×2, `maxWorkers` = max wojowników). „Rekrutuj" = `UsePopulation(1)` + zasoby → osadnik przypisany jako **wojownik** do tych Koszar (licznik „Wojownicy: N"), **nie spawnowany na grid** (wychodzi dopiero w raidzie, Phase 5). Wiele Koszar OK, każde własny licznik + limit.

### UX zaznaczania budynku
- **D-05:** Klik w **postawiony** budynek → panel (przy budynku lub w HUD) z przypisywaniem pracowników (+/-) oraz — dla Koszar — „Rekrutuj wojownika" + koszt. **Mechanizm zaznaczania budynku do zbadania w research** (czy w ogóle istnieje klik-w-budynek — prawdopodobnie nie, do dodania). Feedback przy braku zasobów/populacji: przycisk disabled LUB log „Brak zasobów/populacji" (discretion).

### Hook śmierci → ranni (domknięcie odłożonego z Phase 3 / COMBAT-04)
- **D-06:** Śmierć jednostki (Phase 3 `Destroy`) emituje zdarzenie (np. `OnUnitDied(role)`); `PopulationManager` **zmniejsza aktywną populację** i **inkrementuje licznik „ranni/w leczeniu"**. W Phase 4 ranny NIE wraca jeszcze do puli (to robi Phase 4.1) — tu tylko hook + widoczny licznik rannych. **To zmienia COMBAT-04**: nikt nie ginie na stałe (wcześniej „wojownik przepada") — pełne odradzanie w Phase 4.1.

### Claude's Discretion
- Formuła skalowania produkcji; mechanizm zaznaczania budynku + forma panelu; kształt zdarzenia śmierci (event w `Unit`/`PopulationManager`); jak role są liczone (po typie przypisanego budynku/jednostki).

</decisions>

<canonical_refs>
## Canonical References
- `.planning/ROADMAP.md` §"Phase 4" — oryginalne success criteria (DEF-01..03, UI-06) — rozszerzone tym kontekstem
- `.planning/REQUIREMENTS.md` §"Defense — Koszary" (DEF-01..03), §UI-06 — oraz COMBAT-04 (do zmiany: śmierć → leczenie)
- `.planning/phases/04.1-leczenie-odradzanie-szpital/04.1-CONTEXT.md` — **faza zależna**: leczenie/odradzanie + Szpital buduje na modelu populacji + hooku śmierci stąd
- `.planning/PROJECT.md` §Key Decisions (wojownik = mieszkaniec przypisany do Koszar; analogicznie do Zbieraczy)
- Kod:
  - `Assets/Scripts/Production/ProductionBuilding.cs` — **rework**: auto-assign (L40-60) → ręczne przypisywanie + skalowanie produkcji
  - `Assets/Scripts/Core/PopulationManager.cs` — `UsePopulation/FreePopulation/HasFreePopulation`, `currentPopulation/usedPopulation`; **rozbudować** o role + licznik rannych + hook śmierci
  - `Assets/Scripts/Buildings/BuildingData.cs` — dodać `maxWorkers`; nowy asset Koszary; `Assets/Scripts/Buildings/Building.cs`
  - `Assets/Scripts/Buildings/BuildingSystem.cs` — placement + (research) klik-w-budynek/selekcja
  - `Assets/Scripts/UI/HUDController.cs` — **Win-1250, nie edytować bezpośrednio**; licznik populacji z rolami jako osobny komponent
  - `Assets/Scripts/Units/{Unit,Warrior}.cs` — śmierć (Phase 3) → hook; warrior przypisany do Koszar

</canonical_refs>

<code_context>
## Existing Code Insights
- **`PopulationManager`** ma już `currentPopulation`(wolni)/`usedPopulation`(zajęci)/`maxPopulation` + `UsePopulation/FreePopulation` — baza pod ręczne przypisywanie; rozbudować o role + ranni.
- **`ProductionBuilding`** ma `populationRequired` + auto-assign w Update — to zamieniamy na ręczne (0..max) + skalowanie.
- **`BuildingData`** SO — wzorzec dla Koszar; dodać `maxWorkers`.
- **HUDController.cs = Windows-1250** — licznik populacji z rolami jako osobny komponent (jak ClockDisplay/DayNightDisplay), by nie psuć kodowania.
- **Brak (prawdopodobnie) klik-w-budynek/selekcji** — do zbadania w research; potrzebne dla panelu przypisywania/rekrutacji.

### Build / Test
- Manualny play-mode. Test: postaw budynek produkcyjny → przypisz/odepnij pracowników → produkcja skaluje; licznik populacji pokazuje wolnych+role; postaw Koszary → rekrutuj → „Wojownicy: N", populacja wolna maleje; zabij jednostkę (Phase 3 walka) → populacja maleje + licznik rannych rośnie.

</code_context>

<specifics>
## Specific Ideas
- Model „przypisz ludzi ręcznie" ma być **jednolity** dla wszystkich budynków pracy — produkcyjne i Koszary używają tego samego mechanizmu (Koszary = budynek, gdzie przypisany osadnik staje się wojownikiem).
- Licznik populacji z rolami to też lepszy feedback pod całą grę (widać X wojowników/Y zbieraczy/Z wolnych).
- Hook śmierci celowo minimalny w Phase 4 (tylko licznik rannych) — pełna pętla leczenia w Phase 4.1.

</specifics>

<deferred>
## Deferred Ideas
- **Leczenie rannych → powrót do puli (dom 2 dni) + Szpital (1 dzień, 2 sloty + 1 pracownik, transfer progresu)** → **Phase 4.1**.
- Wychodzenie wojowników z Koszar bronić → Phase 5. Trening/poziomy → Phase 12. Spanie/routine nocą → Phase 11.

</deferred>

---

*Phase: 04-koszary-rekrutacja-wojownik-w (rozszerzona: zarządzanie osadnikami + Koszary)*
*Context gathered: 2026-05-29*
