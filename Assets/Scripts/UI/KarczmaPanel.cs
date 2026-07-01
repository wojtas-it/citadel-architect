using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// P3 (Survival Axis) — Karczma "Swietuj" morale-boost panel.
///
/// When the player SELECTS a placed Karczma building, this self-built panel appears with a "Swietuj"
/// button that spends karczmaChlebCost chleb + karczmaPiwoCost piwo for a one-time karczmaMoraleBoost
/// morale gain, gated by an optional cooldown (karczmaCooldownDays, measured in DayNightCycle days).
///
/// This is a near-verbatim CLONE of CitadelRepair.cs (the cleanest selection-panel template):
///   - PERSISTENT self-bootstrap ([RuntimeInitializeOnLoadMethod(AfterSceneLoad)] + DontDestroyOnLoad)
///     + SceneManager.sceneLoaded -> TryEnterGameplay (works for direct-Play AND menu->GameScene),
///   - builds its OWN Canvas + EventSystem in legacy uGUI (no TMP, no prefab, no scene wiring),
///   - subscribes BuildingSelector.OnBuildingSelected / OnSelectionCleared, gates buildingName=="Karczma",
///   - anchored BOTTOM-LEFT so it never overlaps CitadelRepair's BOTTOM-RIGHT panel.
///
/// It is NOT a BaseGameEvent (those are duration-based like Drought/Raid): the boost is an instantaneous
/// resource->morale conversion, so a direct method on the panel (mirroring CitadelRepair.SpendOne) fits.
///
/// Karczma has maxWorkers=0, so Building.Initialize attaches no WorkerSlots and BuildingPanelController
/// Hides for it — only this panel reacts to selecting a Karczma (clean separation, same trick the Citadel
/// uses for CitadelRepair). The script does NOT reference the Karczma asset at compile time (string match).
/// </summary>
public class KarczmaPanel : MonoBehaviour
{
    // === Swietuj model (PLACEHOLDERS, tune iteratively per CLAUDE.md) ===
    [Header("Swietuj cost / boost (placeholders)")]
    [SerializeField] private int karczmaChlebCost = 5;
    [SerializeField] private int karczmaPiwoCost = 3;
    [SerializeField] private float karczmaMoraleBoost = 20f;
    [Tooltip("Ile dni gry musi minac miedzy kolejnymi 'Swietuj'. 0 = brak cooldownu.")]
    [SerializeField] private int karczmaCooldownDays = 3;

    [Header("Refresh")]
    [Tooltip("Co ile sekund odswiezyc napisy/affordability gdy panel jest otwarty.")]
    [SerializeField] private float refreshInterval = 0.2f;

    const string GameplaySceneName = "GameScene";
    const string KarczmaBuildingName = "Karczma";
    const string ChlebKey = "chleb";
    const string PiwoKey = "piwo";

    static KarczmaPanel instance;

    // Selection state: only show when a Karczma is the selected building.
    private bool karczmaSelected;

    // Cooldown bookkeeping: the game-day of the last successful Swietuj (-9999 = never).
    private int lastSwietujDay = -9999;

