using UnityEngine;

/// <summary>
/// Strategy base class for game events. Each concrete event (Drought, Raid, ...) implements
/// OnStart/OnTick/OnEnd lifecycle. GameEventSystem stores active events in a Dictionary&lt;Type, BaseGameEvent&gt;
/// and ticks them in Update.
/// </summary>
public abstract class BaseGameEvent
{
    /// <summary>Polish display name for UI/logs (e.g. "Susza", "Najazd").</summary>
    public abstract string DisplayName { get; }

    /// <summary>Total duration in seconds. Hardcoded per event subclass for now (Phase 1).</summary>
    public abstract float Duration { get; }

    /// <summary>Seconds elapsed since Start() was called. Driven by Tick().</summary>
    public float ElapsedTime { get; private set; }

    /// <summary>Seconds remaining (clamped to 0).</summary>
    public float TimeRemaining => Mathf.Max(0f, Duration - ElapsedTime);

    /// <summary>
    /// Phase 5 (T1) seam: an event can end itself on a CONDITION (not only the timer) by calling
    /// <see cref="Finish"/>. DroughtEvent never calls Finish() so its 120s timer end (EVT-02) is unchanged.
    /// RaidEvent uses this to end on "all enemies dead" / "Citadel destroyed" (D-04).
    /// </summary>
    private bool finished;

    /// <summary>Subclasses (e.g. RaidEvent) call this to end the event on a condition. Additive — Drought ignores it.</summary>
    protected void Finish() => finished = true;

    /// <summary>True once the timer elapses OR a subclass called Finish(); GameEventSystem reads this to auto-EndEvent.</summary>
    public bool IsFinished => finished || ElapsedTime >= Duration;

    // Sealed framework methods — concrete events override the protected hooks below.

    public void Start()
    {
        ElapsedTime = 0f;
        finished = false;   // reset condition flag on (re)start — keeps Drought's timer-only path intact
        OnStart();
    }

    public void Tick(float deltaTime)
    {
        ElapsedTime += deltaTime;
        OnTick(deltaTime);
    }

    public void End()
    {
        OnEnd();
    }

    // === Strategy hooks — override in subclass ===

    protected abstract void OnStart();
    protected abstract void OnTick(float deltaTime);
    protected abstract void OnEnd();
}
