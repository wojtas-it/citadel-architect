# Phase 12 MANUAL CHECKLIST (HUMAN — Unity Editor)

Code for 12-01 is complete on branch `feature/phase-12-exec`. These items need the
Unity Editor (Inspector wiring + play-test) and cannot be done via grep/static analysis.

---

## A. Unity Inspector wiring — Koszary panel (BuildingPanelController)

In the panel that holds the Koszary actions (the Phase 4 Canvas, next to Rekrutuj + Flaga):

- [ ] Add a **"Trenuj"** Button -> assign to `BuildingPanelController.trainButton`.
- [ ] Add a **cost/level Text (TMP)** -> assign to `trainCostText`.
- [ ] Add a **progress bar**: a UI `Image` with **Image Type = Filled** (Fill Method Horizontal)
      -> assign to `trainProgressFill`.
- [ ] Keep these alongside the recruit/flag widgets; the script auto-hides them for non-Koszary
      buildings (SetActive driven by role == Warrior).

## B. WarriorLabel on the warrior prefab (or via spawn)

- [ ] Easiest: on the **warrior prefab/GameObject**, add the `WarriorLabel` component (it auto-finds
      the Warrior via GetComponentInParent in Awake and uses its own TextMesh).
- [ ] Recommended (matches EnemyLabel): call `WarriorLabel.Attach(warrior, spriteRenderer)` from your
      warrior spawn/deploy code (e.g. in RaidEvent.DeployDefenders after Spawn<Warrior>). This builds
      a TextMesh child automatically — no prefab editing needed.
- [ ] Adjust `worldOffset` / `characterSize` / `fontSize` if the placeholder size needs tweaking.

## C. SerializeField tuning (all balance — Phase 13)

- [ ] `KoszaryTraining.trainDuration` (default 10s).
- [ ] `KoszaryTraining.trainCostPerLevel` (default {3, 6}).
- [ ] `Warrior.baseMaxHP` / `baseDamage` (default 50 / 10) and `levelMultiplier` ({1.0, 1.2, 1.5}).
- [ ] `WorkerSlots.maxLevel` (default 3) if you want a different cap.
- [ ] Ensure the bread chain (Pole->Mlyn->Piekarnia) registers `"chleb"` so training is affordable.

---

## D. PLAY-TEST

- [ ] Build a Koszary, select it -> panel shows **Trenuj** + cost text + progress bar.
- [ ] Click **Trenuj** -> **bread drops** by current cost (3 first time); progress bar starts filling.
- [ ] Progress fills over ~`trainDuration` seconds.
- [ ] During **night** (DayNightCycle.IsNight; press N to skip) the bar **pauses**; at dawn it
      **resumes** (progress kept).
- [ ] (Optional) Pause the game (timeScale 0) -> progress freezes, no decrease.
- [ ] On completion -> Koszary **level +1** (log "Koszary awansowaly na poziom 2"); existing deployed
      warriors of this Koszary get **higher HP + damage** and their **L label** updates (L1 -> L2).
- [ ] Trigger a raid after leveling -> deployed warriors spawn already at the higher level/stats
      (RaidEvent.DeployDefenders -> Warrior.RecomputeStats reads SourceKoszary.Level).
- [ ] Second training costs **6 bread** (escalation); reaches level 3.
- [ ] At **max level (3)** the Trenuj button is **disabled** and cost text shows "Maks. poziom".
- [ ] With **insufficient bread**, Trenuj is disabled; clicking (if reachable) logs a PL message
      ("Brak chleba na trening").
- [ ] Confirm Rekrutuj and Flaga still work (no regression from the panel changes).
