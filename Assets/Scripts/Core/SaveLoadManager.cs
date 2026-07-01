using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using CitadelArchitect.Scenarios;

/// <summary>
/// P6 — ORCHESTRATOR zapisu/wczytywania. Self-bootstrap PERSISTENT (wzorzec SurvivalManager).
///
/// ZAPIS: autozapis o switcie (OnPhaseChanged -> Day), poza raidem, tylko w trwajacej grze (citadela
/// postawiona). Plus reczny ManualSave() z menu pauzy (blokowany podczas najazdu). Slot = per scenariusz.
///
/// WCZYTANIE (handshake): menu ustawia PendingLoadScenarioId + LoadScene("GameScene"). Po zaladowaniu
/// sceny czekamy az gameplay bedzie gotowy (DayNightCycle + GridManager) ORAZ ScenarioApplier zaseeduje
/// scenariusz (ScenarioApplier.AppliedThisScene) — dopiero potem NADPISUJEMY stan zapisem (ApplyLoad).
///
/// ODBUDOWA: zasoby -> targetDays -> dzien (sezon wylicza sie sam) -> budynki (BuildingSystem.Reconstruct
/// Building, reuzywa logike Domow/produkcji) -> HP/poziom -> bonus populacji (Przybysze) -> przypisanie
/// pracownikow (AssignOne + ActivateOne wymusza produkcje bez czekania na fizycznego osadnika) -> cele ->
/// kadencja raidow. SettlerRegistry sam odtwarza fizycznych cywili pod liczniki populacji.
/// </summary>
public class SaveLoadManager : MonoBehaviour
{
    public static SaveLoadManager Instance { get; private set; }

    /// <summary>Ustawiane z menu PRZED LoadScene. null/empty = nowa gra (bez wczytywania).</summary>
    public static string PendingLoadScenarioId;

