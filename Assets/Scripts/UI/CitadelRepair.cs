using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Phase P7 (Odbudowa Cytadeli) -- pay resources (drewno + kamien) to repair the Citadel's HP.
///
/// B4 REWORK: the repair panel now behaves like other building panels -- it appears only when the
/// player CLICKS / SELECTS the Citadel, and is hidden otherwise. It hooks the SAME selection events
/// as BuildingPanelController (BuildingSelector.OnBuildingSelected / OnSelectionCleared); when the
/// selected Building is the Citadel (buildingName == "Cytadela") the panel opens, on any other
/// selection or on cleared selection it closes. (BuildingPanelController ignores the Citadel because
/// it has no WorkerSlots, so the two panels never collide.)
///
/// PANEL CONTENT (per-click incremental repair):
///   "Cytadela HP: {cur}/{max}"
///   "Brakuje: {missing} HP"
///   "Drewno (masz {D}) [+]"  -> spends 1 drewno, heals hpPerWood  HP
///   "Kamien (masz {K}) [+]"  -> spends 1 kamien, heals hpPerStone HP
///   "Napraw max" convenience -> repeatedly spends wood+stone until HP full or resources run out
/// Rows refresh live (current resources, current/missing HP, button interactability).
///
/// RAID HARD-BLOCK (double guard): during an active raid the panel is HIDDEN and every repair action
/// is rejected even if somehow clicked. Raid state is read from GameEventSystem.IsActive&lt;RaidEvent&gt;().
///
/// SELF-BOOTSTRAPPING (UI-03 discipline): creates its OWN Canvas + EventSystem in code (legacy uGUI).
/// NO scene wiring, NO prefab, NO TMP dependency; does NOT edit HUDController.cs (Windows-1250) or any
/// .unity scene. Guarded to the gameplay scene ("GameScene").
///
/// CITADEL LOOKUP: mirrors RaidEvent.FindCitadel / GameOverOverlay -- a <see cref="Building"/> whose
/// buildingData.buildingName == "Cytadela" (or legacy Building.buildingName), reading its
/// <see cref="Health"/> component. Cached; re-found if the cache goes null.
/// </summary>
public class CitadelRepair : MonoBehaviour
{
    // === Repair model. 1 resource unit -> this many HP (tunable in inspector). ===
    [Header("Repair model (HP restored per 1 resource unit)")]
    [SerializeField] private int hpPerWood = 1;
    [SerializeField] private int hpPerStone = 1;

    [Header("Refresh")]
    [Tooltip("How often (seconds) to re-evaluate HP / resources / raid-state while the panel is open.")]
    [SerializeField] private float refreshInterval = 0.2f;

    const string GameplaySceneName = "GameScene";
    const string CitadelBuildingName = "Cytadela";
    const string WoodKey = "drewno";
    const string StoneKey = "kamien";

    static CitadelRepair instance;

    // Cached Citadel HP source (re-found if null).
    private Health citadelHealth;

    // Selection state: only show when the Citadel is the selected building.
    private bool citadelSelected;

    // Built UI.
    private GameObject panelRoot;
    private RectTransform panelRt;
    private Canvas repairCanvas;
    private Text titleLabel;
    private Text hpLabel;
    private Text missingLabel;
    private Text woodLabel;
    private Text stoneLabel;
    private Button woodPlusButton;
    private Button stonePlusButton;
    private Button repairMaxButton;
    private float refreshTimer;

