using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Panel TIMEROW LECZENIA. Po kliknieciu w SZPITAL pokazuje rannych leczonych w szpitalu, po kliknieciu w
/// DOM pokazuje rannych leczonych w domu (i bezdomnych) — przy kazdym ile jeszcze do wyleczenia (czas + %).
/// Pacjenci sa abstrakcyjni (HealingManager nie wiaze ich z konkretnym budynkiem), wiec panel pokazuje
/// kategorie: Szpital -> leczeni w szpitalu, Dom -> leczeni w domu/bezdomni.
///
/// Self-bootstrap PERSISTENT + wlasny Canvas (sortingOrder 31000, prawa krawedz). Podpina sie do
/// BuildingSelector.OnBuildingSelected/OnSelectionCleared (obok panelu Filipa — inna pozycja). Plik UTF-8.
/// </summary>
public class HealingInfoPanel : MonoBehaviour
{
    public static HealingInfoPanel Instance { get; private set; }

    enum Mode { None, Hospital, Home }
    Mode mode = Mode.None;

    RectTransform panel;
    TextMeshProUGUI text;
    float timer;

    const float PanelWidth = 340f;
    const float Pad = 12f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("HealingInfoPanel");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<HealingInfoPanel>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
    }

    void OnEnable()
    {
        BuildingSelector.OnBuildingSelected += OnBuildingSelected;
        BuildingSelector.OnSelectionCleared += Hide;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        BuildingSelector.OnBuildingSelected -= OnBuildingSelected;
        BuildingSelector.OnSelectionCleared -= Hide;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene s, LoadSceneMode m) => Hide();

    void OnBuildingSelected(Building b)
    {
        if (b == null) { Hide(); return; }

        if (b.GetComponent<HospitalBuilding>() != null)
            mode = Mode.Hospital;
        else if (IsHouse(b))
            mode = Mode.Home;
        else { Hide(); return; }

        Rebuild();
    }

    static bool IsHouse(Building b)
    {
        string n = (b.buildingData != null && !string.IsNullOrEmpty(b.buildingData.buildingName))
            ? b.buildingData.buildingName : b.buildingName;
        return string.Equals(n, "Dom", System.StringComparison.OrdinalIgnoreCase);
    }

    void Hide()
    {
        mode = Mode.None;
        if (panel != null && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
    }

    void Update()
    {
        if (mode == Mode.None) return;
        timer += Time.unscaledDeltaTime;
        if (timer < 0.25f) return;
        timer = 0f;
        Rebuild();
    }

    void Rebuild()
    {
        if (panel == null) return;
        var hm = HealingManager.Instance;
        if (hm == null || mode == Mode.None) { Hide(); return; }

        var infos = hm.GetPatientInfos();
        var sb = new StringBuilder();

        if (mode == Mode.Hospital)
        {
            sb.AppendLine("<b>SZPITAL — leczeni</b>");
            int n = 0;
            foreach (var p in infos)
            {
                if (p.location != HealingManager.HealLocation.Hospital) continue;
                sb.AppendLine($"• {Mathf.RoundToInt(p.progress01 * 100f)}%  •  ~{FormatTime(p.remainingSeconds)}");
                n++;
            }
            if (n == 0) sb.AppendLine("Brak leczonych w szpitalu.");
        }
        else // Home
        {
            sb.AppendLine("<b>DOM — leczeni</b>");
            int n = 0;
            foreach (var p in infos)
            {
                if (p.location == HealingManager.HealLocation.Hospital) continue;
                string tag = p.location == HealingManager.HealLocation.Homeless ? "  (bezdomny 2x wolniej)" : "";
                sb.AppendLine($"• {Mathf.RoundToInt(p.progress01 * 100f)}%  •  ~{FormatTime(p.remainingSeconds)}{tag}");
                n++;
            }
            if (n == 0) sb.AppendLine("Brak leczonych w domu.");
        }

        text.text = sb.ToString().TrimEnd();
        float h = text.GetPreferredValues(text.text, PanelWidth - 2f * Pad, 0f).y + 2f * Pad;
        panel.sizeDelta = new Vector2(PanelWidth, h);
        if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
    }

    static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (s < 60) return $"{s}s";
        return $"{s / 60}m {s % 60}s";
    }

    void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        gameObject.AddComponent<GraphicRaycaster>();

        var panelGO = new GameObject("HealingPanel", typeof(RectTransform), typeof(Image));
        panel = (RectTransform)panelGO.transform;
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 0.5f);   // prawa krawedz, srodek w pionie
        panel.pivot = new Vector2(1f, 0.5f);
        panel.anchoredPosition = new Vector2(-16f, 0f);
        panel.sizeDelta = new Vector2(PanelWidth, 120f);
        panelGO.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);

        var textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var trect = (RectTransform)textGO.transform;
        trect.SetParent(panel, false);
        trect.anchorMin = new Vector2(0f, 0f);
        trect.anchorMax = new Vector2(1f, 1f);
        trect.offsetMin = new Vector2(Pad, Pad);
        trect.offsetMax = new Vector2(-Pad, -Pad);
        text = textGO.GetComponent<TextMeshProUGUI>();
        text.fontSize = 19f;
        text.color = new Color(0.85f, 0.95f, 0.85f, 1f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.richText = true;

        panel.gameObject.SetActive(false);
    }
}
