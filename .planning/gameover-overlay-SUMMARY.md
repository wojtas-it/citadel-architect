# GameOverOverlay - Runtime Lose Screen - SUMMARY

A self-contained GAME OVER / lose screen for Citadel Architect. ONE new file, ZERO scene edits,
ZERO Inspector wiring. Builds the whole overlay in code and bootstraps itself.

- New file: `Assets/Scripts/UI/GameOverOverlay.cs` (+ generated `.cs.meta`)
- No existing file was edited (no RaidEvent.cs, no GameOverPanel.cs, no scene). Pure new-file add =
  clean merge with no conflicts.

## What it does (matches the user requirements)

- PAUSES everything: `Time.timeScale = 0f` on lose.
- GREYS OUT the screen: full-screen black Image at alpha 0.75 (also blocks clicks behind it).
- Centered BOX with:
  - Headline: `PRZEGRALES!`
  - Subtitle: `Cytadela zostala zniszczona.`
  - Multi-line run-stats SUMMARY (see below).
  - Two buttons: `Powtorz rozgrywke` (retry/replay) and `Wyjdz do menu` (exit to menu).

## How it bootstraps (no scene, no wiring)

- `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` -> `Bootstrap()` runs once
  after the first scene loads.
- It creates a hidden `DontDestroyOnLoad` GameObject `"GameOverOverlay (runtime)"` and adds the
  `GameOverOverlay` MonoBehaviour. A static `instance` guard keeps it a singleton across domain reloads.
- On lose it builds, in code: a dedicated Canvas (ScreenSpaceOverlay, sortingOrder 32000) +
  CanvasScaler + GraphicRaycaster, and an EventSystem if `EventSystem.current == null` (so buttons are
  clickable). Then the dim layer, the card, the texts (TextMeshProUGUI), and two UGUI Buttons.
- Buttons work at `Time.timeScale == 0` because UGUI input is timeScale-independent. No scaled-time
  animations are used.

## Which lose event it hooks (static vs instance + fallback)

- PRIMARY: `RaidEvent.OnCitadelDestroyed` - a STATIC `event System.Action`
  (declared `Assets/Scripts/Events/RaidEvent.cs:50`, raised at `RaidEvent.cs:132` when the Citadel HP
  hits 0 during a raid). Subscribed EXACTLY like the existing `GameOverPanel.cs`:
  `RaidEvent.OnCitadelDestroyed += Show;` in `OnEnable`, `-=` in `OnDisable`.
- SAFETY NET (fallback): `Update()` polls the Citadel's `Health.CurrentHP <= 0` while not yet shown
  (finds the Building named "Cytadela" the same way RaidEvent does, then reads its `Health`). This only
  catches the unlikely case where the static event is missed. A `shown` bool guards "fire once" so the
  event and the poll can never double-show.

## Stats shown and their EXACT sources (null-safe; missing source => line omitted)

- `Przetrwane dni: {d}` <- `DayNightCycle.Instance.DayNumber`
- `Odparte najazdy: {r}` <- `RaidConfig.Instance.RaidNumber - 1` (clamped >= 0; the last-started raid is
  the lethal one, so survived = number - 1)
- `Numer ostatniego najazdu: {n}` <- `RaidConfig.Instance.RaidNumber`
- `Populacja (wolni/max): {c}/{m}` <- `PopulationManager.Instance.currentPopulation` / `maxPopulation`
- `Wojownicy: {w}   Robotnicy: {k}` <- `PopulationManager.Instance.Warriors` / `Workers`
- `Drewno: {} Kamien: {}` and `Zboze: {} Chleb: {}` <- `ResourceManager.Instance.drewno/kamien/zboze/chleb`

Each block is wrapped in an `Instance != null` check; if a manager is absent that block is skipped
rather than throwing. If literally nothing is available it shows `(brak danych do podsumowania)`.

### Stat intentionally OMITTED

- "Pokonani wrogowie" (enemies defeated) is NOT shown. There is NO cumulative kill counter in the
  project - `UnitRegistry` tracks only LIVE units (`EnemyCount`, `CountLivingWarriors`), and nothing
  tallies total kills. Inventing one would require editing existing files, which this self-contained
  overlay must not do. (If a kill counter is added later, one line in `BuildStatsText()` would surface
  it.)

## Buttons

- `Powtorz rozgrywke` (retry): `Time.timeScale = 1f;` -> destroy overlay -> reload the CURRENT scene
  via `SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)`.
- `Wyjdz do menu` (exit): `Time.timeScale = 1f;` -> destroy overlay -> load the menu scene by name.

## Menu scene name used (+ fallback / TODO)

- Menu scene name: `"MainMenu"`. CONFIRMED to exist: `Assets/Scenes/MainMenu.unity` (and referenced as
  the build-settings menu scene by the existing `GameOverPanel.cs`).
- The Exit button verifies the scene is loadable first
  (`SceneUtility.GetBuildIndexByScenePath` / `Application.CanStreamedLevelBeLoaded`). If "MainMenu" is
  ever renamed/removed from Build Settings, it falls back to `SceneManager.LoadScene(0)` and logs a
  warning. There is an inline `// TODO` to update `MenuSceneName` if the menu scene is renamed.

## Text / glyphs (ASCII-safe Polish)

- Display strings avoid Polish diacritics to dodge TMP missing-glyph boxes (the project hit glyph
  issues before): `PRZEGRALES!`, `Wyjdz do menu`, `Powtorz rozgrywke`, `Przetrwane dni`,
  `Odparte najazdy`, `Populacja`, `Drewno/Kamien/Zboze/Chleb`.
- Inline comments note that full diacritics can be restored once the TMP font asset
  (`LiberationSans SDF`, the project default) supports them.
- Text uses `TextMeshProUGUI` with the default TMP font (`tmp.font` left null ->
  `TMP_Settings.defaultFontAsset`).

## Possible DOUBLE-SHOW with the old scene-wired GameOverPanel

- If the user's scene ALSO has a `GameOverPanel` whose `panelRoot` IS wired, BOTH screens would show on
  lose (both subscribe to the same static `RaidEvent.OnCitadelDestroyed`). In the user's case the panel
  is NOT wired, so only this runtime overlay shows.
- To guarantee no double-show: leave `GameOverPanel`'s `panelRoot` unassigned (it then shows nothing),
  or remove/disable the `GameOverPanel` component from the scene. This overlay does not touch or depend
  on `GameOverPanel` either way. Both setting `Time.timeScale = 0f` is idempotent, so even if both fire
  the only visible artifact would be two stacked panels - avoid by unwiring/removing GameOverPanel.

## UNITY STEPS FOR USER

- NONE. Fully runtime: no scene edits, no prefab, no Inspector references, no menu setup. Just let
  Unity import the new `.cs` (it will compile the script and use the provided `.cs.meta` GUID), press
  Play, and lose a raid - the overlay appears on its own.

## Files

- Created: `Assets/Scripts/UI/GameOverOverlay.cs`
- Created: `Assets/Scripts/UI/GameOverOverlay.cs.meta`
- Created: `.planning/gameover-overlay-SUMMARY.md` (this file)
- Edited: none
