using UnityEngine;

/// <summary>
/// P4b — KUPIEC / KARAWANA (pozytywne). Przejezdny kupiec zostawia dar: +20 drewna i +20 kamienia.
/// Natychmiastowe (Duration 0).
/// </summary>
public class MerchantEvent : BaseGameEvent
{
    public override string DisplayName => "Kupiec";
    public override float Duration => 0f;

    protected override void OnStart()
    {
        var rm = ResourceManager.Instance;
        if (rm != null)
        {
            rm.AddResource("drewno", 20);
            rm.AddResource("kamien", 20);
        }
        NotificationBanner.Show("Przybył kupiec! Podarował 20 drewna i 20 kamienia.", NotificationBanner.Good);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
