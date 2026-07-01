using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Citadel > Build Unit Visual Sets.
/// One-click setup for PixelLab.ai 8-direction unit exports under Assets/Characters/:
/// 1) fixes import settings (Sprite/Single, Point filter, 68 PPU, no compression) on every PNG
///    under Assets/Characters so the pixel art renders crisp at the grid's scale (1 cell = 1 unit).
/// 2) builds/refreshes UnitVisualSet assets in Assets/Resources/UnitVisuals/ by scanning each
///    unit's rotations/ (idle) and animations/&lt;AnimName&gt;/ (walk) folders.
/// </summary>
public static class UnitVisualImporter
{
    const string CharactersRoot = "Assets/Characters";
    const string OutputFolder = "Assets/Resources/UnitVisuals";
    const float PixelsPerUnit = 68f;

    // Index order matches UnitVisualSet.Direction8 (E, NE, N, NW, W, SW, S, SE).
    static readonly string[] DirNames =
    {
        "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east"
    };

    [MenuItem("Tools/Citadel/Build Unit Visual Sets")]
    public static void BuildAll()
    {
        SetImportSettingsRecursive(CharactersRoot);

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "UnitVisuals");

        BuildSet("Assets/Characters/wolf/wolf", "Run", null, "Wolf");
        BuildSet("Assets/Characters/villager/villager", "Walking", null, "Villager");
        BuildSet("Assets/Characters/warrior/warrior", "Walking", "Lead_Jab", "Warrior");
        BuildSet("Assets/Characters/archer/archer", "Walking", "shooting_with_a_bow", "Archer");
        BuildSet("Assets/Characters/swordsman/swordsman", "Walking", "Lead_Jab", "Swordsman");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("UnitVisualImporter: hotowe -- Wolf.asset / Villager.asset w Assets/Resources/UnitVisuals/");
    }

    static void SetImportSettingsRecursive(string folder)
    {
        if (!Directory.Exists(folder)) return;

        foreach (var file in Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories))
        {
            string assetPath = file.Replace('\\', '/');
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer)) continue;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)) { importer.spritePixelsPerUnit = PixelsPerUnit; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }

            if (changed)
                importer.SaveAndReimport();
        }
    }

    /// <summary>
    /// baseFolder e.g. "Assets/Characters/warrior/warrior". walkAnimName e.g. "Walking".
    /// attackAnimName e.g. "Lead_Jab" / "shooting_with_a_bow", or null if the unit has no attack animation.
    /// </summary>
    static void BuildSet(string baseFolder, string walkAnimName, string attackAnimName, string assetName)
    {
        var set = ScriptableObject.CreateInstance<UnitVisualSet>();
        set.idle = new Sprite[8];
        set.walk = new UnitVisualSet.DirAnim[8];
        set.attack = new UnitVisualSet.DirAnim[8];

        for (int i = 0; i < 8; i++)
        {
            string dir = DirNames[i];
            set.idle[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{baseFolder}/rotations/{dir}.png");
            set.walk[i] = LoadAnimFrames(baseFolder, walkAnimName, dir);
            set.attack[i] = attackAnimName != null
                ? LoadAnimFrames(baseFolder, attackAnimName, dir)
                : new UnitVisualSet.DirAnim { frames = new Sprite[0] };

            if (set.idle[i] == null)
                Debug.LogWarning($"UnitVisualImporter: brak idle sprite'a {baseFolder}/rotations/{dir}.png");
        }

        string outPath = $"{OutputFolder}/{assetName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<UnitVisualSet>(outPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(set, existing);
            EditorUtility.SetDirty(existing);
        }
        else
        {
            AssetDatabase.CreateAsset(set, outPath);
        }
    }

    /// <summary>Loads frame_000.png, frame_001.png, ... until a file is missing (handles 3, 4 or 5-frame anims).</summary>
    static UnitVisualSet.DirAnim LoadAnimFrames(string baseFolder, string animName, string dir)
    {
        var frames = new List<Sprite>();
        for (int f = 0; f < 10; f++)
        {
            string path = $"{baseFolder}/animations/{animName}/{dir}/frame_00{f}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) break;
            frames.Add(sprite);
        }
        return new UnitVisualSet.DirAnim { frames = frames.ToArray() };
    }
}
