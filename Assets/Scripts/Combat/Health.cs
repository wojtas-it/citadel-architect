using System;
using UnityEngine;

/// <summary>
/// Damageable HP for NON-Unit objects (the Citadel). Seeded from <see cref="BuildingData.maxHP"/> in
/// <c>Building.Initialize</c>. Units do NOT use this — they implement <see cref="IDamageable"/> directly so
/// their HP stays visible on the Unit component (COMBAT-01).
///
/// Phase 3: VALUES ONLY — the Citadel is NOT attacked yet (CIT-02 enemy-attack is Phase 5, CIT-04 Game Over
/// is Phase 7). <see cref="TakeDamage"/> exists so Phase 5 can call it and Phase 7 can bind the same HP bar
/// (<see cref="UnitHealthBar"/>) to this <see cref="IDamageable"/> (CIT-03).
/// </summary>
public class Health : MonoBehaviour, IDamageable
{
    [Header("HP (CIT-01 — readable in inspector)")]
    [SerializeField] private int maxHP = 150;
    [SerializeField] private int currentHP = 150;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;

    public event Action OnHealthChanged;

    /// <summary>Seed HP from data (called by Building.Initialize). currentHP starts at full.</summary>
    public void Configure(int max)
    {
        maxHP = Mathf.Max(1, max);
        currentHP = maxHP;
        OnHealthChanged?.Invoke();
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || currentHP <= 0) return;
        currentHP = Mathf.Max(0, currentHP - amount);
        OnHealthChanged?.Invoke();
        // Phase 3: no death handling here. Citadel HP=0 -> Game Over is Phase 7 (CIT-04).
    }

    /// <summary>
    /// Phase P7 (citadel repair) -- restore 'amount' HP, clamped to MaxHP, and raise OnHealthChanged.
    /// Added because no heal/restore existed; CitadelRepair uses this to convert resources into HP.
    /// No-op when amount is non-positive or HP is already full. Does NOT revive a destroyed (HP==0)
    /// Citadel, so it cannot undo Game Over.
    /// </summary>
    public void Heal(int amount)
    {
        if (amount <= 0 || currentHP <= 0 || currentHP >= maxHP) return;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        OnHealthChanged?.Invoke();
    }
}
