# 06 — MANUAL CHECKLIST (HUMAN: Unity Editor + play-test)

Phase 6 code is on `feature/phase-06-exec`. Code cannot be auto-verified here (no Unity/dotnet
in the exec environment). Do the steps below in the Unity Editor.

## 0. Compile

- [ ] Open the project in Unity 6 (6000.0.58f1). Confirm it compiles with no errors.
  - New scripts: `CivilianRaidController.cs`, `CivilianDefenderAI.cs`.
  - If the console reports a pre-existing duplicate `RingCells` in `CitadelTarget.cs`, that is a
    Phase 5 stub issue (not from this plan) — finish/clean the Phase 5 stub so it compiles.

## 1. Scene setup (GameScene)

- [ ] Add an empty GameObject named **`CivilianRaidController`** and attach the
      `CivilianRaidController` component (place it next to `PopulationManager` / `GameEventSystem`).
- [ ] Ensure the scene has: a `GameEventSystem`, a `SettlerRegistry`, a `CitadelTarget` (or it is
      created on raid start by `RaidEvent`), and a working `RaidEvent` that can be triggered.
- [ ] Have at least 1 **House** and at least 1 **production building** with assigned civilians who
      are physically present and working (so you can see production running before the raid).
- [ ] (Inspector tuning, optional) On `CivilianRaidController`: `warriorPollInterval` (~0.35 s).
      On `Civilian`: `civilianHP` / `civilianDamage` / `civilianAttackInterval`.

## 2. Scenario A — HIDE (DEF-04): >=1 warrior + raid

- [ ] Have Koszary with >=1 recruited/deployed warrior so `CountLivingWarriors() >= 1` at raid start.
- [ ] Trigger a raid.
- [ ] Expect: every civilian physically walks to its Home (4.2 movement). Controller state = Hiding.
- [ ] Expect: production STOPS for the whole raid (no resources tick).
- [ ] After the raid ends: civilians walk back to their workplaces and production RESUMES.

## 3. Scenario B — DEFEND (DEF-05/07): 0 warriors + raid

- [ ] No Koszary / no warriors (`CountLivingWarriors() == 0` at raid start).
- [ ] Trigger a raid.
- [ ] Expect: every civilian moves toward the nearest enemy (or the Citadel ring if none in range)
      and fights melee (Phase 3 auto-combat). Controller state = Defending.
- [ ] Expect: civilians have LOWER HP/damage than a warrior (check HP bars / damage logs); NONE
      get a rally flag.
- [ ] After the raid: surviving civilians walk back to their posts; production resumes.

## 4. Scenario C — DEF-06 switch: last warrior dies mid-raid

- [ ] Start with >=1 warrior (civilians hide, scenario A).
- [ ] Kill the last warrior during the raid (let enemies do it, or remove it).
- [ ] Expect: within ~0.5 s, all hiding civilians stop heading home and move out to defend
      (lower stats). Controller state flips Hiding -> Defending.

## 5. Return + fallen civilians (D-04 + 4.1)

- [ ] After any defended raid, confirm survivors return to work/home and production resumes.
- [ ] Let a defending civilian die during a raid. Confirm:
  - [ ] it disappears from the map and is NOT returned at raid end (no NRE),
  - [ ] the injured ("Ranni") counter increments via the existing 4.1 pipeline (if the hospital has
        room; otherwise permanent death per 4.1 D-05),
  - [ ] population is not double-counted.

## 6. Edge cases (smoke)

- [ ] Raid starts while a civilian is mid-walk (home<->work): the hide/defend command overrides
      the current move (no stuck unit).
- [ ] 0 civilians alive at raid start: no errors (no-op).
- [ ] A civilian with no workplace defends and survives: returns to Home/idle after the raid.
- [ ] Double raid-end / overlapping events: controller returns to Idle with correct civilian count
      (state guard makes it idempotent).
