using UnityEngine;
using TMPro;

/// <summary>
/// HUD widget for the recovery loop (Phase 4.1). Mirrors DayNightDisplay / PopulationRolesDisplay:
/// a small MonoBehaviour that reads HealingManager.Instance in Update and writes a TextMeshProUGUI.
///
/// SEPARATE component on purpose — HUDController.cs is Windows-1250 encoded (mojibake risk) and must
/// NOT be edited. Reconciliation with Phase 4's "Ranni: N" widget (PopulationRolesDisplay): that widget
/// already shows the RAW injured count, so this one adds only the IN-TREATMENT detail
/// ("W leczeniu: {InHospital}/{TotalInjured}") to avoid a duplicate "Ranni" label.
///
/// healingText is wired by a human in the Unity Editor (NEW TMP object — do not edit HUDController);
/// see 04.1-MANUAL-CHECKLIST.md. All refs are optional and null-safe.
/// </summary>
public class HealingDisplay : MonoBehaviour
{
    [Header("Healing HUD (Phase 4.1)")]
    [Tooltip("Tekst leczenia, np. „W leczeniu: 1/3” (NOWY obiekt TMP — nie edytuj HUDController).")]
    [SerializeField] private TextMeshProUGUI healingText;

    [Tooltip("Pokazac widget gdy nie ma rannych (true) czy ukryc tekst (false).")]
    [SerializeField] private bool showWhenEmpty = true;

    void Update()
    {
        if (healingText == null) return;

        HealingManager hm = HealingManager.Instance;
        if (hm == null)
        {
            if (!showWhenEmpty) healingText.text = "";
            return;
        }

        int total = hm.TotalInjured;
        if (total == 0 && !showWhenEmpty)
        {
            healingText.text = "";
            return;
        }

        // Ranni ZAWSZE sie lecza (w domu wolniej, w szpitalu 2x szybciej). Dawny "0/N" mylil, ze nikt sie
        // nie leczy gdy brak szpitala — teraz pokazujemy ze sa w leczeniu, a szpitalny detal tylko gdy jest.
        int slots = hm.TotalHospitalSlots;
        int homeless = hm.HomelessInTreatment;
        string homelessPart = homeless > 0 ? $"  •  bezdomni {homeless} (2x wolniej)" : "";

        if (total == 0)
            healingText.text = "Ranni: 0";
        else if (slots > 0)
            healingText.text = $"Ranni w leczeniu: {total}  •  szpital {hm.InHospitalCount}/{slots}{homelessPart}";
        else
            healingText.text = $"Ranni w leczeniu: {total}{homelessPart}";
    }
}
