using UnityEngine;

[CreateAssetMenu(fileName = "New Building", menuName = "Citadel/Building Data")]
public class BuildingData : ScriptableObject
{
    [Header("Basic Info")]
    public string buildingName;
    public Sprite sprite;

    [Header("Grid Placement")]
    [Tooltip("Rozmiar na siatce (np. 1x1, 2x2, 3x3)")]
    public Vector2Int gridSize = new Vector2Int(1, 1);

    [Tooltip("Mnożnik skali sprite'a (dostosuj żeby pasował do siatki)")]
    public float spriteScale = 1f;

    [Header("Costs")]
    public int woodCost = 0;
    public int stoneCost = 0;

    [Header("Population")]
    public int populationProvided = 0;  // Dom: +5

    [Header("Workers (Phase 4 — manual assignment)")]
    [Tooltip("Maks. ręcznie przypisanych pracowników (0..N). 0 = budynek nie zatrudnia.")]
    public int maxWorkers = 0;

    [Header("Barracks / Koszary (Phase 4)")]
    [Tooltip("Czy ten budynek to Koszary (przypisany osadnik = wojownik, nie spawnowany na grid).")]
    public bool isBarracks = false;

    [Tooltip("Dodatkowy koszt drewna na rekrutację wojownika (poza 1 populacją). 0 = za darmo.")]
    public int recruitWoodCost = 0;

    [Tooltip("Dodatkowy koszt kamienia na rekrutację wojownika (poza 1 populacją). 0 = za darmo.")]
    public int recruitStoneCost = 0;

    [Header("Healing / Szpital (Phase 4.1 - D-03)")]
    [Tooltip("Szpital: leczy rannych 2x szybciej. Seeduje HospitalBuilding (2 sloty pacjentów + 1 pracownik).")]
    public bool isHealer = false;

    [Header("Production (jeśli applicable)")]
    public bool isProducer = false;
    public string producedResource = "";
    public int productionAmount = 1;
    public float productionInterval = 5f;

    [Header("Production Input (opcjonalny surowiec wejściowy)")]
    [Tooltip("Surowiec zużywany do produkcji (np. 'zboze' dla Piekarni). Pusty = brak wejścia (zachowanie jak dotychczas).")]
    public string inputResource = "";

    [Tooltip("Ile surowca wejściowego zużywa jeden cykl produkcji. Aktywne tylko gdy inputResource jest ustawione.")]
    public int inputAmount = 0;

    [Header("Special")]
    public bool canBeDestroyed = true;  // Cytadela: false

    [Header("Combat / HP")]
    [Tooltip("Maks. HP budynku jako cel ataku. 0 = budynek nie jest celem walki. Cytadela: 150 (CIT-01).")]
    public int maxHP = 0;
}
