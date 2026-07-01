using System.Collections.Generic;

namespace CitadelArchitect.Scenarios
{
    /// <summary>
    /// Phase P5 — static, code-defined catalog of the 4 playable scenarios. No assets, no scene refs.
    /// The menu (MainMenuUI) reads <see cref="All"/> to build the selection cards. The gameplay scene
    /// reads the chosen one via ScenarioManager.Current.
    ///
    /// All numbers (targetDays, raidIntensityMult, starting resources) are PLACEHOLDERS and tunable.
    /// Display strings use full Polish diacritics (TMP renders them); identifiers stay ASCII.
    /// </summary>
    public static class ScenarioCatalog
    {
        public const string IdDolina    = "dolina";
        public const string IdZima      = "zima";
        public const string IdOblezenie = "oblezenie";
        public const string IdPrototyp  = "prototyp";

        /// <summary>The id used as the safe default (sandbox — preserves current direct-launch behavior).</summary>
        public const string DefaultId = IdPrototyp;

        // Cached so repeated menu rebuilds and Current lookups do not re-allocate.
        private static List<ScenarioData> _all;

        /// <summary>The 4 scenarios, in display order. Returns a fresh stable list (cached internally).</summary>
        public static IReadOnlyList<ScenarioData> All
        {
            get
            {
                if (_all == null)
                    _all = BuildAll();
                return _all;
            }
        }

        private static List<ScenarioData> BuildAll()
        {
            return new List<ScenarioData>
            {
                new ScenarioData(
                    id: IdDolina,
                    displayName: "Spokojna Dolina",
                    description: "Łagodny tutorial — mało najazdów, dużo zasobów na start.",
                    targetDays: 20,
                    raidIntensityMult: 0.6f,
                    startWood: 100,
                    startStone: 80,
                    startZboze: 60,
                    startChleb: 20,
                    sandbox: false),

                new ScenarioData(
                    id: IdZima,
                    displayName: "Surowa Zima",
                    description: "Nacisk na przetrwanie i jedzenie; ostre zimy (presja P3 dojdzie później).",
                    targetDays: 30,
                    raidIntensityMult: 1.0f,
                    startWood: 60,
                    startStone: 40,
                    startZboze: 30,
                    startChleb: 10,
                    sandbox: false,
                    startSeason: "Zima"),   // P3: start mid-crisis (winter food pressure od pierwszego dnia)

                new ScenarioData(
                    id: IdOblezenie,
                    displayName: "Oblężenie",
                    description: "Nacisk na obronę — częste, silne najazdy i skąpe zasoby.",
                    targetDays: 40,
                    raidIntensityMult: 1.6f,
                    startWood: 40,
                    startStone: 25,
                    startZboze: 20,
                    startChleb: 0,
                    sandbox: false,
                    startSeason: "Jesien"),   // P3: zima (presja jedzenia) nadejdzie wkrotce

                new ScenarioData(
                    id: IdPrototyp,
                    displayName: "Prototyp (piaskownica)",
                    description: "Tryb testowy bez limitu dni, domyślne parametry.",
                    targetDays: 0,
                    raidIntensityMult: 1.0f,
                    startWood: 50,
                    startStone: 30,
                    startZboze: 20,
                    startChleb: 0,
                    sandbox: true)
            };
        }

        /// <summary>Look up a scenario by id (case-insensitive). Returns null when not found.</summary>
        public static ScenarioData GetById(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            foreach (var s in All)
            {
                if (s != null && string.Equals(s.id, id, System.StringComparison.OrdinalIgnoreCase))
                    return s;
            }
            return null;
        }

        /// <summary>The default scenario (prototyp/sandbox) — used when nothing is selected.</summary>
        public static ScenarioData Default()
        {
            return GetById(DefaultId) ?? BuildAll()[3];
        }
    }
}
