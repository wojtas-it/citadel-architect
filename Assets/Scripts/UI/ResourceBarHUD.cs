using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// HUD ikonowy:
///   - GORA (pasek): ikona + liczba dla kazdego zasobu (drewno/kamien/zboze/chleb/jagody/piwo).
///   - LEWY DOL (panel na polprzezroczystym tle): Populacja, Wojownicy, Robotnicy, Ranni, Morale.
/// KLIK w ikone -> dymek z nazwa (co to za zasob/statystyka). Aktualizacja na zywo. Ikony z Resources/Icons/.
/// Zastepuje stary tekstowy HUD (HUDController). Self-bootstrap, wlasny Canvas, ZERO edycji sceny.
/// </summary>
public class ResourceBarHUD : MonoBehaviour
{
    public static ResourceBarHUD Instance { get; private set; }

    struct Def { public string key, icon, disp; public Color color; }
    static readonly Def[] Ress =
    {
        new Def { key="drewno", icon="wood",    disp="Drewno", color=new Color(0.55f,0.40f,0.22f) },
        new Def { key="kamien", icon="stone",   disp="Kamień", color=new Color(0.60f,0.60f,0.63f) },
        new Def { key="zboze",  icon="wheat",   disp="Zboże",  color=new Color(0.85f,0.72f,0.30f) },
        new Def { key="chleb",  icon="bread",   disp="Chleb",  color=new Color(0.72f,0.52f,0.30f) },
        new Def { key="jagody", icon="berries", disp="Jagody", color=new Color(0.50f,0.25f,0.55f) },
        new Def { key="piwo",   icon="beer",    disp="Piwo",   color=new Color(0.82f,0.55f,0.20f) },
    };

    static readonly string[] StatIcons = { "population", "warrior", "farmer", "injured", "morale" };
    static readonly string[] StatNames = { "Populacja", "Wojownicy", "Robotnicy", "Ranni", "Morale" };

    static readonly Color BarBg   = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color PanelBg = new Color(0f, 0f, 0f, 0.45f);
    static readonly Color TipBg   = new Color(0.06f, 0.05f, 0.04f, 0.95f);
    static readonly Color White   = Color.white;