    bool subscribed;
    bool loadHandled;
    SaveGame pendingSave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SaveLoadManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SaveLoadManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; EnsureSubscribed(); }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; Unsubscribe(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // =========================================================================================
    // Menu API (wolane z MainMenuUI)
    // =========================================================================================

    /// <summary>Nowa gra na scenariuszu: kasuje jego zapis (swiezy start) i laduje GameScene.</summary>
    public static void StartNewGame(ScenarioData s)
    {
        PendingLoadScenarioId = null;
        if (s != null)
        {
            SaveSystem.Delete(s.id);
            ScenarioManager.EnsureExists().Selected = s;
        }
        SceneManager.LoadScene(MainMenuUI.GameplaySceneName);
    }

    /// <summary>Wznow: zaznacz scenariusz do wczytania i zaladuj GameScene (ApplyLoad po gotowosci sceny).</summary>
    public static void StartLoad(ScenarioData s)
    {
        if (s == null) return;
        PendingLoadScenarioId = s.id;
        ScenarioManager.EnsureExists().Selected = s;
        SceneManager.LoadScene(MainMenuUI.GameplaySceneName);
    }

    // =========================================================================================
    // Scene lifecycle / load handshake
    // =========================================================================================

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        loadHandled = false;
        pendingSave = null;
        subscribed = false;
        EnsureSubscribed();

        if (!string.IsNullOrEmpty(PendingLoadScenarioId))
        {
            pendingSave = SaveSystem.Load(PendingLoadScenarioId);
            if (pendingSave == null)
                Debug.LogWarning($"SaveLoadManager: brak/uszkodzony zapis '{PendingLoadScenarioId}' — nowa gra.");
            PendingLoadScenarioId = null;   // skonsumowane
        }
    }

    void Update()
    {
        EnsureSubscribed();

        if (loadHandled || pendingSave == null) return;
        if (DayNightCycle.Instance == null || GridManager.Instance == null) return;
        if (!ScenarioApplier.AppliedThisScene) return;   // pozwol scenariuszowi zaseedowac NAJPIERW

        ApplyLoad(pendingSave);
        pendingSave = null;
        loadHandled = true;
    }

    void EnsureSubscribed()
    {
        if (subscribed) return;
        if (DayNightCycle.Instance == null) return;
        DayNightCycle.Instance.OnPhaseChanged += HandlePhaseChanged;
        subscribed = true;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        if (DayNightCycle.Instance != null)
            DayNightCycle.Instance.OnPhaseChanged -= HandlePhaseChanged;
        subscribed = false;
    }

    // =========================================================================================
    // Save triggers
    // =========================================================================================

    void HandlePhaseChanged(DayNightCycle.Phase phase)
    {
        if (phase != DayNightCycle.Phase.Day) return;   // swit = nowy dzien
        if (!IsPlaying() || RaidActive()) return;
        if (pendingSave != null && !loadHandled) return;   // jeszcze nie wczytano -> nie nadpisuj
        SaveNow(false);
    }

    /// <summary>Reczny zapis z menu pauzy. Blokowany podczas najazdu / przed startem gry.</summary>
    public void ManualSave()
    {
        if (!IsPlaying()) { NotificationBanner.Show("Nie można teraz zapisać.", NotificationBanner.Bad); return; }
        if (RaidActive()) { NotificationBanner.Show("Nie można zapisać podczas najazdu.", NotificationBanner.Bad); return; }
        SaveNow(true);
    }

    /// <summary>
    /// Zapis w momencie PRZEGRANEJ (wybor usera). BEZ guardow Playing/raid — przegrana moze nastapic w
    /// trakcie najazdu. Zapisuje dokladny stan (Cytadela 0 HP / morale 0), wiec Wznow wczyta przegrana =
    /// natychmiastowy game over (swiadoma decyzja). Wolane z GameOverOverlay.Show().
    /// </summary>
    public void SaveOnGameOver()
    {
        if (DayNightCycle.Instance == null) return;   // tylko w scenie gry
        SaveSystem.Save(Capture());
        Debug.Log("SaveLoadManager: zapis po przegranej.");
    }

    static bool IsPlaying()
        => GameManager.Instance != null && GameManager.Instance.currentState == GameManager.GameState.Playing;

    static bool RaidActive()
        => GameEventSystem.Instance != null && GameEventSystem.Instance.IsActive<RaidEvent>();

    void SaveNow(bool manual)
    {
        SaveSystem.Save(Capture());
        if (manual) NotificationBanner.Show("Gra zapisana.", NotificationBanner.Good);
        else Debug.Log("SaveLoadManager: autozapis (świt).");
    }

    // =========================================================================================
    // Capture
    // =========================================================================================

    SaveGame Capture()
    {
        var s = new SaveGame();
        s.scenarioId = ScenarioManager.Current != null ? ScenarioManager.Current.id : "default";
        s.day = DayNightCycle.Instance != null ? DayNightCycle.Instance.DayNumber : 1;
        s.targetDays = WinConditionManager.Instance != null ? WinConditionManager.Instance.TargetDays : 365;

        var rm = ResourceManager.Instance;
        if (rm != null)
        {
            s.drewno = rm.drewno; s.kamien = rm.kamien; s.zboze = rm.zboze;
            s.chleb = rm.chleb; s.jagody = rm.jagody; s.piwo = rm.piwo;
        }

        var pm = PopulationManager.Instance;
        if (pm != null) { s.maxPopulation = pm.maxPopulation; s.morale = pm.morale; }

        Building[] all = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in all)
        {
            if (b == null) continue;
            var bs = new BuildingSave();
            bs.name = (b.buildingData != null && !string.IsNullOrEmpty(b.buildingData.buildingName))
                ? b.buildingData.buildingName : b.buildingName;
            bs.x = b.gridX;
            bs.y = b.gridY;
            var ws = b.GetComponent<WorkerSlots>();
            bs.assignedWorkers = ws != null ? ws.assignedWorkers : 0;
            bs.koszaryLevel = ws != null ? ws.level : 1;
            var h = b.GetComponent<Health>();
            bs.currentHP = h != null ? h.CurrentHP : -1;
            s.buildings.Add(bs);
        }

        if (ObjectiveManager.Instance != null)
            s.objectives = ObjectiveManager.Instance.CaptureForSave(out s.nextObjectiveDay);

        var rs = Object.FindFirstObjectByType<RaidScheduler>();
        if (rs != null) { s.nextRaidDay = rs.NextRaidDay; s.autoRaidCount = rs.AutoRaidCount; s.currentInterval = rs.CurrentInterval; }
        if (RaidConfig.Instance != null) s.raidNumber = RaidConfig.Instance.RaidNumber;

        return s;
    }

    // =========================================================================================
    // Restore
    // =========================================================================================

    void ApplyLoad(SaveGame s)
    {
        // 1) zasoby (nadpisz startowe scenariusza)
        if (ResourceManager.Instance != null)
            ResourceManager.Instance.RestoreAll(s.drewno, s.kamien, s.zboze, s.chleb, s.jagody, s.piwo);

        // 2) warunek zwyciestwa
        if (WinConditionManager.Instance != null)
            WinConditionManager.Instance.SetTargetDays(s.targetDays);

        // 3) dzien -> sezon wylicza sie sam (SeasonManager.Recompute z DayNumber; startSeason ustawil ScenarioApplier)
        if (DayNightCycle.Instance != null)
            DayNightCycle.Instance.SetDayNumber(s.day);

        // 4) budynki — odbuduj i zapamietaj referencje (do przypisania pracownikow)
        var bsys = Object.FindFirstObjectByType<BuildingSystem>();
        var rebuilt = new List<KeyValuePair<BuildingSave, Building>>();
        if (bsys != null)
        {
            bsys.CancelPlacementForLoad();
            foreach (var bsv in s.buildings)
            {
                Building b = bsys.ReconstructBuilding(bsv.name, bsv.x, bsv.y);
                if (b == null) continue;
                rebuilt.Add(new KeyValuePair<BuildingSave, Building>(bsv, b));

                // HP (np. uszkodzona Cytadela)
                if (bsv.currentHP >= 0)
                {
                    var h = b.GetComponent<Health>();
                    if (h != null)
                    {
                        int cur = h.CurrentHP;
                        if (bsv.currentHP < cur) h.TakeDamage(cur - bsv.currentHP);
                        else if (bsv.currentHP > cur) h.Heal(bsv.currentHP - cur);
                    }
                }

                // poziom Koszar
                var ws = b.GetComponent<WorkerSlots>();
                if (ws != null)
                {
                    int guard = 0;
                    while (ws.level < bsv.koszaryLevel && ws.CanLevelUp && guard++ < 10)
                        ws.LevelUp();
                }
            }
        }
        else
        {
            Debug.LogWarning("SaveLoadManager: brak BuildingSystem — nie odtworzono budynków.");
        }

        // 5) populacja: bonus ponad to co daja budynki (Przybysze) + morale
        if (PopulationManager.Instance != null)
        {
            int derivedMax = PopulationManager.Instance.maxPopulation;
            int delta = s.maxPopulation - derivedMax;
            if (delta > 0) PopulationManager.Instance.AddMaxPopulation(delta);
            PopulationManager.Instance.SetMorale(s.morale);
        }

        // 6) pracownicy: przypisz + wymus aktywacje produkcji (bez czekania na fizycznego osadnika)
        foreach (var pair in rebuilt)
        {
            int want = pair.Key.assignedWorkers;
            if (want <= 0) continue;
            var ws = pair.Value.GetComponent<WorkerSlots>();
            if (ws == null) continue;
            for (int i = 0; i < want; i++) ws.AssignOne();
            for (int i = 0; i < want; i++) ws.ActivateOne();
        }

        // 7) cele dynamiczne (P4)
        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.RestoreFromSave(s.objectives, s.nextObjectiveDay);

        // 8) kadencja raidow
        var rs = Object.FindFirstObjectByType<RaidScheduler>();
        if (rs != null) rs.RestoreState(s.nextRaidDay, s.autoRaidCount, s.currentInterval);
        if (RaidConfig.Instance != null) RaidConfig.Instance.SetRaidNumber(s.raidNumber);

        NotificationBanner.Show($"Wczytano grę — Dzień {s.day}.", NotificationBanner.Good);
        Debug.Log($"SaveLoadManager: wczytano scenariusz '{s.scenarioId}', dzień {s.day}, budynków {rebuilt.Count}.");
    }
}
