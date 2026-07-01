using UnityEngine;
using UnityEngine.EventSystems;
using System;

/// <summary>
/// Klik-w-postawiony-budynek → zaznaczenie (Phase 4, D-05 — brakujący mechanizm).
///
/// BuildingSystem.Update konsumuje lewy przycisk na stawianie i prawy na usuwanie. Kiedy NIE
/// jesteśmy w trybie stawiania (currentBuildingData == null), lewy klik dotąd nic nie robił —
/// to jest wolne miejsce na zaznaczanie. Ten komponent:
///   - czeka aż BuildingSystem NIE stawia (IsPlacing == false), inaczej oddaje klik stawianiu,
///   - ignoruje kliki nad UI (panel/przyciski),
///   - hit-testuje kliknięte pole siatki wobec prostokątów budynków (jak RemoveBuilding),
///   - emituje OnBuildingSelected(building) gdy trafi, albo OnSelectionCleared() na pustym terenie.
///
/// Nie obsługuje prawego przycisku — usuwanie zostaje w BuildingSystem. Przypinany do obiektu
/// sceny przez człowieka (patrz 04-MANUAL-CHECKLIST.md); buildingSystem przeciągany w inspektorze.
/// </summary>
public class BuildingSelector : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Scena: BuildingSystem — żeby odłożyć zaznaczanie gdy gracz stawia budynek.")]
    [SerializeField] private BuildingSystem buildingSystem;

    /// <summary>Wybrano postawiony budynek (otwórz panel przypisywania/rekrutacji).</summary>
    public static event Action<Building> OnBuildingSelected;

    /// <summary>Kliknięto pusty teren — wyczyść zaznaczenie (zamknij panel).</summary>
    public static event Action OnSelectionCleared;

    /// <summary>Zewnętrzne wymuszenie zamknięcia panelu (np. gdy gracz wchodzi w tryb stawiania budynku).</summary>
    public static void ClearSelection() => OnSelectionCleared?.Invoke();

    void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;

        // Tryb stawiania wygrywa — niech BuildingSystem postawi budynek.
        if (buildingSystem != null && buildingSystem.IsPlacing) return;

        // 05-03: tryb stawiania flagi wygrywa — lewy klik stawia flage (FlagPlacement), nie zaznaczaj budynku.
        if (FlagPlacement.Instance != null && FlagPlacement.Instance.IsPlacingFlag) return;

        // Nie reaguj na kliki nad UI (panel / przyciski build-menu).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        if (GridManager.Instance == null) return;

        Vector2Int cell = GridManager.Instance.ScreenToGrid(Input.mousePosition);

        // Hit-test prostokąta budynku (ten sam test co RemoveBuilding w BuildingSystem).
        Building[] allBuildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (Building building in allBuildings)
        {
            bool isInBuildingArea =
                cell.x >= building.gridX && cell.x < building.gridX + building.gridSize.x &&
                cell.y >= building.gridY && cell.y < building.gridY + building.gridSize.y;

            if (isInBuildingArea)
            {
                OnBuildingSelected?.Invoke(building);
                return;
            }
        }

        // Pusty teren → wyczyść zaznaczenie.
        OnSelectionCleared?.Invoke();
    }
}
