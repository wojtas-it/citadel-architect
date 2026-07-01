using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 5 (T3) — bounded live-unit registries so the raid AI never calls FindObjectsOfType per tick
/// (RESEARCH §7 performance: ≤30 enemies + ≤15 defenders). Units add themselves in <c>Unit.OnEnable</c>
/// and remove themselves in <c>Unit.OnDisable</c> (symmetric, mirrors GridManager.OnGridChanged discipline).
///
/// "Defender" = any non-Enemy Unit (Civilian / Warrior). "Enemy" = Enemy subclass. Keyed off <c>this is Enemy</c>
/// in Unit so subclasses need no extra hooks.
///
/// Domain-reload safety (RESEARCH §8): with "Reload Domain" disabled the static sets persist between play
/// sessions → stale entries. <see cref="ResetStatics"/> runs on every play-mode load to clear them.
/// </summary>
public static class UnitRegistry
{
    static readonly HashSet<Enemy> enemies = new HashSet<Enemy>();
    static readonly HashSet<Unit> defenders = new HashSet<Unit>();

    /// <summary>Number of living enemies currently on the grid. RaidEvent polls this for kill-all end (D-04).</summary>
    public static int EnemyCount => enemies.Count;

    /// <summary>
    /// Phase 5 (05-02 T6) — count of LIVING warriors currently tracked as defenders. Dead/destroyed
    /// units unregister in <c>Unit.OnDisable</c>, so registry membership == alive. The defender set also
    /// holds Civilians, so we filter by <see cref="Warrior"/>. Phase 6 detects "0 living warriors → civilians
    /// defend" (D-04) via this count. Detection only — no civilian logic here.
    /// </summary>
    public static int CountLivingWarriors()
    {
        int n = 0;
        foreach (var d in defenders)
            if (d is Warrior) n++;
        return n;
    }

    /// <summary>Live enemies (Warrior AI hunts these in 05-02). Enumerate read-only.</summary>
    public static IReadOnlyCollection<Enemy> Enemies => enemies;

    /// <summary>Live defenders — Civilians + Warriors (EnemyAI hunts the nearest within aggroRadius). Enumerate read-only.</summary>
    public static IReadOnlyCollection<Unit> Defenders => defenders;

    public static void Register(Unit u)
    {
        if (u == null) return;
        if (u is Enemy e) enemies.Add(e);
        else defenders.Add(u);
    }

    public static void Unregister(Unit u)
    {
        if (u == null) return;
        if (u is Enemy e) enemies.Remove(e);
        else defenders.Remove(u);
    }

    /// <summary>Clear stale entries on every play-mode load (domain-reload safety — RESEARCH §8).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        enemies.Clear();
        defenders.Clear();
    }
}
