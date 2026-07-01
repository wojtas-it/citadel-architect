using System;
using UnityEngine;

/// <summary>
/// Phase 12 (TRAIN-01/02, D-02/D-07): trening Koszar W CZASIE z paskiem postepu.
///
/// Klik "Trenuj" (BuildingPanelController) -> BeginTraining(): placi chleb Z GORY (eskalujacy koszt,
/// nie zwracany przy pauzie) i startuje timed training. Update() advansuje progress01 czasem GRY;
/// NOC WSTRZYMUJE (DayNightCycle.IsNight) — progres zachowany, wznawia o swicie (mirror
/// ProductionBuilding/HealingManager: takze pauza przy timeScale 0 / dt&lt;=0). Po ukonczeniu:
/// WorkerSlots.LevelUp() i przeliczenie statow zywych wojownikow tych Koszar (RecomputeStats).
///
/// Komponent dolaczany w runtime przez Building.Initialize gdy isBarracks (analogicznie do WorkerSlots/Health).
/// </summary>
[RequireComponent(typeof(WorkerSlots))]
public class KoszaryTraining : MonoBehaviour
{
    [Header("Trening (Phase 12 — tunable, balans Phase 13)")]
    [Tooltip("Czas trwania treningu w sekundach (czas gry; noc wstrzymuje).")]
    [SerializeField] private float trainDuration = 10f;

    [Tooltip("Eskalujący koszt chleba: idx 0 = lvl1->2 (3), idx 1 = lvl2->3 (6).")]
    [SerializeField] private int[] trainCostPerLevel = { 3, 6 };

    private WorkerSlots slots;

    /// <summary>Czy trening aktualnie trwa.</summary>
    public bool IsTraining { get; private set; }

    /// <summary>Postep treningu 0..1 (dla paska w panelu). 0 gdy nie trwa.</summary>
    [Range(0f, 1f)] public float progress01;

    /// <summary>Powiadamia panel o starcie/postepie/zakonczeniu treningu (odswiezenie paska/przycisku).</summary>
    public event Action OnTrainingChanged;

    void Awake()
    {
        slots = GetComponent<WorkerSlots>();
    }

    /// <summary>Koszt chleba treningu z aktualnego poziomu na nastepny (clamp do tablicy; sane default).</summary>
    public int NextTrainCost()
    {
        if (slots == null) slots = GetComponent<WorkerSlots>();
        if (trainCostPerLevel == null || trainCostPerLevel.Length == 0) return 3;
        int idx = Mathf.Clamp((slots != null ? slots.level : 1) - 1, 0, trainCostPerLevel.Length - 1);
        return trainCostPerLevel[idx];
    }

    /// <summary>Czy stac na trening (jest ResourceManager i wystarczajaco chleba).</summary>
    public bool CanAffordTrain()
    {
        return ResourceManager.Instance != null &&
               ResourceManager.Instance.GetResourceAmount("chleb") >= NextTrainCost();
    }

    /// <summary>Czy trwa najazd (RaidEvent) — blokuje start treningu i wstrzymuje trwajacy.</summary>
    private bool RaidActive => GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();

    /// <summary>Czy mozna rozpoczac trening: sa Koszary z miejscem na awans, stac na chleb, nic nie trwa, brak najazdu.</summary>
    public bool CanTrain => slots != null && slots.CanLevelUp && CanAffordTrain() && !IsTraining && !RaidActive;

    /// <summary>
    /// Rozpocznij trening: placi chleb Z GORY (nie zwracany przy pauzie) i startuje pasek postepu.
    /// Loguje po polsku konkretny powod gdy sie nie da; zwraca false.
    /// </summary>
    public bool BeginTraining()
    {
        if (slots == null) slots = GetComponent<WorkerSlots>();

        if (RaidActive)
        {
            Debug.Log("Nie można trenować podczas najazdu");
            return false;
        }
        if (IsTraining)
        {
            Debug.Log("Trening już trwa");
            return false;
        }
        if (slots == null || !slots.CanLevelUp)
        {
            Debug.Log("Koszary na maksymalnym poziomie — nie można trenować");
            return false;
        }
        if (ResourceManager.Instance == null)
        {
            Debug.LogWarning("[KoszaryTraining] Brak ResourceManager — nie mogę pobrać chleba.");
            return false;
        }

        int cost = NextTrainCost();
        if (!ResourceManager.Instance.RemoveResource("chleb", cost))
        {
            Debug.Log("Brak chleba na trening");
            return false;
        }

        IsTraining = true;
        progress01 = 0f;
        Debug.Log($"Rozpoczęto trening (koszt {cost} chleba)");
        OnTrainingChanged?.Invoke();
        return true;
    }

    void Update()
    {
        if (!IsTraining) return;

        // D-07: noc wstrzymuje trening (progres zachowany, wznawia o swicie).
        // Najazd takze wstrzymuje (progres zachowany, wznawia po zakonczeniu raidu).
        if ((DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight) || RaidActive) return;

        // mirror HealingManager: pauza przy timeScale 0 (dt<=0) — postep nie maleje.
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        progress01 += dt / Mathf.Max(0.0001f, trainDuration);
        if (progress01 >= 1f)
        {
            progress01 = 1f;
            CompleteTraining();
        }
        else
        {
            OnTrainingChanged?.Invoke();
        }
    }

    void CompleteTraining()
    {
        IsTraining = false;
        progress01 = 0f;

        if (slots != null && slots.CanLevelUp)
            slots.LevelUp();

        int newLevel = slots != null ? slots.Level : 1;

        // Przelicz staty ZYWYCH wojownikow tych Koszar (wystawionych/idle), by awans dzialal natychmiast.
        Warrior[] all = FindObjectsByType<Warrior>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].SourceKoszary == slots)
                all[i].RecomputeStats(newLevel);
        }

        Debug.Log($"Trening zakończony — poziom Koszar {newLevel}");
        OnTrainingChanged?.Invoke();
    }
}
