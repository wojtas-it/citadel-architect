using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Self-contained, fully RUNTIME-CREATED Game Over / lose screen for Citadel Architect.
///
/// WHY THIS EXISTS (vs. the scene-wired GameOverPanel.cs):
///   The user hand-arranged the scene and does NOT have the GameOverPanel prefab/references wired.
///   GameOverPanel needs Inspector wiring (panelRoot + SceneLoader) that is absent, so it would never
///   show. This component requires ZERO scene edits and ZERO Inspector wiring: it bootstraps itself via
///   [RuntimeInitializeOnLoadMethod], builds its own Canvas + EventSystem + UI in code, and hooks the
///   existing static lose event. Nothing else in the project is touched (pure new-file add).
///
/// HOW IT BOOTSTRAPS:
///   A [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] runs once after the first scene loads, spawns a
///   hidden DontDestroyOnLoad manager GameObject carrying this MonoBehaviour, which subscribes to the
///   lose event in OnEnable / unsubscribes in OnDisable.
///
/// LOSE EVENT IT HOOKS:
///   RaidEvent.OnCitadelDestroyed  -  a STATIC `event System.Action` (see Assets/Scripts/Events/RaidEvent.cs:50,
///   raised at RaidEvent.cs:132 when the Citadel's HP hits 0 during a raid). We subscribe to it EXACTLY the
///   way GameOverPanel.cs does (`RaidEvent.OnCitadelDestroyed += Show` in OnEnable, `-=` in OnDisable).
///   A polling SAFETY NET (Update -> Citadel Health.CurrentHP <= 0) is also included in case the event is
///   ever missed; the event is still the primary trigger and `shown` guards against double-firing.
///
/// TEXT / GLYPHS:
///   The display strings use ASCII-safe Polish (e.g. "PRZEGRALES!", "Wyjdz do menu") to avoid TMP
///   missing-glyph boxes  -  the project has hit glyph issues before. If/when the TMP font asset contains the
///   Polish diacritics, the strings can be restored to full Polish ("PRZEGRALES!" -> "PRZEGRALES!" with
///   proper diacritics, "Wyjdz do menu" -> "Wyjdz do menu", etc.). See ASCII notes inline.
/// </summary>
public class GameOverOverlay : MonoBehaviour
{
    // === Bootstrap (no scene edits, no Inspector wiring) ===

