# Fix: Citadel HP bar never appears in play (CIT-03)

Branch: piotr/dev worktree (agent-a23009156f1f06fca). Committed, NOT merged.
Commit: c691ab7  fix(CIT-03): auto-attach + self-wire Citadel HP bar at raid start

## Root cause (confirmed)

The Citadel HP bar never showed in actual gameplay because `CitadelHealthBar`
was added to the Citadel ONLY by the editor-menu Setup (DefenseLoopSetup), but
the Citadel is Instantiated at RUNTIME from a prefab that does NOT contain the
`CitadelHealthBar` component. So the binder was never present in real play.

Damage itself was already fine: `Building.Initialize` adds a `Health` component
at runtime (Citadel.asset maxHP=150) and `EnemyAI` calls `citadel.Health.TakeDamage`.
The ONLY missing piece was the health-bar component. Fix = auto-attach + self-wire
the bar in CODE at raid start, independent of Setup / prefab contents.

## Per-file changes

### Assets/Scripts/UI/CitadelHealthBar.cs (made self-sufficient)

- Added `public void Bind(Health health, Transform follow, SpriteRenderer renderer)`.
  Injects the runtime refs, (re)subscribes to `Health.OnHealthChanged` defensively
  (`-=` then `+=`, so no double-subscribe even if OnEnable already ran with a null
  Health), then calls `EnsureBar()`.
- Refactored bar creation out of `Start()` into a private idempotent `EnsureBar()`:
  - Guards on `if (bar != null) return;` so a second bar is never created
    (covers AddComponent + Start + Bind all racing to create it).
  - SELF-RESOLVES before bailing: `citadelHealth ??= GetComponent<Health>()` and
    `citadelRenderer ??= GetComponent<SpriteRenderer>()` (written as explicit null
    checks). `citadelTransform` already falls back to `transform` (kept).
  - Only logs the original Polish warning + returns if Health is STILL null after
    self-resolve.
  - This makes a bare `AddComponent<CitadelHealthBar>()` on the Citadel GO (which
    carries Health at runtime) sufficient with no Inspector wiring.
- `Start()` now just calls `EnsureBar()`. Visibility logic (show when raid active
  OR HP < max; hide otherwise), OnEnable/OnDisable event wiring, and ApplyVisibility
  were left unchanged.

### Assets/Scripts/Events/RaidEvent.cs (auto-attach at raid start)

- In `OnStart`, immediately after `citadel = FindCitadel();` (and its null warning),
  added a call: `EnsureCitadelHealthBar(citadel);`.
- Added private static helper:
  `EnsureCitadelHealthBar(CitadelTarget ct)` -> if `ct`/`ct.Building` non-null, gets
  the Citadel GameObject, gets-or-AddComponents `CitadelHealthBar`, then calls
  `bar.Bind(ct.Health, go.transform, go.GetComponent<SpriteRenderer>())`.
  Confirmed property names against CitadelTarget.cs: `ct.Building` (Building),
  `ct.Health` (Health).
- Defensive hardening in `FindCitadel`: where it previously returned `null` if the
  Citadel building had no `Health`, it now AddComponents a `Health` and `Configure`s
  it (uses `buildingData.maxHP` when > 0, else 150). Guarded by the existing
  `if (health == null)` branch, so an existing mid-raid HP value is NEVER reset.
  In practice this branch should not fire (Building.Initialize already adds Health),
  but it guarantees a usable CitadelTarget + a HP bar even on a malformed prefab.

## Verification done

- Both files: braces balanced (CitadelHealthBar 13/13, RaidEvent 42/42).
- All ADDED lines are ASCII-only (verified via diff scan); two stray em-dashes that
  slipped into new comments/strings were replaced with ASCII hyphens.
- Encoding untouched (no re-save/convert; targeted edits only). Existing Polish text
  in pre-existing strings/comments left exactly as-is.
- Only the two allowed files were staged/committed.

## UNITY STEPS FOR USER

For the HP bar + damage: NONE.
- No Inspector wiring needed. No prefab change needed. No Setup re-run needed.
- At raid start, RaidEvent auto-attaches CitadelHealthBar to the runtime Citadel and
  binds its Health/transform/renderer. The bar appears when a raid is active or when
  the Citadel drops below full HP, and hides otherwise.

## SEPARATE scene-wiring item (NOT part of this fix)

The Game Over / lose SCREEN is a separate scene-wiring concern. The Citadel taking
damage and reaching 0 HP is fully handled in code: RaidEvent logs "Cytadela
zniszczona!", raises `RaidEvent.OnCitadelDestroyed`, and calls `Finish()`. BUT if a
`GameOverPanel` (Phase 7 lose UI) is absent from the hand-arranged scene, NO lose
screen will display - the Citadel still takes damage and the destroy event still
fires/logs, there is just no visible Game Over UI. If the lose screen is expected,
verify the GameOverPanel and its subscriber to `OnCitadelDestroyed` exist in the
actual play scene. That is outside the scope of these two files (and scenes are off-
limits for this fix).

## Caveats

- The static helper `EnsureCitadelHealthBar` runs once per raid `OnStart`. It is
  idempotent: a second raid finds the existing component and just re-Binds the (same)
  refs; `EnsureBar` will not create a duplicate bar.
- If a raid starts before any Citadel exists (no building named "Cytadela"),
  `FindCitadel` returns null and the helper no-ops (same as before).
- No files outside the two allowed were edited.
