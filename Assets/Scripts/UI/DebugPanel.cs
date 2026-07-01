using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Panel debugowania (GUI) — otwierany klawiszem F1. W środku: dodawanie zasobów (+/−), populacja/morale,
/// spawn wojowników, wywołanie najazdu (ze skalą = mniej/więcej wrogów), wszystkie zdarzenia losowe,
/// sterowanie czasem i wymuszenie wygranej/przegranej. Tylko do testów.
///
/// Self-bootstrap PERSISTENT, własny Canvas (na samej górze), ZERO edycji sceny. Działa w scenie gry.
/// </summary>
public class DebugPanel : MonoBehaviour
{
    static DebugPanel instance;
    GameObject canvasRoot, panel;
    bool built;

    const KeyCode ToggleKey = KeyCode.F1;
    const string CitadelName = "Cytadela";

    // Layout cursor.
    RectTransform content;
    float curX, curY;
    const float Pad = 12f, RowH = 30f, Gap = 6f, PanelW = 620f;

    static readonly Color PanelBg = new Color(0.05f, 0.05f, 0.07f, 0.92f);
    static readonly Color BtnBg   = new Color(0.20f, 0.20f, 0.26f, 1f);
    static readonly Color BtnWarn = new Color(0.45f, 0.22f, 0.20f, 1f);
    static readonly Color BtnGood = new Color(0.20f, 0.38f, 0.24f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("DebugPanel");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DebugPanel>();
    }

