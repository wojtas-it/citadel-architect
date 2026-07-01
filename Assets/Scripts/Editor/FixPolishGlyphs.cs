#if UNITY_EDITOR
using System.Text;
using UnityEngine;
using UnityEditor;
using TMPro;

namespace CitadelArchitect.EditorTools
{
    /// <summary>
    /// Naprawa POLSKICH ZNAKOW w TMP. Sync fontu (Filip) potrafi zresetowac wczesniej dodane glyphy ->
    /// polskie znaki znikaja z UI. To narzedzie ustawia domyslny font TMP (+ fallbacki) w tryb DYNAMIC
    /// (glyphy doawane na zadanie z pliku TTF) i pre-dodaje polski zestaw. Odpal RAZ z menu, potem zapis.
    ///
    /// Tools > Citadel > Fix Polish Glyphs (TMP). Loguje OK/brak per font.
    /// </summary>
    public static class FixPolishGlyphs
    {
        // Polskie diakrytyki + typograficzne znaki uzywane w UI (cudzyslowy, mysliniki, wielokropek).
        const string Polish = "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ„”«»–—…•";

        [MenuItem("Tools/Citadel/Fix Polish Glyphs (TMP)")]
        public static void Fix()
        {
            var log = new StringBuilder("=== Fix Polish Glyphs (TMP) ===\n");

            TMP_FontAsset def = TMP_Settings.defaultFontAsset;
            if (def == null)
            {
                Debug.LogError("FixPolishGlyphs: brak TMP_Settings.defaultFontAsset (Project Settings > TextMeshPro).");
                return;
            }

            Process(def, log);

            // Globalne fallbacki z TMP Settings.
            var globalFb = TMP_Settings.fallbackFontAssets;
            if (globalFb != null)
                foreach (var fb in globalFb) if (fb != null) Process(fb, log);

            // Fallbacki przypiete bezposrednio do domyslnego fontu.
            if (def.fallbackFontAssetTable != null)
                foreach (var fb in def.fallbackFontAssetTable) if (fb != null) Process(fb, log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            log.AppendLine("Gotowe. Jeśli polskie znaki nadal nie renderują się: Window > TextMeshPro >");
            log.AppendLine("Font Asset Creator -> LiberationSans (źródło TTF) z zakresem polskim, Generate + Save.");
            Debug.Log(log.ToString());
        }

        static void Process(TMP_FontAsset font, StringBuilder log)
        {
            // Dynamic = brakujace glyphy doawane na zadanie z pliku TTF (zamiast pustych kwadratow).
            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
            {
                font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                log.AppendLine($"{font.name}: atlasPopulationMode -> Dynamic");
            }

            bool ok = font.TryAddCharacters(Polish, out string missing);
            EditorUtility.SetDirty(font);
            log.AppendLine($"{font.name}: TryAddCharacters -> {(ok ? "OK" : "częściowo")}" +
                           (string.IsNullOrEmpty(missing) ? " (komplet)" : $" (brak: '{missing}')"));
        }
    }
}
#endif
