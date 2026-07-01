using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// P1 (Czas + Zwyciestwo) - self-bootstrapping top-center "Dzień X / 365" progress label.
///
/// DayNightDisplay already shows the day number inline in its countdown ("Dzień 47s (Dzień 2)"),
/// but NOT the target. This HUD adds only the X / target progress (the win goal) so the player can
/// see how far they are from victory, without duplicating the countdown.
///
/// ROOT-CAUSE FIX (B2a — label never appeared): same bug as GameSpeedController. The old
/// [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] fired ONCE on the FIRST scene (MainMenu, build
/// index 0) where DayNightCycle.Instance is null, so it bailed and never rebuilt when GameScene
/// loaded. That is why the player only saw the scene-wired "Dzień 1" (DayNightDisplay) and never the
/// "/ 365" target. Fix: a persistent (DontDestroyOnLoad) manager that subscribes to
/// SceneManager.sceneLoaded and (re)builds the label whenever a gameplay scene (DayNightCycle present)
/// becomes active. Works in BOTH launch flows (direct-Play on GameScene AND via the menu).
///
/// New file = UTF-8, so the label may use Polish diacritics ("Dzień").
/// </summary>
public class DayProgressHUD : MonoBehaviour
{
    public static DayProgressHUD Instance { get; private set; }

    private GameObject canvasRoot;
    private TextMeshProUGUI label;
    private int lastDay = -1;
    private int lastTarget = -1;

    private const int DefaultTargetDays = 365;

    // WYLACZONE: zastapione przez ObjectiveBar (pokazuje "Cel: Przetrwaj X dni — Dzien Y/X" + pasek postepu).
    private static readonly bool DisabledBySuccessor = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (DisabledBySuccessor) return;
        if (Instance != null) return;

        GameObject go = new GameObject("DayProgressHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<DayProgressHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Build now if we already are in a gameplay scene (direct-Play on GameScene).
        TryBuildForActiveScene();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        DestroyUI();
        TryBuildForActiveScene();
    }

    /// <summary>Build the label iff this scene is a gameplay scene (DayNightCycle present). Idempotent.</summary>
    private void TryBuildForActiveScene()
    {
        if (DayNightCycle.Instance == null) return; // menu / non-gameplay scene -> show nothing
        if (canvasRoot != null) return;             // already built for this scene

        BuildUI();
        Refresh(force: true);
    }

    private void DestroyUI()
    {
        if (canvasRoot != null)
        {
            Destroy(canvasRoot);
            canvasRoot = null;
        }
        label = null;
        lastDay = -1;
        lastTarget = -1;
    }

    void Update()
    {
        Refresh(force: false);
    }

    private void Refresh(bool force)
    {
        DayNightCycle cycle = DayNightCycle.Instance;
        if (cycle == null || label == null) return;

        int day = cycle.DayNumber;
        int target = CurrentTarget();

        // Only rewrite when the day (or target) changes, to avoid per-frame string churn.
        if (!force && day == lastDay && target == lastTarget) return;
        lastDay = day;
        lastTarget = target;

        label.text = $"Dzień {day} / {target}";
    }

    private static int CurrentTarget()
    {
        WinConditionManager win = WinConditionManager.Instance;
        return win != null ? win.TargetDays : DefaultTargetDays;
    }

    private void BuildUI()
    {
        canvasRoot = new GameObject("DayProgressCanvas");
        GameObject canvasGO = canvasRoot;
        canvasGO.transform.SetParent(transform, false);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Above the existing HUD canvas (default sort 0), below the end-screens (32000).
        canvas.sortingOrder = 31000;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // No GraphicRaycaster needed: this label is non-interactive.

        GameObject labelGO = new GameObject("DayProgressLabel");
        labelGO.transform.SetParent(canvasGO.transform, false);
        label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = "Dzień 1 / 365";
        label.fontSize = 28f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.95f, 0.95f, 0.8f, 1f);
        label.alignment = TextAlignmentOptions.Top;
        label.raycastTarget = false;

        RectTransform rt = label.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(360f, 30f);
        rt.anchoredPosition = new Vector2(0f, -2f);   // flush to the very top, above the resource labels
    }
}
