using UnityEngine;

/// <summary>
/// Susza event: pauses production of "zboze" and "jagody" for 120s (D-06).
/// Production pause is NOT implemented here — ProductionBuilding.cs polls
/// GameEventSystem.Instance.IsActive&lt;DroughtEvent&gt;() in its Update loop (Plan 04 will wire that callsite).
/// </summary>
public class DroughtEvent : BaseGameEvent
{
    public override string DisplayName => "Susza";

    /// <summary>D-06: 120s identical to pre-refactor behavior.</summary>
    public override float Duration => 120f;

    protected override void OnStart()
    {
        // Production pause is enforced by ProductionBuilding querying IsActive<DroughtEvent>() in Update —
        // no per-event setup needed. Detail log emitted by GameEventSystem.StartEvent<T>() (preserves "SUSZA rozpoczęta!" string).
    }

    protected override void OnTick(float deltaTime)
    {
        // No per-frame work — TimeRemaining is computed by BaseGameEvent from ElapsedTime.
    }

    protected override void OnEnd()
    {
        // EndEvent log emitted by GameEventSystem (preserves "Susza zakończona!" string).
    }
}
