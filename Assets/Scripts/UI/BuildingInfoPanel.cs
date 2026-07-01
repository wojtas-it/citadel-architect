using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Panel budynku w stylu panelu Cytadeli: pojawia sie PRZY klikni etym budynku (swiat->ekran),
/// prze switujace ciemne tlo + biale napisy. Pokazuje:
///   - nazwe budynku,
///   - JEDNO zdanie co robi (np. "Dostarcza drewna"),
///   - budynek produkcyjny: "Pracownicy: a/max" + [-]/[+] (przypisywanie),
///   - Koszary: "Wojownicy: a/max" + Rekrutuj / Flaga / Trenuj (+ koszt + pasek treningu),
///   - Dom: "Zakwaterowani: x/pojemnosc".
///
/// Self-bootstrap PERSISTENT (jak CitadelRepair) — wlasny Canvas, ZERO edycji sceny. Zastepuje stary
/// scenowy BuildingPanelController (wylacz go w scenie). Cytadele pomija (jej panel = CitadelRepair).
/// Logika przeniesiona 1:1 z BuildingPanelController (WorkerSlots / KoszaryTraining / FlagPlacement).
/// </summary>
public class BuildingInfoPanel : MonoBehaviour
{
    static BuildingInfoPanel instance;
    const string GameplaySceneName = "GameScene";

    // Style (jak CitadelRepair — prze switujace tlo, biale napisy).
    static readonly Color PanelBg   = new Color(0f, 0f, 0f, 0.62f);
    static readonly Color BtnBg     = new Color(0.25f, 0.25f, 0.30f, 0.92f);
    static readonly Color BtnGood   = new Color(0.28f, 0.40f, 0.30f, 0.95f);
    static readonly Color White     = Color.white;

    Canvas canvas;
    RectTransform panelRt;
    GameObject panelRoot;

    TextMeshProUGUI titleText, descText, statText;
    GameObject assignBtnGO, unassignBtnGO;       // produkcja
    Button assignBtn, unassignBtn;
    GameObject recruitBtnGO, flagBtnGO, trainBtnGO;  // Koszary
    Button recruitBtn, flagBtn, trainBtn;
    TextMeshProUGUI recruitCostText, trainCostText;
    Image trainProgressFill;
    static Sprite whiteSprite;

