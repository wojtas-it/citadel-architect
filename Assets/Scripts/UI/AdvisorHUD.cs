using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Doradca: portret po prawej + dymek ze wskazowkami w trakcie gry. Daje OBA rodzaje podpowiedzi:
///   - KONTEKSTOWE (priorytet) gdy cos sie dzieje: najazd, noc, malo jedzenia/drewna, niskie morale,
///     brak wolnej populacji;
///   - inaczej ROTUJACE porady ogolne (tutorialowe), zmieniane co kilka sekund.
///
/// Self-bootstrap PERSISTENT (jak BuildBarHUD). Portret = Resources/Advisor.png jesli jest, inaczej
/// placeholder (ramka + napis "Doradca"). Podmiana portretu = wrzuc plik Advisor do Assets/Resources/.
/// Widoczny dopiero gdy gra trwa (Cytadela postawiona).
/// </summary>
public class AdvisorHUD : MonoBehaviour
{
    public static AdvisorHUD Instance { get; private set; }

    private GameObject canvasRoot;
    private GameObject panel;
    private TextMeshProUGUI bubbleText;
    private GameObject bubbleGo;
    private float bubbleHideAt;
    private float nextIdleTipAt;
    private const float HintSeconds = 12f;   // jak dlugo wskazowka jest widoczna, potem gasnie
    private const float IdleGap = 8f;        // cisza miedzy poradami ogolnymi (po wygasnieciu)
    private const float ReshowSeconds = 6f;  // po kliknieciu w doradce - ostatnia wskazowka na chwile

    private float timer;
    private int rotateIndex = -1;
    private float idleSeconds;
    private string lastShown;

    // Portret + animacja mowienia (idle = rotations/south, talking = klatki animacji).
    private Image portraitImage;
    private Sprite idleSprite;
    private Sprite[] talkFrames;
    private float talkUntil;
    private float frameTimer;
    private int frameIdx;
    private const float TalkSeconds = 2.5f;     // jak dlugo "mowi" po nowej wskazowce
    private const float FrameSeconds = 0.08f;   // tempo animacji ust

    private static readonly Color WoodFrame = new Color(0.30f, 0.22f, 0.14f, 1f);
    private static readonly Color BubbleBg  = new Color(0.09f, 0.07f, 0.05f, 0.92f);
    private static readonly Color Parchment = new Color(0.93f, 0.87f, 0.70f, 1f);
    private static readonly Color Warn      = new Color(0.95f, 0.72f, 0.40f, 1f);

    // Progi (tunable).
    private const int LowBread = 12;
    private const int LowWood  = 12;
    private const float LowMorale = 40f;

