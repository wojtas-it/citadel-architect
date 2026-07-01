# 🛠️ MASTER SETUP — wszystko do zrobienia w Unity (jeden przebieg)

> Kompletna lista: każdy **asset do stworzenia**, **GameObject/komponent do dodania** i **pole do podpięcia**, żeby cały milestone Defense Loop działał i był gotowy do testów. Rób grupami 0→7. Testy per faza: `docs/UNITY-GUIDE.md` (sekcje A-K).
>
> **Legenda:** ➕ stwórz · 🔧 dodaj komponent · 🔗 podepnij SerializeField · 🖱️ przycisk/onClick
> Część (Phase 4/4.1/10) masz już zrobioną i przetestowaną — tu jest **wszystko**, żebyś mógł zweryfikować braki.

---

## 0. NAJPIERW — kompilacja
- [ ] Odśwież Unity, poczekaj na kompilację, **Console = 0 błędów**. (Naprawiony błąd `FlagPlacement.IsValidCell`.) Jeśli coś wyskoczy → wklej Claude'owi.

---

## 1. Osadnicy (Phase 4.2) — fundament ruchu
- [ ] ➕ Pusty GameObject **`SettlerRegistry`** → 🔧 `SettlerRegistry`
  - 🔗 `Homeless Fallback Cell` = `(-1,-1)` (auto-środek) lub konkretna komórka
  - 🔗 `Settlers Per Frame` = `6` · `Verbose Log` = ✓ (na testy)
- [ ] Postaw min. **1 Dom** (`House.asset` istnieje) → spawnuje cywili.

## 2. Raid (Phase 5)
- [ ] ➕ GameObject **`RaidConfig`** (lub na istniejącym managerze) → 🔧 `RaidConfig` (domyślne wartości OK)
- [ ] 🖱️ Przycisk **„Wywołaj najazd"** — istnieje z Phase 1 (`RaidButtonHandler`); teraz odpala prawdziwy RaidEvent (nic nie zmieniasz).
- [ ] ➕ GameObject **`FlagPlacement`** (singleton) → 🔧 `FlagPlacement` *(flaga rally; opcjonalnie `flagSprite`)*
- [ ] *(opcjonalnie)* 🔧 `WarriorLabel` na prefab wojownika (L1/L2/L3) — albo pomiń, dorabia się sam przy spawnie.

## 3. Cywile w raidzie (Phase 6)
- [ ] ➕ GameObject **`CivilianRaidController`** → 🔧 `CivilianRaidController` (bez wiringu).

## 4. Typy wrogów + auto-raid (Phase 8) — ⚠️ KLUCZOWE, bez tego raid = 1 fallback-wróg
- [ ] ➕ Folder `Assets/Scripts/Units/Data/`, w nim **3 assety** (PPM → Create → **Citadel → Enemy Data**):

| pole | **Wilk** | **Łucznik** | **Miecznik** |
|------|------|---------|------|
| enemyName | Wilk | Łucznik | Miecznik |
| label | wilk | łucznik | tank |
| maxHP | 15 | 20 | 30 |
| damage | 3 | 5 | 7 |
| secondsPerCell | 0.4 | 0.6 | 0.8 |
| attackInterval | 1 | 2 | 1.5 |
| attackRange | 1 | 4 | 1 |
| isRanged | ☐ | ☑ | ☐ |
| color | czerwony | czerwony | czerwony |
| shape | (inny) | (inny) | (inny) |

- [ ] Na komponencie **`RaidConfig`**:
  - 🔗 `fallbackType` = `Wilk`
  - 🔗 `mixSchedule` (Size=4): raid 1→{Wilk100} · raid 3→{Wilk60,Łucznik30,Miecznik10} · raid 5→{Wilk40,Łucznik35,Miecznik25} · raid 7→{Wilk25,Łucznik40,Miecznik35}
- [ ] ➕ GameObject **`RaidScheduler`** (lub na obiekcie RaidConfig) → 🔧 `RaidScheduler` (graceDays=3, defaulty OK)

## 5. Ranged (Phase 9)
- [ ] Działa od razu gdy Łucznik (z pkt. 4) ma `isRanged=true`.
- [ ] *(opcjonalnie)* 🔗 `shotLineMaterial` (inaczej fallback) · `impactPrefab` (particle trafienia).

## 6. Trening (Phase 12) — w panelu Koszar (ten z Phase 4)
- [ ] 🖱️ Dodaj przycisk **„Trenuj"** (obok Rekrutuj/Flaga) → 🔗 `BuildingPanelController.trainButton`
- [ ] ➕ TMP koszt/poziom → 🔗 `trainCostText` (lub `trainingInfoText`)
- [ ] ➕ UI **Image (Type=Filled)** pasek postępu → 🔗 `trainProgressFill`
- [ ] 🖱️ Dodaj przycisk **„Flaga"** (z pkt. 2) → 🔗 `BuildingPanelController.flagButton` *(jeśli jeszcze nie ma)*

## 7. UI raidu + Game Over (Phase 7) — UI-heavy
- [ ] 🔧 `CitadelHealthBar` na GameObject **Cytadeli** → 🔗 `citadelHealth` (jej `Health`), `citadelTransform`, `citadelRenderer`, `offset≈(0,1.5,0)`
- [ ] ➕ TMP liczniki (HUD, sibling HUDController) w `root` → 🔧 `RaidCounterDisplay` → 🔗 `label`+`root`
- [ ] ➕ duży wyśrodkowany TMP w `root` → 🔧 `RaidWarningDisplay` → 🔗 `label`+`root`
- [ ] 🔧 `RaidLogReporter` na managerze → 🔗 `citadelHealth`
- [ ] ➕ fullscreen **Canvas** „GameOver": ciemne tło (Raycast Target ✓) + tekst + 2 przyciski
  - 🔧 `GameOverPanel` → 🔗 `panelRoot`, `sceneLoader` · `menuSceneName="MainMenu"` (już w Build Settings)
  - 🖱️ „Restart scenariusza" onClick → `GameOverPanel.OnClickRestart`
  - 🖱️ „Powrót do menu" onClick → `GameOverPanel.OnClickMenu`

---

## ✅ Gdy 0-7 gotowe → pełny test integracyjny
Skróć do testów: `DayNightCycle.dayDuration/nightDuration` ~10s, `HealingManager.dayLengthSeconds` ~10s. Hot-keys: `1/2/3` spawn, `N` skok pory.

Scenariusze (pełne w `docs/UNITY-GUIDE.md` Sekcja K): raid w dzień / w nocy / bez wojowników / z lvl3 / auto-raid po grace / Susza-lock; B1 placement; 30+ jednostek FPS≥30.

**Minimum „grywalne"**: pkt 0 + 1 + 2 + 4 (assety!) → masz pełny raid z typami wrogów, wojownikami i flagą. Reszta (6,7,12) dokłada cywili, UI i trening.
