using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 5 (T4) — the raid/siege event. Mirrors <see cref="DroughtEvent"/>'s Strategy shape but is ACTIVE:
/// it owns spawned enemy GameObjects and ends itself on a CONDITION via the BaseGameEvent.Finish() seam (T1),
/// not on a timer (D-04).
///
/// Lifecycle:
///   OnStart  — cache the Citadel (Building+Health+ring) once; compute an HP budget that scales with
///              DayNumber (D-03a); start the optional warning countdown.
///   OnTick   — after the warning elapses, SpawnWave() ONCE (one random edge, enemies until the budget is
///              spent). Then poll: all enemies dead → Finish(); Citadel HP<=0 → log + raise
///              OnCitadelDestroyed + Finish() (CIT-04 detection hook; Game Over SCREEN is Phase 7).
///   OnEnd    — deploy-return hook (05-02) + cleanup. Surviving enemies (none, if we ended on kill-all) cleared.
///
/// EVT-06 (D-05): single-active-event lock is enforced by GameEventSystem.StartEvent — a raid cannot start
/// during Drought and vice versa. No code here.
///
/// 05-02 (warriors) and 05-03 (flag rally) build on this. Warrior deploy/return is a no-op stub here (T4).
/// </summary>
public class RaidEvent : BaseGameEvent
{
    public override string DisplayName => "Najazd";

    /// <summary>Large sentinel — the raid ends by kill-all / Citadel-destroyed (D-04), never by this timer.</summary>
    public override float Duration => 9999f;

    // Hardcoded fallbacks used when no RaidConfig is in the scene (null-safe — must not crash).
    const int DEFAULT_BASE_HP_BUDGET = 60;
    const int DEFAULT_PER_DAY_HP_BUDGET = 20;
    const float DEFAULT_WARNING_SECONDS = 4f;
    const int DEFAULT_MAX_ENEMIES = 30;
    const float DEFAULT_AGGRO_RADIUS = 3f;
    const float DEFAULT_REPATH_INTERVAL = 0.5f;

    // Phase 8 (08-02 T2/T3) — dual-budget defaults used when no RaidConfig is in the scene.
    const int DEFAULT_BASE_DMG_PER_MIN = 600;
    const int DEFAULT_PER_DAY_DMG_PER_MIN = 150;
    // Fallback per-enemy HP used ONLY when no RaidConfig / no mix is configured (no EnemyData to read maxHP from).
    const int FALLBACK_ENEMY_HP = 20;
    // How many times to re-roll a too-expensive type before giving up the budget (RESEARCH §5).
    const int MAX_REROLL = 4;

    // Hard-coded last-resort visual so an enemy NEVER reads as a civilian even when no EnemyData exists
    // (no RaidConfig, empty mixSchedule, null fallbackType). RED + a non-square shape + a label (ASCII).
    const string FALLBACK_ENEMY_LABEL = "wrog";
    const EnemyShape FALLBACK_ENEMY_SHAPE = EnemyShape.Diamond;

    /// <summary>
    /// CIT-04 detection hook (D-04): raised when the Citadel's HP hits 0 during a raid. Phase 7 (Game Over
    /// screen) subscribes here. Phase 5 only DETECTS — it does not build any lose UI.
    /// </summary>
    public static event Action OnCitadelDestroyed;

    CitadelTarget citadel;
    int hpBudget;
    float warningRemaining;
    bool waveSpawned;
    bool citadelDestroyedFired;

    // Cached tuning (read once from RaidConfig in OnStart).
    float aggroRadius;
    float repathInterval;
    int maxEnemies;

    // Phase 8 (08-02 T3) — mix + dmg/min cap, computed in OnStart.
    int raidNumber;     // this raid's 1-based number (drives the type-mix bracket)
    int dmgPerMinCap;   // soft guard-rail; 0 = disabled

    // 05-02: physical warriors materialized from the Koszary at deploy; returned/dematerialized in OnEnd.
    readonly List<Warrior> deployedWarriors = new List<Warrior>();
    // 05-02: defender aggro radius (warriors actively seek enemies; large default so they don't idle).
    const float DEFAULT_WARRIOR_AGGRO_RADIUS = 50f;

