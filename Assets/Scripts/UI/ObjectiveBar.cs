using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Górny pasek CELU (środek-góra, lekko w prawo). Domyślnie pokazuje TYLKO cel misji:
///   "Cel: Przetrwaj X dni — Dzień Y/X" + rosnący pasek postępu.
///
/// KLIK w pasek -> WYSUWA SIĘ sekcja najazdu pod nim: "Następny najazd: Dzień Z" + KURCZĄCY SIĘ pasek
/// (czas do najazdu, czerwienieje im bliżej; w trakcie najazdu -> "NAJAZD!"). Klik ponownie -> chowa.
///
/// Tylko-do-odczytu: DayNightCycle / WinConditionManager / RaidScheduler / GameEventSystem. Pora roku jest
/// pokazywana osobno (DayNightDisplay, po lewej). Self-bootstrap PERSISTENT.
/// </summary>
public class ObjectiveBar : MonoBehaviour
{
    public static ObjectiveBar Instance { get; private set; }

    GameObject canvasRoot, panel, raidBox;
    TextMeshProUGUI goalText, raidText;
    Image goalFill, raidFill;
    CanvasGroup raidCg;
    RaidScheduler raidScheduler;
    bool built;

    bool raidExpanded;     // czy gracz rozwinął sekcję najazdu
    float raidShown;       // 0..1 animacja wysuwania

    const float PanelW = 460f;
    const float PanelH = 46f;       // wysokość samego paska celu (collapsed)
    const float RaidH  = 44f;       // wysokość wysuwanej sekcji najazdu
    const float PanelX = 60f;       // minimalnie w prawo od środka

