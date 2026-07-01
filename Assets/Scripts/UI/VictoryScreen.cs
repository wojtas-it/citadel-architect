using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// P1 (Czas + Zwyciestwo) - the Victory screen, the WIN counterpart of the project's Game Over screen.
///
/// Same flow as the lose side (GameOverPanel): subscribe to a static event, freeze the game with
/// Time.timeScale = 0f, show a fullscreen overlay with two buttons (retry / exit to menu) that reset
/// timeScale before loading a scene.
///
/// Differences (per spec): this screen is FULLY SELF-BOOTSTRAPPING (no scene wiring). A small
/// DontDestroyOnLoad MANAGER is created at runtime; it subscribes to WinConditionManager.OnVictory
/// (OnEnable/OnDisable). When victory fires it builds a dedicated Canvas overlay on the fly.
///
/// CRITICAL teardown: the overlay Canvas is NOT DontDestroyOnLoad. On a button click we
/// SetActive(false) THEN Destroy it BEFORE loading a scene, so it never lingers into the next scene.
/// Only the lightweight manager persists (so it can show the screen again after a retry).
///
/// New file = UTF-8, so display strings use full Polish diacritics (the project's TMP font renders them).
/// </summary>
public class VictoryScreen : MonoBehaviour
{
    private static VictoryScreen instance;

    private GameObject canvasRoot;

    private const string MenuSceneName = "MainMenu";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;

        GameObject go = new GameObject("VictoryScreenManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VictoryScreen>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnEnable()
    {
        WinConditionManager.OnVictory += Show;
    }

    void OnDisable()
    {
        WinConditionManager.OnVictory -= Show;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>Freeze the game and build the overlay. Bound to WinConditionManager.OnVictory.</summary>
    private void Show()
    {
        if (canvasRoot != null) return; // already showing

        Time.timeScale = 0f;
        EnsureEventSystem();
        BuildOverlay();
    }

    // === Button handlers ===

    private void OnClickRetry()
    {
        Time.timeScale = 1f;
        TeardownOverlay();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnClickExit()
    {
        Time.timeScale = 1f;
        TeardownOverlay();

        if (CanLoadScene(MenuSceneName))
            SceneManager.LoadScene(MenuSceneName);
        else
            SceneManager.LoadScene(0);
    }

    /// <summary>Hide then destroy the overlay so it never persists into the next scene.</summary>
    private void TeardownOverlay()
    {
        if (canvasRoot == null) return;
        canvasRoot.SetActive(false);
        Destroy(canvasRoot);
        canvasRoot = null;
    }

    private static bool CanLoadScene(string sceneName)
    {
        return SceneUtility.GetBuildIndexByScenePath(sceneName) >= 0
            || Application.CanStreamedLevelBeLoaded(sceneName);
    }

    // === Overlay construction ===

    private void BuildOverlay()
    {
        // Dedicated Canvas (NOT DontDestroyOnLoad - torn down on button click).
        canvasRoot = new GameObject("VictoryCanvas");
        Canvas canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot.AddComponent<GraphicRaycaster>();

        // Full-screen dim (green-tinted accent to read as victory).
        Image dim = NewImage("Dim", canvasRoot.transform, new Color(0.04f, 0.18f, 0.08f, 0.65f));
        Stretch(dim.rectTransform);

        // Centered card.
        GameObject card = new GameObject("Card");
        card.transform.SetParent(canvasRoot.transform, false);
        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.10f, 0.13f, 0.11f, 0.97f);
        RectTransform cardRT = cardImg.rectTransform;
        cardRT.anchorMin = new Vector2(0.5f, 0.5f);
        cardRT.anchorMax = new Vector2(0.5f, 0.5f);
        cardRT.pivot = new Vector2(0.5f, 0.5f);
        cardRT.sizeDelta = new Vector2(720f, 660f);
        cardRT.anchoredPosition = Vector2.zero;

        // Headline.
        TextMeshProUGUI headline = NewText("Headline", card.transform, "WYGRAŁEŚ!", 64f, FontStyles.Bold);
        headline.color = new Color(0.55f, 0.95f, 0.6f, 1f);
        headline.alignment = TextAlignmentOptions.Center;
        PlaceTop(headline.rectTransform, -40f, 90f);

        // Subtitle.
        int survivedDays = SurvivedDays();
        TextMeshProUGUI subtitle = NewText("Subtitle", card.transform,
            $"Przetrwałeś {survivedDays} dni!", 30f, FontStyles.Normal);
        subtitle.color = new Color(0.85f, 0.92f, 0.85f, 1f);
        subtitle.alignment = TextAlignmentOptions.Center;
        PlaceTop(subtitle.rectTransform, -140f, 50f);

        // Stats block.
        TextMeshProUGUI stats = NewText("Stats", card.transform, BuildStats(survivedDays), 24f, FontStyles.Normal);
        stats.color = new Color(0.9f, 0.92f, 0.9f, 1f);
        stats.alignment = TextAlignmentOptions.Top;
        RectTransform statsRT = stats.rectTransform;
        statsRT.anchorMin = new Vector2(0.5f, 1f);
        statsRT.anchorMax = new Vector2(0.5f, 1f);
        statsRT.pivot = new Vector2(0.5f, 1f);
        statsRT.sizeDelta = new Vector2(620f, 320f);
        statsRT.anchoredPosition = new Vector2(0f, -210f);

        // Buttons.
        MakeButton(card.transform, "Powtórz rozgrywkę", new Vector2(-160f, 60f), OnClickRetry,
            new Color(0.20f, 0.50f, 0.28f, 0.95f));
        MakeButton(card.transform, "Wyjdź do menu", new Vector2(160f, 60f), OnClickExit,
            new Color(0.40f, 0.30f, 0.22f, 0.95f));
    }

    private static int SurvivedDays()
    {
        DayNightCycle cycle = DayNightCycle.Instance;
        if (cycle != null) return cycle.DayNumber;
        WinConditionManager win = WinConditionManager.Instance;
        return win != null ? win.TargetDays : 365;
    }

    /// <summary>Multi-line stats, all null-safe; omit missing managers.</summary>
    private static string BuildStats(int survivedDays)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"Przetrwane dni:  {survivedDays}");

        if (RaidConfig.Instance != null)
            sb.AppendLine($"Odparte najazdy:  {RaidConfig.Instance.RaidNumber}");

        PopulationManager pop = PopulationManager.Instance;
        if (pop != null)
        {
            sb.AppendLine($"Populacja (wolni / max):  {pop.currentPopulation} / {pop.maxPopulation}");
            sb.AppendLine($"Wojownicy / Robotnicy:  {pop.Warriors} / {pop.Workers}");
        }

        ResourceManager res = ResourceManager.Instance;
        if (res != null)
        {
            sb.AppendLine($"Drewno:  {res.drewno}      Kamień:  {res.kamien}");
            sb.AppendLine($"Zboże:  {res.zboze}      Chleb:  {res.chleb}");
        }

        return sb.ToString().TrimEnd();
    }

    // === UI helpers ===

    private static Image NewImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, FontStyles style)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.raycastTarget = false;
        return t;
    }

    private void MakeButton(Transform parent, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick, Color color)
    {
        GameObject go = new GameObject($"Btn_{label}");
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(300f, 64f);
        rt.anchoredPosition = anchoredPos;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TextMeshProUGUI t = NewText("Label", go.transform, label, 24f, FontStyles.Bold);
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        Stretch(t.rectTransform);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void PlaceTop(RectTransform rt, float y, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(640f, height);
        rt.anchoredPosition = new Vector2(0f, y);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}
