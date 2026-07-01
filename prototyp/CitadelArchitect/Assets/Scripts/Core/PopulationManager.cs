using UnityEngine;
using System;

public class PopulationManager : MonoBehaviour
{
    public static PopulationManager Instance { get; private set; }

    [Header("Population")]
    public int currentPopulation = 0;  // Wolna populacja
    public int maxPopulation = 0;      // Maksymalna z budynków
    public int usedPopulation = 0;     // Zajêta w budynkach produkcyjnych

    [Header("Morale")]
    public float morale = 100f;        // 0-100%

    public event Action OnPopulationChanged;
    public event Action OnMoraleChanged;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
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