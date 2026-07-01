using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Abstract base for all physical grid units (Civilian / Warrior / Enemy).
/// Owns: grid position (gridX, gridY), combat stats (HP/damage/attackInterval), smooth Update-based linear
/// lerp movement, sortingOrder management vs buildings, and registration in GridManager.unitOccupancy.
/// Phase 3 adds autonomous melee combat (8-adjacency scan via GridManager.GetUnitAt), death (Destroy + log),
/// and a runtime HP bar — all inside the existing Update() loop. Implements <see cref="IDamageable"/> (D-08)
/// so the attack code, the HP bar, and Phase 5/9 share one damage vocabulary.
/// </summary>
/// <summary>
/// Phase 4.2 (D-03) — intencja ruchu, niesiona przez GoTo i raportowana w OnArrived. Pozwala
/// subklasie zareagowac roznie na dojscie (cywil: GoingToWork -> aktywuj slot; ReturningHome -> AtHome).
/// ZAMROZONY KONTRAKT — 05-02 (deploy wojownikow) uzywa GoingToRally + ReturningHome.
/// Phase 6 (06-01) dodaje Defending (cywil-obronca wraca na stanowisko po raidzie) — czysto additive
/// na koncu enuma, nie zmienia kolejnosci istniejacych wartosci (kontrakt 04.2/05 nietkniety).
/// </summary>
public enum MoveIntent { Generic, GoingToWork, ReturningHome, GoingToRally, Hiding, Defending }

public abstract class Unit : MonoBehaviour, IDamageable
{
    [Header("Grid Position")]
    public int gridX;
    public int gridY;

    [Header("Combat stats (per-subclass in Awake — placeholders, balance is Phase 13 / BAL-01)")]
    [SerializeField] public int maxHP = 10;
    [SerializeField] public int currentHP = 10;
    [SerializeField] public int damage = 5;             // COMBAT-02 — per-subclass in Awake (D-07)
    [SerializeField] public float attackInterval = 1f;  // COMBAT-02 — seconds between attacks (D-07)

    [Header("Movement (D-01)")]
    [SerializeField] protected float secondsPerCell = 1.2f;

    /// <summary>
    /// Phase 8 (08-01 T2) — ustaw predkosc ruchu (sekundy na komorke; nizsze = szybsze) dla jednostek
    /// data-driven (EnemyData.speed via Enemy.Configure). secondsPerCell jest protected — to minimalny,
    /// reuzywalny setter. Mathf.Max(0.01f) chroni przed dzieleniem przez ~0 w BeginStep. Bez zmiany logiki ruchu.
    /// </summary>
    protected void SetSecondsPerCell(float s) => secondsPerCell = Mathf.Max(0.01f, s);

    [Header("Rendering")]
    [SerializeField] protected SpriteRenderer spriteRenderer;