    /// <summary>
    /// Spawn the single self-bootstrapping instance after the scene loads, but ONLY in the gameplay scene.
    /// AfterSceneLoad so GridManager/Buildings already exist when we first look for the Citadel.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // ROOT-CAUSE FIX: AfterSceneLoad fires ONCE on the first scene (MainMenu); a scene-name guard here
        // bailed so the panel never existed when GameScene was reached via the menu. Arm a PERSISTENT
        // manager and (re)build the panel whenever a gameplay scene loads (see TryEnterGameplay).
        if (instance != null) return;
        var go = new GameObject("CitadelRepair (auto)");
        instance = go.AddComponent<CitadelRepair>();
        Object.DontDestroyOnLoad(go);
    }

    void Awake()
    {
        // Enforce single instance (also covers the rare case of being added by hand to a scene object).
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        TryEnterGameplay();   // builds UI now if we are already in the gameplay scene (direct launch)
    }

    // (Re)build the panel when a gameplay scene becomes active; hide it in menus. Called from Awake and
    // from SceneManager.sceneLoaded so the menu->GameScene flow works (AfterSceneLoad fires only once).
    private void TryEnterGameplay()
    {
        if (SceneManager.GetActiveScene().name == GameplaySceneName)
        {
            if (panelRoot == null)
            {
                EnsureEventSystem();
                BuildUI();
            }
            citadelHealth = null;     // re-find the Citadel in the fresh scene
            citadelSelected = false;
            Refresh();                // start hidden until the Citadel is selected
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

    // === Selection handling (mirrors BuildingPanelController) ===

    private void OnBuildingSelected(Building b)
    {
        bool isCitadel = b != null &&
            ((b.buildingData != null && b.buildingData.buildingName == CitadelBuildingName) ||
             b.buildingName == CitadelBuildingName);

        citadelSelected = isCitadel;
        if (isCitadel)
        {
            // Cache this Citadel's Health directly so we repair exactly the clicked one.
            Health h = b.GetComponent<Health>();
            if (h != null) citadelHealth = h;
        }
        Refresh();
    }

    private void OnSelectionCleared()
    {
        citadelSelected = false;
        Refresh();
    }

    void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < refreshInterval) return;
        refreshTimer = 0f;
        Refresh();
    }

    // === Citadel lookup (mirrors RaidEvent.FindCitadel) ===

    private Health GetCitadelHealth()
    {
        if (citadelHealth != null) return citadelHealth;

        Building[] buildings = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings)
        {
            if (b == null) continue;
            bool isCitadel =
                (b.buildingData != null && b.buildingData.buildingName == CitadelBuildingName) ||
                b.buildingName == CitadelBuildingName;
            if (!isCitadel) continue;

            citadelHealth = b.GetComponent<Health>();
            return citadelHealth;
        }
        return null;
    }

    private static bool RaidActive()
    {
        return GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();
    }

    // === Visibility + text refresh ===

    private void Refresh()
    {
        if (panelRoot == null) return;

        Health hp = GetCitadelHealth();
        bool raid = RaidActive();

        // Show ONLY when the Citadel is selected AND it exists AND no raid is active.
        bool visible = citadelSelected && hp != null && !raid;

        if (panelRoot.activeSelf != visible)
            panelRoot.SetActive(visible);

        if (!visible) return;

        // Pozycjonuj panel OBOK Cytadeli (po prawej), z trzymaniem w obrebie ekranu.
        PositionNextToCitadel(hp.transform);

        int missingHp = Mathf.Max(0, hp.MaxHP - hp.CurrentHP);
        var rm = ResourceManager.Instance;
        int haveWood = rm != null ? rm.GetResourceAmount(WoodKey) : 0;
        int haveStone = rm != null ? rm.GetResourceAmount(StoneKey) : 0;

        if (titleLabel != null) titleLabel.text = "Cytadela";
        if (hpLabel != null) hpLabel.text = $"Cytadela HP: {hp.CurrentHP}/{hp.MaxHP}";
        if (missingLabel != null) missingLabel.text = $"Brakuje: {missingHp} HP";
        if (woodLabel != null) woodLabel.text = $"Drewno (masz {haveWood})";
        if (stoneLabel != null) stoneLabel.text = $"Kamień (masz {haveStone})";

        bool canRepair = missingHp > 0 && !raid;
        if (woodPlusButton != null) woodPlusButton.interactable = canRepair && haveWood >= 1;
        if (stonePlusButton != null) stonePlusButton.interactable = canRepair && haveStone >= 1;
        if (repairMaxButton != null) repairMaxButton.interactable = canRepair && (haveWood >= 1 || haveStone >= 1);
    }

    /// <summary>Ustaw panel po PRAWEJ stronie Cytadeli (swiat->ekran), clamp do ekranu, by nie uciekal.</summary>
    private void PositionNextToCitadel(Transform citadel)
    {
        if (panelRt == null || citadel == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        float sf = repairCanvas != null ? repairCanvas.scaleFactor : 1f;
        float pw = panelRt.sizeDelta.x * sf;
        float ph = panelRt.sizeDelta.y * sf;

        Vector3 sp = cam.WorldToScreenPoint(citadel.position);
        if (sp.z < 0f) return;   // Cytadela za kamera

        float x = sp.x + 60f * sf;                 // po prawej od Cytadeli
        float y = sp.y;
        x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - pw));
        y = Mathf.Clamp(y, ph * 0.5f, Mathf.Max(ph * 0.5f, Screen.height - ph * 0.5f));
        panelRt.position = new Vector3(x, y, 0f);
    }

    // === Repair actions (button clicks) ===

    /// <summary>Spend 1 wood -> heal hpPerWood HP. Blocked during a raid / when full / when short.</summary>
    private void OnAddWood()
    {
        if (!CanRepairNow()) return;
        SpendOne(WoodKey, hpPerWood);
    }

    /// <summary>Spend 1 stone -> heal hpPerStone HP. Blocked during a raid / when full / when short.</summary>
    private void OnAddStone()
    {
        if (!CanRepairNow()) return;
        SpendOne(StoneKey, hpPerStone);
    }

    /// <summary>
    /// Convenience: keep spending wood then stone (1 unit at a time) until the Citadel is full or both
    /// resources are exhausted. Each unit obeys the same per-unit rule (1 resource -> hpPerX HP).
    /// </summary>
    private void OnRepairMax()
    {
        if (!CanRepairNow()) return;

        // Safety cap on iterations (max HP is small; this just prevents any pathological loop).
        int guard = 100000;
        bool any = false;
        while (guard-- > 0 && CanRepairNow())
        {
            bool spent = TrySpendOne(WoodKey, hpPerWood) || TrySpendOne(StoneKey, hpPerStone);
            if (!spent) break;
            any = true;
        }
        if (any) Debug.Log("Naprawiono Cytadelę (max).");
        Refresh();
    }

    /// <summary>Both guards: HP not full AND not during a raid.</summary>
    private bool CanRepairNow()
    {
        if (RaidActive())
        {
            Debug.Log("Nie można naprawiać Cytadeli podczas najazdu.");
            return false;
        }
        Health hp = GetCitadelHealth();
        if (hp == null) return false;
        if (hp.CurrentHP >= hp.MaxHP)
        {
            Debug.Log("Cytadela ma już pełne HP.");
            return false;
        }
        return true;
    }

    private void SpendOne(string resourceKey, int hpPerUnit)
    {
        if (TrySpendOne(resourceKey, hpPerUnit))
            Debug.Log($"Naprawa Cytadeli: -1 {resourceKey}, +{hpPerUnit} HP.");
        Refresh();
    }

    /// <summary>Atomic single-unit repair: remove 1 of resourceKey then heal. Returns false if it could
    /// not happen (raid / full HP / no resources). Used by both the [+] buttons and "Napraw max".</summary>
    private bool TrySpendOne(string resourceKey, int hpPerUnit)
    {
        if (RaidActive()) return false;

        Health hp = GetCitadelHealth();
        if (hp == null || hp.CurrentHP >= hp.MaxHP) return false;

        var rm = ResourceManager.Instance;
        if (rm == null) return false;

        if (rm.GetResourceAmount(resourceKey) < 1) return false;
        if (!rm.RemoveResource(resourceKey, 1)) return false;

        hp.Heal(Mathf.Max(1, hpPerUnit));
        return true;
    }

    // === Self-built UI (legacy uGUI, no prefab / no TMP) ===

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (CitadelRepair)");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        Object.DontDestroyOnLoad(es);
    }

    private void BuildUI()
    {
        // --- own Canvas (overlay) ---
        var canvasGo = new GameObject("CitadelRepair Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600; // above HUD, below end-screens
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        // --- panel pozycjonowany OBOK Cytadeli (swiat->ekran w Refresh), nie w rogu ---
        repairCanvas = canvas;
        panelRoot = new GameObject("Panel");
        panelRoot.transform.SetParent(canvasGo.transform, false);
        var panelImg = panelRoot.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.08f, 0.10f, 0.92f);
        panelRt = panelRoot.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 0f);
        panelRt.anchorMax = new Vector2(0f, 0f);
        panelRt.pivot = new Vector2(0f, 0.5f);   // panel po PRAWEJ stronie punktu (obok Cytadeli)
        panelRt.sizeDelta = new Vector2(340f, 250f);

        // --- title ---
        titleLabel = MakeLabel("Title", panelRoot.transform, "Cytadela", 20, TextAnchor.UpperLeft,
            new Vector2(0f, -6f), new Vector2(-16f, 26f), FontStyleBold: true);
        // --- HP line ---
        hpLabel = MakeLabel("HP", panelRoot.transform, "Cytadela HP: -/-", 17, TextAnchor.UpperLeft,
            new Vector2(0f, -34f), new Vector2(-16f, 24f));
        // --- missing line ---
        missingLabel = MakeLabel("Missing", panelRoot.transform, "Brakuje: - HP", 17, TextAnchor.UpperLeft,
            new Vector2(0f, -58f), new Vector2(-16f, 24f));

        // --- wood row: label + [+] ---
        woodLabel = MakeLabel("WoodLabel", panelRoot.transform, "Drewno (masz -)", 17, TextAnchor.MiddleLeft,
            new Vector2(0f, -90f), new Vector2(-70f, 30f));
        woodPlusButton = MakePlusButton("WoodPlus", panelRoot.transform, new Vector2(-8f, -90f), OnAddWood);

        // --- stone row: label + [+] ---
        stoneLabel = MakeLabel("StoneLabel", panelRoot.transform, "Kamień (masz -)", 17, TextAnchor.MiddleLeft,
            new Vector2(0f, -124f), new Vector2(-70f, 30f));
        stonePlusButton = MakePlusButton("StonePlus", panelRoot.transform, new Vector2(-8f, -124f), OnAddStone);

        // --- "Napraw max" convenience button (bottom) ---
        repairMaxButton = MakeWideButton("RepairMax", panelRoot.transform, "Napraw max",
            new Vector2(0f, 10f), OnRepairMax);

        panelRoot.SetActive(false);
    }

    /// <summary>Make a left-anchored uGUI Text row inside the panel (top-anchored layout).</summary>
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
        // anchoredPosition is relative to the top-left of the panel; add the standard 10px left margin.
        rt.anchoredPosition = new Vector2(10f + anchoredPos.x, anchoredPos.y);
        rt.sizeDelta = sizeDelta;
        return t;
    }

    /// <summary>Small square [+] button anchored to the panel's TOP-RIGHT at the given Y offset.</summary>
    private Button MakePlusButton(string name, Transform parent, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.20f, 0.45f, 0.20f, 1f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(44f, 30f);

        var lbl = MakeButtonChildLabel(go.transform, "+");
        return btn;
    }

    /// <summary>Wide button anchored to the panel's BOTTOM, full width minus margins.</summary>
    private Button MakeWideButton(string name, Transform parent, string text, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.18f, 0.38f, 0.50f, 1f);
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

    /// <summary>
    /// Built-in font for the runtime-built uGUI Text (no asset reference). LegacyRuntime.ttf on modern
    /// Unity; falls back to "Arial.ttf" on older versions. Null-safe.
    /// </summary>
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
