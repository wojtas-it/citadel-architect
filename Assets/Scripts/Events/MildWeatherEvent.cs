using UnityEngine;

/// <summary>
/// P4b — LAGODNA POGODA (pozytywne). Pogodne dni: osadnicy odpoczeli, +8 morale. Natychmiastowe (Duration 0).
/// </summary>
public class MildWeatherEvent : BaseGameEvent
{
    public override string DisplayName => "Łagodna pogoda";
    public override float Duration => 0f;

    protected override void OnStart()
    {
        if (PopulationManager.Instance != null) PopulationManager.Instance.ChangeMorale(8f);
        NotificationBanner.Show("Łagodna pogoda — osadnicy odpoczęli (+8 morale).", NotificationBanner.Good);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