    private static readonly string[] GeneralTips =
    {
        "Stawiaj Domy, by zwiększyć populację (pierwsze 2 nie dają ludzi).",
        "Przypisz osadników do budynków, żeby ruszyła produkcja.",
        "Koszary dają wojowników — rekrutuj ich na obronę przed najazdami.",
        "Flaga w panelu Koszar kieruje wojowników w wybrane miejsce.",
        "Piekarnia robi chleb ze zboża — kluczowe przed zimą.",
        "Prawy klik na budynku to rozbiórka (zwrot 50% surowców).",
        "Klawisz G chowa lub pokazuje siatkę.",
        "Pauza (Esc) pozwala spokojnie zaplanować kolejne budynki.",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("AdvisorHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AdvisorHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { Teardown(); }

    void Teardown()
    {
        if (canvasRoot != null) Destroy(canvasRoot);
        canvasRoot = null; panel = null; bubbleText = null;
        timer = 0f; rotateIndex = -1; idleSeconds = 0f; lastShown = null;
    }

    void Update()
    {
        if (DayNightCycle.Instance == null) { if (canvasRoot != null) Teardown(); return; }
        if (canvasRoot == null) Build();

        // Doradca widoczny OD RAZU po wejsciu w scenariusz (takze podczas stawiania Cytadeli).
        if (panel != null && !panel.activeSelf) panel.SetActive(true);

        AnimatePortrait();

        // Wskazowka gasnie po HintSeconds (Tick lub klik w doradce ja odswiezy).
        if (bubbleGo != null && bubbleGo.activeSelf && Time.unscaledTime > bubbleHideAt)
            bubbleGo.SetActive(false);

        timer += Time.unscaledDeltaTime;
        if (timer >= 1f) { timer = 0f; Tick(); }
    }

    /// <summary>Gdy "mowi" (po nowej wskazowce) odgrywa klatki ust; inaczej stoi przodem (idle/south).</summary>
    void AnimatePortrait()
    {
        if (portraitImage == null || idleSprite == null) return;

        if (Time.unscaledTime < talkUntil && talkFrames != null && talkFrames.Length > 0)
        {
            frameTimer += Time.unscaledDeltaTime;
            if (frameTimer >= FrameSeconds)
            {
                frameTimer = 0f;
                frameIdx = (frameIdx + 1) % talkFrames.Length;
                portraitImage.sprite = talkFrames[frameIdx];
            }
        }
        else if (portraitImage.sprite != idleSprite)
        {
            portraitImage.sprite = idleSprite;   // przestal mowic -> przodem
        }
    }

    void StartTalking()
    {
        talkUntil = Time.unscaledTime + TalkSeconds;
        frameIdx = 0;
        frameTimer = 0f;
    }

    /// <summary>Klatki animacji mowienia z Resources/Advisor/talking, posortowane po nazwie (frame_000..).</summary>
    static Sprite[] LoadTalkFrames()
    {
        var frames = Resources.LoadAll<Sprite>("Advisor/talking");
        if (frames != null && frames.Length > 1)
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        return frames;
    }

    void Tick()
    {
        string ctx = ContextualHint(out bool warn);
        float now = Time.unscaledTime;

        if (ctx != null)
        {
            // Nowy kontekst -> pokaz. Ten sam wciaz aktywny -> nie powtarzaj (cisza po wygasnieciu).
            if (ctx != lastShown) Show(ctx, warn);
            return;
        }

        // Brak kontekstu: rotujaca porada TYLKO gdy dymek schowany i minela przerwa (IdleGap).
        if (!BubbleVisible() && now >= nextIdleTipAt)
        {
            rotateIndex = (rotateIndex + 1) % GeneralTips.Length;
            Show(GeneralTips[rotateIndex], false);
        }
    }

    bool BubbleVisible() => bubbleGo != null && bubbleGo.activeSelf;

    /// <summary>Wskazowka zalezna od stanu gry (priorytetowo). null = brak — wtedy rotujace porady.</summary>
    string ContextualHint(out bool warn)
    {
        warn = true;

        // Start scenariusza: zanim stanie Cytadela, instruuj gracza.
        var gm = GameManager.Instance;
        if (gm != null && gm.currentState == GameManager.GameState.PlacingCitadel)
        {
            warn = false;
            return "Wybierz miejsce na Cytadelę — kliknij na mapie.";
        }

        var ges = GameEventSystem.Instance;
        if (ges != null && ges.IsActive<RaidEvent>())
            return "Najazd! Wojownicy z Koszar bronią sami — postaw flagę, by nimi pokierować.";

        var rm = ResourceManager.Instance;
        if (rm != null && rm.GetResourceAmount("chleb") < LowBread)
            return "Mało chleba — buduj Pola i Piekarnie, zanim przyjdzie głód.";

        var pm = PopulationManager.Instance;
        if (pm != null && pm.morale < LowMorale)
        {
            string issue = SurvivalManager.Instance != null ? SurvivalManager.Instance.MoraleIssue : null;
            switch (issue)
            {
                case "homeless": return "Osadnicy bez dachu nad głową — postaw Domy, morale spada.";
                case "hunger":   return "Głód w osadzie — potrzeba jedzenia (Pola+Piekarnia albo Zbieracze).";
                case "injured":  return "Za dużo rannych — postaw Szpital, by ich leczyć i podnieść morale.";
                default:         return "Niskie morale — zadbaj o dach, jedzenie i leczenie rannych.";
            }
        }

        if (rm != null && rm.GetResourceAmount("drewno") < LowWood)
            return "Mało drewna — postaw Tartak, by go pozyskać.";

        if (pm != null && pm.Unassigned <= 0 && pm.maxPopulation > 0)
            return "Brak wolnej populacji — postaw Domy, by przybyli nowi osadnicy.";

        if (DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight)
        {
            warn = false;
            return "Noc — osadnicy śpią, produkcja stoi. Dobry czas na planowanie.";
        }

        return null;
    }

    /// <summary>Pokaz wskazowke: tekst + dymek widoczny na HintSeconds + animacja mowienia.</summary>
    void Show(string msg, bool warn)
    {
        lastShown = msg;
        if (bubbleText != null) { bubbleText.text = msg; bubbleText.color = warn ? Warn : Parchment; }
        if (bubbleGo != null) bubbleGo.SetActive(true);
        bubbleHideAt = Time.unscaledTime + HintSeconds;
        nextIdleTipAt = bubbleHideAt + IdleGap;   // nastepna porada dopiero po wygasnieciu + przerwie
        StartTalking();
    }

    /// <summary>Klik w doradce: pokaz ostatnia wskazowke jeszcze raz NA CHWILE (ReshowSeconds) + mowienie.</summary>
    public void ReshowLast()
    {
        if (string.IsNullOrEmpty(lastShown) || bubbleGo == null) return;
        bubbleGo.SetActive(true);
        bubbleHideAt = Time.unscaledTime + ReshowSeconds;
        nextIdleTipAt = bubbleHideAt + IdleGap;
        StartTalking();
    }

    // === Budowa UI ===

    void Build()
    {
        EnsureEventSystem();
        canvasRoot = new GameObject("AdvisorCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 29000;   // pod paskiem budowania (30000), nad HUD
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot.AddComponent<GraphicRaycaster>();

        panel = new GameObject("Advisor", typeof(RectTransform));
        panel.transform.SetParent(canvasRoot.transform, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(1f, 0f);
        prt.pivot = new Vector2(1f, 0f);
        prt.anchoredPosition = new Vector2(-20f, 150f);   // prawy dol, nad paskiem budowania
        prt.sizeDelta = new Vector2(560f, 170f);

        // Portret (placeholder lub Resources/Advisor).
        var portraitGo = new GameObject("Portrait", typeof(RectTransform));
        portraitGo.transform.SetParent(panel.transform, false);
        var port = portraitGo.GetComponent<RectTransform>();
        port.anchorMin = port.anchorMax = new Vector2(1f, 0.5f);
        port.pivot = new Vector2(1f, 0.5f);
        port.anchoredPosition = new Vector2(0f, 0f);
        port.sizeDelta = new Vector2(150f, 150f);
        var pimg = portraitGo.AddComponent<Image>();
        pimg.color = WoodFrame;
        // Klik w portret -> pokaz ostatnia wskazowke jeszcze raz (pimg.raycastTarget domyslnie true).
        portraitGo.AddComponent<AdvisorClick>().Init(this);

        idleSprite = Resources.Load<Sprite>("Advisor/south");   // przodem (idle)
        talkFrames = LoadTalkFrames();                          // klatki mowienia

        var innerGo = new GameObject("PortraitInner", typeof(RectTransform));
        innerGo.transform.SetParent(portraitGo.transform, false);
        var inner = innerGo.GetComponent<RectTransform>();
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(8f, 8f); inner.offsetMax = new Vector2(-8f, -8f);
        var iimg = innerGo.AddComponent<Image>();
        iimg.raycastTarget = false;
        portraitImage = iimg;
        if (idleSprite != null) { iimg.sprite = idleSprite; iimg.preserveAspect = true; iimg.color = Color.white; }
        else
        {
            iimg.color = new Color(0.45f, 0.36f, 0.25f, 1f);   // placeholder
            var phGo = new GameObject("PH", typeof(RectTransform));
            phGo.transform.SetParent(innerGo.transform, false);
            var phrt = phGo.GetComponent<RectTransform>();
            phrt.anchorMin = Vector2.zero; phrt.anchorMax = Vector2.one;
            phrt.offsetMin = Vector2.zero; phrt.offsetMax = Vector2.zero;
            var ph = phGo.AddComponent<TextMeshProUGUI>();
            ph.text = "Doradca";
            ph.fontSize = 22f; ph.color = Parchment; ph.alignment = TextAlignmentOptions.Center;
            ph.raycastTarget = false;
        }

        // Dymek z tekstem (na lewo od portretu).
        bubbleGo = new GameObject("Bubble", typeof(RectTransform));
        bubbleGo.transform.SetParent(panel.transform, false);
        var brt = bubbleGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0.5f); brt.anchorMax = new Vector2(0f, 0.5f);
        brt.pivot = new Vector2(0f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, 0f);
        brt.sizeDelta = new Vector2(395f, 150f);
        bubbleGo.AddComponent<Image>().color = BubbleBg;

        var txtGo = new GameObject("Text", typeof(RectTransform));
        txtGo.transform.SetParent(bubbleGo.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(16f, 12f); trt.offsetMax = new Vector2(-16f, -12f);
        bubbleText = txtGo.AddComponent<TextMeshProUGUI>();
        bubbleText.fontSize = 24f;
        bubbleText.color = Parchment;
        bubbleText.alignment = TextAlignmentOptions.Left;
        bubbleText.raycastTarget = false;
        bubbleText.text = "Witaj w Cytadeli! Postaw Domy i ruszaj produkcję.";

        panel.SetActive(false);
        Tick();   // od razu ustaw wlasciwa wskazowke (np. "Wybierz miejsce na Cytadele") + animacja mowienia
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}

/// <summary>Klik w portret doradcy -> pokaz ostatnia wskazowke jeszcze raz (AdvisorHUD.ReshowLast).</summary>
public class AdvisorClick : MonoBehaviour, IPointerClickHandler
{
    AdvisorHUD owner;
    public void Init(AdvisorHUD o) { owner = o; }
    public void OnPointerClick(PointerEventData e) { if (owner != null) owner.ReshowLast(); }
}
