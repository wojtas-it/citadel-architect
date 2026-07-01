using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Pasek budowania w stylu Twierdzy: na dole ekranu miniatury budynkow (sprite z BuildingData).
/// Najechanie na miniature -> tooltip z nazwa + kosztem; klik -> wejscie w tryb stawiania
/// (BuildingSystem.SetBuildingType), dalej dziala istniejacy ghost-placement.
///
/// Self-bootstrap PERSISTENT (jak GameSpeedController/ActiveEventHUD): wlasny Canvas (sortingOrder 30000),
/// budowany raz gdy w scenie jest BuildingSystem. Widoczny dopiero gdy gra trwa (Cytadela postawiona).
/// Zero edycji sceny.
/// </summary>
public class BuildBarHUD : MonoBehaviour
{
    public static BuildBarHUD Instance { get; private set; }

    private GameObject canvasRoot;
    private GameObject barPanel;
    private RectTransform tooltipRt;
    private TextMeshProUGUI tooltipText;
    private BuildingSystem buildingSystem;
    private bool built;

    private static readonly Color BarColor   = new Color(0.10f, 0.08f, 0.05f, 0.85f);
    private static readonly Color ThumbColor  = new Color(0.30f, 0.22f, 0.14f, 1f);
    private static readonly Color TooltipBg   = new Color(0.08f, 0.06f, 0.04f, 0.95f);
    private static readonly Color Parchment   = new Color(0.93f, 0.87f, 0.70f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("BuildBarHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<BuildBarHUD>();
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
        canvasRoot = null; barPanel = null; tooltipRt = null; tooltipText = null;
        buildingSystem = null; built = false;
    }

    void Update()
    {
        // Tylko w scenie rozgrywki.
        if (DayNightCycle.Instance == null) { if (built) Teardown(); return; }

        if (!built)
        {
            buildingSystem = Object.FindFirstObjectByType<BuildingSystem>();
            if (buildingSystem == null) return;       // jeszcze nie ma -> sprobuj w nastepnej klatce
            Build();
        }

        // Widoczny dopiero gdy gra trwa (Cytadela postawiona).
        bool show = GameManager.Instance != null &&
                    GameManager.Instance.currentState == GameManager.GameState.Playing;
        if (barPanel != null && barPanel.activeSelf != show)
            barPanel.SetActive(show);
    }

    void Build()
    {
        EnsureEventSystem();

        canvasRoot = new GameObject("BuildBarCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;   // nad HUD (0), pod ekranami konca (32000)
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot.AddComponent<GraphicRaycaster>();

        var buildings = CollectBuildings();

        const float thumb = 92f, gap = 10f, pad = 14f;
        float width = pad * 2 + buildings.Count * thumb + (buildings.Count - 1) * gap;

        barPanel = new GameObject("BuildBar", typeof(RectTransform));
        barPanel.transform.SetParent(canvasRoot.transform, false);
        var brt = barPanel.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0f, 14f);
        brt.sizeDelta = new Vector2(Mathf.Max(width, 200f), thumb + pad * 2);
        barPanel.AddComponent<Image>().color = BarColor;

        // Miniatury.
        for (int i = 0; i < buildings.Count; i++)
        {
            float x = pad + i * (thumb + gap) - brt.sizeDelta.x * 0.5f + thumb * 0.5f;
            BuildThumb(brt, buildings[i], new Vector2(x, 0f), thumb);
        }

        BuildTooltip();
        barPanel.SetActive(false);
        built = true;
        Debug.Log($"BuildBarHUD: zbudowano pasek ({buildings.Count} budynków).");
    }

    /// <summary>Budynki z BuildingSystem.AvailableBuildings, ktore maja sprite (bez Cytadeli — ta jest pierwsza).</summary>
    List<BuildingData> CollectBuildings()
    {
        var list = new List<BuildingData>();
        var src = buildingSystem != null ? buildingSystem.AvailableBuildings : null;
        if (src != null)
            foreach (var d in src)
                if (d != null && d.sprite != null && d.buildingName != "Cytadela")
                    list.Add(d);
        return list;
    }

    void BuildThumb(Transform parent, BuildingData data, Vector2 pos, float size)
    {
        var go = new GameObject("Thumb_" + data.buildingName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);

        var frame = go.AddComponent<Image>();
        frame.color = ThumbColor;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = frame;
        string name = data.buildingName;
        btn.onClick.AddListener(() => OnThumbClicked(name));

        // Ikona budynku (sprite) wewnatrz ramki.
        var iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.transform.SetParent(go.transform, false);
        var irt = iconGo.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 0f); irt.anchorMax = new Vector2(1f, 1f);
        irt.offsetMin = new Vector2(8f, 8f); irt.offsetMax = new Vector2(-8f, -8f);
        var icon = iconGo.AddComponent<Image>();
        icon.sprite = data.sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        // Hover -> tooltip.
        var hover = go.AddComponent<BuildThumbHover>();
        hover.Init(this, data, rt);
    }

