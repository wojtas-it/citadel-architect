/// <summary>
/// Rola osadnika przypisanego do budynku pracy (Phase 4).
/// Worker  = przypisany do budynku produkcyjnego ("Zbieracze/Pracownicy").
/// Warrior = przypisany do Koszar (wojownik off-grid, wychodzi dopiero w raidzie — Phase 5).
/// Używane przez WorkerSlots, PopulationManager (rozbicie na role) oraz hook śmierci Unit.OnUnitDied.
/// </summary>
public enum WorkerRole
{
    Worker,
    Warrior
}
