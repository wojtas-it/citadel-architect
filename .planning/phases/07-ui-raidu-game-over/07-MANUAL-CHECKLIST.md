# Phase 7 — MANUAL CHECKLIST (HUMAN scene authoring)

The agent wrote all 5 C# components (UTF-8, separate from `HUDController.cs`). This phase is UI-heavy, so the
remaining work is Unity scene authoring in `GameScene.unity`: create the GameObjects/Canvas/Text/Buttons,
attach the components, assign the SerializeFields, wire Button `onClick`, and play-test.

> Reminder: do NOT edit `HUDController.cs` (Windows-1250). All new HUD elements are SEPARATE objects/components.

---

## T0 — Build Settings + Citadel sanity

- [ ] Confirm **"GameScene"** is registered in **File ▸ Build Settings** (verified present + enabled; `SceneLoader.LoadGameScene()` hardcodes it). MainMenu + ScenarioSelect are also registered.
- [ ] **MainMenu (OQ-7):** a `MainMenu` scene EXISTS and is already enabled in Build Settings (`Assets/Scenes/MainMenu.unity`). `GameOverPanel.menuSceneName` defaults to **"MainMenu"** so "Powrót do menu" works out of the box. No action needed unless you rename the scene (then update `menuSceneName`); the button is graceful regardless.
- [ ] Confirm the **Citadel GameObject** has a **`Health`** component and a **`SpriteRenderer`** (RaidEvent finds the Citadel by `buildingName == "Cytadela"`; the same GO carries `Health`).

---

## T1 — Citadel HP bar (`CitadelHealthBar`) — CIT-03

- [ ] Add component **`CitadelHealthBar`** to the **Citadel GameObject**.
- [ ] Assign **`citadelHealth`** = the Citadel's `Health` component.
- [ ] Assign **`citadelTransform`** = the Citadel transform (leave empty to default to this GO's transform).
- [ ] Assign **`citadelRenderer`** = the Citadel's `SpriteRenderer` (for correct sorting above the body).
- [ ] (Optional) Tune **`offset`** (default `(0,1,0)`) so the bar floats above the multi-cell Citadel.
- No prefab/Canvas needed — the bar is built in code.

**Acceptance:**
- [ ] Full HP, no raid → bar hidden.
- [ ] During a raid → bar visible even at full HP.
- [ ] HP < max → bar visible (in or out of raid); fill tracks HP live.
- [ ] Bar floats over the Citadel, renders above its sprite.

---

## T2 — Raid counter (`RaidCounterDisplay`) — UI-02

- [ ] On the **HUD Canvas** (Screen Space - Overlay), create a **`root`** empty (e.g. "RaidCounterRoot") as a SIBLING of the HUDController objects (NOT a child of them).
- [ ] Inside it add a **TMP (TextMeshProUGUI)** text (e.g. top-center).
- [ ] Add component **`RaidCounterDisplay`** (on the root or any HUD GO).
- [ ] Assign **`label`** = the TMP text; **`root`** = the container empty.

**Acceptance:**
- [ ] Hidden outside raids; appears at raid start.
- [ ] Shows `Wrogowie: N | Obrońcy: M`; both numbers update live as units die.

---

## T3 — Pre-raid warning (`RaidWarningDisplay`) — UI-01

- [ ] On the HUD Canvas, create a **`root`** empty (e.g. "RaidWarningRoot") anchored CENTER, high sort order.
- [ ] Inside it add a **big centered TMP** (large font) for "NADCIĄGA NAJAZD! Xs".
- [ ] Add component **`RaidWarningDisplay`**; assign **`label`** + **`root`**.
- [ ] (Optional) `fallbackWarningSeconds` (default 4) used only when no `RaidConfig` is in the scene.

**Acceptance:**
- [ ] At raid start the centered text shows `NADCIĄGA NAJAZD! Xs` (X = `RaidConfig.WarningSeconds`).
- [ ] Countdown decrements to `1s`.
- [ ] Disappears at spawn (remaining→0) / raid end; shows again next raid.

---

## T4 — Raid GameLog (`RaidLogReporter`) — UI-04

- [ ] Add component **`RaidLogReporter`** to a manager/HUD GameObject (the one that hosts GameLog/RaidConfig is fine).
- [ ] Assign **`citadelHealth`** = the Citadel's `Health`.
- [ ] (Optional) tune **`threatThreshold`** (default 0.5 = 50%).
- [ ] Leave **`alsoLogWarriorDeath`** = false (warrior death "Wojownik zginął" is already logged by `Unit.Die()`); enable only if you specifically want the extra emit (brief double-flash).
- No new visual authoring (reuses the existing GameLog text).

**Acceptance:**
- [ ] "Najazd rozpoczęty!" once at raid start.
- [ ] A warrior death produces "Wojownik zginął" in the log (via the existing `Die()` log).
- [ ] "Cytadela zagrożona!" once when HP first < threshold; resets next raid.
- [ ] "Najazd odparty!" at raid end only when the Citadel survives.

---

## T5 — Game Over panel (`GameOverPanel`) — CIT-04 / UI-05

- [ ] Create a **dedicated fullscreen Canvas** (high sort order, above everything).
- [ ] Under it build **`panelRoot`**: a dim **raycast-blocking** background Image (to swallow clicks), a label ("Cytadela upadła" / "Koniec gry"), and two **Buttons**: "Restart scenariusza" + "Powrót do menu".
- [ ] Add component **`GameOverPanel`** (on the Canvas or panel root).
- [ ] Assign **`panelRoot`** = the panel container; **`sceneLoader`** = a `SceneLoader` in the scene.
- [ ] Wire Button onClick: "Restart scenariusza" → **`GameOverPanel.OnClickRestart`**; "Powrót do menu" → **`GameOverPanel.OnClickMenu`**.
- [ ] (MainMenu) `menuSceneName` already defaults to **"MainMenu"** (scene exists + is in Build Settings); change only if you rename the scene.
- Panel starts hidden (set in `Awake`); it appears on `RaidEvent.OnCitadelDestroyed` and sets `Time.timeScale = 0`.

**Acceptance:**
- [ ] Citadel HP=0 during a raid → panel appears, game freezes.
- [ ] "Restart scenariusza" reloads GameScene and play resumes (timeScale reset).
- [ ] "Powrót do menu" loads MainMenu (or graceful fallback — reloads GameScene + logs).
- [ ] Panel blocks clicks to gameplay behind it.

---

## T6 — Integration play-test

- [ ] Raid start → centered "NADCIĄGA NAJAZD! Xs" counts down, disappears at spawn.
- [ ] During raid → Citadel HP bar visible + decreasing; "Wrogowie/Obrońcy" live.
- [ ] GameLog flashes start / warrior death / "Cytadela zagrożona!" at <50% / "Najazd odparty!" if survived.
- [ ] Citadel HP→0 → Game Over panel; both buttons work.
- [ ] `git diff` shows `HUDController.cs` unchanged (UI-03).
