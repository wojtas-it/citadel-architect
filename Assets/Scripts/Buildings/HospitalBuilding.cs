using UnityEngine;

/// <summary>
/// Runtime behaviour for a Szpital (Phase 4.1 — D-03). Added by BuildingSystem.PlaceBuilding when
/// BuildingData.isHealer == true (the additive branch mirroring the isProducer ->
/// AddComponent&lt;ProductionBuilding&gt;() pattern).
///
/// Responsibilities (thin — all the healing math lives in HealingManager):
///   * On enable: register this Szpital + its patient slots with HealingManager.
///   * On disable/destroy: unregister (symmetric, Pitfall-4) so HealingManager trims its in-hospital
///     set and demotes the overflow back to home rate KEEPING progress (no progress lost on demolish).
///   * Expose <see cref="PatientSlots"/> (default 2) and <see cref="HasWorker"/> for the healing tick.
///
/// The 1 WORKER slot is NOT created here — Building.Initialize already adds a WorkerSlots component
/// when BuildingData.maxWorkers &gt; 0 (Szpital asset sets maxWorkers = 1). HasWorker simply reads that
/// shared Phase-4 assignment state, so the Szpital's worker is assigned through the SAME
/// BuildingSelector + assignment panel as every other work building (reused, not rebuilt).
/// </summary>
[RequireComponent(typeof(Building))]
public class HospitalBuilding : MonoBehaviour
{
    [Header("Healing (Phase 4.1 — D-03; balans Phase 13)")]
    [Tooltip("Ile rannych może leżeć w tym Szpitalu naraz (D-03 domyślnie 2).")]
    [SerializeField] private int patientSlots = 2;

    /// <summary>Patient capacity of this Szpital (HealingManager sums these across all Szpitals).</summary>
    public int PatientSlots => Mathf.Max(0, patientSlots);

    /// <summary>
    /// D-03 worker gate: true when the Szpital's 1 worker slot is filled (read from the Phase-4
    /// WorkerSlots component seeded by Building.Initialize when maxWorkers &gt; 0). Null-safe: if there
    /// is no WorkerSlots component (asset misconfigured with maxWorkers == 0) this returns false, so
    /// the Szpital heals at home rate only — HealingManager's allowBonusWithoutWorker flag can override.
    /// </summary>
    public bool HasWorker
    {
        get
        {
            WorkerSlots slots = GetComponent<WorkerSlots>();
            return slots != null && slots.assignedWorkers > 0;
        }
    }

    void OnEnable()
    {
        if (HealingManager.Instance != null)
            HealingManager.Instance.RegisterHospital(this);
    }

    void OnDisable()
    {
        // Symmetric with OnEnable (Pitfall-4). Covers both demolish (Destroy) and disable. Null-safe:
        // HealingManager may already be gone on scene teardown.
        if (HealingManager.Instance != null)
            HealingManager.Instance.UnregisterHospital(this);
    }
}
