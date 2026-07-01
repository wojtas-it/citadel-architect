using UnityEngine;

/// <summary>
/// Runtime debug helper: press 1/2/3 while in Play mode to spawn Civilian/Warrior/Enemy
/// at the grid cell currently under the mouse cursor. Complements the editor menu
/// (which uses camera-center fallback — D-10) by giving precise mouse positioning
/// without needing SceneView OnGUI integration.
///
/// Attach this MonoBehaviour to any GameObject in GameScene (e.g., HUDController) — Inspector workflow.
/// </summary>
public class DebugSpawnInput : MonoBehaviour
{
    [Header("Debug Spawn Keys")]
    [Tooltip("Hot key 1 → Civilian spawn at mouse cursor")]
    [SerializeField] KeyCode civilianKey = KeyCode.Alpha1;

    [Tooltip("Hot key 2 → Warrior spawn at mouse cursor")]
    [SerializeField] KeyCode warriorKey = KeyCode.Alpha2;

    [Tooltip("Hot key 3 → Enemy spawn at mouse cursor")]
    [SerializeField] KeyCode enemyKey = KeyCode.Alpha3;

    void Update()
    {
        if (Input.GetKeyDown(civilianKey)) SpawnAtMouse<Civilian>("Cywil");
        else if (Input.GetKeyDown(warriorKey)) SpawnAtMouse<Warrior>("Wojownik");
        else if (Input.GetKeyDown(enemyKey))    SpawnAtMouse<Enemy>("Wróg");
    }

    void SpawnAtMouse<T>(string typeName) where T : Unit
    {
        if (GridManager.Instance == null)
        {
            Debug.LogError("DebugSpawnInput: GridManager.Instance == null");
            return;
        }

        // ScreenToGrid already does ScreenPointToRay + groundPlane.Raycast + WorldToGrid
        Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);

        if (cell.x < 0 || cell.y < 0)
        {
            Debug.LogWarning("DebugSpawnInput: mysz poza siatką — wskaż komórkę grid");
            return;
        }

        T unit = UnitSpawner.Spawn<T>(cell.x, cell.y);
        if (unit != null)
            Debug.Log($"DebugSpawnInput: {typeName} na ({cell.x},{cell.y})");
    }
}