    static Sprite whiteSprite;
    static readonly Color BarBg     = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color RaidBg    = new Color(0f, 0f, 0f, 0.62f);
    static readonly Color GoalFill  = new Color(0.85f, 0.72f, 0.30f, 1f);  // bursztyn
    static readonly Color SlotEmpty = new Color(0.18f, 0.16f, 0.13f, 1f);
    static readonly Color White     = Color.white;
    static readonly Color RaidFar   = new Color(0.45f, 0.62f, 0.30f, 1f);  // zielonkawy gdy daleko
    static readonly Color RaidNear  = new Color(0.85f, 0.22f, 0.18f, 1f);  // czerwony gdy blisko

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("ObjectiveBar");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ObjectiveBar>();
    }

    void Awake() { if (Instance != null && Instance != this) { Destroy(gameObject); return; } Instance = this; }
    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    void OnSceneLoaded(Scene s, LoadSceneMode m) { Teardown(); }

    void Teardown()
    {
        if (canvasRoot != null) Destroy(canvasRoot);
        canvasRoot = null; panel = null; raidBox = null; raidScheduler = null;
        raidExpanded = false; raidShown = 0f; built = false;
    }

    void Update()
    {
        var dnc = DayNightCycle.Instance;
        if (dnc == null) { if (built) Teardown(); return; }
        if (!built) Build();

        bool show = GameManager.Instance != null && GameManager.Instance.currentState == GameManager.GameState.Playing;
        if (panel != null && panel.activeSelf != show) panel.SetActive(show);
        if (!show) { if (raidBox != null && raidBox.activeSelf) raidBox.SetActive(false); return; }

        AnimateRaid();
        Refresh(dnc);
    }

    /// <summary>Klik w pasek celu -> rozwiń/zwiń sekcję najazdu.</summary>
    public void ToggleRaid() { raidExpanded = !raidExpanded; }

    void AnimateRaid()
    {
        raidShown = Mathf.MoveTowards(raidShown, raidExpanded ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
        if (raidBox == null) return;

        bool vis = raidShown > 0.001f;
        if (raidBox.activeSelf != vis) raidBox.SetActive(vis);
        if (!vis) return;

        if (raidCg != null) raidCg.alpha = raidShown;
        var rt = raidBox.GetComponent<RectTransform>();
        // wysuwa się spod paska celu w dół
        rt.anchoredPosition = new Vector2(PanelX, Mathf.Lerp(-(PanelH - 6f), -(PanelH + 4f), raidShown));
    }

    void Refresh(DayNightCycle dnc)
    {
        int day = dnc.DayNumber;

        // --- Cel ---
        var win = WinConditionManager.Instance;
        int target = win != null ? win.TargetDays : 0;
        if (target > 0)
        {
            goalText.text = $"Cel: Przetrwaj {target} dni — Dzień {day}/{target}";
            goalFill.fillAmount = Mathf.Clamp01((float)day / target);
        }
        else
        {
            goalText.text = "Tryb testowy — bez limitu dni";
            goalFill.fillAmount = 0f;
        }

        // --- Najazd (liczone tylko gdy sekcja widoczna) ---
        if (raidShown <= 0.001f) return;

        bool raidActive = GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
        if (raidActive)
        {
            raidText.text = "NAJAZD! Broń Cytadeli!";
            raidFill.fillAmount = 1f; raidFill.color = RaidNear;
            return;
        }

        if (raidScheduler == null) raidScheduler = Object.FindFirstObjectByType<RaidScheduler>();
        if (raidScheduler == null) { raidText.text = "Najazdy: brak harmonogramu"; raidFill.fillAmount = 0f; return; }

        int raidDay = raidScheduler.NextRaidDay;
        int interval = Mathf.Max(1, raidScheduler.CurrentInterval);

        if (raidDay <= day)
        {
            raidText.text = "Wrogowie nadciągają!";
            raidFill.fillAmount = 1f; raidFill.color = RaidNear;
            return;
        }

        float toRaid = TimeToDawnOf(dnc, raidDay);
        float fullSpan = interval * Mathf.Max(0.01f, dnc.FullDayLength);
        float frac = Mathf.Clamp01(toRaid / fullSpan);   // 1 = daleko, 0 = zaraz

        int daysLeft = raidDay - day;
        raidText.text = daysLeft <= 1 ? "Najazd: jutro o świcie!" : $"Następny najazd: Dzień {raidDay}";
        raidFill.fillAmount = frac;
        raidFill.color = Color.Lerp(RaidNear, RaidFar, frac);
    }

    /// <summary>Sekundy (czas gry) do świtu dnia <paramref name="targetDay"/> z bieżącego momentu.</summary>
    static float TimeToDawnOf(DayNightCycle d, int targetDay)
    {
        float toNextDawn = d.CurrentPhase == DayNightCycle.Phase.Day
            ? d.TimeRemainingInPhase + d.NightDuration
            : d.TimeRemainingInPhase;
        int extraFullDays = Mathf.Max(0, targetDay - (d.DayNumber + 1));
        return toNextDawn + extraFullDays * d.FullDayLength;
    }

    // === Budowa UI ===

    void Build()
    {
        EnsureEventSystem();

        canvasRoot = new GameObject("ObjectiveBarCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 720;
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot.AddComponent<GraphicRaycaster>();

        // --- Pasek celu (klikalny) ---
        panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(canvasRoot.transform, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(PanelX, -12f);
        prt.sizeDelta = new Vector2(PanelW, PanelH);
        var pImg = panel.AddComponent<Image>(); pImg.color = BarBg; pImg.raycastTarget = true;
        panel.AddComponent<BarClick>().bar = this;   // klik -> ToggleRaid

        goalText = Label("Goal", prt, new Vector2(0f, -5f), 19f);
        goalFill = Bar("GoalBar", prt, new Vector2(0f, -28f), GoalFill);

        // --- Wysuwana sekcja najazdu (pod paskiem) ---
        raidBox = new GameObject("RaidBox", typeof(RectTransform));
        raidBox.transform.SetParent(canvasRoot.transform, false);
        var rrt = raidBox.GetComponent<RectTransform>();
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
        rrt.pivot = new Vector2(0.5f, 1f);
        rrt.anchoredPosition = new Vector2(PanelX, -(PanelH + 4f));
        rrt.sizeDelta = new Vector2(PanelW, RaidH);
        raidBox.AddComponent<Image>().color = RaidBg;
        raidCg = raidBox.AddComponent<CanvasGroup>(); raidCg.alpha = 0f; raidCg.interactable = false; raidCg.blocksRaycasts = false;

        raidText = Label("Raid", rrt, new Vector2(0f, -5f), 17f);
        raidFill = Bar("RaidBar", rrt, new Vector2(0f, -26f), RaidFar);

        raidBox.SetActive(false);
        panel.SetActive(false);
        built = true;
    }

    TextMeshProUGUI Label(string name, RectTransform parent, Vector2 pos, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(-24f, 24f);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size; t.fontStyle = FontStyles.Bold; t.color = White;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }

    Image Bar(string name, RectTransform parent, Vector2 pos, Color fillColor)
    {
        var bgGo = new GameObject(name + "_bg", typeof(RectTransform));
        bgGo.transform.SetParent(parent, false);
        var brt = bgGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f); brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = pos; brt.sizeDelta = new Vector2(-24f, 12f);
        var bgImg = bgGo.AddComponent<Image>(); bgImg.color = SlotEmpty; bgImg.sprite = GetWhite(); bgImg.type = Image.Type.Sliced;
        bgImg.raycastTarget = false;

        var fGo = new GameObject(name + "_fill", typeof(RectTransform));
        fGo.transform.SetParent(bgGo.transform, false);
        var frt = fGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(-2f, -2f);
        var fImg = fGo.AddComponent<Image>();
        fImg.color = fillColor; fImg.sprite = GetWhite();
        fImg.type = Image.Type.Filled; fImg.fillMethod = Image.FillMethod.Horizontal; fImg.fillOrigin = 0; fImg.fillAmount = 0f;
        fImg.raycastTarget = false;
        return fImg;
    }

    static Sprite GetWhite()
    {
        if (whiteSprite == null)
            whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        return whiteSprite;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)");
        es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
    }

    /// <summary>Klik w pasek celu -> rozwija/zwija sekcję najazdu.</summary>
    class BarClick : MonoBehaviour, IPointerClickHandler
    {
        public ObjectiveBar bar;
        public void OnPointerClick(PointerEventData e) { if (bar != null) bar.ToggleRaid(); }
    }
}
