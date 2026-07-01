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
    public int workersRequired = 0;     // Tartak: 2 pracowników

    [Header("Production (jeśli applicable)")]
    public bool isProducer = false;
    public string producedResource = "";
    public int productionAmount = 1;
    public float productionInterval = 5f;

    [Header("Special")]
    public bool canBeDestroyed = true;  // Cytadela: false
}
