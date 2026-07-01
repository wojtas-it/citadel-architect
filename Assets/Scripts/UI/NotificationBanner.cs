using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// P4 — wspolny toast/baner powiadomien (cele + zdarzenia losowe). Self-bootstrap PERSISTENT z wlasnym
/// Canvasem (sortingOrder 31500: nad przyciskami predkosci 31000, pod ekranami konca 32000).
///
/// Statyczne API: NotificationBanner.Show(tekst[, kolor]) — kolejkuje krotki baner u gory-srodka, ktory
/// sam znika po kilku sekundach (czas liczony UNSCALED, by x2/x4/pauza nie psuly czasu wyswietlania).
/// Inert w menu (nikt nie wola Show). Kolory: Good (pozytywne), Bad (negatywne), Info (cele/neutralne).
///
/// BOOTSTRAP: PERSISTENT (DontDestroyOnLoad) + RuntimeInitializeOnLoadMethod(AfterSceneLoad). Sam Canvas
/// zyje przez wszystkie sceny; banery pojawiaja sie tylko gdy cos je wywola (gameplay).
/// </summary>
public class NotificationBanner : MonoBehaviour
{
    public static NotificationBanner Instance { get; private set; }

    public static readonly Color Good = new Color(0.40f, 0.80f, 0.42f);
    public static readonly Color Bad  = new Color(0.92f, 0.34f, 0.26f);
    public static readonly Color Info = new Color(0.95f, 0.80f, 0.32f);

    const int SortingOrder = 31500;
    const float VisibleSeconds = 4.5f;
    const float FadeSeconds = 0.6f;
    const float TopY = -150f;     // ponizej HUD sezonu/piwa (SurvivalHUD: -34/-66) i DayProgress (-2)
    const float RowHeight = 54f;
    const float Width = 760f;
    const float Height = 46f;

    readonly List<Toast> toasts = new List<Toast>();

    class Toast
    {
        public RectTransform rect;
        public CanvasGroup group;
        public float age;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("NotificationBanner");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<NotificationBanner>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildCanvas();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        gameObject.AddComponent<GraphicRaycaster>();
    }

    /// <summary>Pokaz baner (domyslny kolor Info). Bezpieczne z dowolnego miejsca (lazy bootstrap).</summary>
    public static void Show(string message) => Show(message, Info);

    public static void Show(string message, Color color)
    {
        if (Instance == null) Bootstrap();
        if (Instance != null) Instance.Spawn(message, color);
    }

    void Spawn(string message, Color color)
    {
        var panelGO = new GameObject("Toast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var rect = (RectTransform)panelGO.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(Width, Height);

        panelGO.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.74f);

        var group = panelGO.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        // kolorowy pasek z lewej (typ powiadomienia)
        var stripe = new GameObject("Stripe", typeof(RectTransform), typeof(Image));
        var srect = (RectTransform)stripe.transform;
        srect.SetParent(rect, false);
        srect.anchorMin = new Vector2(0f, 0f);
        srect.anchorMax = new Vector2(0f, 1f);
        srect.pivot = new Vector2(0f, 0.5f);
        srect.sizeDelta = new Vector2(8f, 0f);
        srect.anchoredPosition = Vector2.zero;
        stripe.GetComponent<Image>().color = color;

        // tekst
        var textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var trect = (RectTransform)textGO.transform;
        trect.SetParent(rect, false);
        trect.anchorMin = new Vector2(0f, 0f);
        trect.anchorMax = new Vector2(1f, 1f);
        trect.offsetMin = new Vector2(22f, 0f);
        trect.offsetMax = new Vector2(-14f, 0f);
        var tmp = textGO.GetComponent<TextMeshProUGUI>();
        tmp.text = message;
        tmp.fontSize = 24f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Left;

        toasts.Insert(0, new Toast { rect = rect, group = group, age = 0f });   // najnowszy na gorze
        Reflow();
    }

    void Update()
    {
        if (toasts.Count == 0) return;

        float dt = Time.unscaledDeltaTime;
        bool removed = false;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            var t = toasts[i];
            t.age += dt;

            if (t.age < FadeSeconds)
                t.group.alpha = Mathf.Clamp01(t.age / FadeSeconds);
            else if (t.age > VisibleSeconds - FadeSeconds)
                t.group.alpha = Mathf.Clamp01((VisibleSeconds - t.age) / FadeSeconds);
            else
                t.group.alpha = 1f;

            if (t.age >= VisibleSeconds)
            {
                Destroy(t.rect.gameObject);
                toasts.RemoveAt(i);
                removed = true;
            }
        }
        if (removed) Reflow();
    }

    void Reflow()
    {
        for (int i = 0; i < toasts.Count; i++)
            toasts[i].rect.anchoredPosition = new Vector2(0f, TopY - i * RowHeight);
    }
}
