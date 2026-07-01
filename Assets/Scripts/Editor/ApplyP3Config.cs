#if UNITY_EDITOR
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CitadelArchitect.EditorTools
{
    /// <summary>
    /// SURGICAL P3 setup: creates the Browar + Karczma BuildingData assets (via the existing creators) and
    /// APPENDS them to BuildingSystem.availableBuildings in the open scene. Does NOT rebuild any UI -- the
    /// two build-menu BUTTONS stay manual (hand-arranged UI, like Piekarnia). Self-verifies (logs OK/FAIL).
    /// Run with GameScene open.
    /// </summary>
    public static class ApplyP3Config
    {
        const string BrowarPath = "Assets/Scripts/Buildings/Data/Browar.asset";
        const string KarczmaPath = "Assets/Scripts/Buildings/Data/Karczma.asset";

        [MenuItem("Tools/Citadel/Apply P3 Config")]
        public static void Apply()
        {
            var log = new StringBuilder();
            log.AppendLine("=== Citadel Apply P3 Config ===");
            int ok = 0, fail = 0;

            // 1) Create the two assets (idempotent creators).
            BrowarSetup.CreateBrowarAsset();
            KarczmaSetup.CreateKarczmaAsset();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var browar = AssetDatabase.LoadAssetAtPath<BuildingData>(BrowarPath);
            var karczma = AssetDatabase.LoadAssetAtPath<BuildingData>(KarczmaPath);
            if (browar != null) { log.AppendLine("OK: Browar.asset"); ok++; } else { log.AppendLine($"FAIL: brak {BrowarPath}"); fail++; }
            if (karczma != null) { log.AppendLine("OK: Karczma.asset"); ok++; } else { log.AppendLine($"FAIL: brak {KarczmaPath}"); fail++; }

            // 2) Append to BuildingSystem.availableBuildings (surgical; no UI rebuild).
            var bs = Object.FindFirstObjectByType<BuildingSystem>(FindObjectsInactive.Include);
            if (bs == null) { log.AppendLine("FAIL: BuildingSystem nie znaleziony - otwórz GameScene."); fail++; }
            else
            {
                if (AddToAvailable(bs, new[] { browar, karczma }, log)) ok++; else fail++;
                EditorUtility.SetDirty(bs);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveOpenScenes();
                log.AppendLine("Scena zapisana.");
            }

            log.AppendLine($"=== WYNIK: {ok} OK, {fail} FAIL ===");
            log.AppendLine("KROK RĘCZNY: dodaj 2 przyciski w menu budowania -> BuildingSystem.SetBuildingType(\"Browar\") i (\"Karczma\").");
            if (fail == 0) Debug.Log(log.ToString());
            else Debug.LogWarning(log.ToString());
        }

        static bool AddToAvailable(BuildingSystem bs, BuildingData[] toAdd, StringBuilder log)
        {
            var so = new SerializedObject(bs);
            var arr = so.FindProperty("availableBuildings");
            if (arr == null || !arr.isArray)
            {
                log.AppendLine("FAIL: pole 'availableBuildings' nie istnieje lub nie jest tablicą.");
                return false;
            }

            foreach (var data in toAdd)
            {
                if (data == null) continue;
                bool present = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == data) { present = true; break; }
                }
                if (present) { log.AppendLine($"OK: {data.name} już w availableBuildings"); continue; }
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = data;
                log.AppendLine($"OK: dodano {data.name} do availableBuildings");
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // verify
            var so2 = new SerializedObject(bs);
            var arr2 = so2.FindProperty("availableBuildings");
            bool allPresent = true;
            foreach (var data in toAdd)
            {
                if (data == null) continue;
                bool found = false;
                for (int i = 0; i < arr2.arraySize; i++)
                    if (arr2.GetArrayElementAtIndex(i).objectReferenceValue == data) { found = true; break; }
                if (!found) { allPresent = false; log.AppendLine($"FAIL: {data.name} nie został dodany do availableBuildings"); }
            }
            return allPresent;
        }
    }
}
#endif
