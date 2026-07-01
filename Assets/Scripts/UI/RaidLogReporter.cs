using UnityEngine;

/// <summary>
/// Phase 7 (07-01 T4, UI-04 / D-05) — emits raid GameLog entries by subscribing to existing events.
/// Reuses <see cref="GameLog"/> (latest-only display; it also mirrors Debug.Log). SEPARATE component —
/// HUDController.cs (Windows-1250) is NOT edited (UI-03).
///
/// Entries (D-05):
///   • "Najazd rozpoczęty!"  — once at raid start.
///   • "Cytadela zagrożona!" — once when the Citadel first drops below <see cref="threatThreshold"/> (50%).
///   • "Najazd odparty!"     — at raid end, ONLY if the Citadel survived (CurrentHP > 0). On a HP=0 end the
///                             Game Over path (GameOverPanel) owns the messaging instead.
///
/// Defender (warrior) death is NOT re-emitted here: <c>Unit.Die()</c> already logs "{TypeName} zginął"
/// (e.g. "Wojownik zginął") via Debug.Log, which GameLog mirrors. Re-emitting would double-flash the line
/// (OQ-6b: rely on the existing Die() log). The optional <see cref="alsoLogWarriorDeath"/> toggle re-enables
/// an explicit "Wojownik zginął" if an exact-string requirement ever forces it (accepting a brief double-flash).
///
/// OnEventStarted/OnEventEnded are PARAMETERLESS Action (fire for ANY event), so we filter by re-querying
/// GameEventSystem.IsActive&lt;RaidEvent&gt;().
///
/// HUMAN: attach to a manager/HUD GameObject and assign citadelHealth (the Citadel's Health). No visual authoring.
/// </summary>
public class RaidLogReporter : MonoBehaviour
{
    [Header("Threat threshold (OQ-1)")]
    [Tooltip("Próg „Cytadela zagrożona!” jako ułamek MaxHP (0..1). Domyślnie 0.5 = 50%.")]
    [SerializeField, Range(0f, 1f)] private float threatThreshold = 0.5f;

    [Header("Citadel ref")]
    [Tooltip("Komponent Health Cytadeli (źródło OnHealthChanged + CurrentHP/MaxHP).")]
    [SerializeField] private Health citadelHealth;

    [Header("Optional (OQ-6b)")]
    [Tooltip("Jeśli TAK, raportuj też „Wojownik zginął” osobno (DUBLUJE log z Unit.Die — krótkie migotanie). Domyślnie NIE.")]
    [SerializeField] private bool alsoLogWarriorDeath = false;

    private bool warnedLow;
    private bool raidActive;

    void OnEnable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted += HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded += HandleEventEnded;
        }
        if (citadelHealth != null)
            citadelHealth.OnHealthChanged += HandleCitadelHealthChanged;
        if (alsoLogWarriorDeath)
            Unit.OnUnitDied += HandleUnitDied;
    }

    void OnDisable()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted -= HandleEventStarted;
            GameEventSystem.Instance.OnEventEnded -= HandleEventEnded;
        }
        if (citadelHealth != null)
            citadelHealth.OnHealthChanged -= HandleCitadelHealthChanged;
        if (alsoLogWarriorDeath)
            Unit.OnUnitDied -= HandleUnitDied;
    }

    private void HandleEventStarted()
    {
        if (GameEventSystem.Instance == null || !GameEventSystem.Instance.IsActive<RaidEvent>())
            return;

        raidActive = true;
        warnedLow = false;
        Emit("Najazd rozpoczęty!");
    }

    private void HandleEventEnded()
    {
        // Parameterless event — act only if it was the raid that ended.
        bool raidStillActive = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        if (raidStillActive) return;     // some other event ended; the raid is still running
        if (!raidActive) return;         // we never saw a raid start

        raidActive = false;

        // "Najazd odparty!" only when the Citadel survived. On HP=0 the Game Over panel owns the message.
        if (citadelHealth == null || citadelHealth.CurrentHP > 0)
            Emit("Najazd odparty!");
    }

    private void HandleCitadelHealthChanged()
    {
        if (warnedLow || citadelHealth == null) return;

        int max = citadelHealth.MaxHP <= 0 ? 1 : citadelHealth.MaxHP;
        float ratio = (float)citadelHealth.CurrentHP / max;
        if (ratio < threatThreshold && citadelHealth.CurrentHP > 0)
        {
            warnedLow = true;
            Emit("Cytadela zagrożona!");
        }
    }

    private void HandleUnitDied(WorkerRole role)
    {
        if (role == WorkerRole.Warrior)
            Emit("Wojownik zginął");
    }

    private void Emit(string message)
    {
        // GameLog mirrors Debug.Log and exposes AddLog. Prefer the direct API when present, else fall back to Debug.Log.
        if (GameLog.Instance != null)
            GameLog.Instance.AddLog(message);
        else
            Debug.Log(message);
    }
}