    void BuildTooltip()
    {
        var go = new GameObject("Tooltip", typeof(RectTransform));
        go.transform.SetParent(canvasRoot.transform, false);
        tooltipRt = go.GetComponent<RectTransform>();
        tooltipRt.pivot = new Vector2(0.5f, 0f);
        tooltipRt.sizeDelta = new Vector2(280f, 84f);
        var bg = go.AddComponent<Image>();
        bg.color = TooltipBg;
        bg.raycastTarget = false;

        var txtGo = new GameObject("Text", typeof(RectTransform));
        txtGo.transform.SetParent(go.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 8f); trt.offsetMax = new Vector2(-12f, -8f);
        tooltipText = txtGo.AddComponent<TextMeshProUGUI>();
        tooltipText.fontSize = 24f;
        tooltipText.color = Parchment;
        tooltipText.alignment = TextAlignmentOptions.Center;
        tooltipText.raycastTarget = false;

        go.SetActive(false);
    }

    // === API dla BuildThumbHover ===

    public void ShowTooltip(BuildingData data, RectTransform thumb)
    {
        if (tooltipRt == null || data == null) return;
        tooltipText.text = data.buildingName + "\n<size=18>" + CostLine(data) + "</size>";

        // Nad miniatura (top-center miniatury w przestrzeni ekranu overlay).
        Vector3 topCenter = thumb.TransformPoint(new Vector3(0f, thumb.rect.height * 0.5f, 0f));
        tooltipRt.position = topCenter + new Vector3(0f, 10f, 0f);
        tooltipRt.gameObject.SetActive(true);
    }

    public void HideTooltip()
    {
        if (tooltipRt != null) tooltipRt.gameObject.SetActive(false);
    }

    static string CostLine(BuildingData d)
    {
        var parts = new List<string>();
        if (d.woodCost > 0) parts.Add(d.woodCost + " drewna");
        if (d.stoneCost > 0) parts.Add(d.stoneCost + " kamienia");
        return parts.Count > 0 ? "Koszt: " + string.Join(", ", parts) : "Koszt: darmowy";
    }

    void OnThumbClicked(string buildingName)
    {
        if (buildingSystem != null) buildingSystem.SetBuildingType(buildingName);
        HideTooltip();
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}

/// <summary>Hover na miniaturze budynku -> pokaz/schowaj tooltip paska (IPointerEnter/Exit).</summary>
public class BuildThumbHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private BuildBarHUD bar;
    private BuildingData data;
    private RectTransform rect;

    public void Init(BuildBarHUD owner, BuildingData d, RectTransform r) { bar = owner; data = d; rect = r; }

    public void OnPointerEnter(PointerEventData e) { if (bar != null) bar.ShowTooltip(data, rect); }
    public void OnPointerExit(PointerEventData e)  { if (bar != null) bar.HideTooltip(); }
}
