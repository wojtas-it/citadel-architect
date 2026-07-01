using UnityEngine;

public class ProductionBuilding : MonoBehaviour
{
    [Header("Production Settings")]
    [SerializeField] public string producedResource = "";
    [SerializeField] public int productionAmount = 1;
    [SerializeField] public float productionInterval = 5f;

    private float productionTimer = 0f;
    private bool isProducing = false;
    private bool hasAssignedWorkers = false;

    public void StartProduction()
    {
        isProducing = true;
        productionTimer = 0f;
        Debug.Log($"{gameObject.name} rozpocz¹³ produkcjê {producedResource}");
    }

    public void AssignWorkers()
    {
        hasAssignedWorkers = true;
    }

    void Update()
    {
        if (!isProducing) return;

        // SprawdŸ czy jest Susza i budynek jest podatny
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.isEventActive)
        {
            if (GameEventSystem.Instance.currentEventName == "Susza")
            {
                // Pole Zbo¿a i Zbieracze nie produkuj¹ podczas Suszy
                if (producedResource == "zboze" || producedResource == "jagody")
                {
                    return; // Nie produkuj
                }
            }
        }

        // SprawdŸ czy budynek ma przypisanych pracowników
        Building building = GetComponent<Building>();
        if (building != null && building.populationRequired > 0)
        {
            if (!hasAssignedWorkers)
            {
                // Spróbuj przypisaæ pracowników jeœli s¹ dostêpni
                if (PopulationManager.Instance.HasFreePopulation(building.populationRequired))
                {
                    if (PopulationManager.Instance.UsePopulation(building.populationRequired))
                    {
                        hasAssignedWorkers = true;
                        Debug.Log($"{gameObject.name} otrzyma³ {building.populationRequired} pracowników!");
                    }
                }
                else
                {
                    return; // Brak pracowników, czekaj
                }
            }
        }

        productionTimer += Time.deltaTime;

        if (productionTimer >= productionInterval)
        {
            Produce();
            productionTimer = 0f;
        }
    }

    void Produce()
    {
        ResourceManager.Instance.AddResource(producedResource, productionAmount);
        Debug.Log($"{gameObject.name} wyprodukowa³ {productionAmount} {producedResource}");
    }
}