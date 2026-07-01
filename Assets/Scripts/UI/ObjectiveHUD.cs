using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// P4a — STALY panel aktywnych celow (lewa krawedz, w pionie wysrodkowany). Self-bootstrap PERSISTENT z
/// wlasnym Canvasem (sortingOrder 31000). Czyta ObjectiveManager.Active i pokazuje opis + postep + dni do
/// deadline. Panel chowa sie gdy brak celow / poza gameplayem (DayNightCycle == null). Wysokosc tla
/// dopasowuje sie do liczby celow. Plik UTF-8 (polskie znaki OK).
/// </summary>
public class ObjectiveHUD : MonoBehaviour
{
    public static ObjectiveHUD Instance { get; private set; }

    const int SortingOrder = 31000;
    const float PanelWidth = 380f;
    const float Pad = 12f;

    RectTransform panel;
    TextMeshProUGUI text;
    float timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("ObjectiveHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ObjectiveHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        gameObject.AddComponent<GraphicRaycaster>();

        var panelGO = new GameObject("ObjectivePanel", typeof(RectTransform), typeof(Image));
        panel = (RectTransform)panelGO.transform;
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);   // lewa krawedz, srodek w pionie
        panel.pivot = new Vector2(0f, 0.5f);
        panel.anchoredPosition = new Vector2(16f, 0f);
        panel.sizeDelta = new Vector2(PanelWidth, 120f);
        panelGO.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

        var textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var trect = (RectTransform)textGO.transform;
        trect.SetParent(panel, false);
        trect.anchorMin = new Vector2(0f, 0f);
        trect.anchorMax = new Vector2(1f, 1f);
        trect.offsetMin = new Vector2(Pad, Pad);
        trect.offsetMax = new Vector2(-Pad, -Pad);
        text = textGO.GetComponent<TextMeshProUGUI>();
        text.fontSize = 20f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.richText = true;

        panel.gameObject.SetActive(false);
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < 0.25f) return;
        timer = 0f;
        Rebuild();
    }

    void Rebuild()
    {
        var om = ObjectiveManager.Instance;
        if (om == null || om.Active.Count == 0 || DayNightCycle.Instance == null)
        {
            if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
            return;
        }

        int day = DayNightCycle.Instance.DayNumber;
        var sb = new StringBuilder();
        sb.AppendLine("<b>CELE</b>");
        foreach (var o in om.Active)
        {
            int cur = Mathf.Min(o.CurrentValue(), o.targetAmount);
            int left = Mathf.Max(0, o.deadlineDay - day);
            sb.AppendLine($"• {o.description}");
            sb.AppendLine($"   {cur}/{o.targetAmount}  •  dni: {left}");
        }
        text.text = sb.ToString().TrimEnd();

        float h = text.GetPreferredValues(text.text, PanelWidth - 2f * Pad, 0f).y + 2f * Pad;
        panel.sizeDelta = new Vector2(PanelWidth, h);

        if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
    }
}
