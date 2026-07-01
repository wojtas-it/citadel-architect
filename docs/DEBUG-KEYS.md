# Debug Keys (Citadel Architect)

Wszystkie klawisze dzialaja TYLKO w scenie rozgrywki (GameScene). W menu / wyborze
scenariusza sa nieaktywne.

| Klawisz | Akcja                                          | Zrodlo (skrypt)            |
| ------- | ---------------------------------------------- | -------------------------- |
| 1       | Spawn Cywil pod kursorem myszy                 | DebugSpawnInput.cs         |
| 2       | Spawn Wojownik pod kursorem myszy              | DebugSpawnInput.cs         |
| 3       | Spawn Wrog pod kursorem myszy                  | DebugSpawnInput.cs         |
| N       | Przeskocz pore dnia (dzien <-> noc)            | DayNightCycle.cs           |
| V       | Wymus zwyciestwo (pokazuje VictoryScreen)      | DebugWinLoseInput.cs       |
| K       | Wymus przegrana (HP Cytadeli -> 0, GameOver)   | DebugWinLoseInput.cs       |
| O       | Wymus nowy cel dynamiczny (P4)                 | DebugP4Input.cs            |
| P       | Wymus losowe zdarzenie (P4)                    | DebugP4Input.cs            |
| Z       | Skok do dnia przed zima (test zimy)            | DebugP4Input.cs            |
| G       | Wlacz/wylacz podswietlenie siatki izometrycznej| GridManager.cs             |

## Szczegoly

- **1 / 2 / 3** -- jednostka pojawia sie w komorce siatki pod kursorem. Jesli mysz
  jest poza siatka, akcja jest pomijana (log w konsoli).
- **N** -- natychmiastowy przeskok do nastepnej pory dnia. Na switcie dzien -> noc -> dzien
  zwieksza sie licznik dni (uzyteczne do testu warunku zwyciestwa "/ 365" oraz nocy).
- **V** -- wywoluje `WinConditionManager.TriggerVictory()`. VictoryScreen (subskrybent
  `WinConditionManager.OnVictory`) wyswietla ekran zwyciestwa i zatrzymuje czas.
- **K** -- znajduje budynek Cytadela (buildingName == "Cytadela") i zadaje obrazenia
  rowne aktualnemu HP, sprowadzajac je do 0. GameOverOverlay (poll HP <= 0) pokazuje
  ekran przegranej. Statycznego zdarzenia `RaidEvent.OnCitadelDestroyed` nie da sie
  wywolac z zewnatrz -- dlatego uzywamy sciezki HP -> 0, ktora uruchamia ten sam flow.

- **O** -- `ObjectiveManager.DebugSpawnNow()` natychmiast tworzy losowy cel dynamiczny
  (zasob / populacja / wojownicy / budynek) z deadline'em. Baner u gory + wpis w panelu CELE z lewej.
- **Z** -- `DayNightCycle.SetDayNumber(FirstWinterDay-1)` przeskakuje do dnia tuz przed zima. Nastepnie
  nacisnij **N** dwa razy (noc -> swit), aby wejsc w zime o switcie i wyzwolic zimowa konsumpcje chleba.
- **G** -- przelacza widocznosc kontenera `GridLines` (izometryczna siatka diamentow). Przydatne, by
  zobaczyc czysty teren bez nakladki siatki. Klawisz konfigurowalny w `GridManager` (pole `toggleGridKey`).
- **P** -- `RandomEventScheduler.DebugFireNow()` natychmiast odpala losowe zdarzenie z puli
  (Pozar / Snieżyca[zima] / Plaga szczurow / Zaraza / Dzikie zwierzeta / Urodzaj[poza zima] / Kupiec /
  Przybysze / Lagodna pogoda). Jesli slot eventu jest zajety (raid/Susza), proba jest pomijana (log).

## Uwaga o przyciskach debugowych (Susza / Najazd)

Przyciski "Wywolaj susze" i "Wywolaj najazd" w HUD sa widoczne TYLKO w scenariuszu
Prototyp (sandbox). W normalnych scenariuszach susze i najazdy pojawiaja sie automatycznie,
wiec te przyciski sa ukrywane (RaidButtonHandler.cs).
