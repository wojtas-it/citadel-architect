using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;
using CitadelArchitect.Scenarios;

/// <summary>
/// Ekran glowny (menu) — self-bootstrapping, budowany w 100% w kodzie, GUARDED do sceny "MainMenu".
///
/// Tlo = obrazek Resources/Menu.png (tytul u gory + drewniana tablica z napisami Zagraj/Opcje/Wyjdz).
/// Na napisach siedza NIEWIDZIALNE buttony (przezroczyste, reaguja podswietleniem na hover + klik):
///   - Zagraj  -> panel wyboru MISJI (Misja 1/2/3) + "Nowa gra" / "Wczytaj".
///   - Opcje   -> panel opcji (Dzwiek Wl/Wyl).
///   - Wyjdz   -> wyjscie z gry.
///
/// Pozycje buttonow nad napisami to ULAMKI tla (anchory) — patrz stale Zagraj/Opcje/Wyjdz Min/Max.
/// Jak nie trafiaja idealnie w tekst (inny przyciecie obrazka), dostroj te liczby.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    public static bool Enabled = true;
    public const string MenuSceneName = "MainMenu";
    public const string GameplaySceneName = "GameScene";
    private const string RootName = "MainMenu (runtime)";

    // ---- Anchor-boxy (ulamki tla) NAD napisami na tablicy. DOSTROJ jak nie trafiaja w tekst. ----
    private static readonly Vector2 ZagrajMin = new Vector2(0.07f, 0.580f), ZagrajMax = new Vector2(0.18f, 0.630f);
    private static readonly Vector2 OpcjeMin  = new Vector2(0.07f, 0.460f), OpcjeMax  = new Vector2(0.18f, 0.535f);
    private static readonly Vector2 WyjdzMin  = new Vector2(0.07f, 0.360f), WyjdzMax  = new Vector2(0.18f, 0.420f);

    // ---- Palette ----
    // Paleta sredniowieczna: drewno / bursztyn / pergamin (bez jaskrawego zielonego/niebieskiego).
    private static readonly Color BgFallback    = new Color(0.10f, 0.08f, 0.06f, 1f);
    private static readonly Color PanelBacking   = new Color(0.09f, 0.07f, 0.05f, 0.88f);
    private static readonly Color TitleColor     = new Color(0.95f, 0.88f, 0.66f, 1f);   // pergamin/zloto
    private static readonly Color BodyColor      = new Color(0.90f, 0.84f, 0.70f, 1f);   // pergamin
    private static readonly Color MissionColor    = new Color(0.26f, 0.19f, 0.12f, 0.96f); // ciemne drewno
    private static readonly Color MissionSelected  = new Color(0.58f, 0.42f, 0.18f, 1f);    // bursztyn (wybrana)
    private static readonly Color NewGameColor    = new Color(0.40f, 0.28f, 0.16f, 1f);     // drewno
    private static readonly Color LoadColor       = new Color(0.33f, 0.24f, 0.15f, 1f);     // drewno ciemniejsze
    private static readonly Color DisabledColor   = new Color(0.27f, 0.24f, 0.20f, 1f);     // wygaszone
    private static readonly Color BackColor       = new Color(0.30f, 0.22f, 0.15f, 1f);     // drewno
    private static readonly Color HoverGlow       = new Color(1f, 0.96f, 0.80f, 0.22f);  // miekki, cieply blask
    private static readonly Color PressGlow       = new Color(1f, 0.96f, 0.80f, 0.34f);
    private static Sprite glowSprite;   // radialna poswiata (alpha gasnie do 0 na brzegach)

    // KALIBRACJA: ustaw na true, by ZOBACZYC pudelka hot-zonow nad napisami (do dopasowania pozycji),
    // potem z powrotem false. Pudelka rysuja sie wtedy na czerwono. Patrz stale Zagraj/Opcje/Wyjdz Min/Max.
    public static bool ShowHotzones = false;
    private static readonly Color HotzoneCalib    = new Color(1f, 0.25f, 0.25f, 0.40f);

    private const string SoundPrefKey = "citadel_sound_on";

    private GameObject _root;
    private GameObject _playPanel;
    private GameObject _optionsPanel;
    private GameObject _confirmModal;

    private readonly List<Image> _missionBgs = new List<Image>();
    private readonly List<ScenarioData> _missions = new List<ScenarioData>();
    private int _selectedIndex = -1;
    private Button _newGameBtn; private Image _newGameImg;
    private Button _loadBtn;    private Image _loadImg;
    private TextMeshProUGUI _missionHint;
    private TextMeshProUGUI _soundLabel;

    private static MainMenuUI _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (!Enabled || _instance != null) return;
        var go = new GameObject("MainMenuUI (runtime)");
        Object.DontDestroyOnLoad(go);
        _instance = go.AddComponent<MainMenuUI>();
    }

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        ApplySoundPref();   // ustaw glosnosc z zapisanej preferencji od razu
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (_instance == this) _instance = null; }

    void Start()
    {
        if (Enabled && SceneManager.GetActiveScene().name == MenuSceneName)
            BuildMenu();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Enabled) return;
        if (scene.name == MenuSceneName) BuildMenu();
        else DestroyMenu();
    }

    private void BuildMenu()
    {
        if (_root != null) return;
        EnsureEventSystem();
        BuildUI();
    }

    private void DestroyMenu()
    {
        if (_root != null) { Destroy(_root); _root = null; }
        _playPanel = _optionsPanel = _confirmModal = null;
        _missionBgs.Clear(); _missions.Clear();
        _selectedIndex = -1;
        _newGameBtn = null; _newGameImg = null; _loadBtn = null; _loadImg = null;
        _missionHint = null; _soundLabel = null;
    }

    // ----------------------------------------------------------------------------------------
    // Budowa UI
    // ----------------------------------------------------------------------------------------

    private void BuildUI()
    {
        var rootGo = new GameObject(RootName, typeof(RectTransform));
        var canvas = rootGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        var scaler = rootGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1375f, 768f);   // = rozmiar Menu.png (anchory pasuja do tekstu)
        scaler.matchWidthOrHeight = 0.5f;
        rootGo.AddComponent<GraphicRaycaster>();
        _root = rootGo;

        // Tlo = Menu.png (rozciagniete na caly ekran). Buttony to dzieci tla -> trzymaja sie napisow.
        var bg = CreateChild(rootGo.transform, "Background");
        StretchFull(bg.GetComponent<RectTransform>());
        var bgImg = bg.AddComponent<Image>();
        Sprite menu = Resources.Load<Sprite>("Menu");
        if (menu != null) { bgImg.sprite = menu; bgImg.color = Color.white; bgImg.preserveAspect = false; }
        else { bgImg.color = BgFallback; Debug.LogWarning("MainMenuUI: brak Resources/Menu.png — tło zastępcze."); }

        // Niewidzialne buttony na napisach tablicy (hover + klik).
        BuildOverlayButton(bg.transform, "Btn_Zagraj", ZagrajMin, ZagrajMax, OnPlayClicked);
        BuildOverlayButton(bg.transform, "Btn_Opcje",  OpcjeMin,  OpcjeMax,  OnOptionsClicked);
        BuildOverlayButton(bg.transform, "Btn_Wyjdz",  WyjdzMin,  WyjdzMax,  OnQuitClicked);

        // Panele (ukryte do czasu klikniecia).
        BuildPlayPanel(rootGo.transform);
        BuildOptionsPanel(rootGo.transform);
        _playPanel.SetActive(false);
        _optionsPanel.SetActive(false);
    }

    /// <summary>Przezroczysty button reagujacy podswietleniem na hover/klik (ColorTint na pustym Image).</summary>
    private Button BuildOverlayButton(Transform parent, string name, Vector2 aMin, Vector2 aMax, UnityEngine.Events.UnityAction onClick)
    {
        var go = CreateChild(parent, name);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        var img = go.AddComponent<Image>();
        // Radialna poswiata generowana w kodzie: alpha MIEKKO gasnie do 0 na brzegach -> nie widac zadnej
        // krawedzi/prostokata, tylko delikatny blask otulajacy napis. Rozciagnieta w elipse na hot-zonie.
        img.sprite = GetGlowSprite();
        img.type = Image.Type.Simple;
        img.color = Color.white;          // bazowa biel; widocznosc + zanikanie steruje ColorBlock (alpha + fade)
        img.raycastTarget = true;

        Color rest = ShowHotzones ? HotzoneCalib : new Color(1f, 1f, 1f, 0f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.ColorTint;
        var cb = btn.colors;
        cb.normalColor      = rest;            // niewidoczny w spoczynku (lub czerwony przy kalibracji)
        cb.highlightedColor = HoverGlow;       // miekki, slaby, cieply blask na hover
        cb.pressedColor     = PressGlow;
        cb.selectedColor    = rest;
        cb.disabledColor    = new Color(1f, 1f, 1f, 0f);
        cb.fadeDuration     = 0.30f;       // lagodne zanikanie blasku (pojawia sie/znika plynnie)
        cb.colorMultiplier  = 1f;
        btn.colors = cb;
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    // ---- Panel "Zagraj": wybor misji + Nowa gra / Wczytaj ----
    private void BuildPlayPanel(Transform parent)
    {
        var panel = CreateChild(parent, "PlayPanel");
        var prt = panel.GetComponent<RectTransform>();
        // Bardziej na srodku i nizej (gora pod tytulem gry, zeby nie wjezdzal na "CitadelArchitect").
        prt.anchorMin = new Vector2(0.30f, 0.08f);
        prt.anchorMax = new Vector2(0.82f, 0.78f);
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = PanelBacking;
        _playPanel = panel;

        var title = CreateText(panel.transform, "Title", "Wybierz misję", 44, TitleColor, TextAlignmentOptions.Center);
        AnchorTop(title.rectTransform, -28f, 70f);
        title.fontStyle = FontStyles.Bold;

        // Lista misji (Misja 1/2/3) = scenariusze nie-sandbox.
        _missions.Clear(); _missionBgs.Clear();
        var all = ScenarioCatalog.All;
        int n = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] == null || all[i].sandbox) continue;   // Prototyp (sandbox) poza menu misji
            BuildMissionButton(panel.transform, all[i], n, -120f - n * 96f);
            n++;
        }

        //_missionHint = CreateText(panel.transform, "Hint", "Kliknij misję, aby ją wybrać.", 24, BodyColor, TextAlignmentOptions.Center);
       // AnchorTop(_missionHint.rectTransform, -120f - n * 96f - 20f, 50f);

        // Nowa gra / Wczytaj / Wstecz — JEDNA LINIA na samym dole (zeby nie zaslanialy misji).
        Vector2 rowSize = new Vector2(215f, 60f);
        const float rowY = 20f;

        _newGameBtn = BuildLabeledButton(panel.transform, "Nowa gra", NewGameColor, OnNewGameClicked);
        _newGameImg = _newGameBtn.GetComponent<Image>();
        var ngRt = (RectTransform)_newGameBtn.transform;
        ngRt.anchorMin = ngRt.anchorMax = new Vector2(0.5f, 0f);
        ngRt.pivot = new Vector2(0.5f, 0f);
        ngRt.anchoredPosition = new Vector2(-235f, rowY);
        ngRt.sizeDelta = rowSize;

        _loadBtn = BuildLabeledButton(panel.transform, "Wczytaj", LoadColor, OnLoadClicked);
        _loadImg = _loadBtn.GetComponent<Image>();
        var ldRt = (RectTransform)_loadBtn.transform;
        ldRt.anchorMin = ldRt.anchorMax = new Vector2(0.5f, 0f);
        ldRt.pivot = new Vector2(0.5f, 0f);
        ldRt.anchoredPosition = new Vector2(0f, rowY);
        ldRt.sizeDelta = rowSize;

        var back = BuildLabeledButton(panel.transform, "Wstecz", BackColor, () => _playPanel.SetActive(false));
        var bkRt = (RectTransform)back.transform;
        bkRt.anchorMin = bkRt.anchorMax = new Vector2(0.5f, 0f);
        bkRt.pivot = new Vector2(0.5f, 0f);
        bkRt.anchoredPosition = new Vector2(235f, rowY);
        bkRt.sizeDelta = rowSize;

        SetInteractable(_newGameBtn, _newGameImg, false, NewGameColor);
        SetInteractable(_loadBtn, _loadImg, false, LoadColor);
    }

    private void BuildMissionButton(Transform parent, ScenarioData data, int index, float topY)
    {
        var go = CreateChild(parent, "Mission_" + data.id);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topY);
        rt.sizeDelta = new Vector2(520f, 80f);

        var img = go.AddComponent<Image>();
        img.color = MissionColor;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        int captured = index;
        btn.onClick.AddListener(() => OnMissionClicked(captured));

        var label = CreateText(go.transform, "Label", $"Misja {index + 1}: {data.displayName}", 28, TitleColor, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        StretchFull(label.rectTransform);

        _missionBgs.Add(img);
        _missions.Add(data);
    }

    // ---- Panel "Opcje": dzwiek ----
    private void BuildOptionsPanel(Transform parent)
    {
        var panel = CreateChild(parent, "OptionsPanel");
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.34f, 0.20f);
        prt.anchorMax = new Vector2(0.78f, 0.72f);
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = PanelBacking;
        _optionsPanel = panel;

        var title = CreateText(panel.transform, "Title", "Opcje", 44, TitleColor, TextAlignmentOptions.Center);
        AnchorTop(title.rectTransform, -28f, 70f);
        title.fontStyle = FontStyles.Bold;

        // Przycisk przelaczania dzwieku.
        var soundBtn = BuildLabeledButton(panel.transform, SoundLabelText(), NewGameColor, OnToggleSound);
        var sbRt = (RectTransform)soundBtn.transform;
        sbRt.anchorMin = sbRt.anchorMax = new Vector2(0.5f, 0.5f);
        sbRt.pivot = new Vector2(0.5f, 0.5f);
        sbRt.anchoredPosition = new Vector2(0f, 20f);
        sbRt.sizeDelta = new Vector2(380f, 70f);
        _soundLabel = soundBtn.GetComponentInChildren<TextMeshProUGUI>();

        var back = BuildLabeledButton(panel.transform, "Wstecz", BackColor, () => _optionsPanel.SetActive(false));
        var bkRt = (RectTransform)back.transform;
        bkRt.anchorMin = bkRt.anchorMax = new Vector2(0.5f, 0f);
        bkRt.pivot = new Vector2(0.5f, 0f);
        bkRt.anchoredPosition = new Vector2(0f, 24f);
        bkRt.sizeDelta = new Vector2(220f, 56f);
    }

    // ----------------------------------------------------------------------------------------
    // Interakcja
    // ----------------------------------------------------------------------------------------

    private void OnPlayClicked()
    {
        if (_optionsPanel != null) _optionsPanel.SetActive(false);
        if (_playPanel != null) _playPanel.SetActive(true);
    }

    private void OnOptionsClicked()
    {
        if (_playPanel != null) _playPanel.SetActive(false);
        if (_optionsPanel != null) _optionsPanel.SetActive(true);
    }

    private void OnQuitClicked()
    {
        Debug.Log("MainMenu: wyjście z gry.");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void OnMissionClicked(int index)
    {
        if (index < 0 || index >= _missions.Count) return;
        _selectedIndex = index;
        for (int i = 0; i < _missionBgs.Count; i++)
            _missionBgs[i].color = (i == index) ? MissionSelected : MissionColor;

        var chosen = _missions[index];
        ScenarioManager.EnsureExists().Selected = chosen;
        if (_missionHint != null) _missionHint.text = "Wybrano: Misja " + (index + 1) + " — " + chosen.displayName;

        SetInteractable(_newGameBtn, _newGameImg, true, NewGameColor);
        SetInteractable(_loadBtn, _loadImg, SaveSystem.Exists(chosen.id), LoadColor);
    }

    private void OnNewGameClicked()
    {
        ScenarioData s = CurrentSelection();
        if (s == null) return;
        if (SaveSystem.Exists(s.id)) ShowOverwriteConfirm(s);
        else SaveLoadManager.StartNewGame(s);
    }

    private void OnLoadClicked()
    {
        ScenarioData s = CurrentSelection();
        if (s == null || !SaveSystem.Exists(s.id)) return;
        SaveLoadManager.StartLoad(s);
    }

    private ScenarioData CurrentSelection()
    {
        if (_selectedIndex >= 0 && _selectedIndex < _missions.Count) return _missions[_selectedIndex];
        return null;
    }

    // ---- Dzwiek (AudioListener.volume + PlayerPrefs) ----
    private static bool SoundOn => PlayerPrefs.GetInt(SoundPrefKey, 1) == 1;
    private static string SoundLabelText() => SoundOn ? "Dźwięk: Wł." : "Dźwięk: Wył.";

    private static void ApplySoundPref() => AudioListener.volume = SoundOn ? 1f : 0f;

    private void OnToggleSound()
    {
        PlayerPrefs.SetInt(SoundPrefKey, SoundOn ? 0 : 1);
        PlayerPrefs.Save();
        ApplySoundPref();
        if (_soundLabel != null) _soundLabel.text = SoundLabelText();
    }

    // ---- Modal nadpisania zapisu ----
    private void ShowOverwriteConfirm(ScenarioData s)
    {
        if (_confirmModal != null) { Destroy(_confirmModal); _confirmModal = null; }
        if (_root == null) { SaveLoadManager.StartNewGame(s); return; }

        var modal = CreateChild(_root.transform, "OverwriteConfirm");
        StretchFull(modal.GetComponent<RectTransform>());
        modal.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.80f);
        _confirmModal = modal;

        var box = CreateChild(modal.transform, "Box");
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.pivot = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(860f, 320f);
        box.AddComponent<Image>().color = new Color(0.16f, 0.17f, 0.21f, 1f);

        var msg = CreateText(box.transform, "Msg",
            "Misja \"" + s.displayName + "\" ma zapis.\nRozpocząć nową grę i nadpisać go?",
            30, BodyColor, TextAlignmentOptions.Center);
        var msgRt = msg.rectTransform;
        msgRt.anchorMin = new Vector2(0.5f, 1f); msgRt.anchorMax = new Vector2(0.5f, 1f);
        msgRt.pivot = new Vector2(0.5f, 1f);
        msgRt.anchoredPosition = new Vector2(0f, -45f);
        msgRt.sizeDelta = new Vector2(800f, 150f);

        ScenarioData captured = s;
        var yes = BuildLabeledButton(box.transform, "Tak, nadpisz", new Color(0.55f, 0.30f, 0.25f, 1f),
            () => { Destroy(_confirmModal); _confirmModal = null; SaveLoadManager.StartNewGame(captured); });
        var yesRt = (RectTransform)yes.transform;
        yesRt.anchorMin = yesRt.anchorMax = new Vector2(0.5f, 0f);
        yesRt.pivot = new Vector2(0.5f, 0f);
        yesRt.anchoredPosition = new Vector2(-170f, 35f);
        yesRt.sizeDelta = new Vector2(320f, 70f);

        var no = BuildLabeledButton(box.transform, "Anuluj", DisabledColor,
            () => { Destroy(_confirmModal); _confirmModal = null; });
        var noRt = (RectTransform)no.transform;
        noRt.anchorMin = noRt.anchorMax = new Vector2(0.5f, 0f);
        noRt.pivot = new Vector2(0.5f, 0f);
        noRt.anchoredPosition = new Vector2(170f, 35f);
        noRt.sizeDelta = new Vector2(320f, 70f);
    }

    private void SetInteractable(Button btn, Image img, bool on, Color onColor)
    {
        if (btn != null) btn.interactable = on;
        if (img != null) img.color = on ? onColor : DisabledColor;
    }

    // ----------------------------------------------------------------------------------------
    // Helpery
    // ----------------------------------------------------------------------------------------

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem (runtime)", typeof(EventSystem));
        es.AddComponent<StandaloneInputModule>();
    }

    /// <summary>Radialna poswiata: biala, alpha gasnie MIEKKO od srodka (1) do 0 na brzegu — zero widocznej
    /// krawedzi. Rozciagnieta na hot-zone daje delikatny owalny blask wokol napisu.</summary>
    private static Sprite GetGlowSprite()
    {
        if (glowSprite != null) return glowSprite;

        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var px = new Color[S * S];
        float c = (S - 1) * 0.5f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - c) / c, dy = (y - c) / c;   // -1..1
                float r = Mathf.Sqrt(dx * dx + dy * dy);    // 0 = srodek, 1 = krawedz
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);                  // smoothstep -> lagodne wygaszenie
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }

        tex.SetPixels(px);
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
        return glowSprite;
    }

    private static GameObject CreateChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    /// <summary>Zakotwicz u gory rodzica (srodek-gora), przesuniecie Y i wysokosc.</summary>
    private static void AnchorTop(RectTransform rt, float y, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(640f, height);
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string content, float size, Color color, TextAlignmentOptions align)
    {
        var go = CreateChild(parent, name);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content; tmp.fontSize = size; tmp.color = color; tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button BuildLabeledButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var go = CreateChild(parent, "Button_" + label);
        var img = go.AddComponent<Image>();
        img.color = color;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        if (onClick != null) btn.onClick.AddListener(onClick);
        var txt = CreateText(go.transform, "Label", label, 30, Color.white, TextAlignmentOptions.Center);
        txt.fontStyle = FontStyles.Bold;
        StretchFull(txt.rectTransform);
        return btn;
    }
}
