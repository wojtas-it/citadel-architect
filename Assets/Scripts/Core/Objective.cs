using System;

/// <summary>P4 — rodzaj celu dynamicznego.</summary>
public enum ObjectiveType { Resource, Population, Warriors, Building }

/// <summary>
/// P4 — pojedynczy cel/zadanie dynamiczne. POLA SERIALIZOWALNE (plain data) — pod przyszly zapis gry (P6).
/// Postep mierzony jest "absolutnie" (CurrentValue >= targetAmount), wiec cel typu "zgromadz X" =
/// "miej X jednoczesnie". Logike spawnu/nagrody/kary trzyma ObjectiveManager.
/// </summary>
[Serializable]
public class Objective
{
    public ObjectiveType type;
    public string targetKey;     // nazwa zasobu / nazwa budynku ("" dla Population/Warriors)
    public int targetAmount;     // wartosc docelowa (absolutna, mierzona >=)
    public int deadlineDay;      // dzien (DayNumber) do ktorego wlacznie trzeba spelnic cel
    public int weight;           // 1..3 — skala kary/nagrody
    public string description;   // tekst PL do HUD / banera

    /// <summary>Aktualna wartosc postepu czytana z managerow (null-safe -> 0).</summary>
    public int CurrentValue()
    {
        switch (type)
        {
            case ObjectiveType.Resource:
                return ResourceManager.Instance != null ? ResourceManager.Instance.GetResourceAmount(targetKey) : 0;
            case ObjectiveType.Population:
            {
                var pm = PopulationManager.Instance;
                return pm != null ? pm.currentPopulation + pm.usedPopulation : 0;
            }
            case ObjectiveType.Warriors:
                return PopulationManager.Instance != null ? PopulationManager.Instance.Warriors : 0;
            case ObjectiveType.Building:
                return ObjectiveManager.CountBuildings(targetKey);
            default:
                return 0;
        }
    }

    public bool IsComplete() => CurrentValue() >= targetAmount;
}