    protected override void OnStart()
    {
        waveSpawned = false;
        citadelDestroyedFired = false;

        // --- read tunables (null-safe fallback to hardcoded defaults) ---
        var cfg = RaidConfig.Instance;
        warningRemaining = cfg != null ? cfg.WarningSeconds : DEFAULT_WARNING_SECONDS;
        maxEnemies       = cfg != null ? cfg.MaxEnemiesPerRaid : DEFAULT_MAX_ENEMIES;
        aggroRadius      = cfg != null ? cfg.DefaultAggroRadius : DEFAULT_AGGRO_RADIUS;
        repathInterval   = cfg != null ? cfg.RepathInterval : DEFAULT_REPATH_INTERVAL;

        // Phase 8 (08-02 T3): this raid's number (drives the type-mix bracket). Persistent counter on the
        // config (survives RaidEvent re-instantiation per raid); fallback 1 when no config in the scene.
        raidNumber = cfg != null ? cfg.NextRaidNumber() : 1;

        // --- dual budget scales with day (D-03a / D-06): both = base + perDay*(DayNumber-1) ---
        int dayNumber = DayNightCycle.Instance != null ? DayNightCycle.Instance.DayNumber : 1;
        hpBudget     = cfg != null ? cfg.HpBudgetForDay(dayNumber)
                                   : DEFAULT_BASE_HP_BUDGET + DEFAULT_PER_DAY_HP_BUDGET * Mathf.Max(0, dayNumber - 1);
        dmgPerMinCap = cfg != null ? cfg.DmgPerMinBudgetForDay(dayNumber)
                                   : DEFAULT_BASE_DMG_PER_MIN + DEFAULT_PER_DAY_DMG_PER_MIN * Mathf.Max(0, dayNumber - 1);

        // P4 (dzikie zwierzeta): jednorazowy mnoznik skali — lekki raid (wilki) ma mniejszy budzet HP.
        float nextScale = cfg != null ? cfg.ConsumeNextRaidScale() : 1f;
        if (!Mathf.Approximately(nextScale, 1f))
        {
            hpBudget = Mathf.Max(1, Mathf.RoundToInt(hpBudget * nextScale));
            Debug.Log($"RaidEvent: skala jednorazowa x{nextScale:0.##} -> budżet HP = {hpBudget}.");
        }

        // --- cache the Citadel as an attack target (RESEARCH §0 Fact B) ---
        citadel = FindCitadel();
        if (citadel == null)
            Debug.LogWarning("RaidEvent: nie znaleziono Cytadeli — wrogowie wyspawnują się, ale nie będą mieli celu budynku.");

        // CIT-03 fix: the Citadel is Instantiated from a prefab WITHOUT a CitadelHealthBar (Setup/Inspector
        // wiring never reaches actual gameplay). Auto-attach + self-wire the bar here so it always appears.
        EnsureCitadelHealthBar(citadel);

        Debug.Log($"RaidEvent: Najazd #{raidNumber}, Dzień {dayNumber} → budżet HP = {hpBudget}, dmg/min ≤ {dmgPerMinCap}; warning {warningRemaining:0.#}s.");

        // 05-02 hook: deploy warriors from every Koszary. No-op stub in 05-01.
        DeployDefenders();

        // If no warning, spawn immediately so a 0s config still spawns on the first frame.
        if (warningRemaining <= 0f)
        {
            SpawnWave();
            waveSpawned = true;
        }
    }

    protected override void OnTick(float deltaTime)
    {
        // 1) Honor the warning countdown, then spawn the (single) wave once.
        if (!waveSpawned)
        {
            warningRemaining -= deltaTime;
            if (warningRemaining <= 0f)
            {
                SpawnWave();
                waveSpawned = true;
            }
            return;   // don't poll end-conditions before the wave exists (0 enemies pre-spawn != kill-all)
        }

        // 2) Lose detection (CIT-04 hook, D-04): Citadel destroyed.
        if (!citadelDestroyedFired && citadel != null && citadel.Health != null && citadel.Health.CurrentHP <= 0)
        {
            citadelDestroyedFired = true;
            Debug.Log("Cytadela zniszczona!");
            OnCitadelDestroyed?.Invoke();   // Phase 7 subscribes (Game Over screen)
            Finish();
            return;
        }

        // 3) End on kill-all (D-04 / ENEMY-05 single wave): all spawned enemies dead.
        if (UnitRegistry.EnemyCount == 0)
            Finish();
    }

