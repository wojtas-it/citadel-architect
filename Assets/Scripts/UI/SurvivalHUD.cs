using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// P3 (Survival Axis) — self-bootstrapping HUD that surfaces the NEW survival data the off-limits
/// HUDController.cs (Windows-1250) cannot show: the current SEASON and the piwo (beer) count. Bread/chleb,
/// populacja and morale are already shown by HUDController, so this HUD only adds season + piwo.
///
/// CLONE of DayProgressHUD.cs (the correct self-bootstrapped HUD pattern): a PERSISTENT
/// (DontDestroyOnLoad) manager armed once via [RuntimeInitializeOnLoadMethod(AfterSceneLoad)], subscribes
/// to SceneManager.sceneLoaded, and (re)builds its UI whenever a gameplay scene (DayNightCycle present)
/// becomes active — inert in menus. Own Canvas (sortingOrder ~31000, above HUD, below end-screens),
/// non-interactive labels (raycastTarget=false), TMP text. Polls + diffs to avoid per-frame string churn.
///
/// LAYOUT (R5 anti-overlap): DayProgressHUD owns top-center at anchoredPosition (0,-2). This HUD places
/// the season label one row LOWER at (0,-34) and the piwo label below it at (0,-66), both top-center, so
/// the three labels stack without colliding. CitadelRepair=bottom-right, KarczmaPanel=bottom-left.
///
/// New file = UTF-8, so Polish season names ("Wiosna/Lato/Jesien/Zima") render fine. Winter is tinted
/// light-blue for emphasis.
/// </summary>
public class SurvivalHUD : MonoBehaviour
{
    public static SurvivalHUD Instance { get; private set; }

    private GameObject canvasRoot;
    private TextMeshProUGUI seasonLabel;
    private TextMeshProUGUI piwoLabel;

    private int lastSeason = -1;
    private int lastPiwo = int.MinValue;

    private static readonly Color NormalSeasonColor = new Color(0.85f, 0.92f, 0.80f, 1f);
    private static readonly Color WinterSeasonColor = new Color(0.65f, 0.85f, 1f, 1f);   // light-blue
    private static readonly Color PiwoColor = new Color(0.95f, 0.80f, 0.35f, 1f);        // amber

    // Pokazuje "Pora roku" po LEWEJ (pod timerem dnia). Numer dnia jest w ObjectiveBar (góra).
    private static readonly bool DisabledBySuccessor = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (DisabledBySuccessor) return;
        if (Instance != null) return;

        GameObject go = new GameObject("SurvivalHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SurvivalHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        TryBuildForActiveScene();   // direct-Play on GameScene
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
        seasonLabel = null;
        piwoLabel = null;
        lastSeason = -1;
        lastPiwo = int.MinValue;
    }

    void Update()
    {
        Refresh(force: false);
    }

    private void Refresh(bool force)
    {
        if (canvasRoot == null) return;

        // === Season ===
        if (seasonLabel != null)
        {
            var sm = SeasonManager.Instance;
            int season = sm != null ? (int)sm.CurrentSeason : -1;
            if (force || season != lastSeason)
            {
                lastSeason = season;
                if (season < 0)
                {
                    seasonLabel.text = "Pora roku: -";
                    seasonLabel.color = NormalSeasonColor;
                }
                else
                {
                    seasonLabel.text = $"Pora roku: {SeasonName((SeasonManager.Season)season)}";
                    seasonLabel.color = ((SeasonManager.Season)season == SeasonManager.Season.Zima)
                        ? WinterSeasonColor : NormalSeasonColor;
                }
            }
        }

        // === piwo ===
        if (piwoLabel != null)
        {
            var rm = ResourceManager.Instance;
            int piwo = rm != null ? rm.piwo : 0;
            if (force || piwo != lastPiwo)
            {
                lastPiwo = piwo;
                piwoLabel.text = $"Piwo: {piwo}";
            }
        }
    }

    private static string SeasonName(SeasonManager.Season s)
    {
        switch (s)
        {
            case SeasonManager.Season.Wiosna: return "Wiosna";
            case SeasonManager.Season.Lato:   return "Lato";
            case SeasonManager.Season.Jesien: return "Jesień";
            case SeasonManager.Season.Zima:   return "Zima";
            default: return "-";
        }
    }

    private void BuildUI()
    {
        canvasRoot = new GameObject("SurvivalHUDCanvas");
        canvasRoot.transform.SetParent(transform, false);
        Canvas canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;   // above the HUD canvas, below end-screens (matches DayProgressHUD)

        CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // No GraphicRaycaster: these labels are non-interactive.

        // Season label: LEWA strona, pod timerem dnia (DayNightDisplay). Numer dnia przeniesiony do ObjectiveBar.
        seasonLabel = MakeTopLeftLabel("SeasonLabel", "Pora roku: -", 24f, NormalSeasonColor,
            new Vector2(16f, -88f));

        // PIWO USUNIETE z naszego HUD — Filip pokazuje piwo w pasku zasobow u gory (ResourceBarHUD),
        // wiec nie dublujemy. piwoLabel zostaje null; Refresh pomija blok piwa.
    }

    private TextMeshProUGUI MakeTopLeftLabel(string name, string text, float fontSize, Color color, Vector2 anchoredPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(canvasRoot.transform, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;

        RectTransform rt = label.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(300f, 30f);
        rt.anchoredPosition = anchoredPos;
        return label;
    }

    private TextMeshProUGUI MakeTopCenterLabel(string name, string text, float fontSize, Color color, Vector2 anchoredPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(canvasRoot.transform, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = TextAlignmentOptions.Top;
        label.raycastTarget = false;

        RectTransform rt = label.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(360f, 30f);
        rt.anchoredPosition = anchoredPos;
        return label;
    }
}
