using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Runtime-creates a "Wywołaj najazd" button in the HUD by CLONING the existing DroughtTestButton.
/// Approach: no scene YAML edits (scene asset is binary YAML — editing risks breaking other refs).
/// On Awake we find DroughtTestButton, Instantiate it as a sibling, offset its position, REASSIGN its
/// onClick UnityEvent (the original has a PERSISTENT StartDrought listener which RemoveAllListeners
/// CANNOT remove — see HIGH-2 fix note), and relabel the child TMP/Text label to "Wywołaj najazd".
///
/// Phase 5 (T6): onClick now triggers a REAL RaidEvent via GameEventSystem.StartEvent&lt;RaidEvent&gt;()
/// (EVT-04). The Phase 2 opposite-edge test spawn (SpawnEnemyWave) is retired — RaidEvent now owns spawning,
/// AI, and lifecycle. EVT-06 (single active event) is enforced inside StartEvent: a raid is blocked + logged
/// while Drought is active and vice versa.
/// Attach this component to ANY GameObject in GameScene (Inspector workflow — see manual checklist).
/// </summary>
public class RaidButtonHandler : MonoBehaviour
{
    [Header("Raid Button")]
    [Tooltip("Offset (X, Y) in pixels of the cloned button relative to DroughtTestButton position.")]
    [SerializeField] Vector2 buttonOffset = new Vector2(0, -60);

    void Awake()
    {
        CreateRaidButton();
    }

    void CreateRaidButton()
    {
        // Find the existing Susza button (verified in GameScene.unity:4062 as named "DroughtTestButton")
        GameObject droughtButtonGO = GameObject.Find("DroughtTestButton");
        if (droughtButtonGO == null)
        {
            Debug.LogError("RaidButtonHandler: nie znaleziono DroughtTestButton w scenie — nie można utworzyć przycisku raid");
            return;
        }

        // B1: manual debug triggers (Susza / Najazd) are ONLY for the Prototyp (sandbox) scenario.
        // In real scenarios raids/droughts arrive automatically, so we hide the drought button we
        // found AND skip creating the raid button entirely when not in sandbox.
        if (!IsSandbox())
        {
            droughtButtonGO.SetActive(false);
            Debug.Log("RaidButtonHandler: scenariusz != Prototyp (sandbox) - ukryto przyciski debugowe (Susza/Najazd).");
            return;
        }

        // Clone as sibling under the same parent canvas
        GameObject raidButtonGO = Instantiate(droughtButtonGO, droughtButtonGO.transform.parent);
        raidButtonGO.name = "RaidTestButton";

        // Offset the position so the buttons don't overlap
        RectTransform rt = raidButtonGO.GetComponent<RectTransform>();
        if (rt != null)
            rt.anchoredPosition += buttonOffset;

        // Relabel the child text (TMP) to "Wywołaj najazd"
        var labelTMP = raidButtonGO.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
        if (labelTMP != null)
            labelTMP.text = "Wywołaj najazd";
        else
        {
            // Fallback for legacy UnityEngine.UI.Text (defensive — DroughtTestButton uses TMP per scene file)
            var legacyText = raidButtonGO.GetComponentInChildren<Text>(includeInactive: true);
            if (legacyText != null) legacyText.text = "Wywołaj najazd";
        }

        // CRITICAL FIX (HIGH-2): The cloned button still has the PERSISTENT StartDrought listener
        // (serialized m_PersistentCalls — RemoveAllListeners does NOT remove these, only runtime listeners).
        // Solution: REPLACE the entire onClick UnityEvent with a fresh instance — drops persistent +
        // runtime listeners in one shot, then add only our raid handler.
        Button btn = raidButtonGO.GetComponent<Button>();
        if (btn == null)
        {
            Debug.LogError("RaidButtonHandler: cloned RaidTestButton has no Button component");
            return;
        }
        btn.onClick = new Button.ButtonClickedEvent();  // Drops persistent StartDrought + any runtime listeners
        btn.onClick.AddListener(TriggerRaid);

        Debug.Log("RaidButtonHandler: utworzono przycisk 'Wywołaj najazd'");
    }

    /// <summary>
    /// EVT-04 (T6): start a real RaidEvent through the event system. EVT-06 (D-05) is enforced inside
    /// StartEvent — if Drought (or any event) is already active, the raid is blocked + "Zdarzenie już aktywne!"
    /// is logged. RaidEvent (not this handler) owns spawning, enemy AI, Citadel attack, and lifecycle.
    /// </summary>
    public void TriggerRaid()
    {
        if (GameEventSystem.Instance == null)
        {
            Debug.LogError("RaidButtonHandler: GameEventSystem.Instance == null — nie można wywołać najazdu");
            return;
        }
        GameEventSystem.Instance.StartEvent<RaidEvent>();
    }

    /// <summary>
    /// B1: true only in the Prototyp sandbox scenario. ScenarioManager.Current is always non-null
    /// (defaults to the prototyp sandbox on direct GameScene launch), so debug buttons stay available
    /// when testing the scene directly, and are hidden in any real (non-sandbox) scenario.
    /// </summary>
    static bool IsSandbox()
    {
        var current = CitadelArchitect.Scenarios.ScenarioManager.Current;
        return current == null || current.sandbox;
    }
}
