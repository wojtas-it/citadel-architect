using UnityEngine;

namespace CitadelArchitect.Scenarios
{
    /// <summary>
    /// Phase P5 — persistent (DontDestroyOnLoad) singleton that carries the player's chosen
    /// <see cref="ScenarioData"/> across the scene load from MainMenu into the gameplay scene.
    ///
    /// FLOW:
    ///   1. MainMenuUI sets <see cref="Selected"/> when the player picks a scenario card.
    ///   2. MainMenuUI calls SceneManager.LoadScene("GameScene").
    ///   3. This object survives the load (DontDestroyOnLoad), so gameplay systems can read
    ///      <see cref="Current"/> to seed themselves.
    ///
    /// SAFE DEFAULT: when the gameplay scene is launched directly (no menu, e.g. pressing Play in
    /// the editor on GameScene), <see cref="Current"/> returns the "prototyp" sandbox scenario, which
    /// matches the project's current direct-launch behavior — nothing breaks without the menu.
    ///
    /// SEAM (wire inline later, see P5 SUMMARY): read <see cref="Current"/> from
    ///   - a future WinConditionManager (Current.targetDays / Current.sandbox)
    ///   - RaidConfig setup (Current.raidIntensityMult)
    ///   - ResourceManager start (Current.startWood/startStone/startZboze/startChleb)
    /// This class deliberately does NOT touch those managers (zero edits to existing files).
    /// </summary>
    public class ScenarioManager : MonoBehaviour
    {
        public static ScenarioManager Instance { get; private set; }

        [Tooltip("Aktualnie wybrany scenariusz. Domyślnie 'prototyp' (piaskownica) — zachowuje obecne zachowanie przy bezpośrednim starcie GameScene.")]
        [SerializeField] private ScenarioData selected;

        /// <summary>The currently selected scenario. Never null after Awake (defaults to prototyp).</summary>
        public ScenarioData Selected
        {
            get
            {
                if (selected == null)
                    selected = ScenarioCatalog.Default();
                return selected;
            }
            set
            {
                selected = value ?? ScenarioCatalog.Default();
            }
        }

        /// <summary>
        /// Static accessor for gameplay systems. Returns the selected scenario if an instance exists,
        /// otherwise the safe prototyp default. Always non-null — callers never need a null check.
        /// </summary>
        public static ScenarioData Current
        {
            get
            {
                if (Instance != null)
                    return Instance.Selected;
                return ScenarioCatalog.Default();
            }
        }

        /// <summary>
        /// Ensure a persistent ScenarioManager exists and return it. Creates a hidden-by-design
        /// GameObject when none is present. Safe to call from the menu or any bootstrap code.
        /// </summary>
        public static ScenarioManager EnsureExists()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject("ScenarioManager (runtime)");
            return go.AddComponent<ScenarioManager>();
        }

        /// <summary>Set the active scenario by id (case-insensitive). No-op when id is unknown.</summary>
        public void SelectById(string id)
        {
            var data = ScenarioCatalog.GetById(id);
            if (data != null)
                Selected = data;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (selected == null)
                selected = ScenarioCatalog.Default();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
