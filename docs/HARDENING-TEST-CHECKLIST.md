# Hardening raidów + Piekarnia — checklist testów (branch `piotr/dev`)

Zmiany scalone do `piotr/dev` (2 merge): **raid robustness** (Fix 1-4) + **Piekarnia** (łańcuch zboże→chleb).
Najpierw KROKI W EDYTORZE (raz), potem SCENARIUSZE w Play. Jak coś nie działa → **wklej Console log**.

---

## A. Kroki w edytorze (zrób raz, przed testem)

1. **Otwórz projekt, poczekaj na rekompilację. Oczekiwane: 0 błędów.** Jak są błędy CS → wklej je, nie idź dalej.
2. **Utwórz asset Piekarni:** menu `Tools > Citadel > Create Piekarnia Asset`. Powstaje `Assets/Scripts/Buildings/Data/Piekarnia.asset` (pomarańczowy placeholder). Bezpieczne do ponownego kliknięcia.
3. **Zarejestruj Piekarnię w systemie budowania (edycja sceny):** zaznacz GameObject **BuildingSystem** → Inspector → pole **Available Buildings** → zwiększ Size o 1 → przeciągnij `Piekarnia.asset` do nowego slotu.
4. **Dodaj przycisk Piekarni do menu budowania (edycja sceny/UI):** skopiuj istniejący przycisk producenta (np. **Tartak**), zmień napis na „Piekarnia", a w jego `OnClick` ustaw `BuildingSystem.SetBuildingType` z argumentem dokładnie `Piekarnia`.
5. **Auto-panel + mix:** uruchom `Tools > Citadel > Setup Defense Loop`. W Console szukaj `BuildingPanelController auto-created...` (Fix 4) — to znaczy że panel z przyciskami Trenuj/Flaga się utworzył (lub że znalazł istniejący).
6. **Mix od raidu #1 (Fix 3):** Twoja scena ma już zapisany `mixSchedule`, więc nowy default sam się nie nadpisze. Wybierz: **RaidManager → RaidConfig → mixSchedule → Size = 0**, potem ponownie `Setup Defense Loop` (przebuduje mix z wariantami), **ALBO** ręcznie ustaw pierwszy bracket (`fromRaidNumber = 1`) na Wilk 70 / Łucznik 20 / Miecznik 10. Sprawdź też że `RaidConfig.fallbackType` wskazuje na EnemyData **Wilk**.
7. **Ctrl+S** (zapis sceny).

---

## B. Scenariusze w Play

### Test 1 — Mix typów wrogów + wizual (Fix 1 + Fix 3)
- Postaw Cytadelę + 2 Domy. Kliknij **Wywołaj najazd**.
- ✅ Oczekiwane: **czerwone kształty** maszerują z JEDNEJ krawędzi: Kwadrat=Wilk, Trójkąt=Łucznik, Romb=Miecznik — każdy z labelem; rozstawione wzdłuż krawędzi.
- ❌ Błąd: widać tylko szare/niebieskie kwadraty (brak wrogów) · czerwone kwadraty BEZ kształtu/labela (mix/fallback niepodpięty) · log `nie wyspawnowano zadnego wroga`.

### Test 2 — Anty-klastrowanie spawnu (Fix 2)
- Obserwuj moment spawnu wrogów.
- ✅ Oczekiwane: wrogowie na RÓŻNYCH komórkach wzdłuż krawędzi (nie kupka na jednym polu).
- ❌ Błąd: wszyscy na jednym polu · spam `komorka (x,y) zajeta przez jednostke -- nie spawnowano` (pojedyncze przy ciasnej mapie są OK).

### Test 3 — Łucznik strzela z dystansu
- **Wymaga Cytadeli.** Zrekrutuj 1-2 wojowników (cel dla łucznika). Wywołaj raid (raid #1 ma teraz 20% szansy na Łucznika; albo tymczasowo ustaw `fallbackType = Lucznik`).
- ✅ Oczekiwane: czerwony **Trójkąt** zatrzymuje się ~4 pola od celu, co ~2s **czerwona linia** błyska do celu, HP celu spada. Log `Lucznik strzela...`.
- ❌ Błąd: trójkąt wchodzi w zwarcie i nie strzela (brak Cytadeli / `Configure` pominięte) · HP spada bez linii = kosmetyka URP (OK, obrażenia działają).

### Test 4 — Piekarnia: łańcuch zboże→chleb
- Postaw **Pole Zboża** + przypisz pracownika → `zboze` rośnie. Postaw **Piekarnię** + przypisz pracownika.
- ✅ Oczekiwane: co cykl `zboze` spada, `chleb` rośnie. Gdy `zboze` się skończy → log `Piekarnia: brak zboze` (throttled) i auto-wznowienie gdy zboże wróci.
- ❌ Błąd: `chleb` rośnie BEZ spadku `zboze` (= „darmowy chleb", wejście niepodpięte) · brak produkcji w ogóle (sprawdź czy Piekarnia ma pracownika i czy nie jest noc).

### Test 5 — Trening wojowników (odblokowany przez chleb)
- Z `chleb > 0` (z Piekarni), **w dzień** zaznacz Koszary → przycisk **Trenuj** aktywny, „Koszt: 3 chleba". Kliknij.
- ✅ Oczekiwane: pasek postępu ~10s → `Trening zakonczony — poziom Koszar 2`, koszt → 6. Drugi trening → L3 → „Maks. poziom", przycisk nieaktywny. Wojownicy wystawieni w raidzie po L2/L3 mają wyższy pasek HP (60/75 zamiast 50).
- ❌ Błąd: Trenuj wyszarzony (brak chleba / noc / brak panelu) · brak przycisku Trenuj (Fix 4 nie utworzył panelu — sprawdź log z kroku A5).

### Test 6 — Auto BuildingPanel (Fix 4)
- Po `Setup Defense Loop` Console: `BuildingPanelController auto-created...` (lub znalazł istniejący). Kliknięcie w budynek pokazuje panel z przyciskami.
- ❌ Błąd: panel się nie pokazuje / przyciski nie działają → możliwe niezgodne nazwy pól w `SetObjectRef` (wklej Console — to szybki fix).

---

## Znane zastrzeżenia (nie-blokujące)
- Linia strzału łucznika może być niewidoczna na URP — **obrażenia i tak trafiają** (hitscan).
- Fix 4 podpina pola panelu po nazwach (`SerializedObject`); jeśli któraś nazwa pola w `BuildingPanelController` jest inna, panel się nie zepnie — objawi się w Teście 6, naprawimy z logu.

## Po testach
Potwierdź co działa / co nie (z logami). Naprawimy resztki, a **na koniec dnia** scalimy `piotr/dev` + branch Filipa → `master`.
