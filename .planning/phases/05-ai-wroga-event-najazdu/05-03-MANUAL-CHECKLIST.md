# 05-03 — Manual Checklist (Human)

> FLAG RALLY: gracz kieruje wojownikami przez flage zbiorki. CODE done; ponizej kroki dla czlowieka (Unity scena/panel wiring + play-test). NIE oznaczam jako verified — to robi czlowiek.

## A. Scena / wiring (jednorazowo)

- [ ] **FlagPlacement**: dodaj komponent `FlagPlacement` na obiekt sceny (np. ten sam co `BuildingSystem`/`BuildingSelector`, albo nowy GameObject "FlagPlacement"). Singleton — wystarczy JEDNA instancja. Bez niego przycisk "Flaga" zaloguje warning i nic nie zrobi.
- [ ] **Przycisk "Flaga" w panelu Koszar**: w panelu `BuildingPanelController` dodaj UI Button "Flaga" (obok "Rekrutuj") i przypisz go do pola `flagButton` w inspektorze. Skrypt sam pokazuje/chowa go tylko dla Koszar (role==Warrior) i podpina onClick.
- [ ] (opcjonalnie) `RallyController` NIE wymaga recznego dodania — `FlagPlacement.BeginPlacement` dodaje go leniwie do Koszar przy pierwszym kliku "Flaga". Mozna dodac recznie, jesli chcesz ustawic `flagColor`/`flagScale` per-Koszary w inspektorze.
- [ ] (opcjonalnie) Tint/skala markera flagi: pola `flagColor`/`flagScale` na `RallyController` oraz `ghostColor`/`ghostScale` na `FlagPlacement`. Domyslnie zolty kwadrat (placeholder — finalna grafika pozniej).

## B. Play-test — podstawowy rally

- [ ] Postaw Koszary, zrekrutuj >=1 wojownika, odpal raid (wojownicy sie materializuja).
- [ ] Kliknij Koszary -> panel pokazuje przycisk **Flaga**.
- [ ] Kliknij **Flaga** -> ghost flagi (zolty kwadrat) chodzi za mysza; panel zaznaczenia sie zamyka.
- [ ] **Lewy klik** na komorce -> flaga zostaje postawiona (marker), tryb stawiania konczy sie.
- [ ] Wojownicy TYCH Koszar maszeruja do flagi (nie do Cytadeli).

## C. Play-test — en-route aggro (wrog po drodze)

- [ ] Postaw flage tak, by miedzy wojownikami a flaga byl wrog -> wojownik najpierw atakuje wroga (zatrzymuje sie, walczy), a po jego smierci RESUME marsz do flagi.
- [ ] Wrog daleko od trasy (poza `rallyEngageRadius`) NIE odciaga wojownika od flagi.

## D. Play-test — overwrite / clear

- [ ] Postaw NOWA flage dla tych samych Koszar -> stara flaga znika, wojownicy ida do nowej (overwrite).
- [ ] **Prawy klik na postawionej fladze** -> flaga znika, wojownicy wracaja do domyslnej obrony (Cytadela / najblizszy wrog).
- [ ] **Prawy klik gdzie indziej** (na budynku, nie na fladze) -> nadal usuwa budynek jak dotad (flaga nie psuje usuwania).
- [ ] **Lewy klik przy stawianiu flagi** NIE zaznacza budynku pod kursorem (arbitracja: tryb flagi wygrywa).
- [ ] Prawy klik W TRAKCIE stawiania flagi = anuluj (flaga nie zostaje postawiona).

## E. Play-test — wiele Koszar (niezalezne druzyny)

- [ ] Dwa Koszary, kazde z wojownikami. Ustaw flage A dla Koszar 1 i flage B dla Koszar 2.
- [ ] Wojownicy Koszar 1 ida do flagi A, wojownicy Koszar 2 do flagi B — niezaleznie.
- [ ] Skasowanie flagi A (prawy klik) NIE rusza flagi B ani wojownikow Koszar 2.

## F. Play-test — raid end cleanup

- [ ] Po koncu raidu (wszyscy wrogowie martwi LUB timeout) wszystkie flagi/markery znikaja (RaidEvent.OnEnd -> ClearAll).
- [ ] Nastepny raid startuje w domyslnej obronie, dopoki nie postawisz flag ponownie.

## G. Uwagi

- Flaga NIE blokuje pathfindingu (brak rezerwacji gridu) i nie ma kosztu — to czysty marker celu.
- `rallyEngageRadius` (WarriorAI, domyslnie 6) < `aggroRadius` (domyslnie 50), zeby flaga dominowala na dystans a wrog "po drodze" byl jednak zwalczany.
- `clearClickTolerance` (FlagPlacement, domyslnie 0) — promien tolerancji trafienia prawym klikiem w komorke flagi; zwieksz jesli trafienie 1-w-1 jest niewygodne.
- Marker flagi: kolorowy kwadrat generowany w kodzie (placeholder), sortingOrder 90 (pod jednostkami, nad budynkami).
