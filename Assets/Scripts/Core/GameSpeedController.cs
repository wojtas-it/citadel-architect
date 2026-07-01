using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// P1 (Czas + Zwyciestwo) - self-bootstrapping game-speed selector (x1 / x2 / x4).
///
/// Builds a tiny top-right UI at runtime (no scene edits, no Inspector wiring).
///
/// ROOT-CAUSE FIX (B2b - invisible speed buttons): the old Bootstrap used a SINGLE
/// [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] that bailed when DayNightCycle.Instance was null.
/// RuntimeInitializeOnLoadMethod fires ONCE for the FIRST scene loaded - which is MainMenu (build
/// index 0). At that moment there is no DayNightCycle, so the guard returned and the controller was
/// NEVER rebuilt when GameScene loaded later. Result: the buttons never appeared in normal play
/// (MainMenu -> GameScene). The fix mirrors the proven GameOverOverlay/VictoryScreen pattern: a tiny
/// PERSISTENT (DontDestroyOnLoad) manager subscribes to SceneManager.sceneLoaded and (re)builds the
/// gameplay UI whenever a gameplay scene (DayNightCycle present) becomes active, and tears it down
/// when leaving it. It now works in BOTH launch flows (direct-Play on GameScene AND via the menu).
///
/// PAUSE vs SPEED (critical): pause is Time.timeScale == 0 and is OWNED by end-screens
/// (GameOverPanel / VictoryScreen) and GameManager (ESC). This controller tracks a SELECTED
/// multiplier (1/2/4) separately and applies it to Time.timeScale ONLY on button click / on (re)build.
/// It never writes Time.timeScale every frame, so it does NOT fight a pause. When a gameplay scene
/// (re)loads the UI is rebuilt and defaults back to x1.
/// </summary>
public class GameSpeedController : MonoBehaviour
{
    public static GameSpeedController Instance { get; private set; }

    /// <summary>Currently selected speed multiplier (1, 2 or 4). NOT the live Time.timeScale
    /// (which may be 0 while paused). End-screens read this is unnecessary, but it is exposed
    /// so other systems can know the intended speed even during a pause.</summary>
    public int SelectedMultiplier { get; private set; } = 1;

    private static readonly int[] Speeds = { 1, 2, 4 };

    private readonly Button[] buttons = new Button[3];
    private readonly Image[] buttonImages = new Image[3];

    private static readonly Color ActiveColor = new Color(0.20f, 0.55f, 0.30f, 0.95f); // green = active
    private static readonly Color InactiveColor = new Color(0.18f, 0.18f, 0.22f, 0.85f);

    // The runtime UI canvas for this scene (rebuilt per gameplay-scene load, destroyed when leaving).
    private GameObject canvasRoot;
    private GameObject pausePanel;   // full-screen pause overlay (child of canvasRoot), hidden by default

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // Persistent manager (like GameOverOverlay/VictoryScreen): created ONCE, survives scene loads,
        // and (re)builds the gameplay UI on every scene that has a DayNightCycle. This is the fix for
        // the "buttons never appear" bug (the old guard bailed on MainMenu and never re-ran).
        if (Instance != null) return;

        GameObject go = new GameObject("GameSpeedController");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GameSpeedController>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Build now if we are ALREADY in a gameplay scene (covers direct-Play on GameScene, where the
        // scene is loaded before this AfterSceneLoad bootstrap runs).
        TryBuildForActiveScene();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        // Re-apply selected multiplier when re-enabled (but never every frame -> no pause fight).
        ApplySelected();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // ESC = ten sam efekt co przycisk pauzy w GUI: toggluje panel Wznow/Zapisz.
        // (Input.GetKeyDown dziala takze przy timeScale==0, wiec ESC wznawia rowniez z pauzy.)
        if (pausePanel == null) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (pausePanel.activeSelf) OnResumeClicked();
            else OnPauseClicked();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Tear down any stale UI from the previous scene, then (re)build only in a gameplay scene.
        DestroyUI();
        TryBuildForActiveScene();
    }