    // Built UI.
    private GameObject panelRoot;
    private Text titleLabel;
    private Text costLabel;
    private Text haveLabel;
    private Text cooldownLabel;
    private Button swietujButton;
    private float refreshTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // PERSISTENT manager + (re)build per gameplay scene (AfterSceneLoad fires once on MainMenu).
        if (instance != null) return;
        var go = new GameObject("KarczmaPanel (auto)");
        instance = go.AddComponent<KarczmaPanel>();
        Object.DontDestroyOnLoad(go);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        TryEnterGameplay();   // builds UI now if we are already in the gameplay scene (direct launch)
    }

    private void TryEnterGameplay()
    {
        if (SceneManager.GetActiveScene().name == GameplaySceneName)
        {
            if (panelRoot == null)
            {
                EnsureEventSystem();
                BuildUI();
            }
            karczmaSelected = false;
            lastSwietujDay = -9999;   // fresh run -> cooldown reset
            Refresh();                // start hidden until a Karczma is selected
        }
        else if (panelRoot != null)
        {
            panelRoot.SetActive(false);   // hide in menus
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryEnterGameplay();
    }

    void OnEnable()
    {
        BuildingSelector.OnBuildingSelected += OnBuildingSelected;
        BuildingSelector.OnSelectionCleared += OnSelectionCleared;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void OnDisable()
    {
        BuildingSelector.OnBuildingSelected -= OnBuildingSelected;
        BuildingSelector.OnSelectionCleared -= OnSelectionCleared;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    // === Selection handling (mirrors CitadelRepair) ===

    private void OnBuildingSelected(Building b)
    {
        karczmaSelected = b != null &&
            ((b.buildingData != null && b.buildingData.buildingName == KarczmaBuildingName) ||
             b.buildingName == KarczmaBuildingName);
        Refresh();
    }

    private void OnSelectionCleared()
    {
        karczmaSelected = false;
        Refresh();
    }

    void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < refreshInterval) return;
        refreshTimer = 0f;
        Refresh();
    }

    // === Visibility + text refresh ===

    private void Refresh()
    {
        if (panelRoot == null) return;

        bool visible = karczmaSelected;
        if (panelRoot.activeSelf != visible)
            panelRoot.SetActive(visible);
        if (!visible) return;

        var rm = ResourceManager.Instance;
        int haveChleb = rm != null ? rm.GetResourceAmount(ChlebKey) : 0;
        int havePiwo = rm != null ? rm.GetResourceAmount(PiwoKey) : 0;

        var pm = PopulationManager.Instance;
        float morale = pm != null ? pm.morale : 0f;

        bool affordable = haveChleb >= karczmaChlebCost && havePiwo >= karczmaPiwoCost;
        bool moraleRoom = morale < 100f;
        bool offCooldown = !OnCooldown(out int daysLeft);

        if (titleLabel != null) titleLabel.text = "Karczma";
        if (costLabel != null) costLabel.text = $"Koszt: {karczmaChlebCost} chleba + {karczmaPiwoCost} piwa";
        if (haveLabel != null) haveLabel.text = $"Masz: {haveChleb} chleba / {havePiwo} piwa";
        if (cooldownLabel != null)
        {
            if (!offCooldown)
                cooldownLabel.text = $"Odnowienie za: {daysLeft} dni";
            else if (!moraleRoom)
                cooldownLabel.text = "Morale już maksymalne";
            else if (!affordable)
                cooldownLabel.text = "Brak zasobów";
            else
                cooldownLabel.text = $"Gotowe (+{karczmaMoraleBoost:F0} morale)";
        }

        if (swietujButton != null)
            swietujButton.interactable = affordable && moraleRoom && offCooldown;
    }

    // === Cooldown ===

    /// <summary>True if a cooldown is active; outputs whole days remaining (>=1 while blocked).</summary>
    private bool OnCooldown(out int daysLeft)
    {
        daysLeft = 0;
        if (karczmaCooldownDays <= 0) return false;

        int today = CurrentDay();
        int elapsed = today - lastSwietujDay;
        if (elapsed >= karczmaCooldownDays) return false;

        daysLeft = Mathf.Max(1, karczmaCooldownDays - elapsed);
        return true;
    }

    private static int CurrentDay()
    {
        return DayNightCycle.Instance != null ? DayNightCycle.Instance.DayNumber : 0;
    }

    // === Swietuj action (button click) ===

    private void OnSwietuj()
    {
        var rm = ResourceManager.Instance;
        var pm = PopulationManager.Instance;
        if (rm == null || pm == null) return;

        if (pm.morale >= 100f)
        {
            Debug.Log("Karczma: morale już maksymalne.");
            return;
        }
        if (OnCooldown(out int daysLeft))
        {
            Debug.Log($"Karczma: Świętuj na cooldownie ({daysLeft} dni).");
            return;
        }
        // Re-check affordability atomically right before spending.
        if (rm.GetResourceAmount(ChlebKey) < karczmaChlebCost || rm.GetResourceAmount(PiwoKey) < karczmaPiwoCost)
        {
            Debug.Log("Karczma: brak zasobów na Świętuj.");
            return;
        }

        if (!rm.RemoveResource(ChlebKey, karczmaChlebCost)) return;
        if (!rm.RemoveResource(PiwoKey, karczmaPiwoCost))
        {
            // Unwind the chleb spend if piwo somehow failed (keeps the cost atomic).
            rm.AddResource(ChlebKey, karczmaChlebCost);
            return;
        }

        pm.ChangeMorale(karczmaMoraleBoost);
        lastSwietujDay = CurrentDay();
        Debug.Log($"Karczma: Świętuj! -{karczmaChlebCost} chleba, -{karczmaPiwoCost} piwa, +{karczmaMoraleBoost:F0} morale.");
        Refresh();
    }

    // === Self-built UI (legacy uGUI, no prefab / no TMP) — BOTTOM-LEFT corner ===

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (KarczmaPanel)");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        Object.DontDestroyOnLoad(es);
    }

    private void BuildUI()
    {
        // --- own Canvas (overlay) ---
        var canvasGo = new GameObject("KarczmaPanel Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600; // above HUD, below end-screens (matches CitadelRepair)
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        // --- panel pinned to BOTTOM-LEFT corner (CitadelRepair owns BOTTOM-RIGHT) ---
        panelRoot = new GameObject("Panel");
        panelRoot.transform.SetParent(canvasGo.transform, false);
        var panelImg = panelRoot.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.06f, 0.06f, 0.92f);   // dark red-brown (tavern)
        var panelRt = panelRoot.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 0f);
        panelRt.anchorMax = new Vector2(0f, 0f);
        panelRt.pivot = new Vector2(0f, 0f);
        panelRt.anchoredPosition = new Vector2(16f, 16f);
        panelRt.sizeDelta = new Vector2(340f, 200f);

        titleLabel = MakeLabel("Title", panelRoot.transform, "Karczma", 20, TextAnchor.UpperLeft,
            new Vector2(0f, -6f), new Vector2(-16f, 26f), FontStyleBold: true);
        costLabel = MakeLabel("Cost", panelRoot.transform, "Koszt: - chleba + - piwa", 16, TextAnchor.UpperLeft,
            new Vector2(0f, -34f), new Vector2(-16f, 24f));
        haveLabel = MakeLabel("Have", panelRoot.transform, "Masz: - chleba / - piwa", 16, TextAnchor.UpperLeft,
            new Vector2(0f, -58f), new Vector2(-16f, 24f));
        cooldownLabel = MakeLabel("Cooldown", panelRoot.transform, "-", 15, TextAnchor.UpperLeft,
            new Vector2(0f, -82f), new Vector2(-16f, 24f));

        swietujButton = MakeWideButton("Swietuj", panelRoot.transform, "Świętuj",
            new Vector2(0f, 10f), OnSwietuj);

        panelRoot.SetActive(false);
    }

    private Text MakeLabel(string name, Transform parent, string text, int fontSize, TextAnchor anchor,
        Vector2 anchoredPos, Vector2 sizeDelta, bool FontStyleBold = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = DefaultFont();
        t.fontSize = fontSize;
        t.fontStyle = FontStyleBold ? FontStyle.Bold : FontStyle.Normal;
        t.color = Color.white;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = text;

        var rt = t.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(10f + anchoredPos.x, anchoredPos.y);
        rt.sizeDelta = sizeDelta;
        return t;
    }

    private Button MakeWideButton(string name, Transform parent, string text, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.50f, 0.30f, 0.18f, 1f);   // amber/brown action button
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(-20f, 36f);

        MakeButtonChildLabel(go.transform, text);
        return btn;
    }

    private Text MakeButtonChildLabel(Transform parent, string text)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = DefaultFont();
        t.fontSize = 18;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = text;
        var rt = t.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return t;
    }

    private static Font DefaultFont()
    {
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { /* older Unity: name differs */ }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            catch { /* leave null */ }
        }
        return f;
    }
}