    /// <summary>
    /// Phase 4.2 (enter-buildings) — minimalny, null-safe setter widocznosci sprite'a. Pozwala subklasie
    /// (Civilian) "schowac" jednostke do budynku (EnterBuilding) BEZ SetActive(false)/Destroy, ktore
    /// odpalilyby OnDisable -> UnregisterSettler -> Reconcile respawn. Jednostka zostaje aktywna,
    /// zarejestrowana i policzona; zmienia sie tylko jej widocznosc. Nie eksponuje pola spriteRenderer szeroko.
    /// </summary>
    protected void SetVisible(bool visible)
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = visible;
        // Phase 4.2 FIX: pasek HP to osobne dziecko (world-space quady) — chowaj go razem z jednostką,
        // inaczej zostaje wiszący nad pustą komórką gdy cywil wejdzie do budynku.
        if (healthBar != null) healthBar.SetVisible(visible);
    }

    /// <summary>
    /// Phase 4.2 (enter-buildings) — przerwij aktywny ruch (jesli jest) bez teleportacji. Czysci kolejke
    /// krokow/cel; jednostka zostaje na biezacej logicznej komorce. Uzywane gdy osadnik "wchodzi do budynku"
    /// (EnterBuilding) zanim dokonczy resztke ruchu. Null-safe (no-op gdy nic nie idzie).
    /// </summary>
    protected void StopMovement()
    {
        path = null;
        pathIndex = 0;
        hasTarget = false;
        isStepping = false;
    }

    /// <summary>
    /// Phase 4.2 (enter-buildings) — przestaw jednostke na podana komorke (logiczna + swiatowa pozycja +
    /// occupancy swap), gdy komorka jest wolna. Uzywane gdy osadnik "wychodzi z budynku" (LeaveBuilding)
    /// na komorke wejscia. Gdy komorka zajeta przez budynek/inna jednostke — zostaje na miejscu (no teleport
    /// na zajete pole). Null-safe na GridManager.
    /// </summary>
    protected void WarpToCell(Vector2Int cell)
    {
        var grid = GridManager.Instance;
        if (grid == null) return;
        if (cell.x == gridX && cell.y == gridY) return;          // juz tam
        if (grid.IsCellOccupied(cell.x, cell.y)) return;         // budynek / poza mapa
        if (grid.IsCellOccupiedByUnit(cell)) return;             // inna jednostka

        grid.UnregisterUnit(new Vector2Int(gridX, gridY));
        gridX = cell.x; gridY = cell.y;
        grid.RegisterUnit(this, new Vector2Int(gridX, gridY));
        transform.position = grid.GridToWorld(gridX, gridY);
        UpdateSortingOrder();
    }

    // === Path-following movement state (Phase 2 — replaces Phase 1 single-lerp) ===
    List<Vector2Int> path;       // remaining cells to walk (start-exclusive, goal-inclusive)
    int pathIndex;               // index into 'path' currently lerping toward
    Vector2Int finalTarget;      // D-05: remembered destination for re-path on grid change
    bool hasTarget;              // any active movement order?

    // === Phase 4.2 (D-03) shared movement: origin memory + current intent ===
    protected Vector2Int? originCell;                        // cell to return to (set by GoTo rememberOrigin:true)
    protected MoveIntent currentIntent = MoveIntent.Generic; // intent of the active order; reported in OnArrived

    Vector3 startWorldPos;
    Vector3 endWorldPos;
    float moveT;                 // 0..1 within current cell step
    float stepDuration;          // seconds for current step (ortho vs diagonal — Pitfall 7)
    bool isStepping;             // currently lerping between two cells?

    // === Combat state (Phase 3) ===
    float attackTimer;           // accumulates dt while a hostile neighbor exists; fires at >= attackInterval (D-03)
    bool isDead;                 // guards against double-death / acting after Destroy is queued
    UnitHealthBar healthBar;     // runtime HP bar above this unit (D-01)

    // === Directional visuals (PixelLab.ai 8-direction sprite sets) ===
    UnitVisualSet visualSet;                                    // null = keep procedural shape/tint sprite
    UnitVisualSet.Direction8 facing = UnitVisualSet.Direction8.S;
    float animTimer;
    int animFrame;
    float attackAnimElapsed;     // time since the current attack animation started (0 = not playing)
    float attackAnimDuration;    // total length of the current attack animation (0 = not playing)

    /// <summary>
    /// Switch this unit to a PixelLab directional sprite set (8-way idle + walk animation).
    /// Resets the sprite tint to white (the imported sprites are already fully colored) and
    /// shows the current-facing idle frame immediately. Pass null to revert to procedural visuals
    /// (not needed today, but keeps the API symmetric).
    /// </summary>
    public void SetVisualSet(UnitVisualSet set)
    {
        visualSet = set;
        if (visualSet == null || spriteRenderer == null) return;

        spriteRenderer.color = Color.white;
        var sprite = visualSet.GetIdle(facing);
        if (sprite != null) spriteRenderer.sprite = sprite;
    }

    // 8-adjacency offsets (Chebyshev neighbors) — static so the scan allocates nothing per call.
    static readonly Vector2Int[] Neighbors8 =
    {
        new Vector2Int( 1, 0), new Vector2Int(-1, 0), new Vector2Int(0,  1), new Vector2Int(0, -1),
        new Vector2Int( 1, 1), new Vector2Int( 1,-1), new Vector2Int(-1, 1), new Vector2Int(-1,-1),
    };

    // === IDamageable (D-08) — HP stays on the Unit so it remains visible in the inspector (COMBAT-01) ===
    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public event Action OnHealthChanged;

    /// <summary>
    /// Phase 8 (08-01 T3) — wymus odswiezenie subskrybentow HP (np. pasek HP) po zmianie maxHP/currentHP
    /// ze statystyk danych (Enemy.Configure ustawia maxHP z EnemyData PO tym jak Initialize zbudowal pasek
    /// na domyslnym maxHP). Bez argumentow — UnitHealthBar.Refresh czyta CurrentHP/MaxHP samodzielnie.
    /// </summary>
    protected void RefreshHealth() => OnHealthChanged?.Invoke();

    // === Phase 4 (D-06) — death → injured hook (changes COMBAT-04) ===
    /// <summary>
    /// Raised when a NON-Enemy unit (Civilian / Warrior) dies, carrying its role. PopulationManager
    /// subscribes to decrement active population + increment the injured counter. Mirrors the
    /// static-event pattern of GridManager.OnGridChanged so Unit stays ignorant of PopulationManager.
    /// </summary>
    public static event Action<WorkerRole> OnUnitDied;

    /// <summary>Role reported on death (D-06). Civilian uses the default Worker; Warrior overrides.</summary>
    protected virtual WorkerRole DeathRole => WorkerRole.Worker;

    /// <summary>
    /// Phase 5 (05-02 T4) — additive per-instance death hook. Called ONCE inside <see cref="Die"/>
    /// (guarded by isDead), AFTER the static OnUnitDied(DeathRole) fired and BEFORE Destroy. Subclasses
    /// override for self-reconciliation that must run exactly once per death without subscribing to the
    /// static event (Warrior decrements its source Koszary here). Base = no-op. Frozen public API unchanged.
    /// </summary>
    protected virtual void OnDied() { }

    public void TakeDamage(int amount)
    {
        if (isDead || amount <= 0) return;
        currentHP = Mathf.Max(0, currentHP - amount);
        OnHealthChanged?.Invoke();
        if (currentHP <= 0) Die();
    }

    /// <summary>Color for runtime sprite tint — gray Civilian, blue Warrior, red Enemy.</summary>
    public abstract Color UnitColor { get; }

    /// <summary>Polish display name for logs (e.g. "Cywil", "Wojownik", "Wróg").</summary>
    public abstract string TypeName { get; }

    protected virtual void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Static-event subscription (Pitfall 4): symmetric +=/-= prevents leak/NRE on destroyed units.
    // Phase 5 (T3): also (un)register in the live-unit registries so the raid AI never scans the whole
    // scene per tick. Symmetric add/remove — same discipline as the OnGridChanged subscription.
    // Phase 4.2: protected virtual (bylo private) by Civilian mogl dolozyc rejestracje w SettlerRegistry
    // wywolujac base. Zachowanie bez zmian dla Warrior/Enemy. WAZNE: override MUSI wolac base.
    protected virtual void OnEnable()  { GridManager.OnGridChanged += HandleGridChanged; UnitRegistry.Register(this); }
    protected virtual void OnDisable() { GridManager.OnGridChanged -= HandleGridChanged; UnitRegistry.Unregister(this); }

    /// <summary>
    /// Position the unit on the grid, tint sprite, register occupancy.
    /// Called by UnitSpawner after AddComponent — NOT idempotent (subsequent calls overwrite).
    /// </summary>
    public virtual void Initialize(int x, int y)
    {
        gridX = x;
        gridY = y;
        // Phase 4.2 (04.2-04): stojaca jednostka dostaje deterministyczny sub-cell jitter (nie idealnie na srodku).
        transform.position = GridManager.Instance.GridToWorld(x, y) + SubCellOffset();
        if (spriteRenderer != null)
            spriteRenderer.color = UnitColor;
        UpdateSortingOrder();
        GridManager.Instance.RegisterUnit(this, new Vector2Int(x, y));

        // D-01: reusable runtime HP bar above the unit (binds to this as IDamageable). The same widget
        // is reused over the Citadel in Phase 7 (CIT-03). Destroyed with the unit (it follows transform).
        if (healthBar == null)
            healthBar = UnitHealthBar.Create(this, transform, new Vector3(0f, 0.6f, 0f), spriteRenderer);

        // Wrogowie maja CZERWONY pasek HP (jasno->ciemnoczerwony wg HP) — rozroznienie od obroncow
        // (Cywil/Wojownik), ktorzy zostaja przy zielony->czerwony.
        if (healthBar != null && this is Enemy)
            healthBar.SetFillColors(new Color(0.92f, 0.16f, 0.16f), new Color(0.35f, 0f, 0f));
    }

    /// <summary>
    /// Begin path-following toward target. Computes a Pathfinder route from the current cell (D-05a),
    /// remembers finalTarget for re-path (D-05). No straight-line lerp (Phase 1 behavior removed).
    /// </summary>
    public void MoveTo(Vector2Int target)
    {
        finalTarget = target;
        hasTarget = true;
        ComputePath(target);
    }

    // === Phase 4.2 (D-03) — shared movement API. ZAMROZONY KONTRAKT (05-02 zalezy). ===

    /// <summary>
    /// Idz do komorki docelowej, opcjonalnie zapamietujac komorke startu jako origin (do ReturnToOrigin),
    /// niosac intencje raportowana w OnArrived. Reuzywa istniejacy MoveTo (Pathfinder + finalTarget + re-path).
    /// originCell zapamietywany TYLKO gdy rozpoczynamy nowy ruch (!hasTarget), by re-issue w trakcie
    /// nie nadpisal pierwotnego startu.
    /// </summary>
    public void GoTo(Vector2Int target, bool rememberOrigin, MoveIntent intent = MoveIntent.Generic)
    {
        if (rememberOrigin && !hasTarget)
            originCell = new Vector2Int(gridX, gridY);
        currentIntent = intent;

        // Juz w komorce docelowej: Pathfinder zwrocilby pusta sciezke (start-exclusive) i OnArrived
        // nigdy by nie padlo. Zglos dojscie od razu (pewny callback dla assign-flow 04.2-03).
        if (target.x == gridX && target.y == gridY)
        {
            OnArrived(intent);
            return;
        }

        MoveTo(target);
    }

    /// <summary>Wroc do zapamietanej komorki origin (jesli jest), intent ReturningHome.</summary>
    public void ReturnToOrigin()
    {
        if (originCell.HasValue)
            GoTo(originCell.Value, false, MoveIntent.ReturningHome);
    }

    /// <summary>
    /// "Wroc do domu". Bazowo = ReturnToOrigin(). Subklasy override: Civilian -> komorka przy Domu
    /// (04.2-05), Warrior -> Koszary (05-02).
    /// </summary>
    public virtual void ReturnHome()
    {
        ReturnToOrigin();
    }

    void ComputePath(Vector2Int target)
    {
        var start = new Vector2Int(gridX, gridY);
        path = Pathfinder.FindPath(start, target);
        pathIndex = 0;

        if (path == null || path.Count == 0)
        {
            // D-06 / PATH-03: can't move at all (boxed in / already at nearest reachable). Stop gracefully — never throw.
            isStepping = false;
            hasTarget = false;
            Debug.LogWarning($"{TypeName}: brak ścieżki do ({target.x},{target.y}) — zatrzymano przy najbliższej dostępnej komórce");
            return;
        }

        // D-06 / PATH-03: target unreachable but we can still get closer — walk to the nearest reachable cell + warn.
        Vector2Int dest = path[path.Count - 1];
        if (dest != target)
            Debug.LogWarning($"{TypeName}: brak ścieżki do ({target.x},{target.y}) — idę do najbliższej dostępnej komórki ({dest.x},{dest.y})");

        BeginStep();   // start lerping toward path[0] from current world pos (no teleport)
    }

    void BeginStep()
    {
        Vector2Int next = path[pathIndex];
        startWorldPos = transform.position;                       // smooth from wherever we are (Pitfall 3)
        endWorldPos   = GridManager.Instance.GridToWorld(next.x, next.y);
        bool diagonal = (next.x != gridX) && (next.y != gridY);   // Pitfall 7
        stepDuration  = Mathf.Max(0.0001f, secondsPerCell * (diagonal ? 1.41421356f : 1f));
        moveT = 0f;
        isStepping = true;
    }

    void HandleGridChanged()
    {
        // D-05 / PATH-02: recompute from current logical cell to remembered finalTarget. No teleport.
        if (!hasTarget) return;
        ComputePath(finalTarget);
    }

    /// <summary>
    /// Phase 4.2 (D-03): wolane RAZ gdy jednostka dotrze na koniec sciezki (cel lub najblizsza dostepna).
    /// Bazowo no-op; subklasy reaguja wg intencji (Civilian: GoingToWork -> aktywuj slot itd.).
    /// </summary>
    protected virtual void OnArrived(MoveIntent intent) { }

    void Update()
    {
        // Combat runs in the SAME Update() as movement (Phase 1 decision — survives timeScale=0, pauses on
        // disable). No Coroutine, no central manager, NO Pathfinder.FindPath here (PATH-04 invariant intact).
        CombatTick();
        UpdateVisual();   // facing + walk-frame, BEFORE early returns so idle units keep their last facing
        if (HasHostileNeighbor()) return;   // D-03: stop to fight — freeze lerp, KEEP path/finalTarget (no teleport on resume)

        if (!isStepping) return;

        moveT += Time.deltaTime / stepDuration;
        if (moveT >= 1f)
        {
            // Arrived at path[pathIndex] — commit logical cell + occupancy swap (Phase 1 invariant)
            transform.position = endWorldPos;
            Vector2Int arrived = path[pathIndex];
            GridManager.Instance.UnregisterUnit(new Vector2Int(gridX, gridY));
            gridX = arrived.x; gridY = arrived.y;
            GridManager.Instance.RegisterUnit(this, new Vector2Int(gridX, gridY));
            UpdateSortingOrder();

            pathIndex++;
            if (pathIndex >= path.Count)
            {
                isStepping = false;   // reached end of path (final target OR nearest-reachable)
                hasTarget  = false;
                // Phase 4.2 (04.2-04): jednostka STOI -> nalozenie sub-cell jitter (czysto wizualne).
                transform.position = GridManager.Instance.GridToWorld(gridX, gridY) + SubCellOffset();
                OnArrived(currentIntent);   // Phase 4.2 (D-03): jedyny punkt zakonczenia ruchu — pewny callback
            }
            else
            {
                BeginStep();          // next cell
            }
        }
        else
        {
            transform.position = Vector3.Lerp(startWorldPos, endWorldPos, moveT);
            UpdateSortingOrder();     // per-tick depth (Phase 1 decision — cheap int set)
        }
    }

    /// <summary>
    /// Picks the directional sprite each frame: while stepping, recompute facing from the current
    /// step's world-space movement vector and cycle through the matching walk animation; while
    /// idle, hold the idle sprite for the last facing direction. No-op if SetVisualSet was never
    /// called (units without PixelLab assets keep their procedural shape sprite untouched).
    /// </summary>
    void UpdateVisual()
    {
        if (visualSet == null || spriteRenderer == null) return;

        if (attackAnimDuration > 0f)
        {
            attackAnimElapsed += Time.deltaTime;
            if (attackAnimElapsed >= attackAnimDuration)
            {
                attackAnimDuration = 0f;   // animation finished — fall through to idle/walk below
            }
            else
            {
                int frameCount = visualSet.GetAttackFrameCount(facing);
                float frameDuration = attackAnimDuration / frameCount;
                int frame = Mathf.FloorToInt(attackAnimElapsed / frameDuration);
                var attackSprite = visualSet.GetAttackFrame(facing, frame);
                if (attackSprite != null)
                {
                    spriteRenderer.sprite = attackSprite;
                    return;
                }
                attackAnimDuration = 0f;
            }
        }

        if (isStepping)
        {
            Vector2 delta = endWorldPos - startWorldPos;
            if (delta.sqrMagnitude > 0.0001f)
                facing = UnitVisualSet.GetDirection8(delta);

            float frameDuration = 1f / Mathf.Max(0.01f, visualSet.frameRate);
            animTimer += Time.deltaTime;
            if (animTimer >= frameDuration)
            {
                animTimer -= frameDuration;
                animFrame++;
            }

            var sprite = visualSet.GetWalkFrame(facing, animFrame) ?? visualSet.GetIdle(facing);
            if (sprite != null) spriteRenderer.sprite = sprite;
        }
        else
        {
            animTimer = 0f;
            animFrame = 0;
            var sprite = visualSet.GetIdle(facing);
            if (sprite != null) spriteRenderer.sprite = sprite;
        }
    }

    // === Combat (Phase 3 — COMBAT-03 / COMBAT-06 / D-03 / D-06) ===

    /// <summary>
    /// Once per frame: if a hostile unit sits on an adjacent cell, accumulate dt and, every attackInterval,
    /// deal damage to the nearest such target. Melee ONLY (8-adjacency) — never attacks at distance >= 2.
    /// </summary>
    void CombatTick()
    {
        if (isDead) return;

        Unit target = FindNearestHostileNeighbor();
        if (target == null)
        {
            attackTimer = 0f;   // no fight → reset so the first hit on contact lands after one full interval
            return;
        }

        attackTimer += Time.deltaTime;
        if (attackTimer < attackInterval) return;
        attackTimer = 0f;

        target.TakeDamage(damage);   // IDamageable — uniform path with the Citadel (Phase 5) and ranged (Phase 9)
        Debug.Log($"{TypeName} zaatakował {target.TypeName} (-{damage} HP)");   // D-01 Polish GameLog (per attack)
        TriggerAttackAnim(target.transform.position);
    }

    /// <summary>
    /// Faces this unit toward <paramref name="targetPos"/> and starts its directional attack animation
    /// (e.g. Lead_Jab / shooting_with_a_bow), if the visual set has one for that direction. No-op
    /// for units without a visual set or without attack frames — combat itself is unaffected either way.
    /// Public so EnemyAI can trigger it for ranged shots, which bypass Unit.CombatTick entirely (RangedAttack).
    /// </summary>
    public void TriggerAttackAnim(Vector3 targetPos)
    {
        if (visualSet == null) return;

        Vector2 delta = targetPos - transform.position;
        if (delta.sqrMagnitude > 0.0001f)
            facing = UnitVisualSet.GetDirection8(delta);

        int frameCount = visualSet.GetAttackFrameCount(facing);
        if (frameCount == 0) return;

        attackAnimElapsed = 0f;
        attackAnimDuration = frameCount / Mathf.Max(0.01f, visualSet.attackFrameRate);
    }

    /// <summary>D-06: Enemy is hostile to Civilian/Warrior and vice versa (by class type — no Faction enum in v1).</summary>
    protected bool IsHostileTo(Unit other)
        => other != null && !other.isDead && (this is Enemy) != (other is Enemy);

    /// <summary>
    /// Nearest hostile unit within Chebyshev distance 1 (adjacent — albo to samo pole), lub null.
    ///
    /// FIX (asymetria walki: "wojownik nie zadaje obrazen wilkom a one jemu"): skanujemy OGRANICZONY
    /// UnitRegistry (≤30 wrogow / ≤15 obroncow) po REALNYCH gridX/gridY, a NIE po slowniku okupacji
    /// (GridManager.GetUnitAt). Slownik bywa nieaktualny w trakcie ruchu (rejestracja komorki rozjezdza
    /// sie z logiczna pozycja), przez co jedna strona "nie widziala" drugiej na sasiednim polu. Skan po
    /// pozycji jest SYMETRYCZNY i odporny na ten wyscig. Chebyshev<=1 obejmuje tez dystans 0, wiec dwie
    /// jednostki wciecete na styk zawsze walcza. Tani (male zbiory, raz/klatke przez CombatTick/IsEngaged).
    /// </summary>
    Unit FindNearestHostileNeighbor()
    {
        Unit best = null;
        int bestCheb = int.MaxValue;

        if (this is Enemy)
        {
            foreach (var d in UnitRegistry.Defenders)
            {
                if (d == null || d.isDead) continue;
                int cheb = Mathf.Max(Mathf.Abs(d.gridX - gridX), Mathf.Abs(d.gridY - gridY));
                if (cheb <= 1 && cheb < bestCheb) { bestCheb = cheb; best = d; }
            }
        }
        else
        {
            foreach (var e in UnitRegistry.Enemies)
            {
                if (e == null || e.isDead) continue;
                int cheb = Mathf.Max(Mathf.Abs(e.gridX - gridX), Mathf.Abs(e.gridY - gridY));
                if (cheb <= 1 && cheb < bestCheb) { bestCheb = cheb; best = e; }
            }
        }
        return best;
    }

    /// <summary>True while at least one hostile unit is adjacent — freezes movement to fight (D-03).</summary>
    bool HasHostileNeighbor() => FindNearestHostileNeighbor() != null;

    /// <summary>
    /// Phase 5 (T3): read-only — true while this unit is pinned in melee (a hostile is adjacent).
    /// EnemyAI/WarriorAI gate their re-targeting on this so they never issue MoveTo while the existing
    /// Phase 3 freeze keeps the unit fighting (avoids spamming the pathfinder mid-fight — PATH-04). Additive.
    /// </summary>
    public bool IsEngagedInMelee => FindNearestHostileNeighbor() != null;

    /// <summary>
    /// COMBAT-04 / D-02 / D-06: HP &lt;= 0 → Polish death log + Destroy. Phase 4 adds the death → injured
    /// hook: a NON-Enemy death raises OnUnitDied(DeathRole) BEFORE Destroy (state read while alive) so
    /// PopulationManager decrements active population + increments the injured counter. Enemy deaths are
    /// population-neutral. OnDestroy() already unregisters grid occupancy.
    /// </summary>
    void Die()
    {
        if (isDead) return;
        isDead = true;
        Debug.Log($"{TypeName} zginął");   // D-01 Polish GameLog (per death)

        // D-06: only defender (Civilian/Warrior) deaths touch population — Enemy deaths do not.
        if (!(this is Enemy))
            OnUnitDied?.Invoke(DeathRole);

        // Phase 5 (05-02 T4): per-instance death hook (Warrior reconciles its source Koszary). Runs exactly
        // once (guarded by isDead above). Population math already done via OnUnitDied — do NOT repeat it here.
        OnDied();

        Destroy(gameObject);
    }

    /// <summary>
    /// Iso depth: smaller (gridX + gridY) = closer to south camera = renders ON TOP.
    /// Constant 1000 ensures units always render above buildings (sortingOrder=0 default per BuildingPrefab.prefab L82).
    /// </summary>
    void UpdateSortingOrder()
    {
        if (spriteRenderer == null) return;
        int gw = GridManager.Instance.GetGridWidth();
        int gh = GridManager.Instance.GetGridHeight();
        spriteRenderer.sortingOrder = 1000 + (gw + gh) - (gridX + gridY);
    }

    /// <summary>
    /// Phase 4.2 (04.2-04, D-04) — czysto WIZUALNY deterministyczny sub-cell offset z stabilnego ID jednostki.
    /// Stosowany TYLKO gdy jednostka STOI (spawn + koniec ruchu); podczas ruchu celujemy w srodek komorki.
    /// NIE zmienia gridX/gridY ani occupancy (model 1-unit/cell nietkniety — pathfinding/melee bez zmian).
    /// Zakres ~±tileWidth/4 (X) i ±tileHeight/4 (Y) wg izometrii 2:1 (tileWidth=cellSize, tileHeight=cellSize*0.5).
    /// </summary>
    Vector3 SubCellOffset()
    {
        if (GridManager.Instance == null) return Vector3.zero;

        // Hash stabilnego ID -> dwie wartosci w [-1,1]. Deterministyczne (ta sama jednostka = ten sam offset).
        int id = GetInstanceID();
        uint h = (uint)id * 2654435761u;            // Knuth multiplicative hash
        float fx = ((h & 0xFFFF) / 65535f) * 2f - 1f;          // [-1,1]
        float fy = (((h >> 16) & 0xFFFF) / 65535f) * 2f - 1f;  // [-1,1]

        float cell = GridManager.Instance.GetCellSize();
        float jitterX = fx * (cell * 0.25f);        // ±tileWidth/4
        float jitterY = fy * (cell * 0.5f * 0.25f); // ±tileHeight/4 (tileHeight = cell*0.5)
        return new Vector3(jitterX, jitterY, 0f);
    }

    void OnDestroy()
    {
        if (GridManager.Instance != null)
            GridManager.Instance.UnregisterUnit(new Vector2Int(gridX, gridY));
    }
}
