using UnityEngine;
using TMPro;

/// <summary>
/// Phase 7 (07-01 T2, UI-02 / D-02) — minimal live raid counter: "Wrogowie: N | Obrońcy: M".
///
/// Visible ONLY during a raid (toggled by the GameEventSystem start/end signal); hidden otherwise.
/// Mirrors the <see cref="DayNightDisplay"/> pattern: a small MonoBehaviour that reads a registry in
/// Update and writes a <see cref="TextMeshProUGUI"/>. SEPARATE component — HUDController.cs (Windows-1250)
/// is NOT edited (UI-03).
///
/// Data comes from <see cref="UnitRegistry"/> (static class, no roster-changed event), so we POLL while
/// visible: enemies = <c>UnitRegistry.EnemyCount</c>, defenders = <c>UnitRegistry.Defenders.Count</c>
/// (Civilians + Warriors that are alive — the registry unregisters on death). Polling is trivial (≤45 units)
/// and only runs while the counter is shown.
///
/// OnEventStarted/OnEventEnded are PARAMETERLESS Action (fire for ANY event), so we filter by re-querying
/// GameEventSystem.IsActive&lt;RaidEvent&gt;() rather than inspecting an event argument.
///
/// HUMAN: add a TMP text to the HUD canvas (sibling of HUDController's objects, NOT inside them), wrap it in
/// a 'root' container, attach this component, assign label + root.
/// </summary>
public class RaidCounterDisplay : MonoBehaviour
{
    [Header("Raid counter (UI-02)")]
    [Tooltip("Tekst licznika, np. „Wrogowie: 5 | Obrońcy: 3”. NOWY obiekt TMP — nie edytuj HUDController.")]
    [SerializeField] private TextMeshProUGUI label;

    [Tooltip("Kontener pokazywany tylko podczas raidu (zwykle rodzic tekstu). Domyślnie ukryty.")]
    [SerializeField] private GameObject root;

    void Awake()
    {
        // Hidden until a raid starts.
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

        // A raid may already be active when this enables (e.g. component toggled mid-raid).
        bool raidActive = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        SetVisible(raidActive);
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
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>())
            SetVisible(true);
    }

    private void HandleEventEnded()
    {
        // Only hide once no raid is active (parameterless event fires for any event end).
        bool raidActive = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        if (!raidActive)
            SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        if (root != null && root.activeSelf != visible)
            root.SetActive(visible);
    }

    void Update()
    {
        // Only build the string while shown (poll because UnitRegistry has no change event).
        if (label == null) return;
        if (root != null && !root.activeSelf) return;

        int enemies = UnitRegistry.EnemyCount;
        int defenders = UnitRegistry.Defenders.Count;
        label.text = $"Wrogowie: {enemies} | Obrońcy: {defenders}";
    }
}
