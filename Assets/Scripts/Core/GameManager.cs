using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { PlacingCitadel, Playing, Paused }
    public GameState currentState = GameState.PlacingCitadel;  // <-- START OD CYTADELI

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    // ESC (pauza) obsluguje teraz GameSpeedController - otwiera TEN SAM panel co przycisk pauzy w GUI
    // (Wznow / Zapisz gre). Stara pauza bez panelu zostala usunieta, by ESC i przycisk robily to samo.

    public void TogglePause()
    {
        if (currentState == GameState.Playing)
        {
            Pause();
        }
        else
        {
            Resume();
        }
    }

    public void Pause()
    {
        currentState = GameState.Paused;
        Time.timeScale = 0f;
        Debug.Log("Gra zapauzowana");
    }

    public void Resume()
    {
        currentState = GameState.Playing;
        Time.timeScale = 1f;
        Debug.Log("Gra wznowiona");
    }

    public void CitadelPlaced()
    {
        currentState = GameState.Playing;
        Debug.Log("Cytadela postawiona! Gra rozpoczęta.");
    }
}