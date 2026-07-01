using UnityEngine;
using TMPro;

public class GameLog : MonoBehaviour
{
    public static GameLog Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI logText;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        // Dodaj tylko Debug.Log (nie warnings, nie errors)
        if (type == LogType.Log)
        {
            AddLog(logString);
        }
    }

    public void AddLog(string message)
    {
        // Poka¿ tylko ostatni log (bez historii)
        if (logText != null)
        {
            logText.text = message;
        }
    }
}