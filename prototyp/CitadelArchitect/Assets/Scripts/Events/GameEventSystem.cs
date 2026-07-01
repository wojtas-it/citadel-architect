using UnityEngine;
using System;

public class GameEventSystem : MonoBehaviour
{
    public static GameEventSystem Instance { get; private set; }

    [Header("Current Event")]
    public bool isEventActive = false;
    public string currentEventName = "";
    public float eventTimeRemaining = 0f;

    public event Action OnEventStarted;
    public event Action OnEventEnded;
    public event Action OnEventTick;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Update()
    {
        if (isEventActive)
        {
            eventTimeRemaining -= Time.deltaTime;
            OnEventTick?.Invoke();

            if (eventTimeRemaining <= 0f)
            {
                EndEvent();
            }
        }
    }

    public void StartDrought()
    {
        if (isEventActive)
        {
            Debug.LogWarning("Zdarzenie ju¿ aktywne!");
            return;
        }

        isEventActive = true;
        currentEventName = "Susza";
        eventTimeRemaining = 120f; // 2 minuty = 120 sekund

        Debug.Log("SUSZA rozpoczêta! Pole Zbo¿a i Zbieracze nie produkuj¹ przez 2 minuty.");
        OnEventStarted?.Invoke();
    }

    void EndEvent()
    {
        Debug.Log($"{currentEventName} zakoñczona!");

        isEventActive = false;
        currentEventName = "";
        eventTimeRemaining = 0f;

        OnEventEnded?.Invoke();
    }

    public string GetEventTimerText()
    {
        int minutes = Mathf.FloorToInt(eventTimeRemaining / 60f);
        int seconds = Mathf.FloorToInt(eventTimeRemaining % 60f);
        return $"{minutes:00}:{seconds:00}";
    }
}