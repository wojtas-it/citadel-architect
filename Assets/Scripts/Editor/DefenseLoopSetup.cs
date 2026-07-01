// Phase 1..13 "Defense Loop" one-click scene setup (editor-only tooling).
//
// WHAT THIS IS
//   A single static editor class exposed under Tools > Citadel that builds, idempotently, the
//   ScriptableObject assets, manager GameObjects, Citadel HP bar and raid HUD needed for the
//   defense loop. The human runs the menu ONCE instead of ~40 manual inspector steps. The script
//   edits the *currently open scene at run time* (when the menu is clicked) — it never edits .unity
//   YAML directly.
//
// DESIGN RULES (see docs/AUTOSETUP-README.md)
//   - IDEMPOTENT: every create step FINDS-OR-CREATEs (by GameObject name / asset path). Re-running
//     the menu must not duplicate objects or assets.
//   - GRACEFUL: each logical group is wrapped in try/catch; one failing group logs an error and the
//     rest continue. Things that can only exist after the human places Cytadela/Koszary at runtime
//     (Citadel HP bar, Koszary panel buttons) are detected and SKIPPED-with-a-log, never crash.
//   - PRIVATE [SerializeField] fields are written through SerializedObject/FindProperty(exactName).
//     Public fields are assigned directly. Field names were read from source, not guessed.
//
// Compile this clean FIRST, then run Tools > Citadel > Setup Defense Loop, then Ctrl+S.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace CitadelArchitect.EditorTools
{
    public static class DefenseLoopSetup
    {
        // Folder where EnemyData ScriptableObjects live (mirrors Buildings/Data convention).
        const string EnemyDataFolder = "Assets/Scripts/Units/Data";

        // Running tallies for the end-of-run summary.
        static readonly List<string> _created = new List<string>();
        static readonly List<string> _existing = new List<string>();
        static readonly List<string> _skipped = new List<string>();

        // ============================================================================================
        //  MENU ITEMS
        // ============================================================================================

        [MenuItem("Tools/Citadel/Setup Defense Loop", priority = 0)]
        public static void SetupAll()
        {
            ResetTallies();
            RunGroup("A. EnemyData assets", SetupEnemyDataAssetsInternal);
            RunGroup("B. Manager GameObjects", SetupManagersInternal);
            RunGroup("C. Citadel HP bar + RaidLogReporter", SetupCitadelInternal);
            RunGroup("D. Raid UI", SetupRaidUiInternal);
            RunGroup("E. Koszary panel buttons", SetupKoszaryPanelButtonsInternal);
            Finish("Setup Defense Loop");
        }

        [MenuItem("Tools/Citadel/Setup Enemy Data Assets", priority = 20)]
        public static void SetupEnemyDataAssetsMenu()
        {
            ResetTallies();
            RunGroup("A. EnemyData assets", SetupEnemyDataAssetsInternal);
            Finish("Setup Enemy Data Assets");
        }

        [MenuItem("Tools/Citadel/Setup Scene Objects", priority = 21)]
        public static void SetupSceneObjectsMenu()
        {
            ResetTallies();
            RunGroup("B. Manager GameObjects", SetupManagersInternal);
            RunGroup("C. Citadel HP bar + RaidLogReporter", SetupCitadelInternal);
            Finish("Setup Scene Objects");
        }

        [MenuItem("Tools/Citadel/Setup Raid UI", priority = 22)]
        public static void SetupRaidUiMenu()
        {
            ResetTallies();
            // Citadel lookup first so RaidLogReporter can be wired in the UI group.
            RunGroup("C. Citadel HP bar + RaidLogReporter", SetupCitadelInternal);
            RunGroup("D. Raid UI", SetupRaidUiInternal);
            RunGroup("E. Koszary panel buttons", SetupKoszaryPanelButtonsInternal);
            Finish("Setup Raid UI");
        }

        // ============================================================================================
        //  GROUP A — EnemyData ScriptableObject assets (Wilk / Lucznik / Miecznik)
        // ============================================================================================

        static void SetupEnemyDataAssetsInternal()
        {
            EnsureFolder(EnemyDataFolder);

            // Wilk  — HP15 / dmg3 / speed0.4 / atk1   / range1 / melee  / shape0 (Square)   / label "wilk"
            CreateEnemyDataIfMissing(
                fileName: "Wilk", enemyName: "Wilk", label: "wilk",
                maxHP: 15, damage: 3, attackInterval: 1f, attackRange: 1, isRanged: false,
                speed: 0.4f, shape: EnemyShape.Square);

            // Lucznik — HP20 / dmg5 / speed0.6 / atk2 / range4 / RANGED / shape1 (Triangle) / label "łucznik"
            CreateEnemyDataIfMissing(
                fileName: "Lucznik", enemyName: "Łucznik", label: "łucznik",
                maxHP: 20, damage: 5, attackInterval: 2f, attackRange: 4, isRanged: true,
                speed: 0.6f, shape: EnemyShape.Triangle);

            // Miecznik — HP30 / dmg7 / speed0.8 / atk1.5 / range1 / melee / shape2 (Diamond) / label "tank"
            CreateEnemyDataIfMissing(
                fileName: "Miecznik", enemyName: "Miecznik", label: "tank",
                maxHP: 30, damage: 7, attackInterval: 1.5f, attackRange: 1, isRanged: false,
                speed: 0.8f, shape: EnemyShape.Diamond);

            AssetDatabase.SaveAssets();
        }

        static EnemyData CreateEnemyDataIfMissing(
            string fileName, string enemyName, string label,
            int maxHP, int damage, float attackInterval, int attackRange, bool isRanged,
            float speed, EnemyShape shape)
        {
            string path = $"{EnemyDataFolder}/{fileName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (existing != null)
            {
                _existing.Add($"EnemyData '{fileName}'");
                return existing;
            }

            var so = ScriptableObject.CreateInstance<EnemyData>();
            // EnemyData fields are all PUBLIC -> direct assignment (read from EnemyData.cs).
            so.enemyName = enemyName;
            so.label = label;
            so.maxHP = maxHP;
            so.damage = damage;
            so.attackInterval = attackInterval;
            so.attackRange = attackRange;
            so.isRanged = isRanged;
            so.speed = speed;
            so.color = Color.red;          // all enemies are RED (D-03)
            so.shape = shape;

            AssetDatabase.CreateAsset(so, path);
            _created.Add($"EnemyData '{fileName}' ({path})");
            return so;
        }

        static EnemyData LoadEnemyData(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<EnemyData>($"{EnemyDataFolder}/{fileName}.asset");
        }

        // ============================================================================================
        //  GROUP B — Manager GameObjects
        // ============================================================================================

        static void SetupManagersInternal()
        {
            // --- SettlerRegistry: homelessFallbackCell=(-1,-1), settlersPerFrame=6, verboseLog=true ---
            {
                var go = FindOrCreateGameObject("SettlerRegistry");
                var comp = GetOrAddComponent<SettlerRegistry>(go);
                var so = new SerializedObject(comp);
                SetVector2Int(so, "homelessFallbackCell", new Vector2Int(-1, -1));
                SetInt(so, "settlersPerFrame", 6);
                SetBool(so, "verboseLog", true);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // --- RaidConfig + RaidScheduler on a shared "RaidManager" GameObject ---
            GameObject raidGo = FindOrCreateGameObject("RaidManager");

            // RaidConfig: fallbackType=Wilk + mixSchedule (4 brackets). All target fields are private.
            {
                var cfg = GetOrAddComponent<RaidConfig>(raidGo);
                var wilk = LoadEnemyData("Wilk");
                var lucznik = LoadEnemyData("Lucznik");
                var miecznik = LoadEnemyData("Miecznik");

                var so = new SerializedObject(cfg);

                var fallback = so.FindProperty("fallbackType");
                if (fallback != null && fallback.objectReferenceValue == null && wilk != null)
                    fallback.objectReferenceValue = wilk;

                // Build mixSchedule only if empty, so a human-tuned schedule is never clobbered (idempotent).
                var mix = so.FindProperty("mixSchedule");
                if (mix != null && mix.arraySize == 0)
                {
                    // RaidConfig.RaidMix { int fromRaidNumber; TypeWeight[] weights }
                    // RaidConfig.TypeWeight { EnemyData type; float weight }
                    // Fix 3: raid #1 already shows VARIETY (not single-type) but stays easy -- Wilk-heavy.
                    // HP budget at raid 1 (~60) keeps it small; the 70/20/10 mix just avoids "all wilki".
                    BuildMixBracket(mix, 0, fromRaid: 1,
                        (wilk, 70f), (lucznik, 20f), (miecznik, 10f));
                    BuildMixBracket(mix, 1, fromRaid: 3,
                        (wilk, 50f), (lucznik, 30f), (miecznik, 20f));
                    BuildMixBracket(mix, 2, fromRaid: 5,
                        (wilk, 40f), (lucznik, 35f), (miecznik, 25f));
                    BuildMixBracket(mix, 3, fromRaid: 7,
                        (wilk, 25f), (lucznik, 40f), (miecznik, 35f));
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // RaidScheduler: leave inspector defaults (graceDays=3, firstInterval=3, minInterval=1,
            // speedUpEveryNRaids=2 — all set in the field initializers). Just ensure the component exists.
            GetOrAddComponent<RaidScheduler>(raidGo);

            // --- FlagPlacement (singleton, default tunables) ---
            {
                var go = FindOrCreateGameObject("FlagPlacement");
                GetOrAddComponent<FlagPlacement>(go);
            }

            // --- CivilianRaidController (singleton, default poll interval) ---
            {
                var go = FindOrCreateGameObject("CivilianRaidController");
                GetOrAddComponent<CivilianRaidController>(go);
            }

            // --- SceneLoader (used by GameOverPanel) ---
            {
                var loader = UnityEngine.Object.FindFirstObjectByType<SceneLoader>();
                if (loader == null)
                {
                    var go = FindOrCreateGameObject("SceneLoader");
                    GetOrAddComponent<SceneLoader>(go);
                }
                else _existing.Add("SceneLoader (component)");
            }
        }

        // Writes one RaidMix into mixSchedule[index] with the given (type, weight) pairs.
        static void BuildMixBracket(SerializedProperty mixArray, int index, int fromRaid,
            params (EnemyData type, float weight)[] pairs)
        {
            if (mixArray.arraySize <= index) mixArray.arraySize = index + 1;
            var elem = mixArray.GetArrayElementAtIndex(index);

            var fromProp = elem.FindPropertyRelative("fromRaidNumber");
            if (fromProp != null) fromProp.intValue = fromRaid;

            var weights = elem.FindPropertyRelative("weights");
            if (weights == null) return;
            weights.arraySize = pairs.Length;
            for (int i = 0; i < pairs.Length; i++)
            {
                var tw = weights.GetArrayElementAtIndex(i);
                var typeProp = tw.FindPropertyRelative("type");
                var weightProp = tw.FindPropertyRelative("weight");
                if (typeProp != null) typeProp.objectReferenceValue = pairs[i].type;
                if (weightProp != null) weightProp.floatValue = pairs[i].weight;
            }
        }

        // ============================================================================================
        //  GROUP C — Citadel HP bar + (cache for) RaidLogReporter wiring
        // ============================================================================================

        // Cached within one menu run so the Raid-UI group can wire RaidLogReporter to the same Health.
        static Health _citadelHealth;
        static Transform _citadelTransform;
        static SpriteRenderer _citadelRenderer;

        static void SetupCitadelInternal()
        {
            _citadelHealth = null;
            _citadelTransform = null;
            _citadelRenderer = null;

            GameObject citadel = FindCitadel();
            if (citadel == null)
            {
                _skipped.Add("CitadelHealthBar — Cytadela not found in scene. Place Cytadela in Play setup (it is spawned at runtime), then run Tools > Citadel > Setup Scene Objects again; the HP bar attaches to the Citadel GO.");
                return;
            }

            _citadelHealth = citadel.GetComponent<Health>();
            _citadelTransform = citadel.transform;
            _citadelRenderer = citadel.GetComponent<SpriteRenderer>();

            // Attach CitadelHealthBar to the Citadel GameObject and wire its private fields.
            var bar = citadel.GetComponent<CitadelHealthBar>();
            bool created = bar == null;
            if (bar == null) bar = Undo.AddComponent<CitadelHealthBar>(citadel);

            var so = new SerializedObject(bar);
            SetObjectRef(so, "citadelHealth", _citadelHealth);
            SetObjectRef(so, "citadelTransform", _citadelTransform);
            SetObjectRef(so, "citadelRenderer", _citadelRenderer);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (created) _created.Add("CitadelHealthBar on Cytadela (Health/transform/renderer wired)");
            else _existing.Add("CitadelHealthBar on Cytadela (re-wired)");
        }

        // ============================================================================================
        //  GROUP D — Raid UI (Canvas + EventSystem + HUD widgets)
        // ============================================================================================

        static void SetupRaidUiInternal()
        {
            Canvas canvas = FindOrCreateCanvas();
            EnsureEventSystem();

            // RaidCounter (top-left): TMP label + RaidCounterDisplay (label + root).
            {
                var root = FindOrCreateUiChild(canvas.transform, "RaidCounter");
                SetRect(root.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(140f, -40f), new Vector2(260f, 48f));
                var tmp = FindOrCreateTmp(root.transform, "RaidCounter_Label", "Wrogowie: 0 | Obrońcy: 0", 24,
                    TextAlignmentOptions.Left);
                StretchFull(tmp.rectTransform);
                var disp = GetOrAddComponent<RaidCounterDisplay>(root);
                var so = new SerializedObject(disp);
                SetObjectRef(so, "label", tmp);
                SetObjectRef(so, "root", root);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // RaidWarning (big centered): TMP + RaidWarningDisplay (label, root, fallbackWarningSeconds).
            {
                var root = FindOrCreateUiChild(canvas.transform, "RaidWarning");
                SetRect(root.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 160f), new Vector2(900f, 120f));
                var tmp = FindOrCreateTmp(root.transform, "RaidWarning_Label", "NADCIĄGA NAJAZD! 4s", 56,
                    TextAlignmentOptions.Center);
                tmp.color = Color.red;
                StretchFull(tmp.rectTransform);
                var disp = GetOrAddComponent<RaidWarningDisplay>(root);
                var so = new SerializedObject(disp);
                SetObjectRef(so, "label", tmp);
                SetObjectRef(so, "root", root);
                SetFloat(so, "fallbackWarningSeconds", 4f);
                so.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false); // RaidWarningDisplay.Awake hides root anyway; keep it inactive in the editor too.
            }

            // PopulationRoles (top-right): TMP + PopulationRolesDisplay (rolesText).
            {
                var root = FindOrCreateUiChild(canvas.transform, "PopulationRoles");
                SetRect(root.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-230f, -40f), new Vector2(440f, 48f));
                var tmp = FindOrCreateTmp(root.transform, "PopulationRoles_Label",
                    "Wolni: 0 / 0 | Wojownicy: 0 | Pracownicy: 0 | Ranni: 0", 20, TextAlignmentOptions.Right);
                StretchFull(tmp.rectTransform);
                var disp = GetOrAddComponent<PopulationRolesDisplay>(root);
                var so = new SerializedObject(disp);
                SetObjectRef(so, "rolesText", tmp);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // GameOver panel: fullscreen dim Image + label + Restart/Menu buttons. Starts inactive.
            SetupGameOverPanel(canvas);

            // RaidLogReporter on the RaidManager GameObject; wire citadelHealth if the Citadel was found.
            {
                GameObject raidGo = FindOrCreateGameObject("RaidManager");
                var reporter = GetOrAddComponent<RaidLogReporter>(raidGo);
                var so = new SerializedObject(reporter);
                if (_citadelHealth != null) SetObjectRef(so, "citadelHealth", _citadelHealth);
                SetFloat(so, "threatThreshold", 0.5f);
                SetBool(so, "alsoLogWarriorDeath", false);
                so.ApplyModifiedPropertiesWithoutUndo();
                if (_citadelHealth == null)
                    _skipped.Add("RaidLogReporter.citadelHealth — Cytadela not found; wire it at runtime, or re-run after placing Cytadela.");
            }
        }

        static void SetupGameOverPanel(Canvas canvas)
        {
            var panel = FindOrCreateUiChild(canvas.transform, "GameOverPanel");

            // Full-screen stretch.
            StretchFull(panel.GetComponent<RectTransform>());

            // Dim background Image (raycast target ON so it blocks clicks behind it).
            var bg = panel.GetComponent<Image>();
            if (bg == null) bg = panel.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.75f);
            bg.raycastTarget = true;

            // Title label.
            var title = FindOrCreateTmp(panel.transform, "GameOver_Label", "KONIEC GRY\nCytadela padła", 56,
                TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 140f), new Vector2(900f, 180f));
            title.color = Color.white;

            // Buttons.
            var restartBtn = FindOrCreateButton(panel.transform, "RestartButton", "Restart scenariusza",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(360f, 64f));
            var menuBtn = FindOrCreateButton(panel.transform, "MenuButton", "Powrót do menu",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(360f, 64f));

            // GameOverPanel component + wiring (panelRoot + sceneLoader are private SerializeFields).
            var comp = GetOrAddComponent<GameOverPanel>(panel);
            var so = new SerializedObject(comp);
            SetObjectRef(so, "panelRoot", panel);
            var loader = UnityEngine.Object.FindFirstObjectByType<SceneLoader>();
            if (loader != null) SetObjectRef(so, "sceneLoader", loader);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Persistent onClick listeners -> GameOverPanel.OnClickRestart / OnClickMenu (both public; idempotent rewire).
            WirePersistentClick(restartBtn, comp, GameOverClick.Restart);
            WirePersistentClick(menuBtn, comp, GameOverClick.Menu);

            panel.SetActive(false); // GameOverPanel.Awake hides it; keep inactive in the editor too.
        }

        enum GameOverClick { Restart, Menu }

        static void WirePersistentClick(Button button, GameOverPanel target, GameOverClick which)
        {
            if (button == null || target == null) return;
            // Clear existing persistent calls so re-running does not stack duplicate listeners.
            int n = button.onClick.GetPersistentEventCount();
            for (int i = n - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(button.onClick, i);

            if (which == GameOverClick.Restart)
                UnityEventTools.AddPersistentListener(button.onClick, target.OnClickRestart);
            else
                UnityEventTools.AddPersistentListener(button.onClick, target.OnClickMenu);
        }

        // ============================================================================================
        //  GROUP E — Koszary panel buttons (Phase 12 Trenuj + Phase 5 Flaga)
        // ============================================================================================

        static void SetupKoszaryPanelButtonsInternal()
        {
            var panelCtrl = UnityEngine.Object.FindFirstObjectByType<BuildingPanelController>(FindObjectsInactive.Include);
            if (panelCtrl == null)
            {
                // Fix 4: auto-create a full BuildingPanelController host so the Trenuj/Flaga buttons are ALWAYS
                // wired, instead of silently skipping when the human has not built the assignment panel yet.
                // Reuses the existing UI helpers (Canvas + buttons + TMP). All BuildingPanelController fields
                // are private SerializeFields -> wired via SerializedObject below. The controller wires its
                // own onClick handlers + Show/Hide at runtime; we only create + serialize the references.
                panelCtrl = CreateBuildingPanelController();
            }

            var so = new SerializedObject(panelCtrl);

            // Anchor new children under the panelRoot if it is set, else under the controller's own transform.
            Transform parent = panelCtrl.transform;
            var panelRootProp = so.FindProperty("panelRoot");
            if (panelRootProp != null && panelRootProp.objectReferenceValue is GameObject pr && pr != null)
                parent = pr.transform;

            // Trenuj button (Phase 12). BuildingPanelController.Show() wires onClick to its OWN private
            // OnTrainClicked handler at runtime — so we only create + serialize the reference here.
            var trainBtn = FindOrCreateButton(parent, "TrainButton", "Trenuj",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(160f, 44f));

            // Train cost / level TMP (the EXACT field name is 'trainCostText').
            var trainCost = FindOrCreateTmp(parent, "TrainCostText", "Koszt: 3 chleba", 20,
                TextAlignmentOptions.Left);
            SetRect(trainCost.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(190f, 20f), new Vector2(220f, 44f));

            // Train progress Filled image ('trainProgressFill').
            var progressGo = FindOrCreateUiChild(parent, "TrainProgressFill");
            var progressImg = progressGo.GetComponent<Image>();
            if (progressImg == null) progressImg = progressGo.AddComponent<Image>();
            progressImg.type = Image.Type.Filled;
            progressImg.fillMethod = Image.FillMethod.Horizontal;
            progressImg.fillAmount = 0f;
            progressImg.color = new Color(0.3f, 0.8f, 0.3f, 1f);
            SetRect(progressGo.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 70f), new Vector2(390f, 16f));

            // Flaga button (Phase 5). onClick wired by the controller (private OnFlagClicked) at runtime.
            var flagBtn = FindOrCreateButton(parent, "FlagButton", "Flaga",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 96f), new Vector2(160f, 44f));

            // Wire the private serialized fields on BuildingPanelController (EXACT names from source).
            SetObjectRef(so, "trainButton", trainBtn);
            SetObjectRef(so, "trainCostText", trainCost);
            SetObjectRef(so, "trainProgressFill", progressImg);
            SetObjectRef(so, "flagButton", flagBtn);
            so.ApplyModifiedPropertiesWithoutUndo();

            _created.Add("Koszary panel buttons (Trenuj + Flaga + progress + cost) wired to BuildingPanelController (onClick handled by the controller at runtime)");
        }

        /// <summary>
        /// Fix 4 -- auto-create a complete BuildingPanelController host (panelRoot + title/slots labels +
        /// assign/unassign/recruit buttons + recruit cost). The Koszary-specific Trenuj/Flaga/progress/cost
        /// are created + wired by the caller (SetupKoszaryPanelButtonsInternal) after this returns. All
        /// references are wired through SerializedObject (private SerializeFields). Idempotent: re-finds the
        /// "BuildingPanel" child if it already exists.
        /// </summary>
        static BuildingPanelController CreateBuildingPanelController()
        {
            Canvas canvas = FindOrCreateCanvas();
            EnsureEventSystem();

            // Panel root (bottom-left card). BuildingPanelController hides/shows this via panelRoot.
            var panelRoot = FindOrCreateUiChild(canvas.transform, "BuildingPanel");
            SetRect(panelRoot.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(220f, 160f), new Vector2(420f, 300f));
            var bg = panelRoot.GetComponent<Image>();
            if (bg == null) bg = panelRoot.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.12f, 0.16f, 0.92f);

            // Controller lives on the panel root GameObject.
            var ctrl = GetOrAddComponent<BuildingPanelController>(panelRoot);

            // Title + slots labels.
            var title = FindOrCreateTmp(panelRoot.transform, "Title", "Budynek", 26, TextAlignmentOptions.Left);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -28f), new Vector2(-20f, 40f));
            title.color = Color.white;

            var slots = FindOrCreateTmp(panelRoot.transform, "SlotsText", "Pracownicy: 0/0", 20,
                TextAlignmentOptions.Left);
            SetRect(slots.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -70f), new Vector2(-20f, 36f));
            slots.color = Color.white;

            // Assign / Unassign (production) buttons.
            var assignBtn = FindOrCreateButton(panelRoot.transform, "AssignButton", "+",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 20f), new Vector2(56f, 44f));
            var unassignBtn = FindOrCreateButton(panelRoot.transform, "UnassignButton", "-",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(300f, 20f), new Vector2(56f, 44f));

            // Recruit (Koszary) button + cost label.
            var recruitBtn = FindOrCreateButton(panelRoot.transform, "RecruitButton", "Rekrutuj wojownika",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 144f), new Vector2(220f, 44f));
            var recruitCost = FindOrCreateTmp(panelRoot.transform, "RecruitCostText", "Koszt: -", 18,
                TextAlignmentOptions.Left);
            SetRect(recruitCost.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(250f, 144f), new Vector2(150f, 44f));
            recruitCost.color = Color.white;

            // Wire the private serialized fields the caller does NOT touch (Koszary buttons wired by caller).
            var so = new SerializedObject(ctrl);
            SetObjectRef(so, "panelRoot", panelRoot);
            SetObjectRef(so, "titleText", title);
            SetObjectRef(so, "slotsText", slots);
            SetObjectRef(so, "assignButton", assignBtn);
            SetObjectRef(so, "unassignButton", unassignBtn);
            SetObjectRef(so, "recruitButton", recruitBtn);
            SetObjectRef(so, "recruitCostText", recruitCost);
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);   // hidden until a building is selected (controller toggles it)

            _created.Add("BuildingPanelController auto-created (panelRoot + title/slots + assign/unassign/recruit) -- Trenuj/Flaga wired next");
            return ctrl;
        }

        // ============================================================================================
        //  SCENE / GAMEOBJECT HELPERS
        // ============================================================================================

        static GameObject FindOrCreateGameObject(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null)
            {
                _existing.Add($"GameObject '{name}'");
                return existing;
            }
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            _created.Add($"GameObject '{name}'");
            return go;
        }

        static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c != null) return c;
            c = Undo.AddComponent<T>(go);
            _created.Add($"Component {typeof(T).Name} on '{go.name}'");
            return c;
        }

        // Find the Citadel GO: by Building.buildingData.buildingName == "Cytadela", then by name contains
        // "Cytadela"/"Citadel". CitadelTarget is a plain C# class (not a component) — cannot be searched here.
        static GameObject FindCitadel()
        {
            var buildings = UnityEngine.Object.FindObjectsByType<Building>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var b in buildings)
            {
                if (b == null) continue;
                string bn = b.buildingData != null ? b.buildingData.buildingName : b.buildingName;
                if (!string.IsNullOrEmpty(bn) &&
                    (bn.IndexOf("Cytadela", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     bn.IndexOf("Citadel", StringComparison.OrdinalIgnoreCase) >= 0))
                    return b.gameObject;
            }

            // Fallback: GameObject name contains "Cytadela"/"Citadel".
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (go == null) continue;
                if (go.name.IndexOf("Cytadela", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    go.name.IndexOf("Citadel", StringComparison.OrdinalIgnoreCase) >= 0)
                    return go;
            }
            return null;
        }

        // ============================================================================================
        //  UI HELPERS
        // ============================================================================================

        static Canvas FindOrCreateCanvas()
        {
            // Reuse any existing Screen-Space Overlay canvas (HUD) if present.
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c != null && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    _existing.Add($"Canvas '{c.name}' (reused)");
                    return c;
                }
            }
            if (canvases.Length > 0 && canvases[0] != null)
            {
                _existing.Add($"Canvas '{canvases[0].name}' (reused)");
                return canvases[0];
            }

            var go = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(go, "Create HUD Canvas");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            _created.Add("Canvas 'HUD Canvas'");
            return canvas;
        }

        static void EnsureEventSystem()
        {
            var es = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (es != null) { _existing.Add("EventSystem"); return; }
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            _created.Add("EventSystem");
        }

        static GameObject FindOrCreateUiChild(Transform parent, string name)
        {
            var existing = FindChildByName(parent, name);
            if (existing != null)
            {
                _existing.Add($"UI '{name}'");
                return existing.gameObject;
            }
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            _created.Add($"UI '{name}'");
            return go;
        }

        static TMP_Text FindOrCreateTmp(Transform parent, string name, string text, float fontSize,
            TextAlignmentOptions align)
        {
            var existing = FindChildByName(parent, name);
            TextMeshProUGUI tmp;
            if (existing != null)
            {
                tmp = existing.GetComponent<TextMeshProUGUI>();
                if (tmp == null) tmp = existing.gameObject.AddComponent<TextMeshProUGUI>();
                _existing.Add($"TMP '{name}'");
            }
            else
            {
                var go = new GameObject(name, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
                go.transform.SetParent(parent, false);
                tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.text = text;
                _created.Add($"TMP '{name}'");
            }
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            return tmp;
        }

        static Button FindOrCreateButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            var existing = FindChildByName(parent, name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                _existing.Add($"Button '{name}'");
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
                go.transform.SetParent(parent, false);
                go.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.3f, 1f);
                _created.Add($"Button '{name}'");
            }

            if (go.GetComponent<Image>() == null) go.AddComponent<Image>();
            if (go.GetComponent<Button>() == null) go.AddComponent<Button>();
            var btn = go.GetComponent<Button>();

            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, anchoredPos, size);

            // Button label (TMP child).
            var labelChild = FindChildByName(go.transform, "Label");
            TextMeshProUGUI tmp;
            if (labelChild == null)
            {
                var lgo = new GameObject("Label", typeof(RectTransform));
                lgo.transform.SetParent(go.transform, false);
                tmp = lgo.AddComponent<TextMeshProUGUI>();
            }
            else
            {
                tmp = labelChild.GetComponent<TextMeshProUGUI>();
                if (tmp == null) tmp = labelChild.gameObject.AddComponent<TextMeshProUGUI>();
            }
            StretchFull(tmp.rectTransform);
            tmp.text = label;
            tmp.fontSize = 22;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return btn;
        }

        static Transform FindChildByName(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var ch = parent.GetChild(i);
                if (ch.name == name) return ch;
            }
            return null;
        }

        static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            if (rt == null) return;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        static void StretchFull(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // ============================================================================================
        //  ASSET / FOLDER HELPERS
        // ============================================================================================

        static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            // Create each missing segment under Assets/.
            string[] parts = assetPath.Split('/');
            string accum = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = accum + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(accum, parts[i]);
                accum = next;
            }
            _created.Add($"Folder '{assetPath}'");
        }

        // ============================================================================================
        //  SerializedObject SETTERS (private [SerializeField] fields MUST go through these)
        // ============================================================================================

        static void SetInt(SerializedObject so, string field, int value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.intValue = value;
            else WarnMissingField(so, field);
        }

        static void SetFloat(SerializedObject so, string field, float value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.floatValue = value;
            else WarnMissingField(so, field);
        }

        static void SetBool(SerializedObject so, string field, bool value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.boolValue = value;
            else WarnMissingField(so, field);
        }

        static void SetVector2Int(SerializedObject so, string field, Vector2Int value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.vector2IntValue = value;
            else WarnMissingField(so, field);
        }

        static void SetObjectRef(SerializedObject so, string field, UnityEngine.Object value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.objectReferenceValue = value;
            else WarnMissingField(so, field);
        }

        static void WarnMissingField(SerializedObject so, string field)
        {
            string tn = so != null && so.targetObject != null ? so.targetObject.GetType().Name : "?";
            Debug.LogWarning($"[DefenseLoopSetup] Field '{field}' not found on {tn} — skipped (API changed?).");
        }

        // ============================================================================================
        //  ORCHESTRATION
        // ============================================================================================

        static void ResetTallies()
        {
            _created.Clear();
            _existing.Clear();
            _skipped.Clear();
        }

        static void RunGroup(string groupName, Action body)
        {
            try { body(); }
            catch (Exception ex)
            {
                Debug.LogError($"[DefenseLoopSetup] Group failed: {groupName} — {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        static void Finish(string runLabel)
        {
            try
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                var scene = SceneManager.GetActiveScene();
                if (scene.IsValid())
                    EditorSceneManager.MarkSceneDirty(scene);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DefenseLoopSetup] Finish/save failed — {ex.Message}");
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"[DefenseLoopSetup] {runLabel} — DONE.");
            sb.AppendLine($"CREATED ({_created.Count}):");
            foreach (var s in _created) sb.AppendLine("  + " + s);
            sb.AppendLine($"ALREADY PRESENT ({_existing.Count}):");
            foreach (var s in _existing) sb.AppendLine("  = " + s);
            sb.AppendLine($"SKIPPED / NEEDS HUMAN ({_skipped.Count}):");
            foreach (var s in _skipped) sb.AppendLine("  ! " + s);
            sb.AppendLine("Reminder: press Ctrl+S to save the scene. (TMP: if text is invisible, import TMP Essentials via Window > TextMeshPro > Import TMP Essential Resources.)");

            if (_skipped.Count > 0) Debug.LogWarning(sb.ToString());
            else Debug.Log(sb.ToString());
        }
    }
}
