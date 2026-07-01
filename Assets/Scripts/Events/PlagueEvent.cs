using UnityEngine;

/// <summary>
/// P4b — ZARAZA (choroba, negatywne). Osadnicy choruja: CALA produkcja stoi przez czas trwania zdarzenia
/// (ProductionBuilding pollituje GameEventSystem.IsActive&lt;PlagueEvent&gt;() — analogicznie do Suszy/raidu,
/// tylko Susza pauzuje WYLACZNIE zbiory, a Zaraza WSZYSTKO). Dodatkowo jednorazowy spadek morale.
/// </summary>
public class PlagueEvent : BaseGameEvent
{
    public override string DisplayName => "Zaraza";
    public override float Duration => 45f;

    protected override void OnStart()
    {
        if (PopulationManager.Instance != null) PopulationManager.Instance.ChangeMorale(-12f);
        NotificationBanner.Show("Zaraza! Osadnicy chorują — produkcja wstrzymana (morale -12).", NotificationBanner.Bad);
    }

    protected override void OnTick(float deltaTime) { }

    protected override void OnEnd()
    {
        NotificationBanner.Show("Zaraza minęła — produkcja wraca do normy.", NotificationBanner.Info);
    }
}