    /// <summary>Build the speed UI iff this scene is a gameplay scene (DayNightCycle present). Idempotent.</summary>
    private void TryBuildForActiveScene()
    {
        if (DayNightCycle.Instance == null) return; // menu / non-gameplay scene -> show nothing
        if (canvasRoot != null) return;             // already built for this scene

        // Default to x1 on every (re)build.
        SelectedMultiplier = 1;
        BuildUI();
        ApplySelected();
        RefreshHighlight();
    }

    private void DestroyUI()
    {
        if (canvasRoot != null)
        {
            Destroy(canvasRoot);
            canvasRoot = null;
        }
        pausePanel = null;   // child of canvasRoot -> already destroyed; just drop the ref
        for (int i = 0; i < buttons.Length; i++) buttons[i] = null;
        for (int i = 0; i < buttonImages.Length; i++) buttonImages[i] = null;
    }

    /// <summary>Set Time.timeScale to the selected multiplier. Skips the write while paused
    /// (timeScale == 0 owned by an end-screen / ESC) so we do not steal the pause.</summary>
    private void ApplySelected()
    {
        if (Time.timeScale == 0f) return; // paused -> let the pauser own it
        Time.timeScale = SelectedMultiplier;
    }

    private void OnSpeedClicked(int multiplier)
    {
        SelectedMultiplier = multiplier;
        // Apply immediately (clicking a speed button implies the game is running, not paused).
        Time.timeScale = SelectedMultiplier;
        if (pausePanel != null) pausePanel.SetActive(false);   // a speed click also resumes
        RefreshHighlight();
    }

    // Pause = timeScale 0 + show the pause screen. (Separate from GameManager's ESC pause; this is the
    // on-screen button + screen the user asked for. "Wznow" restores the SELECTED speed, not forced x1.)
    private void OnPauseClicked()
    {
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    private void OnResumeClicked()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = SelectedMultiplier;
    }

    // P6: reczny zapis z menu pauzy (blokowany podczas najazdu przez SaveLoadManager).
    private void OnSaveClicked()
    {
        if (SaveLoadManager.Instance != null) SaveLoadManager.Instance.ManualSave();
    }

    // Powrot do glownego menu: odpauzuj (timeScale 1) i zaladuj scene menu.
    private void OnMenuClicked()
    {
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        SceneManager.LoadScene(MainMenuUI.MenuSceneName);
    }

    private void RefreshHighlight()
    {
        for (int i = 0; i < Speeds.Length; i++)
        {
            if (buttonImages[i] != null)
                buttonImages[i].color = (Speeds[i] == SelectedMultiplier) ? ActiveColor : InactiveColor;
        }
    }

    // === Runtime UI construction (no scene assets) ===

    private void BuildUI()
    {
        EnsureEventSystem();

        // Own Canvas (overlay). High sortingOrder (31000) so it sits ABOVE the existing HUD canvas
        // (which renders at the default 0) but still BELOW the end-screens (32000) so Victory/GameOver
        // cover it. The previous 5000 was actually fine for layering; the real bug was the bootstrap
        // never running (see class header) - but align to the proven overlay band to be safe.
        canvasRoot = new GameObject("GameSpeedCanvas");
        GameObject canvasGO = canvasRoot;
        canvasGO.transform.SetParent(transform, false);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // Top-right container row.
        GameObject row = new GameObject("SpeedRow");
        row.transform.SetParent(canvasGO.transform, false);
        RectTransform rowRT = row.AddComponent<RectTransform>();
        rowRT.anchorMin = new Vector2(1f, 1f);
        rowRT.anchorMax = new Vector2(1f, 1f);
        rowRT.pivot = new Vector2(1f, 1f);
        rowRT.anchoredPosition = new Vector2(-16f, -16f);
        rowRT.sizeDelta = new Vector2(250f, 48f);   // room for Pause + x1/x2/x4

        float btnW = 56f;
        float gap = 6f;
        for (int i = 0; i < Speeds.Length; i++)
        {
            int speed = Speeds[i];
            int idx = i;
            float x = -(i * (btnW + gap));

            GameObject btnGO = new GameObject($"Speed_x{speed}");
            btnGO.transform.SetParent(row.transform, false);

            RectTransform brt = btnGO.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(x, 0f);
            brt.sizeDelta = new Vector2(btnW, 48f);

            Image img = btnGO.AddComponent<Image>();
            img.color = InactiveColor;
            buttonImages[idx] = img;

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => OnSpeedClicked(speed));
            buttons[idx] = btn;

            // Label.
            GameObject labelGO = new GameObject("Label");
            labelGO.transform.SetParent(btnGO.transform, false);
            RectTransform lrt = labelGO.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            TextMeshProUGUI label = labelGO.AddComponent<TextMeshProUGUI>();
            label.text = $"x{speed}";
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 22f;
            label.color = Color.white;
            label.raycastTarget = false;
        }