    Building currentBuilding;
    WorkerSlots currentSlots;
    KoszaryTraining currentTraining;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("BuildingInfoPanel (auto)");
        instance = go.AddComponent<BuildingInfoPanel>();
        DontDestroyOnLoad(go);
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        TryEnterGameplay();
    }

    void OnEnable()
    {
        BuildingSelector.OnBuildingSelected += OnSelected;
        BuildingSelector.OnSelectionCleared += OnCleared;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        BuildingSelector.OnBuildingSelected -= OnSelected;
        BuildingSelector.OnSelectionCleared -= OnCleared;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { TryEnterGameplay(); }

    void TryEnterGameplay()
    {
        if (SceneManager.GetActiveScene().name == GameplaySceneName)
        {
            if (panelRoot == null) { EnsureEventSystem(); BuildUI(); }

            // Wylacz STARY scenowy panel, by nie pokazywaly sie dwa naraz (ten zastepuje BuildingPanelController).
            var old = Object.FindFirstObjectByType<BuildingPanelController>();
            if (old != null && old.enabled) { old.enabled = false; Debug.Log("BuildingInfoPanel: wyłączono stary BuildingPanelController."); }

            Detach();
            if (panelRoot != null) panelRoot.SetActive(false);
        }
        else if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    // === Wybor budynku ===

    void OnSelected(Building b)
    {
        // Cytadela ma wlasny panel (CitadelRepair).
        if (b == null || IsCitadel(b)) { OnCleared(); return; }

        Detach();
        currentBuilding = b;
        currentSlots = b.GetComponent<WorkerSlots>();
        currentTraining = b.GetComponent<KoszaryTraining>();
        if (currentSlots != null) currentSlots.OnSlotsChanged += Refresh;
        if (currentTraining != null) currentTraining.OnTrainingChanged += Refresh;

        Configure();
        if (panelRoot != null) panelRoot.SetActive(true);
        Refresh();
    }

    void OnCleared()
    {
        Detach();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    void Detach()
    {
        if (currentSlots != null) currentSlots.OnSlotsChanged -= Refresh;
        if (currentTraining != null) currentTraining.OnTrainingChanged -= Refresh;
        currentBuilding = null; currentSlots = null; currentTraining = null;
    }

    static bool IsCitadel(Building b)
        => (b.buildingData != null && b.buildingData.buildingName == "Cytadela") || b.buildingName == "Cytadela";

    // Ustaw, ktore elementy widoczne + rozmiar panelu, wg typu budynku.
    void Configure()
    {
        bool isBarracks = currentSlots != null && currentSlots.role == WorkerRole.Warrior;
        bool isProducer = currentSlots != null && currentSlots.role == WorkerRole.Worker;
        bool isHousing  = currentSlots == null && currentBuilding != null && currentBuilding.HousingCapacity > 0;

        titleText.text = currentBuilding.buildingName;
        descText.text = Describe(currentBuilding);

        SetActive(assignBtnGO, isProducer);
        SetActive(unassignBtnGO, isProducer);
        SetActive(recruitBtnGO, isBarracks);
        SetActive(flagBtnGO, isBarracks);
        SetActive(trainBtnGO, isBarracks);
        SetActive(recruitCostText, isBarracks);
        SetActive(trainCostText, isBarracks);
        SetActive(trainProgressFill, isBarracks);
        SetActive(statText, isProducer || isBarracks || isHousing);

        float h = isBarracks ? 300f : (isProducer ? 172f : (isHousing ? 120f : 96f));
        panelRt.sizeDelta = new Vector2(340f, h);
    }

    // === Opis (jedno zdanie) ===

    static string Describe(Building b)
    {
        var d = b.buildingData;
        if (d == null) return "";
        if (d.isBarracks) return "Szkoli i wystawia wojowników do obrony.";
        if (d.isHealer) return "Leczy rannych osadników.";
        if (d.isProducer)
        {
            if (!string.IsNullOrEmpty(d.inputResource))
                return $"Przetwarza {Gen(d.inputResource)} w {Acc(d.producedResource)}.";
            return $"Dostarcza {Gen(d.producedResource)}.";
        }
        if (b.HousingCapacity > 0 || d.buildingName == "Dom") return "Daje mieszkania osadnikom.";
        if (d.populationProvided > 0) return "Zwiększa populację osady.";
        return "";
    }

    // Dopelniacz surowca ("Dostarcza drewna").
    static string Gen(string r)
    {
        switch (r)
        {
            case "drewno": return "drewna";
            case "kamien": return "kamienia";
            case "zboze":  return "zboża";
            case "chleb":  return "chleba";
            case "jagody": return "jagód";
            case "piwo":   return "piwa";
            default: return r;
        }
    }
    // Biernik ("Przetwarza zboze w make").
    static string Acc(string r)
    {
        switch (r)
        {
            case "chleb": return "chleb";
            case "piwo":  return "piwo";
            default: return r;
        }
    }

    // === Odswiezanie (co klatke gdy otwarty) ===

    void Update()
    {
        if (currentBuilding == null || panelRoot == null || !panelRoot.activeSelf) return;
        PositionNextTo(currentBuilding.transform);
        Refresh();
    }

    void Refresh()
    {
        if (currentBuilding == null) return;

        bool isBarracks = currentSlots != null && currentSlots.role == WorkerRole.Warrior;
        bool isProducer = currentSlots != null && currentSlots.role == WorkerRole.Worker;
        bool isHousing  = currentSlots == null && currentBuilding.HousingCapacity > 0;

        if (statText != null)
        {
            if (isBarracks)
                statText.text = $"Wojownicy: {currentSlots.assignedWorkers}/{currentSlots.maxWorkers}";
            else if (isProducer)
                statText.text = $"Pracownicy: {currentSlots.assignedWorkers}/{currentSlots.maxWorkers}";
            else if (isHousing)
            {
                int housed = currentBuilding.HousingCapacity - currentBuilding.HousingFree;
                statText.text = $"Zakwaterowani: {housed}/{currentBuilding.HousingCapacity}";
            }
        }

        if (isProducer)
        {
            if (assignBtn != null) assignBtn.interactable = currentSlots.CanAssign;
            if (unassignBtn != null) unassignBtn.interactable = currentSlots.CanUnassign;
        }

        if (isBarracks)
        {
            if (recruitBtn != null) recruitBtn.interactable = currentSlots.CanAssign && CanAffordRecruit();
            if (recruitCostText != null) recruitCostText.text = RecruitCostLabel();

            if (trainBtn != null) trainBtn.interactable = currentTraining != null && currentTraining.CanTrain;
            if (trainCostText != null)
            {
                if (currentTraining == null) trainCostText.text = "";
                else if (!currentSlots.CanLevelUp) trainCostText.text = "Maks. poziom";
                else if (currentTraining.IsTraining) trainCostText.text = $"Trening... (poziom {currentSlots.Level}/{currentSlots.MaxLevel})";
                else trainCostText.text = $"Koszt: {currentTraining.NextTrainCost()} chleba";
            }
            if (trainProgressFill != null)
                trainProgressFill.fillAmount = currentTraining != null ? currentTraining.progress01 : 0f;
        }
    }

    // === Akcje (1:1 z BuildingPanelController) ===

    void OnAssign()   { if (currentSlots != null) { currentSlots.AssignOne(); Refresh(); } }
    void OnUnassign() { if (currentSlots != null) { currentSlots.UnassignOne(); Refresh(); } }

    void OnRecruit()
    {
        if (currentSlots == null) return;
        if (!CanAffordRecruit()) { Debug.Log("Brak zasobów na rekrutację"); Refresh(); return; }
        if (!currentSlots.CanAssign) { Debug.Log("Brak wolnej populacji lub slotów"); Refresh(); return; }
        PayRecruit();
        if (currentSlots.AssignOne())   // garnizon: od razu wystawia fizycznego wojownika
            Debug.Log($"Zrekrutowano wojownika (Wojownicy: {currentSlots.assignedWorkers})");
        Refresh();
    }

    void OnFlag()
    {
        if (currentBuilding == null) return;
        if (FlagPlacement.Instance == null) { Debug.LogWarning("[BuildingInfoPanel] Brak FlagPlacement."); return; }
        FlagPlacement.Instance.BeginPlacement(currentBuilding);
    }

    void OnTrain()
    {
        if (currentTraining == null) { Debug.Log("Ten budynek nie szkoli."); return; }
        currentTraining.BeginTraining();
        Refresh();
    }

    int RecruitWood()  => currentBuilding?.buildingData != null ? currentBuilding.buildingData.recruitWoodCost : 0;
    int RecruitStone() => currentBuilding?.buildingData != null ? currentBuilding.buildingData.recruitStoneCost : 0;

    bool CanAffordRecruit()
    {
        var rm = ResourceManager.Instance;
        return rm != null && rm.GetResourceAmount("drewno") >= RecruitWood() && rm.GetResourceAmount("kamien") >= RecruitStone();
    }

    void PayRecruit()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;
        if (RecruitWood() > 0) rm.RemoveResource("drewno", RecruitWood());
        if (RecruitStone() > 0) rm.RemoveResource("kamien", RecruitStone());
    }

    string RecruitCostLabel()
    {
        int w = RecruitWood(), s = RecruitStone();
        return (w == 0 && s == 0) ? "Koszt: 1 osadnik" : $"Koszt: 1 osadnik, {w} drewna, {s} kamienia";
    }

    // === Pozycjonowanie przy budynku (swiat->ekran), clamp do ekranu ===

    void PositionNextTo(Transform building)
    {
        if (panelRt == null || building == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        float sf = canvas != null ? canvas.scaleFactor : 1f;
        float pw = panelRt.sizeDelta.x * sf, ph = panelRt.sizeDelta.y * sf;
        Vector3 sp = cam.WorldToScreenPoint(building.position);
        if (sp.z < 0f) return;
        float x = Mathf.Clamp(sp.x + 60f * sf, 0f, Mathf.Max(0f, Screen.width - pw));
        float y = Mathf.Clamp(sp.y, ph * 0.5f, Mathf.Max(ph * 0.5f, Screen.height - ph * 0.5f));
        panelRt.position = new Vector3(x, y, 0f);
    }

    // === Budowa UI ===

    void BuildUI()
    {
        var canvasGo = new GameObject("BuildingInfo Canvas");
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 650;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        panelRoot = new GameObject("Panel", typeof(RectTransform));
        panelRoot.transform.SetParent(canvasGo.transform, false);
        panelRt = panelRoot.GetComponent<RectTransform>();
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0f, 0f);
        panelRt.pivot = new Vector2(0f, 0.5f);
        panelRt.sizeDelta = new Vector2(340f, 172f);
        panelRoot.AddComponent<Image>().color = PanelBg;

        titleText = Label("Title", 22, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(0f, -8f), 30f);
        descText  = Label("Desc", 16, FontStyles.Italic, TextAlignmentOptions.TopLeft, new Vector2(0f, -40f), 44f);
        statText  = Label("Stat", 18, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(0f, -88f), 26f);

        // Produkcja: [-] [+]
        unassignBtnGO = MakeButton("Unassign", "−", BtnBg, new Vector2(14f, 132f), new Vector2(50f, 40f), OnUnassign, out unassignBtn);
        assignBtnGO   = MakeButton("Assign",   "+", BtnGood, new Vector2(74f, 132f), new Vector2(50f, 40f), OnAssign, out assignBtn);

        // Koszary: Rekrutuj / Flaga / Trenuj + koszty + pasek
        recruitBtnGO = MakeButton("Recruit", "Rekrutuj", BtnGood, new Vector2(14f, 132f), new Vector2(200f, 40f), OnRecruit, out recruitBtn);
        recruitCostText = Label("RecruitCost", 14, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(0f, -176f), 22f);
        flagBtnGO  = MakeButton("Flag", "Flaga", BtnBg, new Vector2(14f, 196f), new Vector2(95f, 38f), OnFlag, out flagBtn);
        trainBtnGO = MakeButton("Train", "Trenuj", BtnBg, new Vector2(119f, 196f), new Vector2(95f, 38f), OnTrain, out trainBtn);
        trainCostText = Label("TrainCost", 14, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(0f, -238f), 22f);

        var fillGO = new GameObject("TrainFill", typeof(RectTransform));
        fillGO.transform.SetParent(panelRoot.transform, false);
        var frt = fillGO.GetComponent<RectTransform>();
        frt.anchorMin = new Vector2(0f, 1f); frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 1f);
        frt.anchoredPosition = new Vector2(14f, -266f); frt.sizeDelta = new Vector2(312f, 14f);
        trainProgressFill = fillGO.AddComponent<Image>();
        trainProgressFill.color = new Color(0.30f, 0.80f, 0.35f, 1f);
        trainProgressFill.type = Image.Type.Filled;
        trainProgressFill.fillMethod = Image.FillMethod.Horizontal;
        if (whiteSprite == null) whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        trainProgressFill.sprite = whiteSprite;
        trainProgressFill.fillAmount = 0f;

        panelRoot.SetActive(false);
    }

    TextMeshProUGUI Label(string name, float size, FontStyles style, TextAlignmentOptions align, Vector2 topPos, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(panelRoot.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(14f + topPos.x, topPos.y);
        rt.sizeDelta = new Vector2(-28f, height);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size; t.fontStyle = style; t.color = White; t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    GameObject MakeButton(string name, string label, Color bg, Vector2 topLeftPos, Vector2 size,
        UnityEngine.Events.UnityAction onClick, out Button btn)
    {
        var go = new GameObject("Btn_" + name, typeof(RectTransform));
        go.transform.SetParent(panelRoot.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(topLeftPos.x, -topLeftPos.y);
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = bg;
        btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var lblGO = new GameObject("Label", typeof(RectTransform));
        lblGO.transform.SetParent(go.transform, false);
        var lrt = lblGO.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var lt = lblGO.AddComponent<TextMeshProUGUI>();
        lt.text = label; lt.fontSize = 18; lt.fontStyle = FontStyles.Bold; lt.color = White;
        lt.alignment = TextAlignmentOptions.Center; lt.raycastTarget = false;
        return go;
    }

    static void SetActive(Component c, bool on) { if (c != null) c.gameObject.SetActive(on); }
    static void SetActive(GameObject go, bool on) { if (go != null) go.SetActive(on); }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (BuildingInfo)");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(es);
    }
}