    protected override void OnEnd()
    {
        // 05-02 hook: return surviving warriors to their Koszary + reconcile counters. No-op stub in 05-01.
        ReturnDefenders();

        // 05-03 (D-02d / T6): clear every Koszary rally flag + marker so the next raid starts in default
        // defense unless the player re-rallies. Without this, stale RallyCell + markers would linger.
        if (FlagPlacement.Instance != null)
            FlagPlacement.Instance.ClearAll();

        // End log ("Najazd zakończona!") emitted by GameEventSystem.EndEventInternal.
        // (Any leftover enemies — none on a kill-all end — would be cleaned here in a future wave/abort path.)
    }

    // === Spawn (ENEMY-01, ENEMY-04 budget, ENEMY-05 single wave) ===

    /// <summary>
    /// Spawn one wave of enemies from ONE random map edge, consuming the HP budget. Isolated so Phase 13
    /// can call it on a wave timer without restructuring (ENEMY-05). Each enemy gets an EnemyAI brain
    /// pointed at the cached Citadel.
    /// </summary>
    void SpawnWave()
    {
        var grid = GridManager.Instance;
        if (grid == null)
        {
            Debug.LogError("RaidEvent.SpawnWave: GridManager.Instance == null — nie spawnuję.");
            return;
        }

        int w = grid.GetGridWidth();
        int h = grid.GetGridHeight();

        // ENEMY-01: ONE random edge so the wave reads as "coming from the north/south/east/west".
        int edge = UnityEngine.Random.Range(0, 4);   // 0=top, 1=bottom, 2=left, 3=right
        string edgeName = edge switch { 0 => "góra", 1 => "dół", 2 => "lewa", _ => "prawa" };

        var cfg = RaidConfig.Instance;

        // Phase 8 (08-02 T3, D-04/D-06): pick WEIGHTED enemy types until either budget is spent.
        // HP budget is the primary dial; dmg/min is a soft guard-rail (0 = disabled). Per-type maxHP/dmg
        // come from EnemyData (Enemy.Configure); without a config we fall back to a single anonymous type.
        int spentHp = 0;
        int spentDpm = 0;
        int spawned = 0;
        int reroll = 0;

        // P2b: enemies emerge from the WILDERNESS (forest/mountain border) when it exists; else fall back
        // to one random map edge. Cells are filtered to free (no building/unit) and shuffled so the wave
        // spreads out instead of stacking (the "all on field 3,3" fix holds both ways).
        var wild = WildernessTerrain.Instance;
        List<Vector2Int> wildSource = (wild != null && wild.IsGenerated) ? wild.GetSpawnCells() : null;
        List<Vector2Int> freeCells;
        string sourceName;
        if (wildSource != null && wildSource.Count > 0)
        {
            freeCells = BuildFreeCellsFrom(wildSource, grid);
            sourceName = "dziczy";
        }
        else
        {
            freeCells = BuildFreeEdgeCells(grid, edge, w, h);
            sourceName = "krawędzi " + edgeName;
        }
        int cellIndex = 0;

        while (spentHp < hpBudget && spawned < maxEnemies && cellIndex < freeCells.Count)
        {
            // Choose a type for this slot. PickType is null-safe (falls back to fallbackType / null).
            // Fix 1: if the config gives us nothing, fall back to cfg.fallbackType explicitly, so a
            // missing/empty mixSchedule still yields a real EnemyData (visual + stats) whenever possible.
            EnemyData type = cfg != null ? cfg.PickType(raidNumber) : null;
            if (type == null && cfg != null) type = cfg.FallbackType;

            int typeHp  = type != null ? Mathf.Max(1, type.maxHP) : FALLBACK_ENEMY_HP;
            float typeDpm = type != null ? type.DamagePerMinute : 0f;

            bool fitsHp  = spentHp + typeHp <= hpBudget;
            bool fitsDpm = dmgPerMinCap <= 0 || spentDpm + Mathf.CeilToInt(typeDpm) <= dmgPerMinCap;
            if (!fitsHp || !fitsDpm)
            {
                // Re-roll a cheaper type a few times before giving up the remaining budget (RESEARCH §5).
                reroll++;
                if (reroll > MAX_REROLL) break;
                continue;
            }
            reroll = 0;

            // Take the next distinct free cell. Re-check unit occupancy in case a warrior moved onto it
            // between BuildFreeEdgeCells and now (defensive; warriors deploy before SpawnWave).
            Vector2Int cell = freeCells[cellIndex++];
            if (grid.IsCellOccupied(cell.x, cell.y) || grid.IsCellOccupiedByUnit(cell))
                continue;   // edge cell got blocked -- skip it, try the next distinct cell

            Enemy e = UnitSpawner.Spawn<Enemy>(cell.x, cell.y);
            if (e == null) continue;   // Spawn now rejects unit-occupied cells too (UnitSpawner hardening)

            // Attach + configure the AI brain (points at the cached Citadel; staggers its first re-path).
            // Order: AddComponent EnemyAI BEFORE Enemy.Configure so Configure's GetComponent<EnemyAI>().ApplyData runs.
            var ai = e.gameObject.AddComponent<EnemyAI>();
            ai.Configure(citadel, aggroRadius, repathInterval);

            // Fix 1: EVERY enemy must read as an enemy (red, shaped, labeled) -- never a shapeless square.
            if (type != null)
            {
                e.Configure(type);                       // 08-01 T3 — SO stats -> Unit + EnemyAI range/ranged
                UnitSpawner.ApplyEnemyVisual(e, type);   // 08-01 T6 — shape sprite + world-space label
            }
            else
            {
                // Truly no EnemyData anywhere (no config / empty mix / null fallbackType). Apply a hard-coded
                // visual default so the unit is still visibly an enemy (RED diamond + "wrog" label).
                UnitSpawner.ApplyEnemyFallbackVisual(e, FALLBACK_ENEMY_SHAPE, Color.red, FALLBACK_ENEMY_LABEL);
            }

            spentHp  += typeHp;
            spentDpm += Mathf.CeilToInt(typeDpm);
            spawned++;
        }

        Debug.Log($"RaidEvent: wyspawnowano {spawned} wrogów z {sourceName}; zużyto HP {spentHp}/{hpBudget}, dmg/min {spentDpm}/{dmgPerMinCap}.");

        if (spawned == 0)
            Debug.LogWarning("RaidEvent: nie wyspawnowano żadnego wroga (budżet za mały, krawędź zajęta lub brak skonfigurowanego typu) — raid zakończy się natychmiast.");
    }