        // Pause button (left of x4). "II" = pause glyph. Sets timeScale 0 + shows the pause screen.
        {
            float x = -(Speeds.Length * (btnW + gap));
            GameObject btnGO = new GameObject("PauseButton");
            btnGO.transform.SetParent(row.transform, false);
            RectTransform brt = btnGO.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(x, 0f);
            brt.sizeDelta = new Vector2(btnW, 48f);

            Image img = btnGO.AddComponent<Image>();
            img.color = InactiveColor;

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(OnPauseClicked);

            GameObject labelGO = new GameObject("Label");
            labelGO.transform.SetParent(btnGO.transform, false);
            RectTransform lrt = labelGO.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            TextMeshProUGUI label = labelGO.AddComponent<TextMeshProUGUI>();
            label.text = "II";
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 22f;
            label.color = Color.white;
            label.raycastTarget = false;
        }

        BuildPausePanel();
    }

    /// <summary>Full-screen pause overlay as the LAST child of the speed canvas (renders above the buttons,
    /// below the end-screens). Hidden by default; shown on Pause, hidden on Resume / speed click.</summary>
    private void BuildPausePanel()
    {
        pausePanel = new GameObject("PausePanel");
        pausePanel.transform.SetParent(canvasRoot.transform, false);
        RectTransform prt = pausePanel.AddComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        Image dim = pausePanel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.7f);

        GameObject titleGO = new GameObject("PauseTitle");
        titleGO.transform.SetParent(pausePanel.transform, false);
        RectTransform trt = titleGO.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.5f);
        trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.pivot = new Vector2(0.5f, 0.5f);
        trt.anchoredPosition = new Vector2(0f, 60f);
        trt.sizeDelta = new Vector2(400f, 90f);
        TextMeshProUGUI title = titleGO.AddComponent<TextMeshProUGUI>();
        title.text = "PAUZA";
        title.alignment = TextAlignmentOptions.Center;
        title.fontSize = 64f;
        title.fontStyle = FontStyles.Bold;
        title.color = Color.white;
        title.raycastTarget = false;

        GameObject rbGO = new GameObject("ResumeButton");
        rbGO.transform.SetParent(pausePanel.transform, false);
        RectTransform rrt = rbGO.AddComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0.5f);
        rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.pivot = new Vector2(0.5f, 0.5f);
        rrt.anchoredPosition = new Vector2(0f, -40f);
        rrt.sizeDelta = new Vector2(220f, 56f);
        Image rImg = rbGO.AddComponent<Image>();
        rImg.color = new Color(0.16f, 0.14f, 0.12f, 0.88f);   // neutralny, polprzezroczysty (jak panel Cytadeli)
        Button rBtn = rbGO.AddComponent<Button>();
        rBtn.targetGraphic = rImg;
        rBtn.onClick.AddListener(OnResumeClicked);

        GameObject rl = new GameObject("Label");
        rl.transform.SetParent(rbGO.transform, false);
        RectTransform rlrt = rl.AddComponent<RectTransform>();
        rlrt.anchorMin = Vector2.zero;
        rlrt.anchorMax = Vector2.one;
        rlrt.offsetMin = Vector2.zero;
        rlrt.offsetMax = Vector2.zero;
        TextMeshProUGUI rLabel = rl.AddComponent<TextMeshProUGUI>();
        rLabel.text = "Wznów";
        rLabel.alignment = TextAlignmentOptions.Center;
        rLabel.fontSize = 24f;
        rLabel.color = Color.white;
        rLabel.raycastTarget = false;

        // P6: przycisk "Zapisz grę" pod "Wznów".
        GameObject sbGO = new GameObject("SaveButton");
        sbGO.transform.SetParent(pausePanel.transform, false);
        RectTransform srt = sbGO.AddComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 0.5f);
        srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(0f, -110f);
        srt.sizeDelta = new Vector2(220f, 56f);
        Image sImg = sbGO.AddComponent<Image>();
        sImg.color = new Color(0.16f, 0.14f, 0.12f, 0.88f);   // neutralny, polprzezroczysty
        Button sBtn = sbGO.AddComponent<Button>();
        sBtn.targetGraphic = sImg;
        sBtn.onClick.AddListener(OnSaveClicked);

        GameObject sl = new GameObject("Label");
        sl.transform.SetParent(sbGO.transform, false);
        RectTransform slrt = sl.AddComponent<RectTransform>();
        slrt.anchorMin = Vector2.zero;
        slrt.anchorMax = Vector2.one;
        slrt.offsetMin = Vector2.zero;
        slrt.offsetMax = Vector2.zero;
        TextMeshProUGUI sLabel = sl.AddComponent<TextMeshProUGUI>();
        sLabel.text = "Zapisz grę";
        sLabel.alignment = TextAlignmentOptions.Center;
        sLabel.fontSize = 24f;
        sLabel.color = Color.white;
        sLabel.raycastTarget = false;

        // Przycisk "Powrót do menu" pod "Zapisz grę".
        GameObject mbGO = new GameObject("MenuButton");
        mbGO.transform.SetParent(pausePanel.transform, false);
        RectTransform mrt = mbGO.AddComponent<RectTransform>();
        mrt.anchorMin = new Vector2(0.5f, 0.5f);
        mrt.anchorMax = new Vector2(0.5f, 0.5f);
        mrt.pivot = new Vector2(0.5f, 0.5f);
        mrt.anchoredPosition = new Vector2(0f, -180f);
        mrt.sizeDelta = new Vector2(220f, 56f);
        Image mImg = mbGO.AddComponent<Image>();
        mImg.color = new Color(0.16f, 0.14f, 0.12f, 0.88f);   // neutralny, polprzezroczysty
        Button mBtn = mbGO.AddComponent<Button>();
        mBtn.targetGraphic = mImg;
        mBtn.onClick.AddListener(OnMenuClicked);

        GameObject ml = new GameObject("Label");
        ml.transform.SetParent(mbGO.transform, false);
        RectTransform mlrt = ml.AddComponent<RectTransform>();
        mlrt.anchorMin = Vector2.zero;
        mlrt.anchorMax = Vector2.one;
        mlrt.offsetMin = Vector2.zero;
        mlrt.offsetMax = Vector2.zero;
        TextMeshProUGUI mLabel = ml.AddComponent<TextMeshProUGUI>();
        mLabel.text = "Powrót do menu";
        mLabel.alignment = TextAlignmentOptions.Center;
        mLabel.fontSize = 24f;
        mLabel.color = Color.white;
        mLabel.raycastTarget = false;

        pausePanel.SetActive(false);
    }

    /// <summary>Make sure an EventSystem exists so the buttons receive clicks.</summary>
    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}
