using UnityEngine;
using UnityEditor;

#if UNITY_EDITOR
// P3: Tworzy/aktualizuje BuildingData asset dla Browaru (lancuch produkcyjny: jagody -> piwo).
//
// Wzorzec skopiowany z PiekarniaSetup (zboze -> chleb): AssetDatabase.CreateAsset nadaje poprawny GUID
// i .meta, sprite jest generowany proceduralnie (placeholder), menu jest idempotentne (ponowne
// uruchomienie aktualizuje istniejacy asset).
//
// Browar uzywa istniejacego mechanizmu wejscie->wyjscie (BuildingData.inputResource/inputAmount +
// ProductionBuilding) - ZERO zmian w BuildingSystem/ProductionBuilding.
//
// UWAGA: koszty (drewno/kamien), inputAmount i interwal sa placeholderem do zestrojenia podczas testow
// (CLAUDE.md: liczby ustalamy iteracyjnie). Trzymaj ASCII (pliki Buildings sa Windows-1250).
public static class BrowarSetup
{
    private const string AssetFolder = "Assets/Scripts/Buildings/Data";
    private const string AssetPath = AssetFolder + "/Browar.asset";

    // Klucze surowcow zgodne z ResourceManager: wejscie "jagody" (z Gatherers), wyjscie "piwo" (P3-T1).
    private const string InputResourceKey = "jagody";
    private const string OutputResourceKey = "piwo";

    [MenuItem("Tools/Citadel/Create Browar Asset")]
    public static void CreateBrowarAsset()
    {
        EnsureDataFolder();

        BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(AssetPath);
        bool isNew = data == null;
        if (isNew)
        {
            data = ScriptableObject.CreateInstance<BuildingData>();
        }

        // ----- Wartosci Browaru (placeholder do balansu) -----
        data.buildingName = "Browar";
        data.gridSize = new Vector2Int(2, 2);   // sredni budynek (jak Piekarnia)
        data.spriteScale = 0.25f;               // zgodnie z innymi assetami w Data/
        data.woodCost = 15;                     // placeholder
        data.stoneCost = 10;                    // placeholder
        data.populationProvided = 0;
        data.maxWorkers = 2;                    // 2 piwowarow (skaluje tempo jak inni producenci)
        data.isBarracks = false;
        data.isHealer = false;

        // Produkcja: zuzywa jagody, wytwarza piwo.
        data.isProducer = true;
        data.producedResource = OutputResourceKey;  // "piwo"
        data.productionAmount = 1;
        data.productionInterval = 14f;              // placeholder (wolniej niz Piekarnia=12s)
        data.inputResource = InputResourceKey;      // "jagody"
        data.inputAmount = 1;                        // 1 jagoda -> 1 piwo na cykl

        data.canBeDestroyed = true;
        data.maxHP = 0;

        if (isNew)
        {
            AssetDatabase.CreateAsset(data, AssetPath);
        }

        // Placeholder sprite: bursztynowy/zloty kwadrat (odrozni Browar od pomaranczowej Piekarni).
        EnsurePlaceholderSprite(data);

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Browar BuildingData {(isNew ? "utworzony" : "zaktualizowany")}: {AssetPath} " +
                  $"(wejście={InputResourceKey} x{data.inputAmount} -> wyjście={OutputResourceKey} x{data.productionAmount})");

        EditorUtility.DisplayDialog(
            "Browar",
            (isNew ? "Utworzono" : "Zaktualizowano") + " Browar.asset w Scripts/Buildings/Data/\n\n" +
            "Surowiec wejściowy: " + InputResourceKey + " (x" + data.inputAmount + ")\n" +
            "Produkt: " + OutputResourceKey + " (x" + data.productionAmount + ")\n\n" +
            "DALEJ (ręcznie w Unity):\n" +
            "1. Zaznacz BuildingSystem w scenie GameScene.\n" +
            "2. W Inspectorze dodaj Browar.asset do listy 'Available Buildings'.\n" +
            "3. Podepnij przycisk w build menu wywołujący SetBuildingType(\"Browar\").\n" +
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
        tex.name = "BrowarPlaceholderTex";
        Color fill = new Color(0.85f, 0.65f, 0.15f, 1f); // bursztyn/zloto (piwo)
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = "BrowarPlaceholderSprite";

        AssetDatabase.AddObjectToAsset(tex, data);
        AssetDatabase.AddObjectToAsset(sprite, data);
        data.sprite = sprite;
    }
}
#endif
