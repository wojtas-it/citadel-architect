using UnityEngine;

/// <summary>
/// Phase 7 (07-01 T1, CIT-03 / D-01) — visibility binder for the Citadel's world-space HP bar.
///
/// Reuses <see cref="UnitHealthBar"/> (Phase 3) over the Citadel by calling
/// <see cref="UnitHealthBar.Create"/> with the Citadel's <see cref="Health"/>, transform and renderer.
/// <see cref="UnitHealthBar"/> has NO hide logic (always visible once created), so this binder owns
/// visibility: the bar shows when a raid is active OR the Citadel is below full HP, and hides otherwise.
///
/// SEPARATE component on purpose — HUDController.cs is Windows-1250 encoded and must NOT be edited (UI-03).
/// HUMAN: attach to the Citadel GameObject and assign citadelHealth / citadelTransform / citadelRenderer
/// (the Citadel GO carries the Health component; RaidEvent finds it by buildingName == "Cytadela").
/// All refs are SerializeFields, null-safe; nothing crashes if a ref is missing (the bar simply won't show).
///
/// Raid state is read from <see cref="GameEventSystem"/> via IsActive&lt;RaidEvent&gt;() — the OnEventStarted/
/// OnEventEnded events are PARAMETERLESS Action (they fire for ANY event), so we re-query active-raid state
/// rather than inspecting an event argument.
/// </summary>
public class CitadelHealthBar : MonoBehaviour
{
    [Header("Citadel refs (assign in Inspector — the Citadel GO carries Health)")]
    [Tooltip("Komponent Health Cytadeli (źródło CurrentHP/MaxHP + OnHealthChanged).")]
    [SerializeField] private Health citadelHealth;

    [Tooltip("Transform nad którym unosi się pasek (zwykle transform Cytadeli).")]
    [SerializeField] private Transform citadelTransform;

    [Tooltip("SpriteRenderer Cytadeli — pasek sortuje się tuż nad nim (opcjonalny).")]
    [SerializeField] private SpriteRenderer citadelRenderer;

    [Tooltip("Przesunięcie paska względem transformu (świat). Domyślnie ~1 nad budynkiem.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.8f, 0f);

    private UnitHealthBar bar;
    private bool raidActive;

    // Pasek Cytadeli wiekszy/bardziej widoczny niz paski jednostek (skalujemy root paska po utworzeniu).
    const float CitadelBarScale = 3f;

    /// <summary>
    /// Runtime initializer (RaidEvent.EnsureCitadelHealthBar). The Citadel is Instantiated from a prefab
    /// that does NOT carry this component, so Setup/Inspector wiring never reaches actual gameplay. RaidEvent
    /// AddComponents this at raid start and calls Bind to inject the runtime Health/transform/renderer.
    /// Idempotent: (re)creates the bar if Start already ran and bailed on a null Health.
    /// </summary>
    public void Bind(Health health, Transform follow, SpriteRenderer renderer)
    {
        citadelHealth = health;
        citadelTransform = follow;
        citadelRenderer = renderer;

        // OnEnable may have run with a null Health (no OnHealthChanged subscription). Subscribe now.
        if (citadelHealth != null)
        {
            citadelHealth.OnHealthChanged -= ApplyVisibility;   // avoid a double-subscribe if already wired
            citadelHealth.OnHealthChanged += ApplyVisibility;
        }

        // Create the bar now if Start already ran and bailed (or hasn't run yet but we have a Health).
        EnsureBar();
    }

    void Start()
    {
        EnsureBar();
    }

    /// <summary>
    /// Idempotent bar creation. Self-resolves missing refs from this GameObject (the Citadel GO carries
    /// Health/SpriteRenderer at runtime), so a bare AddComponent&lt;CitadelHealthBar&gt;() is sufficient.
    /// Only warns + bails if Health is STILL null after self-resolve. Never creates a second bar.
    /// </summary>
    private void EnsureBar()
    {
        if (bar != null) return;   // already created - idempotent

        if (citadelHealth == null) citadelHealth = GetComponent<Health>();
        if (citadelRenderer == null) citadelRenderer = GetComponent<SpriteRenderer>();

        if (citadelHealth == null)
        {
            Debug.LogWarning("CitadelHealthBar: brak referencji Health Cytadeli — pasek HP nie zostanie utworzony.");
            return;
        }

        Transform follow = citadelTransform != null ? citadelTransform : transform;
        bar = UnitHealthBar.Create(citadelHealth, follow, offset, citadelRenderer);

        // Powiekszenie: pasek Cytadeli ma byc wyrazniejszy niz paski jednostek (skalujemy root paska).
        if (bar != null)
            bar.transform.localScale = new Vector3(CitadelBarScale, CitadelBarScale, 1f);

        // Reflect the current raid state (a raid could already be active when this runs).
        raidActive = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        ApplyVisibility();
    }

    void OnEnable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted += HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded += HandleEventEnded;
        }
        if (citadelHealth != null)
            citadelHealth.OnHealthChanged += ApplyVisibility;
    }

    void OnDisable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted -= HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded -= HandleEventEnded;
        }
        if (citadelHealth != null)
            citadelHealth.OnHealthChanged -= ApplyVisibility;
    }

    // OnEventStarted/Ended are parameterless (fire for ANY event) — filter by re-querying the raid state.
    private void HandleEventStarted()
    {
        bool nowRaid = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        if (nowRaid) raidActive = true;
        ApplyVisibility();
    }

    private void HandleEventEnded()
    {
        bool stillRaid = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        raidActive = stillRaid;
        ApplyVisibility();
    }

    private void ApplyVisibility()
    {
        if (bar == null) return;

        bool belowMax = citadelHealth != null && citadelHealth.CurrentHP < citadelHealth.MaxHP;
        bool visible = raidActive || belowMax;

        if (bar.gameObject.activeSelf != visible)
            bar.gameObject.SetActive(visible);
    }
}