    static Vector2Int RandomCellOnEdge(int edge, int w, int h)
    {
        return edge switch
        {
            0 => new Vector2Int(UnityEngine.Random.Range(0, w), h - 1),   // top
            1 => new Vector2Int(UnityEngine.Random.Range(0, w), 0),       // bottom
            2 => new Vector2Int(0, UnityEngine.Random.Range(0, h)),       // left
            _ => new Vector2Int(w - 1, UnityEngine.Random.Range(0, h)),   // right
        };
    }

    // P2b -- filter a source cell list (e.g. wilderness spawn cells) to free cells (no building, no unit)
    // and shuffle (Fisher-Yates), so enemies emerge spread out instead of stacking on one cell.
    static List<Vector2Int> BuildFreeCellsFrom(List<Vector2Int> source, GridManager grid)
    {
        var cells = new List<Vector2Int>(source.Count);
        foreach (var c in source)
        {
            if (grid.IsCellOccupied(c.x, c.y)) continue;
            if (grid.IsCellOccupiedByUnit(c)) continue;
            cells.Add(c);
        }
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }
        return cells;
    }

    /// <summary>
    /// Fix 2 -- build the list of DISTINCT cells along one map edge that are free of both buildings AND
    /// units, shuffled (Fisher-Yates) so the wave does not always cluster at the same corner. The spawn
    /// loop consumes these in order, so two enemies in the same wave can never share a cell.
    /// </summary>
    static List<Vector2Int> BuildFreeEdgeCells(GridManager grid, int edge, int w, int h)
    {
        var cells = new List<Vector2Int>();

        // Enumerate every cell on the chosen edge once (distinct by construction).
        int count = (edge <= 1) ? w : h;
        for (int i = 0; i < count; i++)
        {
            Vector2Int c = edge switch
            {
                0 => new Vector2Int(i, h - 1),   // top
                1 => new Vector2Int(i, 0),       // bottom
                2 => new Vector2Int(0, i),       // left
                _ => new Vector2Int(w - 1, i),   // right
            };
            if (grid.IsCellOccupied(c.x, c.y)) continue;          // building / out-of-bounds
            if (grid.IsCellOccupiedByUnit(c)) continue;           // another unit already there
            cells.Add(c);
        }

        // Fisher-Yates shuffle so enemies spread along the edge instead of marching from one end.
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }
        return cells;
    }

    // === Citadel lookup (Unity 6: FindObjectsByType, RESEARCH §8) ===

    static CitadelTarget FindCitadel()
    {
        Building[] buildings = UnityEngine.Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings)
        {
            if (b == null) continue;
            bool isCitadel =
                (b.buildingData != null && b.buildingData.buildingName == "Cytadela") ||
                b.buildingName == "Cytadela";
            if (!isCitadel) continue;

            Health health = b.GetComponent<Health>();
            if (health == null)
            {
                // Defensive hardening: a Citadel should always have Health (Building.Initialize adds it when
                // maxHP > 0). If it is genuinely missing, add + configure one so the raid always has a target.
                // Guarded by the null check so we NEVER reset an existing, mid-raid HP value.
                int max = (b.buildingData != null && b.buildingData.maxHP > 0) ? b.buildingData.maxHP : 150;
                Debug.LogWarning("RaidEvent: Cytadela bez komponentu Health - dodaje go w runtime (maxHP=" + max + ").");
                health = b.gameObject.AddComponent<Health>();
                health.Configure(max);
            }
            return new CitadelTarget(b, health);
        }
        return null;
    }

    /// <summary>
    /// CIT-03 fix: ensure the Citadel GameObject carries a self-wired <see cref="CitadelHealthBar"/>. The
    /// Citadel is Instantiated at RUNTIME from a prefab that does NOT contain CitadelHealthBar, so the
    /// editor-Setup wiring never reaches actual gameplay and the bar never appeared. AddComponent here and
    /// Bind the runtime Health/transform/renderer. Idempotent: re-uses an existing bar if one is present.
    /// </summary>
    static void EnsureCitadelHealthBar(CitadelTarget ct)
    {
        if (ct == null || ct.Building == null) return;

        GameObject go = ct.Building.gameObject;
        CitadelHealthBar bar = go.GetComponent<CitadelHealthBar>();
        if (bar == null) bar = go.AddComponent<CitadelHealthBar>();
        bar.Bind(ct.Health, go.transform, go.GetComponent<SpriteRenderer>());
    }

    // === 05-02 deploy/return (T2 / T5) ===

    /// <summary>
    /// 05-02 (T2): for every Koszary (a <see cref="WorkerSlots"/> with role==Warrior), read its
    /// <c>assignedWorkers</c> count and spawn that many physical <see cref="Warrior"/> GameObjects on free
    /// cells around the building. Each warrior gets: a back-ref to its source Koszary (death reconciliation),
    /// a home cell (return target), level (Phase 12 no-op), and a <see cref="WarriorAI"/> defending brain.
    ///
    /// CRITICAL: deploy is a PURE GameObject lifecycle — it does NOT touch WorkerSlots/population counters.
    /// The Koszary counter (assignedWorkers) only says HOW MANY to spawn; it stays unchanged by deploy/return.
    /// Only a warrior's DEATH decrements it (Warrior.OnDied -> WorkerSlots.RemoveOneSilently). (RESEARCH §3.)
    /// </summary>
    void DeployDefenders()
    {
        // GARNIZON (nowy model): wojownicy istnieja na stale przy Koszarach od rekrutacji (WorkerSlots).
        // Raid ich NIE wystawia — sami atakuja wrogow przez WarriorAI. Zostawione puste celowo.
        deployedWarriors.Clear();
    }

    /// <summary>
    /// 05-04 (T2): deploy EXACTLY ONE warrior from the given Koszary, immediately, using the SAME
    /// spawn/config/track logic as <see cref="DeployDefenders"/>. Public so the recruit-while-raid path
    /// (BuildingPanelController.OnRecruitClicked) can call it: a warrior recruited DURING an active raid
    /// comes out at once instead of waiting for the next raid. Null-safe; no-op for non-Koszary slots.
    /// Adds to <c>deployedWarriors</c> so return/cleanup (ReturnDefenders) still covers it.
    /// </summary>
    public void DeployOneFrom(WorkerSlots koszary)
    {
        // GARNIZON (nowy model): rekrutacja (takze w trakcie raidu) od razu wystawia fizycznego wojownika
        // przez WorkerSlots.AssignOne. Tu NIC nie robimy — inaczej bylby podwojny spawn. Zachowane dla API.
    }

    /// <summary>
    /// Shared per-warrior spawn body used by BOTH <see cref="DeployDefenders"/> (start-of-raid, all
    /// warriors) and <see cref="DeployOneFrom"/> (one warrior recruited mid-raid). Spawns ONE physical
    /// Warrior on a free cell around the Koszary, wires its source/home/stats + a WarriorAI defending
    /// brain, and tracks it in <c>deployedWarriors</c> for return/cleanup.
    /// </summary>
    void SpawnOneDefender(WorkerSlots slots, CitadelTarget citadelTarget)
    {
        if (slots == null) return;

        Building koszary = slots.Building;
        Vector2Int homeCell = (koszary != null) ? koszary.GetEntranceCell()
                                                 : new Vector2Int(0, 0);

        Vector2Int cell = FreeDeployCell(homeCell);
        Warrior w = UnitSpawner.Spawn<Warrior>(cell.x, cell.y);
        if (w == null) return;   // cell blocked/out-of-bounds — UnitSpawner warned; skip this one

        w.SetSourceKoszary(slots);   // back-ref for death reconciliation (T4)
        w.SetHomeCell(homeCell);     // return target (T5)
        w.RecomputeStats();          // Phase 12 level scaling — no-op (level 1)

        WarriorAI ai = w.GetComponent<WarriorAI>();
        if (ai == null) ai = w.gameObject.AddComponent<WarriorAI>();
        ai.Configure(citadelTarget, DEFAULT_WARRIOR_AGGRO_RADIUS, repathInterval);

        deployedWarriors.Add(w);
    }

    /// <summary>
    /// 05-02 (T5): at raid end, every SURVIVING deployed warrior walks back to its Koszary and dematerializes
    /// (Warrior.BeginReturn -> GoTo home -> OnArrived(ReturningHome) -> Destroy). The Koszary counter is
    /// UNCHANGED by return (it was unchanged by deploy too). Dead warriors already left the list via Destroy;
    /// we null-check defensively (a warrior could die on the same frame the raid ends).
    /// </summary>
    void ReturnDefenders()
    {
        // GARNIZON (nowy model): wojownicy NIE dematerializuja sie po raidzie — gdy znikna wrogowie,
        // WarriorAI sam zawraca ich do Koszar (homeCell). Nic nie robimy.
        deployedWarriors.Clear();
    }

    /// <summary>
    /// Pick a free cell to deploy a warrior onto: prefer the Koszary's walkable ring (GetEntranceCell gives one),
    /// then spiral outward if it's taken. Returns the home cell as a last resort (UnitSpawner null-checks occupancy).
    /// </summary>
    Vector2Int FreeDeployCell(Vector2Int homeCell)
    {
        var grid = GridManager.Instance;
        if (grid == null) return homeCell;

        // Search an expanding square around the home cell for a cell free of buildings AND units.
        for (int r = 0; r <= 3; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;   // ring at radius r only
                    int x = homeCell.x + dx;
                    int y = homeCell.y + dy;
                    if (grid.IsCellOccupied(x, y)) continue;                       // building/out-of-bounds
                    if (grid.IsCellOccupiedByUnit(new Vector2Int(x, y))) continue; // another unit
                    return new Vector2Int(x, y);
                }
            }
        }
        return homeCell;   // fallback — UnitSpawner will warn + skip if it's actually blocked
    }
}
