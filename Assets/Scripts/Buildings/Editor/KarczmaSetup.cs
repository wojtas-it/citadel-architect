using UnityEngine;
using UnityEditor;

#if UNITY_EDITOR
// P3: Tworzy/aktualizuje BuildingData asset dla Karczmy.
//
// Karczma NIE jest producentem i NIE zatrudnia pracownikow (maxWorkers=0). Jej funkcja to akcja
// "Swietuj" obslugiwana przez panel KarczmaPanel.cs (P3-T5), ktory pojawia sie po zaznaczeniu Karczmy
// i zamienia chleb+piwo na morale.
//
// WAZNE: maxWorkers=0 sprawia, ze Building.Initialize NIE dolacza WorkerSlots, wiec
// BuildingPanelController.Show() robi Hide() dla Karczmy (brak WorkerSlots -> return) - tylko
// KarczmaPanel reaguje na zaznaczenie. Czyste rozdzielenie, bez kolizji paneli (ta sama sztuczka co
// Cytadela z CitadelRepair).
//
// Wzorzec skopiowany z PiekarniaSetup. Koszty sa placeholderem (CLAUDE.md: balans iteracyjnie).
// Trzymaj ASCII (pliki Buildings sa Windows-1250).
public static class KarczmaSetup
{
    private const string AssetFolder = "Assets/Scripts/Buildings/Data";
    private const string AssetPath = AssetFolder + "/Karczma.asset";

    [MenuItem("Tools/Citadel/Create Karczma Asset")]
    public static void CreateKarczmaAsset()
    {
        EnsureDataFolder();

        BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(AssetPath);
        bool isNew = data == null;
        if (isNew)
        {
            data = ScriptableObject.CreateInstance<BuildingData>();
        }

        // ----- Wartosci Karczmy (placeholder do balansu) -----
        data.buildingName = "Karczma";
        data.gridSize = new Vector2Int(2, 2);   // sredni budynek
        data.spriteScale = 0.25f;               // zgodnie z innymi assetami w Data/
        data.woodCost = 20;                     // placeholder
        data.stoneCost = 15;                    // placeholder
        data.populationProvided = 0;
        data.maxWorkers = 0;                    // brak slotow pracy -> brak WorkerSlots -> tylko KarczmaPanel reaguje
        data.isBarracks = false;
        data.isHealer = false;

        // Brak produkcji: funkcja Karczmy to akcja Swietuj (KarczmaPanel), nie lancuch produkcyjny.
        data.isProducer = false;
        data.producedResource = "";
        data.productionAmount = 1;
        data.productionInterval = 5f;
        data.inputResource = "";
        data.inputAmount = 0;

        data.canBeDestroyed = true;
        data.maxHP = 0;

        if (isNew)
        {
            AssetDatabase.CreateAsset(data, AssetPath);
        }

        // Placeholder sprite: ciemnoczerwony/brazowy kwadrat (karczma).
        EnsurePlaceholderSprite(data);

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Karczma BuildingData {(isNew ? "utworzona" : "zaktualizowana")}: {AssetPath} " +
                  $"(maxWorkers={data.maxWorkers}, isProducer={data.isProducer} -> funkcja: panel Świętuj)");

        EditorUtility.DisplayDialog(
            "Karczma",
            (isNew ? "Utworzono" : "Zaktualizowano") + " Karczma.asset w Scripts/Buildings/Data/\n\n" +
            "Karczma nie produkuje i nie zatrudnia (maxWorkers=0).\n" +
            "Funkcja: po zaznaczeniu pokazuje panel 'Świętuj' (chleb+piwo -> morale).\n\n" +
            "DALEJ (ręcznie w Unity):\n" +
            "1. Zaznacz BuildingSystem w scenie GameScene.\n" +
            "2. W Inspectorze dodaj Karczma.asset do listy 'Available Buildings'.\n" +
            "3. Podepnij przycisk w build menu wywołujący SetBuildingType(\"Karczma\").\n" +
            "4. (Opcjonalnie) podmień placeholder sprite na docelowy.",
            "OK");

        Selection.activeObject = data;
        EditorGUIUtility.PingObject(data);
    }

    private static void EnsureDataFolder()
    {
        if (AssetDatabase.IsValidFolder(AssetFolder)) return;

        if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
            AssetDatabase.CreateFolder("Assets", "Scripts");
        if (!AssetDatabase.IsValidFolder("Assets/Scripts/Buildings"))
            AssetDatabase.CreateFolder("Assets/Scripts", "Buildings");
        AssetDatabase.CreateFolder("Assets/Scripts/Buildings", "Data");
    }

    // Tworzy (raz) placeholder sprite jako sub-asset i przypisuje go do BuildingData.sprite.
    private static void EnsurePlaceholderSprite(BuildingData data)
    {
        if (data.sprite != null) return; // nie nadpisuj recznie ustawionego sprite

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "KarczmaPlaceholderTex";
        Color fill = new Color(0.55f, 0.18f, 0.15f, 1f); // ciemnoczerwony/brazowy (karczma)
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = "KarczmaPlaceholderSprite";

        AssetDatabase.AddObjectToAsset(tex, data);
        AssetDatabase.AddObjectToAsset(sprite, data);
        data.sprite = sprite;
    }
}
#endif
