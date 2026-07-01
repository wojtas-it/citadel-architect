using UnityEngine;
using TMPro;

/// <summary>
/// Phase 7 (07-01 T3, UI-01 / D-03) — big centered pre-raid warning: "NADCIĄGA NAJAZD! Xs".
///
/// Phase 5 exposes NO dedicated "warning started" event and no public remaining-time getter
/// (RaidEvent.warningRemaining is private). So this component runs its OWN countdown: it starts on the
/// GameEventSystem raid-start signal and counts down from <see cref="RaidConfig.WarningSeconds"/> (fallback
/// 4s when no RaidConfig in scene). The raid spawns its wave after that same number of seconds, so the
/// displayed countdown stays aligned with the actual spawn WITHOUT any Phase 5 change.
///
/// SEPARATE component — HUDController.cs (Windows-1250) is NOT edited (UI-03).
///
/// OnEventStarted/OnEventEnded are PARAMETERLESS Action (fire for ANY event), so we filter by re-querying
/// GameEventSystem.IsActive&lt;RaidEvent&gt;(). The warning hides when the countdown reaches 0 (= spawn moment)
/// or when the raid ends; it re-arms on the next raid (hidden, not disabled).
///
/// HUMAN: add a big CENTERED TMP (anchor center, large font, high sort order) wrapped in a 'root' container
/// on the HUD canvas; attach this component; assign label + root.
/// </summary>
public class RaidWarningDisplay : MonoBehaviour
{
    [Header("Pre-raid warning (UI-01)")]
    [Tooltip("Duży wyśrodkowany tekst, np. „NADCIĄGA NAJAZD! 4s”. NOWY obiekt TMP — nie edytuj HUDController.")]
    [SerializeField] private TextMeshProUGUI label;

    [Tooltip("Kontener ostrzeżenia (zwykle rodzic tekstu). Domyślnie ukryty; pokazywany tylko w oknie ostrzeżenia.")]
    [SerializeField] private GameObject root;

    [Tooltip("Awaryjny czas ostrzeżenia (sekundy), gdy brak RaidConfig w scenie.")]
    [SerializeField] private float fallbackWarningSeconds = 4f;

    private bool counting;
    private float remaining;

    void Awake()
    {
        if (root != null)
            root.SetActive(false);
    }

    void OnEnable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted += HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded += HandleEventEnded;
        }
    }

    void OnDisable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted -= HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded -= HandleEventEnded;
        }
    }

    private void HandleEventStarted()
    {
        // Parameterless event — only react if the active event is a raid.
        if (GameEventSystem.Instance == null || !GameEventSystem.Instance.IsActive<RaidEvent>())
            return;

        remaining = RaidConfig.Instance != null ? RaidConfig.Instance.WarningSeconds : fallbackWarningSeconds;

        // No warning window (instant raid) — keep hidden.
        if (remaining <= 0f)
        {
            Hide();
            return;
        }

        counting = true;
        if (root != null)
            root.SetActive(true);
        UpdateLabel();
    }

    private void HandleEventEnded()
    {
        // Raid ended (or any event ended while we were counting) — stop + hide.
        Hide();
    }

    void Update()
    {
        if (!counting) return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            // Reached the spawn moment — the wave appears now, so the warning disappears.
            Hide();
            return;
        }

        UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (label != null)
            label.text = $"NADCIĄGA NAJAZD! {Mathf.CeilToInt(remaining)}s";
    }

    private void Hide()
    {
        counting = false;
        if (root != null)
            root.SetActive(false);
    }
}