    GameObject canvasRoot;
    TextMeshProUGUI[] countTexts;
    TextMeshProUGUI[] statTexts;
    RectTransform tooltipRt; TextMeshProUGUI tooltipText; float tooltipHideAt;
    Image moraleIconImg; float moraleFlashUntil; float lastMoraleVal = -1f;
    bool built, subscribed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("ResourceBarHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ResourceBarHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; Unsubscribe(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { Teardown(); }

    void Teardown()
    {
        Unsubscribe();
        if (canvasRoot != null) Destroy(canvasRoot);
        canvasRoot = null; countTexts = null; statTexts = null; tooltipRt = null; tooltipText = null;
        moraleIconImg = null; lastMoraleVal = -1f; built = false;
    }

    void Update()
    {
        if (DayNightCycle.Instance == null) { if (built) Teardown(); return; }
        if (!built)
        {
            if (ResourceManager.Instance == null) return;
            Build();
        }
        EnsureSubscribed();

        // Ukryj dymek po czasie.
        if (tooltipRt != null && tooltipRt.gameObject.activeSelf && Time.unscaledTime > tooltipHideAt)
            tooltipRt.gameObject.SetActive(false);

        // Flash ikony morale na czerwono ~1 s po spadku.
        if (moraleIconImg != null)
            moraleIconImg.color = Time.unscaledTime < moraleFlashUntil ? new Color(1f, 0.30f, 0.30f, 1f) : White;
    }

    void EnsureSubscribed()
    {
        if (subscribed) return;
        if (ResourceManager.Instance != null) ResourceManager.Instance.OnResourceChanged += Refresh;
        if (PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged += Refresh;
            PopulationManager.Instance.OnMoraleChanged += Refresh;
        }
        subscribed = true;
        Refresh();
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        if (ResourceManager.Instance != null) ResourceManager.Instance.OnResourceChanged -= Refresh;
        if (PopulationManager.Instance != null)
        {
            PopulationManager.Instance.OnPopulationChanged -= Refresh;
            PopulationManager.Instance.OnMoraleChanged -= Refresh;
        }
        subscribed = false;
    }

    void Refresh()
    {
        var rm = ResourceManager.Instance;
        if (rm != null && countTexts != null)
            for (int i = 0; i < Ress.Length; i++)
                if (countTexts[i] != null) countTexts[i].text = rm.GetResourceAmount(Ress[i].key).ToString();

        var pm = PopulationManager.Instance;
        if (pm != null && statTexts != null)
        {
            if (statTexts[0] != null) statTexts[0].text = $"{pm.currentPopulation + pm.usedPopulation}/{pm.maxPopulation}";
            if (statTexts[1] != null) statTexts[1].text = pm.Warriors.ToString();
            if (statTexts[2] != null) statTexts[2].text = pm.Workers.ToString();
            if (statTexts[3] != null) statTexts[3].text = pm.Injured.ToString();
            if (statTexts[4] != null) statTexts[4].text = $"{pm.morale:F0}%";

            // Mignij ikoną morale na czerwono gdy spada.
            if (lastMoraleVal >= 0f && pm.morale < lastMoraleVal - 0.5f)
                moraleFlashUntil = Time.unscaledTime + 1f;
            lastMoraleVal = pm.morale;
        }
    }

    void Build()
    {
        canvasRoot = new GameObject("ResourceBarCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 700;
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        BuildTopBar();
        BuildStatsPanel();
        BuildTooltip();

        built = true;
        Debug.Log("ResourceBarHUD: zbudowano HUD (zasoby + statystyki).");
    }

    void BuildTopBar()
    {
        const float iconSize = 38f, entryW = 122f, padX = 14f, barH = 54f;
        float totalW = padX * 2 + Ress.Length * entryW;

        var bar = NewPanel("ResourceBar", new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(totalW, barH), BarBg);

        countTexts = new TextMeshProUGUI[Ress.Length];
        float x = padX;
        for (int i = 0; i < Ress.Length; i++)
        {
            MakeIcon("Icon_" + Ress[i].key, bar, new Vector2(x, 0f), new Vector2(0f, 0.5f), iconSize, Ress[i].icon, Ress[i].color, Ress[i].disp);
            countTexts[i] = MakeText("Count_" + Ress[i].key, bar, new Vector2(x + iconSize + 6f, 0f), new Vector2(0f, 0.5f),
                new Vector2(entryW - iconSize - 6f, barH), 26f);
            x += entryW;
        }
    }

    void BuildStatsPanel()
    {
        const float iconSize = 30f, rowH = 36f, padX = 10f, padY = 8f;
        float panelW = 150f, panelH = padY * 2 + StatIcons.Length * rowH;

        var panel = NewPanel("StatsPanel", new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(panelW, panelH), PanelBg);

        statTexts = new TextMeshProUGUI[StatIcons.Length];
        for (int i = 0; i < StatIcons.Length; i++)
        {
            float y = -(padY + i * rowH);
            var ico = MakeIcon("StatIcon_" + StatIcons[i], panel, new Vector2(padX, y - (rowH - iconSize) * 0.5f), new Vector2(0f, 1f),
                iconSize, StatIcons[i], new Color(0.5f, 0.5f, 0.55f, 1f), StatNames[i]);
            if (StatIcons[i] == "morale") moraleIconImg = ico;

            var go = new GameObject("StatVal_" + StatIcons[i], typeof(RectTransform));
            go.transform.SetParent(panel.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(padX + iconSize + 8f, y);
            rt.sizeDelta = new Vector2(panelW - padX - iconSize - 8f, rowH);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = 22f; t.fontStyle = FontStyles.Bold; t.color = White;
            t.alignment = TextAlignmentOptions.Left; t.raycastTarget = false; t.text = "";
            statTexts[i] = t;
        }
    }

    void BuildTooltip()
    {
        var go = new GameObject("Tooltip", typeof(RectTransform));
        go.transform.SetParent(canvasRoot.transform, false);
        tooltipRt = go.GetComponent<RectTransform>();
        tooltipRt.sizeDelta = new Vector2(170f, 40f);
        var bg = go.AddComponent<Image>(); bg.color = TipBg; bg.raycastTarget = false;

        var txt = new GameObject("Text", typeof(RectTransform));
        txt.transform.SetParent(go.transform, false);
        var trt = txt.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(10f, 4f); trt.offsetMax = new Vector2(-10f, -4f);
        tooltipText = txt.AddComponent<TextMeshProUGUI>();
        tooltipText.fontSize = 22f; tooltipText.color = White; tooltipText.alignment = TextAlignmentOptions.Center; tooltipText.raycastTarget = false;
        go.SetActive(false);
    }

    public void ShowIconTooltip(string name, RectTransform icon)
    {
        if (tooltipRt == null || icon == null) return;
        tooltipText.text = name;

        Vector3 sp = icon.position;                       // ScreenSpaceOverlay -> piksele
        bool topHalf = sp.y > Screen.height * 0.5f;
        tooltipRt.pivot = new Vector2(0.5f, topHalf ? 1f : 0f);
        float w = tooltipRt.sizeDelta.x;
        float x = Mathf.Clamp(sp.x + 16f, w * 0.5f, Screen.width - w * 0.5f);
        float y = sp.y + (topHalf ? -24f : 24f);
        tooltipRt.position = new Vector3(x, y, 0f);

        tooltipRt.gameObject.SetActive(true);
        tooltipHideAt = Time.unscaledTime + 2.5f;
    }

    // === Helpery ===

    GameObject NewPanel(string name, Vector2 anchor, Vector2 pos, Vector2 size, Color bg)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvasRoot.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.AddComponent<Image>().color = bg;
        return go;
    }

    Image MakeIcon(string name, GameObject parent, Vector2 pos, Vector2 anchor, float size, string icon, Color fallback, string tooltipName)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(size, size);
        var img = go.AddComponent<Image>();
        var spr = Resources.Load<Sprite>("Icons/" + icon);
        if (spr != null) { img.sprite = spr; img.color = White; img.preserveAspect = true; }
        else img.color = fallback;
        img.raycastTarget = true;   // klikalne -> tooltip
        var click = go.AddComponent<IconClick>();
        click.Init(this, tooltipName, rt);
        return img;
    }

    TextMeshProUGUI MakeText(string name, GameObject parent, Vector2 pos, Vector2 anchor, Vector2 size, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize; t.fontStyle = FontStyles.Bold; t.color = White;
        t.alignment = TextAlignmentOptions.Left; t.raycastTarget = false; t.text = "";
        return t;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}

/// <summary>Klik w ikone HUD -> pokaz dymek z nazwa (przez ResourceBarHUD.ShowIconTooltip).</summary>
public class IconClick : MonoBehaviour, IPointerClickHandler
{
    ResourceBarHUD owner; string tip; RectTransform rt;
    public void Init(ResourceBarHUD o, string name, RectTransform r) { owner = o; tip = name; rt = r; }
    public void OnPointerClick(PointerEventData e) { if (owner != null) owner.ShowIconTooltip(tip, rt); }
}
