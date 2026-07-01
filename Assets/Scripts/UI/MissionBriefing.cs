using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;
using CitadelArchitect.Scenarios;

/// <summary>
/// List powitalny (briefing) na starcie scenariusza — pełnoekranowy, półprzezroczysty „pergamin" z fabułą
/// i celem. Gra stoi (Time.timeScale = 0): timer dnia i stawianie Cytadeli RUSZAJĄ dopiero po kliknięciu
/// „Rozpocznij". Treść per scenariusz (ScenarioManager.Current.id). Sandbox/prototyp = bez listu.
///
/// Self-bootstrap PERSISTENT, własny Canvas (na górze, pod ekranami końca). Zero edycji sceny.
/// </summary>
public class MissionBriefing : MonoBehaviour
{
    static MissionBriefing instance;
    GameObject canvasRoot;
    bool pendingShow, shown;
    static bool clearBlockNextFrame;

    /// <summary>True gdy list jest otwarty (gra czeka). BuildingSystem czyta to, by klik w „Rozpocznij" NIE postawił Cytadeli.</summary>
    public static bool IsActive { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("MissionBriefing");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MissionBriefing>();
    }

    void Awake() { if (instance != null && instance != this) { Destroy(gameObject); return; } instance = this; }
    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (instance == this) instance = null; }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        Teardown();
        IsActive = false; clearBlockNextFrame = false;
        shown = false;
        pendingShow = (s.name == MainMenuUI.GameplaySceneName);
    }

    void Update()
    {
        if (clearBlockNextFrame) { IsActive = false; clearBlockNextFrame = false; }
        if (!pendingShow || shown) return;
        if (DayNightCycle.Instance == null) return;   // poczekaj aż scena gry gotowa
        ShowBriefing();
    }

    void ShowBriefing()
    {
        pendingShow = false;

        string id = (ScenarioManager.Current != null) ? ScenarioManager.Current.id : null;
        if (!GetLetter(id, out string title, out string body))
        {
            shown = true;   // brak listu dla tego scenariusza (np. piaskownica) -> nic nie pokazuj
            return;
        }

        shown = true;
        IsActive = true;
        Time.timeScale = 0f;   // pauza: timer + stawianie Cytadeli czekają na "Rozpocznij"
        EnsureEventSystem();
        Build(title, body);
    }

    void Begin()
    {
        Time.timeScale = 1f;
        Teardown();
        clearBlockNextFrame = true;   // utrzymaj blokadę jeszcze TEN frame, by ten sam klik nie postawił Cytadeli
    }

    void Teardown()
    {
        if (canvasRoot != null) Destroy(canvasRoot);
        canvasRoot = null;
    }

    // === Treści listów (per scenariusz) ===
    static bool GetLetter(string id, out string title, out string body)
    {
        switch (id)
        {
            case "dolina":
                title = "Spokojna Dolina";
                body =
                    "Do Zarządcy nowej osady,\n\n" +
                    "Z woli Księcia obejmujesz Spokojną Dolinę. Załóż Cytadelę i utrzymaj ją przez 20 dni, " +
                    "nim nadejdzie zaopatrzenie.\n\n" +
                    "Dolina jest cicha, lecz nie pusta — leśne bandy i wilki czyhają na słabych. Zbuduj domy, " +
                    "nakarm lud, postaw choć garść wojów.\n\n" +
                    "Pokaż, że potrafisz rządzić.\n\n" +
                    "— Książę Borzywoj";
                return true;

            case "zima":
                title = "Surowa Zima";
                body =
                    "Do Zarządcy Północnej Strażnicy,\n\n" +
                    "Wysyłam Cię tam, gdzie zima zabija szybciej niż miecz. Utrzymaj Cytadelę przez 30 dni mrozu.\n\n" +
                    "Gromadź chleb, nim śnieg zetnie pola — głód wykończy lud prędzej niż wróg. A wróg przyjdzie: " +
                    "zza zamarzniętej rzeki nadciągają hordy Mroźnej Północy.\n\n" +
                    "Przetrwaj. O nic więcej nie proszę.\n\n" +
                    "— Wojewoda Świętopełk";
                return true;

            case "oblezenie":
                title = "Oblężenie";
                body =
                    "Do Komendanta Granicznej Cytadeli,\n\n" +
                    "Stoisz na rubieży, o którą bije się ogniem i krwią. Utrzymaj Cytadelę przez 40 dni — " +
                    "odsiecz nadejdzie, jeśli dotrwasz.\n\n" +
                    "Plemiona Dzikiego Pogranicza szturmują bez litości, częściej i mocniej z każdym dniem. " +
                    "Mur, wojsko, chleb — bez nich brama padnie.\n\n" +
                    "Nie zaśnij. Oni nie śpią.\n\n" +
                    "— Marszałek Dobrogost";
                return true;

            default:
                title = null; body = null;
                return false;
        }
    }

    // === UI ===
    void Build(string title, string body)
    {
        canvasRoot = new GameObject("MissionBriefingCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;   // nad HUD, pod ekranami końca (32000)
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot.AddComponent<GraphicRaycaster>();

        // Przyciemnienie całego ekranu (blokuje też klik w grę pod spodem).
        var dim = NewImage("Dim", canvasRoot.transform, new Color(0f, 0f, 0f, 0.72f));
        var drt = dim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
        drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;

        // Karta-pergamin (półprzezroczysta, ciemna).
        var card = NewImage("Card", canvasRoot.transform, new Color(0.12f, 0.10f, 0.08f, 0.92f));
        var crt = card.rectTransform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f); crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(840f, 580f); crt.anchoredPosition = Vector2.zero;

        // Tytuł.
        var t = NewText("Title", card.transform, title, 40f, FontStyles.Bold,
            new Color(0.95f, 0.84f, 0.55f, 1f), TextAlignmentOptions.Center);
        var trt = t.rectTransform; trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f); trt.offsetMin = new Vector2(40f, -90f); trt.offsetMax = new Vector2(-40f, -28f);

        // Treść listu.
        var b = NewText("Body", card.transform, body, 23f, FontStyles.Normal,
            new Color(0.90f, 0.86f, 0.74f, 1f), TextAlignmentOptions.TopLeft);
        var brt = b.rectTransform; brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 0.5f); brt.offsetMin = new Vector2(48f, 96f); brt.offsetMax = new Vector2(-48f, -110f);

        // Przycisk "Rozpocznij".
        MakeButton(card.transform, "Rozpocznij", new Color(0.16f, 0.14f, 0.12f, 0.96f), new Vector2(0f, 34f), Begin);
    }

    Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>(); img.color = color;
        return img;
    }

    TextMeshProUGUI NewText(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align;
        t.raycastTarget = false; t.richText = true;
        return t;
    }

    void MakeButton(Transform parent, string label, Color bg, Vector2 anchoredPos, System.Action onClick)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>(); img.color = bg;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(260f, 60f); rt.anchoredPosition = anchoredPos;

        var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
        var colors = btn.colors; colors.highlightedColor = new Color(0.30f, 0.26f, 0.20f, 1f);
        colors.pressedColor = new Color(0.10f, 0.09f, 0.07f, 1f); colors.fadeDuration = 0.08f; btn.colors = colors;
        btn.onClick.AddListener(() => onClick());

        var lbl = NewText("Label", go.transform, label, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        var lrt = lbl.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)");
        es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
    }
}