    static GameOverOverlay instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;   // domain-reload-safe single instance
        var go = new GameObject("GameOverOverlay (runtime)");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameOverOverlay>();
    }

    // === Config ===

    // Menu scene name  -  confirmed to exist (Assets/Scenes/MainMenu.unity, in Build Settings). The Exit
    // button loads it by name when loadable; otherwise it falls back to SceneManager.LoadScene(0).
    const string MenuSceneName = "MainMenu";

    // === State ===

    bool shown;
    bool citadelEverSeen;    // czy Cytadela kiedykolwiek istniala (do wykrycia jej zniknięcia = przegrana)
    GameObject canvasRoot;   // the whole runtime overlay; destroyed on Retry/Exit

    void OnEnable()
    {
        // Subscribe to the static lose event EXACTLY like GameOverPanel.cs (static-event discipline).
        RaidEvent.OnCitadelDestroyed += Show;
        // Reset stanu na (re)load sceny (nowa gra / wczytanie / retry) — inaczej 'shown' z poprzedniej gry
        // blokowalby kolejna przegrana, a 'citadelEverSeen' falszywie wyzwalalby ja zaraz po starcie.
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void OnDisable()
    {
        RaidEvent.OnCitadelDestroyed -= Show;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        citadelEverSeen = false;
        Time.timeScale = 1f;      // nowa scena startuje odpauzowana
        if (canvasRoot != null) Teardown();
        shown = false;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // === Safety net: poll the Citadel's HP in case the event is ever missed ===
    // The static event is the PRIMARY trigger; this only catches the (unlikely) case where the event did
    // not fire. `shown` guards against double-show. We re-find the Citadel cheaply only while not shown.

    void Update()
    {
        if (shown) return;

        // Citadel lose (CIT-04): two robust paths — (a) HP<=0 while it still stands, (b) it was present and
        // is now GONE (some death paths Destroy the building so the HP poll/event can miss it).
        var citadel = FindCitadelHealth();
        if (citadel != null)
        {
            citadelEverSeen = true;
            if (citadel.CurrentHP <= 0)
            {
                Debug.Log("GameOverOverlay: Cytadela HP<=0 -> PRZEGRANA.");
                Show();
                return;
            }
        }
        else if (citadelEverSeen)
        {
            Debug.Log("GameOverOverlay: Cytadela zniknęła (zniszczona) -> PRZEGRANA.");
            Show();
            return;
        }

        // P3 (Survival Axis) lose hook: morale hitting 0 is also a loss (independent OR condition). `morale`
        // is clamped to >= 0 by ChangeMorale, so `<= 0` fires exactly when it bottoms out.
        var pop = PopulationManager.Instance;
        if (pop != null && pop.morale <= 0f)
        {
            Debug.Log("GameOverOverlay: morale<=0 -> PRZEGRANA.");
            Show();
        }
    }

    static Health FindCitadelHealth()
    {
        // Mirror RaidEvent.FindCitadel name-matching ("Cytadela"); null-safe.
        Building[] buildings = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings)
        {
            if (b == null) continue;
            bool isCitadel =
                (b.buildingData != null && b.buildingData.buildingName == "Cytadela") ||
                b.buildingName == "Cytadela";
            if (!isCitadel) continue;
            return b.GetComponent<Health>();
        }
        return null;
    }

    // === Show ===

    void Show()
    {
        if (shown) return;   // fire once
        shown = true;

        // Wybor usera: zapis stanu w momencie przegranej (Wznow wczyta przegrana -> natychmiastowy game over).
        SaveLoadManager.Instance?.SaveOnGameOver();

        // PAUSE everything. uGUI input is timeScale-independent, so the buttons still work at timeScale 0.
        Time.timeScale = 0f;

        EnsureEventSystem();
        BuildUI();
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem (GameOverOverlay)");
        DontDestroyOnLoad(es);
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    // === UI construction (all procedural) ===

    void BuildUI()
    {
        // --- dedicated full-screen Canvas above everything ---
        canvasRoot = new GameObject("GameOverCanvas");
        // NIE DontDestroyOnLoad: overlay ma zniknac przy przeladowaniu sceny (Retry/Exit). Przy zwyklym
        // przegranym (bez zmiany sceny) i tak zostaje; Teardown dodatkowo gasi go natychmiast.

        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;   // draw on top of all existing HUD canvases

        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot.AddComponent<GraphicRaycaster>();

        // --- full-screen dim "grey out" (also eats clicks to anything behind) ---
        var dim = NewUIObject("Dim", canvasRoot.transform);
        var dimImg = dim.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.75f);
        StretchFull(dim.GetComponent<RectTransform>());

        // --- centered card / box ---
        var card = NewUIObject("Card", canvasRoot.transform);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.10f, 0.11f, 0.14f, 0.98f);
        var cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = cardRT.anchorMax = new Vector2(0.5f, 0.5f);
        cardRT.pivot = new Vector2(0.5f, 0.5f);
        cardRT.sizeDelta = new Vector2(520f, 460f);
        cardRT.anchoredPosition = Vector2.zero;

        // thin border accent (a slightly larger image behind the card)
        var border = NewUIObject("Border", canvasRoot.transform);
        var borderImg = border.AddComponent<Image>();
        borderImg.color = new Color(0.6f, 0.18f, 0.18f, 1f);   // dark red accent
        var borderRT = border.GetComponent<RectTransform>();
        borderRT.anchorMin = borderRT.anchorMax = new Vector2(0.5f, 0.5f);
        borderRT.pivot = new Vector2(0.5f, 0.5f);
        borderRT.sizeDelta = new Vector2(528f, 468f);
        borderRT.anchoredPosition = Vector2.zero;
        border.transform.SetSiblingIndex(card.transform.GetSiblingIndex());   // behind the card

        // --- headline ---
        // Pelne polskie diakrytyki (font TMP je renderuje - patrz komentarz klasy).
        var headline = NewText("Headline", card.transform, "PRZEGRAŁEŚ!", 56, FontStyles.Bold,
            new Color(0.92f, 0.30f, 0.30f, 1f), TextAlignmentOptions.Center);
        var headRT = headline.rectTransform;
        headRT.anchorMin = new Vector2(0f, 1f);
        headRT.anchorMax = new Vector2(1f, 1f);
        headRT.pivot = new Vector2(0.5f, 1f);
        headRT.offsetMin = new Vector2(20f, -100f);
        headRT.offsetMax = new Vector2(-20f, -24f);

        // --- subtitle ---
        var subtitle = NewText("Subtitle", card.transform, "Cytadela została zniszczona.", 22, FontStyles.Normal,
            new Color(0.80f, 0.80f, 0.85f, 1f), TextAlignmentOptions.Center);
        var subRT = subtitle.rectTransform;
        subRT.anchorMin = new Vector2(0f, 1f);
        subRT.anchorMax = new Vector2(1f, 1f);
        subRT.pivot = new Vector2(0.5f, 1f);
        subRT.offsetMin = new Vector2(20f, -140f);
        subRT.offsetMax = new Vector2(-20f, -104f);

        // --- stats (multi-line) ---
        var stats = NewText("Stats", card.transform, BuildStatsText(), 22, FontStyles.Normal,
            new Color(0.90f, 0.90f, 0.92f, 1f), TextAlignmentOptions.TopLeft);
        var statsRT = stats.rectTransform;
        statsRT.anchorMin = new Vector2(0f, 0f);
        statsRT.anchorMax = new Vector2(1f, 1f);
        statsRT.pivot = new Vector2(0.5f, 0.5f);
        statsRT.offsetMin = new Vector2(40f, 90f);    // leave room for buttons at the bottom
        statsRT.offsetMax = new Vector2(-40f, -150f);

        // --- buttons (side by side, anchored to the card bottom) ---
        // Pelne polskie etykiety.
        MakeButton(card.transform, "Powtórz rozgrywkę",
            new Color(0.20f, 0.45f, 0.25f, 1f), new Vector2(-118f, 46f), OnRetry);
        MakeButton(card.transform, "Wyjdź do menu",
            new Color(0.40f, 0.22f, 0.22f, 1f), new Vector2(118f, 46f), OnExit);
    }

    // === Stats text (null-safe; OMIT any line whose source is missing  -  never NRE) ===

    static string BuildStatsText()
    {
        var sb = new StringBuilder();

        // Days survived  -  DayNightCycle.DayNumber.
        var dnc = DayNightCycle.Instance;
        if (dnc != null)
            sb.AppendLine($"Przetrwane dni: {dnc.DayNumber}");

        // Raids  -  RaidConfig.RaidNumber is the 1-based number of the LAST raid started (the lethal one).
        // Raids the colony actually survived = that number minus the fatal one (clamped >= 0).
        var rc = RaidConfig.Instance;
        if (rc != null)
        {
            int survived = Mathf.Max(0, rc.RaidNumber - 1);
            sb.AppendLine($"Odparte najazdy: {survived}");
            sb.AppendLine($"Numer ostatniego najazdu: {rc.RaidNumber}");
        }

        // Population  -  PopulationManager (free + assigned snapshot).
        var pm = PopulationManager.Instance;
        if (pm != null)
        {
            sb.AppendLine($"Populacja (wolni/max): {pm.currentPopulation}/{pm.maxPopulation}");
            sb.AppendLine($"Wojownicy: {pm.Warriors}   Robotnicy: {pm.Workers}");
        }

        // Resources  -  ResourceManager.
        var res = ResourceManager.Instance;
        if (res != null)
        {
            sb.AppendLine($"Drewno: {res.drewno}   Kamień: {res.kamien}");
            sb.AppendLine($"Zboże: {res.zboze}   Chleb: {res.chleb}");
        }

        // NOTE: "Pokonani wrogowie" (enemies defeated) is intentionally OMITTED  -  no cumulative kill
        // counter exists in the project (UnitRegistry tracks only LIVE units). Adding one would require
        // editing existing files, which this self-contained overlay must not do.

        if (sb.Length == 0)
            sb.AppendLine("(brak danych do podsumowania)");

        return sb.ToString().TrimEnd();
    }

    // === Button actions ===

    void OnRetry()
    {
        // Reset timeScale FIRST (or the reloaded scene starts frozen), then reload the CURRENT scene.
        Time.timeScale = 1f;
        Teardown();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnExit()
    {
        Time.timeScale = 1f;
        Teardown();

        if (CanLoadScene(MenuSceneName))
        {
            SceneManager.LoadScene(MenuSceneName);
        }
        else
        {
            // TODO: if the menu scene is ever renamed/removed from Build Settings, update MenuSceneName.
            // Fallback keeps the button alive instead of crashing on a missing scene.
            Debug.LogWarning($"GameOverOverlay: scena menu \"{MenuSceneName}\" niedostepna w Build Settings  -  laduje scene 0 (fallback).");
            SceneManager.LoadScene(0);
        }
    }

    void Teardown()
    {
        // SetActive(false) chowa overlay NATYCHMIAST (synchronicznie). Sam Destroy jest odroczony do konca
        // klatki i przy LoadScene potrafil zostawic widoczny panel w nowej scenie. Najpierw gasimy, potem niszczymy.
        if (canvasRoot != null)
        {
            canvasRoot.SetActive(false);
            Destroy(canvasRoot);
        }
        canvasRoot = null;
        shown = false;
    }

    static bool CanLoadScene(string sceneName)
    {
        return SceneUtility.GetBuildIndexByScenePath(sceneName) >= 0
            || Application.CanStreamedLevelBeLoaded(sceneName);
    }

    // === Small UI helpers ===

    static GameObject NewUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, float size,
        FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = NewUIObject(name, parent);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.richText = true;
        // Word wrapping is on by default in TMP; we omit the (deprecated in uGUI 2.0) enableWordWrapping
        // setter to avoid a build warning. Behavior is identical.
        // tmp.font defaults to TMP_Settings.defaultFontAsset (LiberationSans SDF) when left null - fine.
        return tmp;
    }

    void MakeButton(Transform parent, string label, Color bg, Vector2 anchoredPos, System.Action onClick)
    {
        var go = NewUIObject("Button_" + label, parent);
        var img = go.AddComponent<Image>();
        img.color = bg;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(220f, 56f);
        rt.anchoredPosition = anchoredPos;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
        colors.fadeDuration = 0.05f;
        btn.colors = colors;
        btn.onClick.AddListener(() => onClick());

        var txt = NewText("Label", go.transform, label, 22, FontStyles.Bold, Color.white,
            TextAlignmentOptions.Center);
        StretchFull(txt.rectTransform);
    }
}
