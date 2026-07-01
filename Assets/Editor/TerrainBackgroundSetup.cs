using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Narzedzie edytorowe: tworzy/aktualizuje obiekt tla (TerrainBackground) w aktywnej scenie i podpina
/// obrazki z Assets/Background/&lt;scenariusz&gt;.(jpg|jpeg|png). Po jednym obiekcie tla na scenariusz, kazdy
/// z wlasna (reczna) skala/pozycja. Patrz TerrainBackground.
/// </summary>
public static class TerrainBackgroundSetup
{
    const string BackgroundFolder = "Assets/Background";

    [MenuItem("Tools/Citadel Terrain/Setup Background In Scene")]
    public static void SetupBackground()
    {
        var bg = Object.FindFirstObjectByType<TerrainBackground>();
        if (bg == null)
        {
            var go = new GameObject("TerrainBackground");
            Undo.RegisterCreatedObjectUndo(go, "Create TerrainBackground");
            bg = go.AddComponent<TerrainBackground>();
        }

        var dolina = LoadBackgroundSprite("dolina");
        var zima = LoadBackgroundSprite("zima");
        var oblez = LoadBackgroundSprite("oblezenie");
        var proto = LoadBackgroundSprite("prototyp");

        var so = new SerializedObject(bg);
        so.FindProperty("spriteDolina").objectReferenceValue = dolina;
        so.FindProperty("spriteZima").objectReferenceValue = zima;
        so.FindProperty("spriteOblezenie").objectReferenceValue = oblez;
        // Prototyp fallback = dolina (dopoki nie wrzucisz osobnego obrazka dla Prototypu).
        so.FindProperty("spritePrototyp").objectReferenceValue = proto != null ? proto : dolina;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Zbuduj WIDOCZNE obiekty tla (po jednym na scenariusz z obrazkiem), nowe dopasuj do planszy.
        bg.EnsureChildren();
        bg.ActivateForScenario(null); // podglad: pokaz jeden (fallback Prototyp), reszta wylaczona

        EditorSceneManager.MarkSceneDirty(bg.gameObject.scene);
        Selection.activeGameObject = bg.gameObject;

        Debug.Log($"TerrainBackgroundSetup: tlo podpiete (dolina={(dolina != null)}, zima={(zima != null)}, " +
                  $"oblezenie={(oblez != null)}, prototyp={(proto != null ? "wlasny" : "= dolina")}).");
    }

    /// <summary>Laduje obrazek tla z Assets/Background/&lt;name&gt;.(jpg|jpeg|png), wymuszajac typ Sprite. Null jak brak.</summary>
    private static Sprite LoadBackgroundSprite(string baseName)
    {
        string[] exts = { ".jpg", ".jpeg", ".png" };
        foreach (string ext in exts)
        {
            string path = $"{BackgroundFolder}/{baseName}{ext}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return null;
    }
}
