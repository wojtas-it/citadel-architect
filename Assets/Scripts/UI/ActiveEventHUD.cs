using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// P4 fix — STALY pasek aktywnego zdarzenia u gory: "Nazwa: Xs". Pokazuje sie gdy trwa zdarzenie z realnym
/// czasem (Susza/Zaraza/Snieżyca...). Raid (bez timera) -> "NAJAZD!". Zdarzenia natychmiastowe (Duration 0)
/// nie pojawiaja sie tu (znikaja od razu — maja swoj toast w NotificationBanner).
///
/// Self-bootstrap PERSISTENT + wlasny Canvas (sortingOrder 31000). Polls GameEventSystem. Plik UTF-8.
/// </summary>
public class ActiveEventHUD : MonoBehaviour
{
    public static ActiveEventHUD Instance { get; private set; }

    GameObject canvasRoot;
    TextMeshProUGUI label;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("ActiveEventHUD");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ActiveEventHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        TryBuild();
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { DestroyUI(); TryBuild(); }

    void TryBuild()
    {
        if (DayNightCycle.Instance == null) return;   // menu
        if (canvasRoot != null) return;
        BuildUI();
    }

    void DestroyUI()
    {
        if (canvasRoot != null) { Destroy(canvasRoot); canvasRoot = null; }
        label = null;
    }

    void BuildUI()
    {
        canvasRoot = new GameObject("ActiveEventCanvas");
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var scaler = canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var go = new GameObject("ActiveEventLabel");
        go.transform.SetParent(canvasRoot.transform, false);
        label = go.AddComponent<TextMeshProUGUI>();
        label.fontSize = 26f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.95f, 0.55f, 0.30f, 1f);
        label.alignment = TextAlignmentOptions.Top;
        label.raycastTarget = false;
        var rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(560f, 34f);
        rt.anchoredPosition = new Vector2(0f, -98f);   // pod sezonem (-34), nad banerami (-150)
        go.SetActive(false);
    }

    void Update()
    {
        if (label == null) return;

        var ges = GameEventSystem.Instance;
        if (ges == null || !ges.isEventActive)
        {
            if (label.gameObject.activeSelf) label.gameObject.SetActive(false);
            return;
        }

        string name = ges.currentEventName;
        float rem = ges.eventTimeRemaining;

        string text;
        if (name == "Najazd") text = "NAJAZD!";
        else if (rem > 0.5f) text = $"{name}: {Mathf.CeilToInt(rem)}s";
        else text = name;

        label.text = text;
        if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
    }
}
