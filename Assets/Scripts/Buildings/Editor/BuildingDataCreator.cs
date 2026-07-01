using UnityEngine;
using UnityEditor;

#if UNITY_EDITOR
public class BuildingDataCreator : EditorWindow
{
    [MenuItem("Tools/Citadel/Create Building Data from Sprites")]
    public static void ShowWindow()
    {
        GetWindow<BuildingDataCreator>("Building Data Creator");
    }

    void OnGUI()
    {
        GUILayout.Label("Automatyczne tworzenie BuildingData", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "To narzędzie stworzy BuildingData assety z istniejących sprite'ów w BuildingSystem.\n\n" +
            "Kliknij przycisk poniżej, a assety zostaną utworzone w folderze Scripts/Buildings/Data/",
            MessageType.Info
        );

        if (GUILayout.Button("Stwórz BuildingData Assety", GUILayout.Height(40)))
        {
            CreateBuildingDataAssets();
        }
    }

    void CreateBuildingDataAssets()
    {
        BuildingSystem buildingSystem = FindObjectOfType<BuildingSystem>();

        if (buildingSystem == null)
        {
            EditorUtility.DisplayDialog("Błąd", "Nie znaleziono BuildingSystem w scenie!\n\nOtwórz scenę GameScene gdzie jest BuildingSystem.", "OK");
            return;
        }

        // Pobierz stare sprite'y przez SerializedObject (nawet jeśli pola są private)
        SerializedObject so = new SerializedObject(buildingSystem);

        Sprite citadelSprite = so.FindProperty("citadelSprite")?.objectReferenceValue as Sprite;
        Sprite houseSprite = so.FindProperty("houseSprite")?.objectReferenceValue as Sprite;
        Sprite wheatFieldSprite = so.FindProperty("wheatFieldSprite")?.objectReferenceValue as Sprite;
        Sprite sawmillSprite = so.FindProperty("sawmillSprite")?.objectReferenceValue as Sprite;
        Sprite quarrySprite = so.FindProperty("quarrySprite")?.objectReferenceValue as Sprite;
        Sprite gatherersSprite = so.FindProperty("gatherersSprite")?.objectReferenceValue as Sprite;

        // DEBUG - pokaż co znalazło
        string debugInfo = "Znalezione sprite'y:\n";
        debugInfo += $"Cytadela: {(citadelSprite != null ? citadelSprite.name : "BRAK")}\n";
        debugInfo += $"Dom: {(houseSprite != null ? houseSprite.name : "BRAK")}\n";
        debugInfo += $"Pole Zboża: {(wheatFieldSprite != null ? wheatFieldSprite.name : "BRAK")}\n";
        debugInfo += $"Tartak: {(sawmillSprite != null ? sawmillSprite.name : "BRAK")}\n";
        debugInfo += $"Kamieniołom: {(quarrySprite != null ? quarrySprite.name : "BRAK")}\n";
        debugInfo += $"Zbieracze: {(gatherersSprite != null ? gatherersSprite.name : "BRAK")}\n";

        Debug.Log(debugInfo);

        // Jeśli wszystkie są null, pokaż błąd
        if (citadelSprite == null && houseSprite == null && wheatFieldSprite == null &&
            sawmillSprite == null && quarrySprite == null && gatherersSprite == null)
        {
            EditorUtility.DisplayDialog("Błąd",
                "Nie znaleziono żadnych sprite'ów w BuildingSystem!\n\n" +
                "Sprawdź w Inspectorze BuildingSystem czy pola:\n" +
                "- citadelSprite\n" +
                "- houseSprite\n" +
                "- wheatFieldSprite\n" +
                "itd. mają przypisane sprite'y.",
                "OK");
            return;
        }

        // Stwórz foldery jeśli nie istnieją
        if (!AssetDatabase.IsValidFolder("Assets/Scripts/Buildings/Data"))
        {
            // Upewnij się że foldery nadrzędne istnieją
            if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
            {
                AssetDatabase.CreateFolder("Assets", "Scripts");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Buildings"))
            {
                AssetDatabase.CreateFolder("Assets/Scripts", "Buildings");
            }
            AssetDatabase.CreateFolder("Assets/Scripts/Buildings", "Data");
        }

        int created = 0;

        // Cytadela - 3x3, największy budynek
        if (citadelSprite != null)
        {
            created += CreateAsset("Citadel", "Cytadela", citadelSprite,
                new Vector2Int(3, 3), 0.8f, 0, 0, 10, false);
        }

        // Dom - 1x1, mały
        if (houseSprite != null)
        {
            created += CreateAsset("House", "Dom", houseSprite,
                new Vector2Int(1, 1), 0.9f, 15, 10, 5, true);
        }

        // Pole Zboża - 2x1, prostokątne
        if (wheatFieldSprite != null)
        {
            created += CreateAsset("WheatField", "Pole Zboża", wheatFieldSprite,
                new Vector2Int(2, 1), 0.9f, 5, 0, 0, true, true, "zboze", 1, 5f);
        }

        // Tartak - 2x2, średni
        if (sawmillSprite != null)
        {
            created += CreateAsset("Sawmill", "Tartak", sawmillSprite,
                new Vector2Int(2, 2), 0.9f, 10, 0, 0, true, true, "drewno", 1, 6f);
        }

        // Kamieniołom - 2x2, średni
        if (quarrySprite != null)
        {
            created += CreateAsset("Quarry", "Kamieniołom", quarrySprite,
                new Vector2Int(2, 2), 0.9f, 8, 0, 0, true, true, "kamien", 1, 7f);
        }

        // Zbieracze - 1x1, mały
        if (gatherersSprite != null)
        {
            created += CreateAsset("Gatherers", "Zbieracze", gatherersSprite,
                new Vector2Int(1, 1), 0.9f, 6, 0, 0, true, true, "jagody", 1, 4f);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Sukces!",
            $"Utworzono {created} BuildingData assetów w folderze Scripts/Buildings/Data/\n\n" +
            "Teraz przypisz je do BuildingSystem w Inspectorze!",
            "OK");
    }

    int CreateAsset(string fileName, string buildingName, Sprite sprite, Vector2Int gridSize, float spriteScale,
        int woodCost, int stoneCost, int populationProvided, bool canBeDestroyed,
        bool isProducer = false, string producedResource = "", int productionAmount = 0, float productionInterval = 0f,
        string inputResource = "", int inputAmount = 0)
    {
        BuildingData data = ScriptableObject.CreateInstance<BuildingData>();
        data.buildingName = buildingName;
        data.sprite = sprite;
        data.gridSize = gridSize;
        data.spriteScale = spriteScale;
        data.woodCost = woodCost;
        data.stoneCost = stoneCost;
        data.populationProvided = populationProvided;
        data.canBeDestroyed = canBeDestroyed;
        data.isProducer = isProducer;
        data.producedResource = producedResource;
        data.productionAmount = productionAmount;
        data.productionInterval = productionInterval;
        data.inputResource = inputResource;
        data.inputAmount = inputAmount;

        string path = $"Assets/Scripts/Buildings/Data/{fileName}.asset";
        AssetDatabase.CreateAsset(data, path);

        Debug.Log($"Utworzono: {path} (rozmiar: {gridSize})");
        return 1;
    }
}
#endif
