# Citadel Architect

Izometryczny (2:1) city-builder w Unity (C#) z warstwą **obrony osady** (Defense Loop): budujesz osadę na siatce, zarządzasz osadnikami i łańcuchami produkcji, a w nocy/podczas najazdów bronisz Cytadeli.

Projekt zaliczeniowy „Tworzenie gier II" 2025/2026 — zespół: **Filip Wojtasiński (37747)**, **Piotr Mól (36395)**.

---

## 🛠️ Środowisko / jak uruchomić

| | |
|---|---|
| **Silnik** | Unity **6000.2.7f2** (Unity 6) — dokładnie ta wersja (patrz `ProjectSettings/ProjectVersion.txt`) |
| **Język** | C# (klasyczny MonoBehaviour, bez ECS/DOTS) |
| **Render** | 2D, izometria 2:1 |
| **Platforma dev** | Windows (projekt powstał na Win 11) |

### Kroki
1. Zainstaluj **Unity Hub** + edytor **6000.2.7f2** (Unity 6). Inna wersja może wymusić upgrade projektu.
2. W Unity Hub → **Add** → wskaż katalog repo (ten z folderami `Assets/`, `ProjectSettings/`, `Packages/`).
3. Otwórz projekt. Unity samo odbuduje folder `Library/` (nie ma go w repo — jest w `.gitignore`).
4. Otwórz scenę **`Assets/Scenes/GameScene.unity`**.
5. Naciśnij **Play**.
   - Pierwszy krok w grze: postaw **Cytadelę** (ghost preview, lewy klik). Potem z menu budowania stawiaj Dom / Pole Zboża / Tartak / Kamieniołom / Koszary / Szpital.

> Jeśli teksty TMP są niewidoczne: **Window → TextMeshPro → Import TMP Essential Resources**.

### Sterowanie (skrót)
- **Lewy klik** — postaw budynek (w trybie stawiania) / zaznacz postawiony budynek (panel).
- **Prawy klik** — anuluj stawianie / usuń budynek / skasuj flagę rally.
- Klik **Koszary** → panel: *Rekrutuj* wojownika, *Trenuj*, *Flaga* (rally).
- Klik budynek produkcyjny → panel: **+/−** przypisz pracowników (produkcja skaluje się z liczbą).
- Przycisk **„Wywołaj najazd"** — ręczny raid. **„Wywołaj suszę"** — zdarzenie Susza.
- Debug: **1/2/3** spawn Cywil/Wojownik/Wróg pod myszą · **N** przeskocz porę dnia.

### Narzędzie szybkiej konfiguracji sceny
`Tools → Citadel → Setup Defense Loop` — jednym kliknięciem tworzy assety wrogów (EnemyData) + managery + UI raidu. Szczegóły: `docs/AUTOSETUP-README.md`.

---

## 🎮 Co jest w grze (milestone „Defense Loop")

- **Osadnicy fizyczni** — chodzą dom↔praca; rano do pracy, noc do domów (spanie), bezdomni tracą morale.
- **Ekonomia** — ręczne przypisywanie pracowników (skaluje produkcję); łańcuch zasobów; Dom = miejsca mieszkalne.
- **Koszary** — rekrutacja wojowników, **trening** (poziomy 1-3 za chleb), **flaga rally** (kierowanie obroną).
- **Szpital** — leczenie rannych (nikt nie ginie na stałe; dom 2 dni / Szpital 1 dzień).
- **Najazdy** — 3 typy wrogów (Wilk / Łucznik / Miecznik), budżet rosnący z czasem, auto-trigger; wrogowie atakują Cytadelę.
- **Obrona** — wojownicy bronią; cywile chowają się lub bronią gdy brak wojowników; łucznicy strzelają z dystansu.
- **Cykl dzień/noc** — produkcja stoi w nocy; raid możliwy o każdej porze.
- **UI raidu + Game Over** — pasek HP Cytadeli, liczniki, ekran końca.

---

## 📁 Struktura

```
Assets/Scripts/
├── Buildings/    budynki, WorkerSlots (praca), Koszary/Szpital, panele
├── Combat/       IDamageable, Health, RangedAttack
├── Core/         managery: Population, DayNightCycle, Healing, SettlerRegistry, GameManager, SceneLoader
├── Events/       GameEventSystem (Strategy), Drought/Raid, RaidConfig, RaidScheduler
├── Grid/         GridManager (siatka + occupancy)
├── Pathfinding/  Pathfinder (A*)
├── Production/   ProductionBuilding
├── UI/           HUD, paski HP, panele raidu, Game Over
├── Units/        Unit + Civilian/Warrior/Enemy, AI, spawner, flaga rally
└── Editor/       DefenseLoopSetup (Tools menu)
```

## 📚 Dokumentacja w repo
- `docs/CHANGELOG.md` — pełny changelog milestone (47 nowych + 9 zmienionych skryptów).
- `docs/CHANGELOG-DIFFS.md` — surowy diff zmienionych plików.
- `docs/UNITY-GUIDE.md` / `docs/UNITY-SETUP-MASTER.md` — setup sceny + scenariusze testowe.
- `.planning/` — artefakty planistyczne (roadmap, fazy, konteksty).

---

## ⚠️ Stan
Rdzeń gry (budowanie, ekonomia osadników, dzień/noc, raid, walka, obrona) przetestowany i działa. Część elementów (typy wrogów w mixie, ranged, trening, Game Over UI) jest **code-complete** i wymaga dograń/testów w scenie — patrz `docs/UNITY-GUIDE.md`. Balans liczb (HP/dmg/koszty) jest na wartościach placeholder, wystawiony jako SerializeField do strojenia.
