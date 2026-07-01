#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CitadelArchitect.EditorTools
{
    /// <summary>
    /// SURGICAL one-click config for this milestone. Sets ONLY specific serialized values on EXISTING
    /// scene components -- it does NOT create / move / rebuild any UI, so it NEVER clobbers the
    /// hand-arranged layout (unlike Setup Defense Loop). Self-verifies: reads each value back and logs
    /// OK / FAIL. Run with GameScene open.
    ///
    ///   - DayNightCycle : dayDuration = 150, nightDuration = 30
    ///   - GridManager   : gridWidth = 100, gridHeight = 100  (wilderness auto-generates at runtime)
    ///   - Build Settings: MainMenu at index 0 + GameScene present
    /// </summary>
    public static class ApplyGameConfig
    {
        const float DAY = 150f;
        const float NIGHT = 30f;
        const int GRID = 100;

        [MenuItem("Tools/Citadel/Apply Config")]
        public static void Apply()
        {
            int ok = 0, fail = 0;
            var log = new StringBuilder();
            log.AppendLine("=== Citadel Apply Config ===");

            // 1) DayNightCycle 150 / 30
            var dnc = Object.FindFirstObjectByType<DayNightCycle>(FindObjectsInactive.Include);
            if (dnc == null) { log.AppendLine("FAIL: DayNightCycle nie znaleziony - otwórz GameScene."); fail++; }
            else
            {
                var so = new SerializedObject(dnc);
                bool a = SetFloat(so, "dayDuration", DAY, log);
                bool b = SetFloat(so, "nightDuration", NIGHT, log);
                EditorUtility.SetDirty(dnc);
                if (a && b) ok++; else fail++;
            }

            // 2) GridManager 100 x 100
            var grid = Object.FindFirstObjectByType<GridManager>(FindObjectsInactive.Include);
            if (grid == null) { log.AppendLine("FAIL: GridManager nie znaleziony - otwórz GameScene."); fail++; }
            else
            {
                var so = new SerializedObject(grid);
                bool a = SetInt(so, "gridWidth", GRID, log);
                bool b = SetInt(so, "gridHeight", GRID, log);
                EditorUtility.SetDirty(grid);
                if (a && b) ok++; else fail++;
            }

            // 3) Build Settings: MainMenu @0 + GameScene present
            if (EnsureBuildSettings(log)) ok++; else fail++;

            // Persist component changes (surgical: only the values above were touched).
            if (dnc != null || grid != null)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveOpenScenes();
                log.AppendLine("Scena zapisana.");
            }

            log.AppendLine($"=== WYNIK: {ok} OK, {fail} FAIL ===");
            if (fail == 0) Debug.Log(log.ToString());
            else Debug.LogWarning(log.ToString());
        }

        static bool SetFloat(SerializedObject so, string field, float val, StringBuilder log)
        {
            var p = so.FindProperty(field);
            if (p == null) { log.AppendLine($"FAIL: pole '{field}' nie istnieje."); return false; }
            p.floatValue = val;
            so.ApplyModifiedPropertiesWithoutUndo();
            float got = new SerializedObject(so.targetObject).FindProperty(field).floatValue;
            bool okv = Mathf.Approximately(got, val);
            log.AppendLine($"{(okv ? "OK" : "FAIL")}: {field} = {got} (oczekiwano {val})");
            return okv;
        }

        static bool SetInt(SerializedObject so, string field, int val, StringBuilder log)
        {
            var p = so.FindProperty(field);
            if (p == null) { log.AppendLine($"FAIL: pole '{field}' nie istnieje."); return false; }
            p.intValue = val;
            so.ApplyModifiedPropertiesWithoutUndo();
            int got = new SerializedObject(so.targetObject).FindProperty(field).intValue;
            bool okv = got == val;
            log.AppendLine($"{(okv ? "OK" : "FAIL")}: {field} = {got} (oczekiwano {val})");
            return okv;
        }

        static bool EnsureBuildSettings(StringBuilder log)
        {
            string menu = FindScenePath("MainMenu");
            string game = FindScenePath("GameScene");
            if (menu == null || game == null)
            {
                log.AppendLine($"FAIL: nie znaleziono scen (MainMenu={menu}, GameScene={game}).");
                return false;
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => s.path == menu || s.path == game);
            scenes.Insert(0, new EditorBuildSettingsScene(menu, true));
            scenes.Add(new EditorBuildSettingsScene(game, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            var paths = EditorBuildSettings.scenes.Select(s => s.path).ToList();
            bool okv = paths.Count > 0 && paths[0] == menu && paths.Contains(game);
            log.AppendLine($"{(okv ? "OK" : "FAIL")}: Build Settings [0]={System.IO.Path.GetFileName(paths.FirstOrDefault())}, GameScene present={paths.Contains(game)}");
            return okv;
        }

        static string FindScenePath(string sceneName)
        {
            foreach (var g in AssetDatabase.FindAssets($"t:Scene {sceneName}"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == sceneName) return p;
            }
            return null;
        }
    }
}
#endif
