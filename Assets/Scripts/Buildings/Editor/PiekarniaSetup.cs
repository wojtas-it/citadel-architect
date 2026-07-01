using UnityEngine;
using UnityEditor;

#if UNITY_EDITOR
// Tworzy/aktualizuje BuildingData asset dla Piekarni (lancuch produkcyjny: zboze -> chleb).
//
// Po co osobny edytor zamiast recznie pisanego .asset (YAML):
//  - AssetDatabase.CreateAsset nadaje assetowi poprawny GUID i .meta (jak Tartak/Pole Zboza),
//  - sprite jest generowany proceduralnie (placeholder, brak gotowego sprite Piekarni w BuildingSystem),
//  - menu mozna uruchomic ponownie -> asset zostaje zaktualizowany (idempotentne).
//
// UWAGA: build cost (drewno/kamien) i balans (inputAmount, interwal) sa placeholderem do zestrojenia
// podczas testow (zgodnie z CLAUDE.md: liczby ustalamy iteracyjnie).
public static class PiekarniaSetup
{
    private const string AssetFolder = "Assets/Scripts/Buildings/Data";
    private const string AssetPath = AssetFolder + "/Piekarnia.asset";

    // Klucze surowcow zgodne z ResourceManager: wejscie "zboze" (jak Pole Zboza), wyjscie "chleb"
    // (koszt treningu wojownika w Koszarach). Trzymaj ASCII (pliki Buildings sa Windows-1250).
    private const string InputResourceKey = "zboze";
    private const string OutputResourceKey = "chleb";

    [MenuItem("Tools/Citadel/Create Piekarnia Asset")]
    public static void CreatePiekarniaAsset()
    {
        EnsureDataFolder();

        // Jesli asset juz istnieje, zaktualizuj go w miejscu (zachowuje GUID, nie tworzy duplikatu).
        BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(AssetPath);
        bool isNew = data == null;
        if (isNew)
        {
            data = ScriptableObject.CreateInstance<BuildingData>();
        }

        // ----- Wartosci Piekarni (placeholder do balansu) -----
        data.buildingName = "Piekarnia";
        data.gridSize = new Vector2Int(2, 2);   // jak Tartak/Kamieniolom (sredni budynek)
        data.spriteScale = 0.25f;               // zgodnie z innymi assetami w Data/
        data.woodCost = 15;                     // koszt mid-buildingu (Tartak=10, Szpital=20+15)
        data.stoneCost = 10;
        data.populationProvided = 0;
        data.maxWorkers = 2;                    // 2 piekarzy (skaluje tempo jak inni producenci)
        data.isBarracks = false;
        data.isHealer = false;

        // Produkcja: zuzywa zboze, wytwarza chleb.
        data.isProducer = true;
        data.producedResource = OutputResourceKey;  // "chleb"
        data.productionAmount = 1;
        data.productionInterval = 12f;              // wolniej niz Pole Zboza (5s): chleb ma powstawac
                                                    // wyrazniej wolniej niz przybywa zboze (zboze sie odklada)
        data.inputResource = InputResourceKey;      // "zboze"
        data.inputAmount = 1;                        // 1 zboze -> 1 chleb na cykl

        data.canBeDestroyed = true;
        data.maxHP = 0;

        if (isNew)
        {
            AssetDatabase.CreateAsset(data, AssetPath);
        }

        // Placeholder sprite: pomaranczowy kwadrat (odrozni Piekarnie od innych budynkow).
        // Trzymany jako sub-asset BuildingData, zeby nie tworzyc osobnych plikow PNG i ich importu.
        EnsurePlaceholderSprite(data);

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Piekarnia BuildingData {(isNew ? "utworzona" : "zaktualizowana")}: {AssetPath} " +
                  $"(wejście={InputResourceKey} x{data.inputAmount} -> wyjście={OutputResourceKey} x{data.productionAmount})");

        EditorUtility.DisplayDialog(
            "Piekarnia",
            (isNew ? "Utworzono" : "Zaktualizowano") + " Piekarnia.asset w Scripts/Buildings/Data/\n\n" +
            "Surowiec wejściowy: " + InputResourceKey + " (x" + data.inputAmount + ")\n" +
            "Produkt: " + OutputResourceKey + " (x" + data.productionAmount + ")\n\n" +
            "DALEJ (ręcznie w Unity):\n" +
            "1. Zaznacz BuildingSystem w scenie GameScene.\n" +
            "2. W Inspectorze dodaj Piekarnia.asset do listy 'Available Buildings'.\n" +
            "3. Podepnij przycisk w build menu wywołujący SetBuildingType(\"Piekarnia\").\n" +
            "4. (Opcjonalnie) podmień placeholder sprite na docelowy.",
            "OK");

        // Zaznacz asset w Project window dla wygody.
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
        tex.name = "PiekarniaPlaceholderTex";
        Color fill = new Color(0.85f, 0.55f, 0.20f, 1f); // pomaranczowy (chleb/piec)
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = "PiekarniaPlaceholderSprite";

        AssetDatabase.AddObjectToAsset(tex, data);
        AssetDatabase.AddObjectToAsset(sprite, data);
        data.sprite = sprite;
    }
}
#endif
