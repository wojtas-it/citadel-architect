# CITADEL ARCHITECT - Status Projektu

**Deadline: 25 maja 2026 (Sprint 3)** - ZA 2 DNI!

## ✅ CO DZIAŁA (Sprint 1+2, ~75-80%)

### Core Systems
- [x] GridManager - siatka 20×20, izometryczna, raycast
- [x] BuildingSystem - stawianie (LMB), usuwanie z refundem (RMB)
- [x] ResourceManager - 14 zasobów, eventy
- [x] GameManager - stany gry, pauza (ESC)
- [x] GameClock - timer MM:SS
- [x] PopulationManager - current/max/used population
- [x] ProductionSystem - timery, 4 łańcuchy (Zboże, Drewno, Kamień, Jagody)
- [x] GameEventSystem - framework, Susza 120s
- [x] UIManager - HUD, eventy, log, zegar
- [x] SceneFlow - MainMenu → ScenarioSelect → GameScene

### Budynki (6/20)
- [x] Cytadela - punkt centralny
- [x] Dom - +5 populacji
- [x] Pole Zboża - +1 Zboże/5s, 1 pracownik
- [x] Tartak - +1 Drewno/6s, 2 pracowników
- [x] Kamieniołom - +1 Kamień/7s, 3 pracowników
- [x] Zbieracze - +1 Jagody/4s, 1 pracownik

### Zdarzenia (1/6)
- [x] Susza - 120s, blokuje Zboże/Jagody

---

## 🚨 PILNE PROBLEMY DO NAPRAWY

### Grafika (KRYTYCZNE)
- [ ] **Budynki za małe** - cellSize vs sprite scale
- [ ] **Wszystkie budynki identyczne** - jeden sprite dla wszystkich typów
- [ ] **Siatka nie pasuje do terenu** - proporcje
- [ ] **Czarne tło** - brak kafelków trawy
- [ ] **Kolizje niestabilne** - budynki się nakładają

### Assety
- [x] Medieval Buildings - zaimportowane w Assets/Buildings/
- [ ] Isometric Pathways - pobrane, NIE zaimportowane (teren!)
- [ ] Peaceful Isometric - pobrane, wymaga slice

---

## 📋 DO ZROBIENIA (Sprint 3 - TERAZ)

### Priorytet 1 - Grafika (dzisiaj)
- [ ] Zaimportować Isometric Pathways do Unity
- [ ] Stworzyć tło z kafelków trawy
- [ ] Przypisać różne sprite'y do 6 istniejących budynków
- [ ] Dostroić cellSize vs rozmiar sprite'ów
- [ ] Naprawić kolizje

### Priorytet 2 - Budynki (jutro rano)
- [ ] Kopalnia (Żelazo)
- [ ] Chata Rybacka (Ryby)
- [ ] Młyn (Zboże→Mąka)
- [ ] Piekarnia (Mąka→Chleb)
- [ ] Browar (Zboże+Deski→Piwo)
- [ ] Kuźnia (Żelazo+Drewno→Narzędzia)
- [ ] Wędzarnia (Ryby+Drewno→Wędzone Ryby)
- [ ] Przetwórnia (Jagody→Dżem)
- [ ] Kamieniołom Zaawansowany (Kamień+Narzędzia→Kamienne Bloki)
- [ ] Magazyn (pojemność)
- [ ] Studnia (bonus morale)
- [ ] Ratusz
- [ ] Droga
- [ ] Rynek
- [ ] Wieża Strażnicza (podgląd zdarzenia)

### Priorytet 3 - Mechaniki (jutro popołudnie)
- [ ] 5 brakujących zdarzeń (Pożar, Plaga, Zima, Zalanie, Dobry połów)
- [ ] System losowania zdarzeń (3-5 min)
- [ ] ScenarioManager - cele win/lose
- [ ] MoraleSystem - wpływ na wydajność
- [ ] PauseMenu + EndScreen UI

### Priorytet 4 - Scenariusze (jutro wieczór)
- [ ] Tutorial - 20 Chlebów, bez zdarzeń
- [ ] Pierwsza Zima - 50 Chlebów + 20 Piw w 15 min
- [ ] Scenariusz 3 - morale >50% przez 20 min

---

## 🎯 STRATEGIA

1. **DZISIAJ (23.05)** - Naprawić grafikę, gra musi wyglądać dobrze
2. **JUTRO (24.05)** - 14 budynków + mechaniki + scenariusze
3. **25.05 (deadline)** - Ostatnie poprawki, testy, oddanie

---

## 📝 NOTATKI

- Użytkownik chce ELASTYCZNOŚCI - instrukcje nie są bezwzględne
- Priorytet: gra ma być zajebista, nie idealnie według spec
- Oszczędzamy tokeny - używamy tego pliku zamiast czytać cały kod
