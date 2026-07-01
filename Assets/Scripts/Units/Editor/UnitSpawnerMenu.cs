#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor menu items for spawning units in Play mode. Uses camera-center fallback
/// (RESEARCH.md D-10 — simpler than SceneView mouse pickup; Event.current.mousePosition
/// is null when invoked from menu bar). For true mouse-cursor spawn, use the
/// DebugSpawnInput runtime helper (keys 1/2/3).
/// </summary>
public static class UnitSpawnerMenu
{
    [MenuItem("Tools/Citadel/Spawn Civilian at Mouse")]
    public static void SpawnCivilian() => SpawnAtCameraCenter<Civilian>("Cywil");

    [MenuItem("Tools/Citadel/Spawn Warrior at Mouse")]
    public static void SpawnWarrior() => SpawnAtCameraCenter<Warrior>("Wojownik");

    [MenuItem("Tools/Citadel/Spawn Enemy at Mouse")]
    public static void SpawnEnemy() => SpawnAtCameraCenter<Enemy>("Wróg");

    // Validate callbacks — disable menu items outside Play mode.
    [MenuItem("Tools/Citadel/Spawn Civilian at Mouse", true)]
    [MenuItem("Tools/Citadel/Spawn Warrior at Mouse", true)]
    [MenuItem("Tools/Citadel/Spawn Enemy at Mouse", true)]
    public static bool ValidateSpawn() => Application.isPlaying;

    static void SpawnAtCameraCenter<T>(string typeName) where T : Unit
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Spawn niedostępny",
                "Editor menu działa tylko w play mode. Naciśnij Play first.",
                "OK");
            return;
        }

        // Use FindFirstObjectByType (Unity 6 preferred — Pitfall 7) instead of deprecated FindObjectOfType
        var grid = Object.FindFirstObjectByType<GridManager>();
        if (grid == null)
        {
            Debug.LogError("UnitSpawnerMenu: GridManager nie znaleziony w scenie");
            return;
        }

        // Camera-center spawn (D-10): main camera viewport center -> ScreenToGrid
        // (Event.current.mousePosition is null from MenuItem callbacks; camera-center is the simple always-works choice.)
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("UnitSpawnerMenu: Camera.main is null — set MainCamera tag on the scene camera");
            return;
        }

        Vector3 viewportCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        Vector2Int cell = grid.ScreenToGrid(viewportCenter);

        if (cell.x < 0 || cell.y < 0)
        {
            Debug.LogWarning($"UnitSpawnerMenu: camera center poza siatką ({cell.x},{cell.y}) — przesuń kamerę nad grid");
            return;
        }

        // UnitSpawner.Spawn already enforces IsCellOccupied + logs warning if occupied (UNIT-05)
        T unit = UnitSpawner.Spawn<T>(cell.x, cell.y);
        if (unit != null)
            Debug.Log($"Wyspawnowano {typeName} na ({cell.x},{cell.y})");
    }
}
#endif
