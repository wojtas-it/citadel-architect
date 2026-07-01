using UnityEngine;
using TMPro;

/// <summary>
/// HUD z rozbiciem populacji na role (Phase 4, D-03). Pokazuje wolnych + total + Wojownicy /
/// Pracownicy / Ranni, np.: „Wolni: 3 / 10  |  Wojownicy: 2  |  Pracownicy: 4  |  Ranni: 1".
///
/// To OSOBNY komponent (jak DayNightDisplay/ClockDisplay) — HUDController.cs jest w Windows-1250
/// i NIE wolno go edytować. Subskrybuje PopulationManager.OnPopulationChanged i przerysowuje tekst
/// przy każdej zmianie populacji (przypisanie / rekrutacja / odpięcie / rozbiórka / ranny).
///
/// Pole rolesText przypina człowiek w Unity (NOWY obiekt TMP, nie ruszamy istniejącego tekstu
/// Populacja z HUDController) — patrz 04-MANUAL-CHECKLIST.md. Wszystkie referencje null-safe.
/// </summary>
public class PopulationRolesDisplay : MonoBehaviour
{
    [Header("Roles HUD (D-03)")]
    [Tooltip("Tekst z rozbiciem populacji na role (NOWY obiekt TMP — nie edytuj HUDController).")]
    [SerializeField] private TextMeshProUGUI rolesText;

    void Start()
    {
        if (PopulationManager.Instance != null)
            PopulationManager.Instance.OnPopulationChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (PopulationManager.Instance != null)
            PopulationManager.Instance.OnPopulationChanged -= Refresh;
    }

    void Refresh()
    {
        if (rolesText == null) return;

        PopulationManager pm = PopulationManager.Instance;
        if (pm == null) return;

        // „Ranni" pokazujemy zawsze (0 jest ok) — to forward-looking licznik pod Phase 4.1.
        rolesText.text =
            $"Wolni: {pm.Unassigned} / {pm.maxPopulation}  |  " +
            $"Wojownicy: {pm.Warriors}  |  " +
            $"Pracownicy: {pm.Workers}  |  " +
            $"Ranni: {pm.Injured}";
    }
}
