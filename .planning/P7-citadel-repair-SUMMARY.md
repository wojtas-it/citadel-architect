# Phase P7: Odbudowa Cytadeli (Citadel Repair) -- SUMMARY

## Goal

Outside of a raid, the player can repair the Citadel by spending resources (drewno + kamien).
HP rises PROPORTIONALLY to what is paid (full payment = full HP, partial allowed). Repair is
HARD-BLOCKED during an active raid. A small panel self-activates when relevant.

## Files

- NEW: `Assets/Scripts/UI/CitadelRepair.cs` (+ generated `CitadelRepair.cs.meta`)
- EDITED: `Assets/Scripts/Combat/Health.cs` (added `public void Heal(int amount)`)

### Why Health.cs was edited

Health.cs had NO heal/restore method -- only `Configure(int)`, `TakeDamage(int)`, and the
`OnHealthChanged` event. Per the hard constraint, a minimal `Heal` was added:

- Signature: `public void Heal(int amount)`
- Clamps to MaxHP (`Mathf.Min(maxHP, currentHP + amount)`).
- Raises `OnHealthChanged` (so the existing CitadelHealthBar binder updates with no extra wiring).
- No-op when amount <= 0, when HP is already full, OR when HP == 0 (so it can NEVER revive a
  destroyed Citadel / undo Game Over).
- ASCII-only addition (file is UTF-8 but the new code uses no diacritics, safe even if Win-1250).

No other existing file was touched. No `.unity` scene, no RaidEvent / GameOverPanel /
BuildingPanelController / CitadelHealthBar / GridManager / BuildingSystem, no STATE/ROADMAP/
REQUIREMENTS/CLAUDE.

## Cost model + tunables

Proportional, resources-per-HP. SerializeField tunables on CitadelRepair:

- `woodPerHp  = 0.5f`  (drewno per 1 HP)
- `stonePerHp = 0.5f`  (kamien per 1 HP)
- `refreshInterval = 0.25f` (how often the panel re-evaluates HP / resources / raid-state)

Consequence: a full 150 HP Citadel repair from 0-missing-to-full costs ~75 drewna + ~75 kamienia.

Affordability (proportional, partial allowed):
`affordableHp = min(missingHp, floor(haveWood / woodPerHp), floor(haveStone / stonePerHp))`

On click:
- If `affordableHp <= 0` -> logs "Brak surowcow na naprawe" and does nothing.
- Else removes `ceil(affordableHp * woodPerHp)` drewna AND `ceil(affordableHp * stonePerHp)` kamienia
  via `ResourceManager.RemoveResource` (returns bool). Both removals must succeed; if the second
  fails the first is refunded via `AddResource` (no partial charge). Then `Health.Heal(affordableHp)`
  and logs "Naprawiono Cytadele o {affordableHp} HP".

(Cost-per-HP of 0 is guarded: that resource then never limits the repair, avoiding divide-by-zero.)

## How the panel shows / hides (damaged + not-raid)

Self-bootstrapping, no scene wiring:

- `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` spawns ONE instance, but ONLY when the active
  scene is "GameScene" (gameplay guard). Awake also re-checks the scene and disables itself otherwise.
  Single-instance enforced (duplicates self-destroy).
- Builds its OWN Canvas (ScreenSpaceOverlay, sortingOrder 500) + ensures an EventSystem exists
  (creates one if the scene has none). Panel is built in code with legacy uGUI (UnityEngine.UI.Text /
  Button / Image) -- NO prefab, NO TMP dependency, NO HUDController edit. Pinned to the BOTTOM-RIGHT
  corner so it stays out of the way.
- Citadel Health is found like RaidEvent/GameOverPanel: a `Building` whose
  `buildingData.buildingName == "Cytadela"` (or legacy `Building.buildingName`), reading its `Health`.
  Cached; re-found if the cache goes null.
- Raid state read via `GameEventSystem.Instance.IsActive<RaidEvent>()`.

VISIBLE only when: Citadel exists AND `0 < CurrentHP < MaxHP` AND NOT raid-active.
A lightweight `Update` (throttled by `refreshInterval`, unscaled time so it works even if a future
freeze sets timeScale 0) re-evaluates visibility and refreshes the text:
- info line: current/max HP, missing HP, and drewno/kamien required for a FULL repair;
- button label: "Napraw Cytadele (+N HP)" with the currently affordable HP, or
  "Brak surowcow na naprawe" when nothing is affordable.

DOUBLE raid guard:
1. Visibility: the panel hides whenever a raid is active.
2. Action: `OnRepairClicked` rejects (logs "Nie mozna naprawiac Cytadeli podczas najazdu.") if a raid
   is active, even if the click somehow lands.

## UNITY STEPS FOR USER

NONE. The component is fully self-bootstrapping (auto-spawned after scene load, gameplay-scene
guarded), builds its own Canvas + EventSystem + panel/button in code, finds the Citadel and the
managers at runtime, and uses Unity's built-in font. No scene editing, no prefab, no inspector
wiring required. (Tunables woodPerHp / stonePerHp / refreshInterval are optional to tweak but have
sensible defaults.)
