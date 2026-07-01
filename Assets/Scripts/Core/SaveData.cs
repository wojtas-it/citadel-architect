using System;
using System.Collections.Generic;

/// <summary>
/// P6 — zapis pojedynczego budynku (plain data, JsonUtility). Pozycja = origin (Building.gridX/gridY).
/// </summary>
[Serializable]
public class BuildingSave
{
    public string name;          // BuildingData.buildingName (np. "Cytadela", "Dom", "Browar")
    public int x;                // origin X (Building.gridX)
    public int y;                // origin Y (Building.gridY)
    public int assignedWorkers;  // WorkerSlots.assignedWorkers (0 gdy brak slotow)
    public int koszaryLevel = 1; // WorkerSlots.level (Koszary; 1 dla reszty)
    public int currentHP = -1;   // Health.CurrentHP; -1 = budynek bez Health
}

/// <summary>
/// P6 — pelny stan zapisu gry (JsonUtility). Zakres: PELNY, miedzy raidami. Jednostki najazdu nietrwale
/// (autozapis pomija raid). currentPopulation/usedPopulation NIE sa zapisywane — wyprowadzane na wczytaniu
/// (odbudowa budynkow -> maxPopulation; przypisanie pracownikow -> used). maxPopulation zapamietuje rowniez
/// bonus z Przybyszow (P4). Objective jest [Serializable] -> serializuje sie bezposrednio.
/// </summary>
[Serializable]
public class SaveGame
{
    public int version = 1;
    public string scenarioId;    // ScenarioData.id (slot zapisu = per scenariusz)
    public int day;              // DayNightCycle.DayNumber
    public int targetDays;       // WinConditionManager.TargetDays

    // zasoby (wszystkie 7)
    public int drewno, kamien, zboze, chleb, jagody, piwo;

    // populacja
    public int maxPopulation;    // max (budynki + ewentualny bonus Przybyszow)
    public float morale;

    // budynki (typ + pozycja + pracownicy + HP + poziom Koszar)
    public List<BuildingSave> buildings = new List<BuildingSave>();

    // cele dynamiczne (P4)
    public List<Objective> objectives = new List<Objective>();
    public int nextObjectiveDay;

    // kadencja raidow
    public int nextRaidDay;
    public int autoRaidCount;
    public int currentInterval;
    public int raidNumber;
}
