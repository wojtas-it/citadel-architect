using UnityEngine;

/// <summary>
/// Phase 7 (07-01 T5, CIT-04 / UI-05 / D-04) — the Game Over screen.
///
/// Subscribes to <see cref="RaidEvent.OnCitadelDestroyed"/> (static Action raised when the Citadel's HP hits 0
/// during a raid — Phase 5 only DETECTS; this is the Game Over hook). On that signal it shows a fullscreen
/// panel and freezes the game (Time.timeScale = 0; uGUI still works at timeScale 0). Two buttons resume play:
///   • OnClickRestart() — reset timeScale, reload "GameScene" via SceneLoader (restart scenariusza).
///   • OnClickMenu()    — reset timeScale, load the menu scene via SceneLoader (powrót do menu).
///
/// SEPARATE component — HUDController.cs (Windows-1250) is NOT edited (UI-03).
///
/// MainMenu (OQ-7): a "MainMenu" scene EXISTS and is enabled in Build Settings (Assets/Scenes/MainMenu.unity),
/// so <see cref="menuSceneName"/> defaults to "MainMenu". The button stays GRACEFUL anyway: it verifies the
/// scene is loadable (SceneUtility / Application.CanStreamedLevelBeLoaded) before loading, and (per
/// <see cref="menuFallbackReloadsGame"/>) falls back to reloading GameScene with a clear log if the scene is
/// ever missing/renamed — so the button is never dead and never crashes on a missing scene.
///
/// Static-event discipline: subscribe in OnEnable, unsubscribe in OnDisable (avoids leaks across reloads).
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    [Header("Refs")]
    [Tooltip("Pełnoekranowy panel Game Over (tło blokujące kliknięcia + napis + 2 przyciski). Ukryty na starcie.")]
    [SerializeField] private GameObject panelRoot;

    [Tooltip("SceneLoader do restartu sceny / powrotu do menu.")]
    [SerializeField] private SceneLoader sceneLoader;

    [Header("MainMenu (OQ-7 — graceful)")]
    [Tooltip("Nazwa sceny menu w Build Settings (istnieje „MainMenu”). Pusta/niedostępna => fallback poniżej.")]
    [SerializeField] private string menuSceneName = "MainMenu";

    [Tooltip("Gdy menu nie istnieje: TAK => przycisk „Powrót do menu” przeładowuje GameScene (nigdy martwy); NIE => tylko log.")]
    [SerializeField] private bool menuFallbackReloadsGame = true;

    void Awake()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    void OnEnable()
    {
        RaidEvent.OnCitadelDestroyed += Show;
    }

    void OnDisable()
    {
        RaidEvent.OnCitadelDestroyed -= Show;
    }

    /// <summary>Show the panel and freeze the game (OQ-5). Bound to RaidEvent.OnCitadelDestroyed.</summary>
    private void Show()
    {
        if (panelRoot != null)
            panelRoot.SetActive(true);
        Time.timeScale = 0f;
    }

    /// <summary>Restart the scenario: reset timeScale FIRST (or the reload starts frozen), then reload GameScene.</summary>
    public void OnClickRestart()
    {
        Time.timeScale = 1f;
        if (sceneLoader != null)
            sceneLoader.LoadGameScene();
        else
            Debug.LogWarning("GameOverPanel: brak SceneLoader — nie można przeładować GameScene.");
    }

    /// <summary>Return to menu (graceful — see class summary / OQ-7). Resets timeScale before loading.</summary>
    public void OnClickMenu()
    {
        Time.timeScale = 1f;

        if (sceneLoader == null)
        {
            Debug.LogWarning("GameOverPanel: brak SceneLoader — nie można wczytać sceny menu.");
            return;
        }

        if (!string.IsNullOrEmpty(menuSceneName) && CanLoadScene(menuSceneName))
        {
            sceneLoader.LoadScene(menuSceneName);
            return;
        }

        // No (valid) MainMenu scene configured — do not crash on a missing scene.
        if (menuFallbackReloadsGame)
        {
            Debug.Log($"GameOverPanel: scena menu „{menuSceneName}” niedostępna w Build Settings — przeładowuję GameScene (fallback OQ-7).");
            sceneLoader.LoadGameScene();
        }
        else
        {
            Debug.LogWarning($"GameOverPanel: scena menu „{menuSceneName}” niedostępna w Build Settings — przycisk „Powrót do menu” nie zrobi nic (skonfiguruj MainMenu, OQ-7).");
        }
    }

    /// <summary>True if a scene of this name is registered in Build Settings (avoids LoadScene crash on missing scene).</summary>
    private static bool CanLoadScene(string sceneName)
    {
        return UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(sceneName) >= 0
            || Application.CanStreamedLevelBeLoaded(sceneName);
    }
}
