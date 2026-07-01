using UnityEngine;

/// <summary>
/// P4b — URODZAJ (pozytywne). Obfite zbiory: +40 zboza, +25 jagod. Scheduler odpala poza zima.
/// Natychmiastowe (Duration 0).
/// </summary>
public class BountifulHarvestEvent : BaseGameEvent
{
    public override string DisplayName => "Urodzaj";
    public override float Duration => 0f;

    protected override void OnStart()
    {
        var rm = ResourceManager.Instance;
        if (rm != null)
        {
            rm.AddResource("zboze", 40);
            rm.AddResource("jagody", 25);
        }
        NotificationBanner.Show("Urodzaj! Zbiory obrodziły (+40 zboża, +25 jagód).", NotificationBanner.Good);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
