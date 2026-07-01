# Fix Pass Summary: Training UI + Raid Guard

Worktree: agent-a1d5e94b6121b3d04 (branch piotr/dev)
Scope: 3 fixes, 2 files. No out-of-scope edits.

## Commits

- e3be260  fix(ui): animate training progress bar + live button refresh
- c8743bb  fix(koszary): block and pause training during a raid

## Files Changed

### Assets/Scripts/UI/BuildingPanelController.cs (Fix 1 + Fix 2)

New fields:
- `static Sprite whiteFillSprite` — cached 1x1 white sprite, created once.
- `static readonly Color trainFillIdleColor` (0.30, 0.80, 0.35, 1) — green when idle.
- `static readonly Color trainFillBusyColor` (0.55, 0.55, 0.55, 1) — grey while training.

Show(...):
- Calls new `HardenTrainProgressFill()` after binding currentTraining (before
  panel activation).

New method `HardenTrainProgressFill()`:
- Early-returns if `trainProgressFill == null`.
- Forces `type = Image.Type.Filled` and `fillMethod = Image.FillMethod.Horizontal`.
- If `sprite == null`, lazily creates the cached white sprite via
  `Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), new Vector2(0.5f,0.5f))`
  and assigns it. This is the root cause of Fix 1: a Filled Image with no sprite
  renders a solid quad and ignores fillAmount.

New method `Update()`:
- Early-returns if `currentSlots == null` (panel closed) — no per-frame work
  while closed.
- (a) Drives `trainProgressFill.fillAmount = currentTraining != null ? currentTraining.progress01 : 0f` every frame.
- (b) Recolors the fill: green when idle, grey while
  `currentTraining != null && currentTraining.IsTraining` (so it "greys out and
  fills up" during training).
- (c) Calls existing `Refresh()` live so Trenuj/Rekrutuj interactable + cost
  update as soon as resources change (previously updated only on panel open or
  slot/training events).

Verified: `Refresh()` only sets interactable / text / fillAmount and is guarded
by `if (currentSlots == null) return;`. It does NOT touch `onClick`, so calling
it per frame adds no duplicate listeners and does not break the Recruit button.
onClick listeners are still wired exactly once in `Show()` via `WireButton`
(RemoveAllListeners + AddListener), untouched.

### Assets/Scripts/Buildings/KoszaryTraining.cs (Fix 3)

New helper:
- `private bool RaidActive => GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();`

CanTrain:
- Now `slots != null && slots.CanLevelUp && CanAffordTrain() && !IsTraining && !RaidActive`.
  Combined with Fix 2's live Refresh, the Trenuj button greys out when a raid
  starts and re-enables when it ends.

BeginTraining:
- New early guard at the TOP, before any chleb is deducted, beside the existing
  IsTraining guard:
  `if (RaidActive) { Debug.Log("Nie mozna trenowac podczas najazdu"); return false; }`

Update() pause:
- Night-pause early-return extended to also pause during a raid:
  `if ((DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight) || RaidActive) return;`
  In-flight training freezes during a raid (progress preserved) and resumes
  after, mirroring the existing night-pause behavior exactly.

Accessibility confirmed: `GameEventSystem`, `RaidEvent`, and `IsActive<T>()` are
global (no namespace). `IsActive<T>()` signature is
`public bool IsActive<T>() where T : BaseGameEvent`. No new usings needed;
BuildingPanelController already used the same RaidEvent pattern.

## Compile Sanity

- Brace balance verified: BuildingPanelController.cs 41/41, KoszaryTraining.cs 19/19.
- No duplicate Update() within either file (one each).
- No duplicate field/method declarations introduced.
- All additions ASCII-only (no Polish diacritics). Existing non-ASCII bytes and
  file encodings left untouched.
- `Image` / `Sprite` / `Texture2D` available: `using UnityEngine.UI;` and
  `using UnityEngine;` already present in BuildingPanelController.cs.

## UNITY STEPS FOR USER

NONE. All fixes are pure code.

- The progress bar self-heals at runtime regardless of scene wiring: even if the
  existing trainProgressFill Image in the scene has type=Filled with no sprite,
  Show() now forces the correct type/fillMethod and assigns a runtime white
  sprite. No Inspector changes required.
- No new serialized fields requiring wiring were added (the new fields are static
  / non-serialized).

## Caveats

- HardenTrainProgressFill runs in Show() each time a Barracks panel opens; the
  sprite is cached statically so there is no per-open allocation after the first.
- The white sprite uses Texture2D.whiteTexture; the fill color is applied via
  Image.color (green/grey), so the bar tints correctly over the white sprite.
- Update() calls Refresh() every frame only while the panel is open
  (currentSlots != null); cost is a few interactable/text assignments — same work
  Refresh already did on events, just continuous.
- No files outside the two allowed files were edited.
