# TODO - Citadel Architect

## 🔥 DZISIAJ (23.05) - GRAFIKA

- [ ] Sprawdzić obecny kod GridManager - jak działa cellSize
- [ ] Sprawdzić BuildingPrefab - jaki ma scale
- [ ] Zaimportować Isometric Pathways do Unity
- [ ] Setup Tilemap dla tła (trawa)
- [ ] Przypisać sprite'y z Medieval Buildings do budynków:
  - [ ] Cytadela
  - [ ] Dom
  - [ ] Pole Zboża
  - [ ] Tartak
  - [ ] Kamieniołom
  - [ ] Zbieracze
- [ ] Dostroić proporcje (cellSize, sprite scale, tilemap)
- [ ] Test kolizji - naprawić jeśli potrzeba

---

## 📦 JUTRO (24.05) - BUDYNKI

### Pozyskiwanie
- [ ] Kopalnia - 12 Drewna, +1 Żelazo/8s, 3 prac
- [ ] Chata Rybacka - 8 Drewna, +1 Ryby/6s, 2 prac

### Przetwarzanie  
- [ ] Młyn - 15 Drewna + 10 Kamienia, Zboże→Mąka (1:1, 4s), 1 prac
- [ ] Piekarnia - 20 Drewna + 15 Kamienia, Mąka→Chleb (1:1, 5s), 2 prac
- [ ] Browar - 25 Drewna + 20 Kamienia, Zboże+Deski→Piwo (2+1:1, 8s), 2 prac
- [ ] Kuźnia - 30 Drewna + 25 Kamienia, Żelazo+Drewno→Narzędzia (2+1:1, 10s), 3 prac
- [ ] Wędzarnia - 18 Drewna, Ryby+Drewno→Wędzone Ryby (2+1:1, 7s), 1 prac
- [ ] Przetwórnia - 15 Drewna, Jagody→Dżem (2:1, 6s), 1 prac
- [ ] Kamieniołom Zaawansowany - 40 Drewna + 30 Kamienia, Kamień+Narzędzia→Kamienne Bloki (3+1:1, 12s), 4 prac

### Infrastruktura
- [ ] Magazyn - 25 Drewna + 20 Kamienia, +200 pojemności, 0 prac
- [ ] Studnia - 15 Drewna + 10 Kamienia, +10% morale, 0 prac
- [ ] Ratusz - 50 Drewna + 40 Kamienia, wymagany dla scenariuszy, 0 prac
- [ ] Droga - 2 Kamienia, bonus prędkości (opcjonalne)
- [ ] Rynek - 35 Drewna + 30 Kamienia, handel (opcjonalne)
- [ ] Wieża Strażnicza - 30 Drewna + 25 Kamienia, podgląd zdarzenia, 1 prac

---

## ⚡ JUTRO (24.05) - ZDARZENIA

- [ ] Pożar - niszczy 1 losowy budynek produkcyjny (instant)
- [ ] Plaga szkodników - -30% Zboża i Jagód (instant)
- [ ] Surowa zima - -30% wydajności, +50% zużycia Chleba (240s)
- [ ] Zalanie kopalni - Kopalnia OFF (120s)
- [ ] Dobry połów - Chata +100% (120s, pozytywne)
- [ ] System losowania - co 3-5 min, max 1 aktywne

---

## 🎮 JUTRO (24.05) - SCENARIUSZE

- [ ] ScenarioManager - cele, monitoring, win/lose
- [ ] Tutorial - 20 Chlebów, bez zdarzeń, bez limitu
- [ ] Pierwsza Zima - 50 Chlebów + 20 Piw w 15 min
- [ ] Scenariusz 3 - morale >50% przez 20 min

---

## 🧠 JUTRO (24.05) - MORALE

- [ ] MoraleSystem - podstawowa mechanika
- [ ] Wpływ na wydajność (80-100%: +20%, 0-24%: odpływ)
- [ ] UI - wyświetlanie morale w HUD

---

## 🎨 JUTRO (24.05) - UI

- [ ] PauseMenu - ESC już działa, trzeba UI
- [ ] EndScreen - wygrana/przegrana
- [ ] Przyciski menu (Resume, Restart, Main Menu)

---

## OPCJONALNE (jeśli zostanie czas)

- [ ] Tilemap zamiast LineRenderer siatki
- [ ] Animacje budynków (dymy z kominów?)
- [ ] Dźwięki (kliknięcia, budowanie)
- [ ] Tutorial tooltips
- [ ] Save/Load (chyba nie zdążymy)
