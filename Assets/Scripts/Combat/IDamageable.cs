using System;

/// <summary>
/// Shared damage contract (D-08) — implemented by <see cref="Unit"/> and by the Citadel's
/// <see cref="Health"/> component. Lets the combat layer, the HP bar (<see cref="UnitHealthBar"/>),
/// and future Phase 5 (enemy hits Citadel) / Phase 9 (ranged) all speak one vocabulary:
/// read HP, deal damage, observe HP changes — without per-frame polling.
/// </summary>
public interface IDamageable
{
    /// <summary>Current hit points (clamped to >= 0 by the implementation).</summary>
    int CurrentHP { get; }

    /// <summary>Maximum hit points.</summary>
    int MaxHP { get; }

    /// <summary>Apply 'amount' damage. Implementations clamp at 0 and handle death/Game Over themselves.</summary>
    void TakeDamage(int amount);

    /// <summary>Raised after CurrentHP changes — drives the HP bar (event-driven, no polling).</summary>
    event Action OnHealthChanged;
}