    void Awake() { if (instance != null && instance != this) { Destroy(gameObject); return; } instance = this; }
    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (instance == this) instance = null; }
    void OnSceneLoaded(Scene s, LoadSceneMode m) { Teardown(); }

    void Teardown() { if (canvasRoot != null) Destroy(canvasRoot); canvasRoot = null; panel = null; built = false; }

    void Update()
    {
        if (DayNightCycle.Instance == null) { if (built) Teardown(); return; }
        if (Input.GetKeyDown(ToggleKey))
        {
            if (!built) Build();                              // pierwsze F1 = zbuduj i pokaz
            else if (panel != null) panel.SetActive(!panel.activeSelf);
        }
    }

    // ======================= AKCJE =======================

    void AddRes(string key, int amount)
    {
        var rm = ResourceManager.Instance; if (rm == null) return;
        if (amount >= 0) rm.AddResource(key, amount);
        else rm.RemoveResource(key, -amount);
    }

    void AddMaxPop(int n) { PopulationManager.Instance?.AddMaxPopulation(n); }
    void SetMorale(float v) { PopulationManager.Instance?.SetMorale(v); }
    void ChangeMorale(float d) { PopulationManager.Instance?.ChangeMorale(d); }

    void Event<T>() where T : BaseGameEvent, new()
    {
        var ges = GameEventSystem.Instance;
        if (ges == null) { Debug.LogWarning("DebugPanel: brak GameEventSystem."); return; }
        ges.StartEvent<T>();
    }

    void Raid(float scale)
    {
        if (RaidConfig.Instance != null) RaidConfig.Instance.SetNextRaidScale(scale);
        GameEventSystem.Instance?.StartEvent<RaidEvent>();
    }

    void NextPhase() { DayNightCycle.Instance?.SkipToNextPhase(); }
    void DayPlus() { var d = DayNightCycle.Instance; if (d != null) d.SetDayNumber(d.DayNumber + 1); }
    void JumpWinter()
    {
        var d = DayNightCycle.Instance; var s = SeasonManager.Instance;
        if (d != null && s != null) d.SetDayNumber(s.FirstWinterDay());
    }
    void ForceWin() { WinConditionManager.Instance?.TriggerVictory(); }
    void ForceLose() { var h = FindCitadelHealth(); if (h != null) h.TakeDamage(h.CurrentHP); }

    void SpawnWarriors(int n)
    {
        var grid = GridManager.Instance; if (grid == null) return;
        Vector2Int home = CitadelCell(grid);
        int placed = 0, guard = 0;
        for (int r = 1; r <= 8 && placed < n && guard < 400; r++)
            for (int dx = -r; dx <= r && placed < n; dx++)
                for (int dy = -r; dy <= r && placed < n; dy++)
                {
                    guard++;
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                    int x = home.x + dx, y = home.y + dy;
                    if (grid.IsCellOccupied(x, y) || grid.IsCellOccupiedByUnit(new Vector2Int(x, y))) continue;
                    var w = UnitSpawner.Spawn<Warrior>(x, y);
                    if (w == null) continue;
                    w.SetHomeCell(home);
                    w.RecomputeStats();
                    var ai = w.GetComponent<WarriorAI>() ?? w.gameObject.AddComponent<WarriorAI>();
                    ai.Configure(null, 50f, 0.5f);
                    placed++;
                }
        Debug.Log($"DebugPanel: wystawiono {placed} wojowników (debug).");
    }

    static Vector2Int CitadelCell(GridManager grid)
    {
        var all = UnityEngine.Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in all)
            if (b != null && (b.buildingName == CitadelName || (b.buildingData != null && b.buildingData.buildingName == CitadelName)))
                return b.GetEntranceCell();
        return new Vector2Int(grid.GetGridWidth() / 2, grid.GetGridHeight() / 2);
    }

    static Health FindCitadelHealth()
    {
        var all = UnityEngine.Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in all)
            if (b != null && (b.buildingName == CitadelName || (b.buildingData != null && b.buildingData.buildingName == CitadelName)))
                return b.GetComponent<Health>();
        return null;
    }

    // ======================= BUDOWA UI =======================

    void Build()
    {
        EnsureEventSystem();

        canvasRoot = new GameObject("DebugCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31500;   // nad HUD/paskami, pod ekranami konca (32000)
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        canvasRoot.AddComponent<GraphicRaycaster>();

        panel = new GameObject("DebugPanelRoot", typeof(RectTransform));
        panel.transform.SetParent(canvasRoot.transform, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
        prt.pivot = new Vector2(0f, 1f);
        prt.anchoredPosition = new Vector2(12f, -70f);
        prt.sizeDelta = new Vector2(PanelW, 900f);
        panel.AddComponent<Image>().color = PanelBg;

        content = prt;
        curX = Pad; curY = -Pad;

        Header("DEBUG  (F1 zamyka)");

        Header("ZASOBY");
        ResRow("Drewno", "drewno"); ResRow("Kamień", "kamien"); ResRow("Zboże", "zboze");
        ResRow("Chleb", "chleb");   ResRow("Jagody", "jagody"); ResRow("Piwo", "piwo");

        Header("POPULACJA / MORALE");
        Btn("+5 max pop", 110, BtnBg, () => AddMaxPop(5));
        Btn("Morale=100", 110, BtnGood, () => SetMorale(100));
        Btn("Morale -20", 100, BtnWarn, () => ChangeMorale(-20));
        Btn("Morale=0", 90, BtnWarn, () => SetMorale(0));
        NewRow();

        Header("WOJSKO (spawn przy Cytadeli)");
        Btn("+1 wojownik", 120, BtnGood, () => SpawnWarriors(1));
        Btn("+5 wojowników", 140, BtnGood, () => SpawnWarriors(5));
        NewRow();

        Header("NAJAZD (skala = mniej/więcej wrogów)");
        Btn("Najazd x0.5", 110, BtnWarn, () => Raid(0.5f));
        Btn("Najazd x1", 95, BtnWarn, () => Raid(1f));
        Btn("Najazd x2", 95, BtnWarn, () => Raid(2f));
        Btn("Najazd x4", 95, BtnWarn, () => Raid(4f));
        NewRow();

        Header("ZDARZENIA");
        Btn("Pożar", 90, BtnBg, Event<FireEvent>);
        Btn("Susza", 90, BtnBg, Event<DroughtEvent>);
        Btn("Zaraza", 90, BtnBg, Event<PlagueEvent>);
        Btn("Szczury", 90, BtnBg, Event<RatPlagueEvent>);
        Btn("Śnieżyca", 100, BtnBg, Event<BlizzardEvent>);
        NewRow();
        Btn("Urodzaj", 90, BtnGood, Event<BountifulHarvestEvent>);
        Btn("Kupiec", 90, BtnGood, Event<MerchantEvent>);
        Btn("Przybysze", 110, BtnGood, Event<MigrantsEvent>);
        Btn("Łagodna", 100, BtnGood, Event<MildWeatherEvent>);
        NewRow();

        Header("CZAS / KONIEC");
        Btn("Pora dnia +", 110, BtnBg, NextPhase);
        Btn("Dzień +1", 95, BtnBg, DayPlus);
        Btn("Skok do zimy", 120, BtnBg, JumpWinter);
        Btn("WYGRAJ", 95, BtnGood, ForceWin);
        Btn("PRZEGRAJ", 100, BtnWarn, ForceLose);
        NewRow();

        // Dopasuj wysokosc panelu do zawartosci.
        prt.sizeDelta = new Vector2(PanelW, Mathf.Abs(curY) + Pad);

        built = true;
    }

    void ResRow(string label, string key)
    {
        Text(label, 90);
        Btn("+50", 56, BtnGood, () => AddRes(key, 50));
        Btn("+500", 64, BtnGood, () => AddRes(key, 500));
        Btn("-50", 56, BtnWarn, () => AddRes(key, -50));
        NewRow();
    }

    // ======================= HELPERY LAYOUTU =======================

    void Header(string text)
    {
        if (curX > Pad) NewRow();
        var go = new GameObject("H_" + text, typeof(RectTransform));
        go.transform.SetParent(content, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(Pad, curY);
        rt.sizeDelta = new Vector2(PanelW - 2 * Pad, RowH);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = 20; t.fontStyle = FontStyles.Bold; t.color = new Color(1f, 0.9f, 0.6f, 1f);
        t.alignment = TextAlignmentOptions.Left; t.raycastTarget = false;
        curY -= RowH; curX = Pad;
    }

    void Text(string text, float w)
    {
        var go = new GameObject("T_" + text, typeof(RectTransform));
        go.transform.SetParent(content, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(curX, curY);
        rt.sizeDelta = new Vector2(w, RowH);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = 18; t.color = Color.white; t.alignment = TextAlignmentOptions.Left; t.raycastTarget = false;
        curX += w + Gap;
    }

    void Btn(string label, float w, Color bg, Action action)
    {
        if (curX + w > PanelW - Pad) NewRow();
        var go = new GameObject("B_" + label, typeof(RectTransform));
        go.transform.SetParent(content, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(curX, curY);
        rt.sizeDelta = new Vector2(w, RowH);
        var img = go.AddComponent<Image>(); img.color = bg;
        var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
        if (action != null) btn.onClick.AddListener(() => action());

        var lg = new GameObject("L", typeof(RectTransform));
        lg.transform.SetParent(go.transform, false);
        var lrt = lg.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        var lt = lg.AddComponent<TextMeshProUGUI>();
        lt.text = label; lt.fontSize = 16; lt.color = Color.white; lt.alignment = TextAlignmentOptions.Center; lt.raycastTarget = false;

        curX += w + Gap;
    }

    void NewRow() { curX = Pad; curY -= RowH + Gap; }

    static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)");
        es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
    }
}
