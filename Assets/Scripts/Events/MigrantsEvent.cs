using UnityEngine;

/// <summary>
/// P4b — PRZYBYSZE / OSADNICY (pozytywne). Do osady dolacza grupa osadnikow: +3 populacji (wolnej i max,
/// jak model Domow). Natychmiastowe (Duration 0).
/// </summary>
public class MigrantsEvent : BaseGameEvent
{
    public override string DisplayName => "Przybysze";
    public override float Duration => 0f;

    protected override void OnStart()
    {
        if (PopulationManager.Instance != null) PopulationManager.Instance.AddMaxPopulation(3);
        NotificationBanner.Show("Przybyli nowi osadnicy! (+3 populacji)", NotificationBanner.Good);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
