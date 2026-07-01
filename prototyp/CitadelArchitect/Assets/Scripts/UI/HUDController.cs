using UnityEngine;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Resource Texts")]
    [SerializeField] private TextMeshProUGUI drewnoText;
    [SerializeField] private TextMeshProUGUI kamienText;
    [SerializeField] private TextMeshProUGUI zbozeText;
    [SerializeField] private TextMeshProUGUI makaText;
    [SerializeField] private TextMeshProUGUI chlebText;
    [SerializeField] private TextMeshProUGUI jagodyText;

    [Header("Population & Morale")]
    [SerializeField] private TextMeshProUGUI populationText;
    [SerializeField] private TextMeshProUGUI moraleText;

    void Start()
    {
        ResourceManager.Instance.OnResourceChanged += UpdateUI;
        PopulationManager.Instance.OnPopulationChanged += UpdateUI;
        PopulationManager.Instance.OnMoraleChanged += UpdateUI;
        UpdateUI();
    }

    void UpdateUI()
    {
        drewnoText.text = "Drewno: " + ResourceManager.Instance.drewno;
        kamienText.text = "Kamieñ: " + ResourceManager.Instance.kamien;
        zbozeText.text = "Zbo¿e: " + ResourceManager.Instance.zboze;
        makaText.text = "M¹ka: " + ResourceManager.Instance.maka;
        chlebText.text = "Chleb: " + ResourceManager.Instance.chleb;
        jagodyText.text = "Jagody: " + ResourceManager.Instance.jagody;

        // Populacja i Morale
        populationText.text = $"Populacja: {PopulationManager.Instance.currentPopulation} / {PopulationManager.Instance.maxPopulation}";
        moraleText.text = $" Morale: {PopulationManager.Instance.morale:F0}%";
    }

    void OnDestroy()
    {
        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnResourceChanged -= UpdateUI;
        if (PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged -= UpdateUI;
            PopulationManager.Instance.OnMoraleChanged -= UpdateUI;
        }
    }
}