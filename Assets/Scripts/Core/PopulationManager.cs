using UnityEngine;
using System;

public class PopulationManager : MonoBehaviour
{
    public static PopulationManager Instance { get; private set; }

    [Header("Population")]
    public int currentPopulation = 0;  // Wolna populacja
    public int maxPopulation = 0;      // Maksymalna z budynków
    public int usedPopulation = 0;     // Zajęta w budynkach produkcyjnych

    [Header("Morale")]
    public float morale = 100f;        // 0-100%

    public event Action OnPopulationChanged;
    public event Action OnMoraleChanged;

    // Phase 4 (D-03/D-06): liczniki ról + licznik rannych (additive).
    // To tylko bookkeeping do wyświetlania — arytmetyka wolnej/zajętej puli zostaje
    // w UsePopulation/FreePopulation (nietknięta).
    private int warriorsCount = 0;
    private int workersCount = 0;
    private int injuredCount = 0;

    public int Warriors => warriorsCount;            // przypisani jako wojownicy (Koszary)
    public int Workers => workersCount;              // przypisani do budynków produkcyjnych
    public int Unassigned => currentPopulation;      // wolni osadnicy
    public int Injured => injuredCount;              // ranni, czekają na leczenie (Phase 4.1)

    /// <summary>Mnoznik produkcji wg morale: >=70 = 1.0 (pelna), ponizej liniowo w dol do 0.3 przy morale 0.
    /// Czytane przez ProductionBuilding — niezadowoleni osadnicy produkuja wolniej. Niskie morale = spirala.</summary>
    public float ProductionMultiplier
    {
        get
        {
            float m = Mathf.Clamp(morale, 0f, 100f);
            return m >= 70f ? 1f : Mathf.Lerp(0.3f, 1f, m / 70f);
        }
    }

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void OnEnable()
    {
        // Phase 4 (D-06): śmierć jednostki nie-Enemy zasila licznik rannych. Symetryczne +=/-= (brak wycieku).
        Unit.OnUnitDied += RegisterInjured;
    }

    void OnDisable()
    {
        Unit.OnUnitDied -= RegisterInjured;
    }

    // === POPULACJA ===

    public void AddMaxPopulation(int amount)
    {
        maxPopulation += amount;
        currentPopulation += amount;
        OnPopulationChanged?.Invoke();
        Debug.Log($"+{amount} max populacji (teraz: {currentPopulation}/{maxPopulation})");
    }

    public void RemoveMaxPopulation(int amount)
    {
        maxPopulation -= amount;
        if (currentPopulation > maxPopulation)
            currentPopulation = maxPopulation;
        OnPopulationChanged?.Invoke();
    }

    public bool UsePopulation(int amount)
    {
        if (currentPopulation >= amount)
        {
            currentPopulation -= amount;
            usedPopulation += amount;
            OnPopulationChanged?.Invoke();
            return true;
        }
        Debug.LogWarning("Brak wolnej populacji!");
        return false;
    }

    public void FreePopulation(int amount)
    {
        currentPopulation += amount;
        usedPopulation -= amount;
        if (currentPopulation < 0) currentPopulation = 0;
        OnPopulationChanged?.Invoke();
    }

    public bool HasFreePopulation(int amount)
    {
        return currentPopulation >= amount;
    }

    // === ROLE / RANNI (Phase 4 — additive, bez zmiany matematyki Use/Free) ===

    public void RegisterAssigned(WorkerRole role)
    {
        if (role == WorkerRole.Warrior) warriorsCount++;
        else workersCount++;
        OnPopulationChanged?.Invoke();
    }

    public void RegisterUnassigned(WorkerRole role)
    {
        if (role == WorkerRole.Warrior)
            warriorsCount = Mathf.Max(0, warriorsCount - 1);
        else
            workersCount = Mathf.Max(0, workersCount - 1);
        OnPopulationChanged?.Invoke();
    }

    // D-06: zginęła jednostka nie-Enemy. Slot przepada (usedPopulation--), licznik roli spada,
    // licznik rannych rośnie. currentPopulation NIE jest ruszane — ranni NIE wracają do puli wolnej
    // w Phase 4 (Phase 4.1 robi leczenie/powrót).
    public void RegisterInjured(WorkerRole role)
    {
        usedPopulation = Mathf.Max(0, usedPopulation - 1);
        if (role == WorkerRole.Warrior)
            warriorsCount = Mathf.Max(0, warriorsCount - 1);
        else
            workersCount = Mathf.Max(0, workersCount - 1);
        injuredCount++;
        OnPopulationChanged?.Invoke();
        Debug.Log($"Osadnik ranny (ranni: {injuredCount})");
    }

    // Phase 4.1 (D-01): ranny wyleczony przez HealingManager wraca do WOLNEJ puli (nieprzypisany,
    // mozna go znow przypisac gdziekolwiek). Odwrotnosc czesci RegisterInjured: licznik rannych spada,
    // currentPopulation rosnie o 1. maxPopulation/usedPopulation NIE sa ruszane (slot juz przepadl przy
    // RegisterInjured). Wolane DOKLADNIE raz na pacjenta przy progress01 >= 1 (brak podwojnego liczenia).
    public void ReturnHealed()
    {
        if (injuredCount <= 0) return;   // guard: nigdy nie schodzimy ponizej 0 rannych
        injuredCount--;
        currentPopulation++;
        OnPopulationChanged?.Invoke();
        Debug.Log($"Osadnik wyleczony — wraca do puli (ranni: {injuredCount}, wolni: {currentPopulation})");
    }

    // === MORALE ===

    public void ChangeMorale(float amount)
    {
        morale += amount;
        morale = Mathf.Clamp(morale, 0f, 100f);
        OnMoraleChanged?.Invoke();
        Debug.Log($"Morale: {morale:F0}%");
    }

    public void SetMorale(float value)
    {
        morale = Mathf.Clamp(value, 0f, 100f);
        OnMoraleChanged?.Invoke();
    }
}