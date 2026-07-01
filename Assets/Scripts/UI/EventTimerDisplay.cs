using UnityEngine;
using TMPro;

/// <summary>
/// HUD timer aktywnego zdarzenia. FIX (2026-05-30): wcześniej hardkodował "SUSZA {s}s (brak produkcji!)"
/// dla KAŻDEGO eventu → przy Najeździe pokazywał błędnie "SUSZA" + countdown 9999s (raid nie ma timera,
/// kończy się gdy wrogowie martwi). Teraz rozróżnia typ zdarzenia po DisplayName:
///   • Susza  → "Susza {s}s (brak produkcji!)" (ma realny timer 120s + pauzuje produkcję),
///   • Najazd → "NAJAZD!" (bez countdownu — kończy się po pokonaniu wrogów, nie po czasie),
///   • inne   → "{Nazwa}".
/// </summary>
public class EventTimerDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;

    void Update()
    {
        if (GameEventSystem.Instance == null || timerText == null) return;

        if (!GameEventSystem.Instance.isEventActive)
        {
            timerText.gameObject.SetActive(false);
            return;
        }

        string name = GameEventSystem.Instance.currentEventName; // "Susza" / "Najazd" / ...

        if (name == "Najazd")
        {
            // Raid nie ma sensownego countdownu (Duration 9999, kończy się przy kill-all).
            timerText.text = "NAJAZD!";
        }
        else if (name == "Susza")
        {
            int sekundy = Mathf.CeilToInt(GameEventSystem.Instance.eventTimeRemaining);
            timerText.text = $"Susza {sekundy}s (brak produkcji!)";
        }
        else
        {
            int sekundy = Mathf.CeilToInt(GameEventSystem.Instance.eventTimeRemaining);
            timerText.text = sekundy > 0 ? $"{name} {sekundy}s" : name;
        }

        timerText.gameObject.SetActive(true);
    }
}
