using UnityEngine;
using TMPro;

public class EventTimerDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameObject timerPanel;

    void Start()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted += ShowTimer;
            GameEventSystem.Instance.OnEventEnded += HideTimer;
        }

        HideTimer();
    }

    void Update()
    {
        if (GameEventSystem.Instance != null && GameEventSystem.Instance.isEventActive)
        {
            UpdateTimerText();
        }
    }

    void ShowTimer()
    {
        if (timerPanel != null)
            timerPanel.SetActive(true);
    }

    void HideTimer()
    {
        if (timerPanel != null)
            timerPanel.SetActive(false);
    }

    void UpdateTimerText()
    {
        if (timerText != null)
        {
            string timeStr = GameEventSystem.Instance.GetEventTimerText();
            timerText.text = $"SUSZA {timeStr} (brak produkcji!)";
        }
    }

    void OnDestroy()
    {
        if (GameEventSystem.Instance != null)
        {
            GameEventSystem.Instance.OnEventStarted -= ShowTimer;
            GameEventSystem.Instance.OnEventEnded -= HideTimer;
        }
    }
}