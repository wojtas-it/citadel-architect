using System;

namespace CitadelArchitect.Scenarios
{
    /// <summary>
    /// Phase P5 (Scenariusze + Menu glowne) — plain serializable data object describing one
    /// playable scenario. INTENTIONALLY NOT a ScriptableObject: keeping it code-only means no
    /// .asset / scene wiring is required and there is zero risk of merge conflict with the team's
    /// scene/asset files. All starting parameters live here so the gameplay scene can read them
    /// from <see cref="ScenarioManager.Current"/> after a scene load.
    ///
    /// SEAMS for later inline wiring (see P5 SUMMARY):
    ///   - <see cref="targetDays"/>        -> future WinConditionManager.SetTargetDays(...)
    ///   - <see cref="raidIntensityMult"/> -> scale RaidConfig budgets (baseHpBudget / baseDmgPerMin)
    ///   - start* fields                   -> ResourceManager.drewno/kamien/zboze/chleb on game start
    ///
    /// Values defined in <see cref="ScenarioCatalog"/> are placeholders and freely tunable.
    /// </summary>
    [Serializable]
    public class ScenarioData
    {
        /// <summary>Stable ASCII identifier (e.g. "dolina"). Used for lookup / save references.</summary>
        public string id;

        /// <summary>Human-facing name shown in the menu (Polish diacritics OK).</summary>
        public string displayName;

        /// <summary>Short description shown under the name in the menu (Polish diacritics OK).</summary>
        public string description;

        /// <summary>Days to survive to win. 0 means "no day limit" (see <see cref="sandbox"/>).</summary>
        public int targetDays;

        /// <summary>Multiplier applied to raid intensity (1.0 = baseline). Wired into RaidConfig later.</summary>
        public float raidIntensityMult = 1f;

        /// <summary>Starting wood (maps to ResourceManager.drewno).</summary>
        public int startWood;

        /// <summary>Starting stone (maps to ResourceManager.kamien).</summary>
        public int startStone;

        /// <summary>Starting grain (maps to ResourceManager.zboze).</summary>
        public int startZboze;

        /// <summary>Starting bread (maps to ResourceManager.chleb).</summary>
        public int startChleb;

        /// <summary>True = endless mode, no win-by-days limit (ignore <see cref="targetDays"/>).</summary>
        public bool sandbox;

        /// <summary>
        /// P3: starting season as an ASCII string ("Wiosna"/"Lato"/"Jesien"/"Zima"). String (not the
        /// SeasonManager.Season enum) keeps ScenarioData free of any assembly-order coupling to the runtime
        /// manager; ScenarioApplier parses it -> enum and calls SeasonManager.SetStartSeason. Default "Wiosna".
        /// </summary>
        public string startSeason = "Wiosna";

        public ScenarioData() { }

        public ScenarioData(
            string id,
            string displayName,
            string description,
            int targetDays,
            float raidIntensityMult,
            int startWood,
            int startStone,
            int startZboze,
            int startChleb,
            bool sandbox,
            string startSeason = "Wiosna")
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.targetDays = targetDays;
            this.raidIntensityMult = raidIntensityMult;
            this.startWood = startWood;
            this.startStone = startStone;
            this.startZboze = startZboze;
            this.startChleb = startChleb;
            this.sandbox = sandbox;
            this.startSeason = startSeason;
        }
    }
}
