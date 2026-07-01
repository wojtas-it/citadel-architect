using UnityEngine;

/// <summary>
/// P4b — POZAR (kleska, negatywne). Natychmiastowe: splonely zapasy drewna (do 30) + lekki spadek morale.
/// Duration 0 => efekt w OnStart, zdarzenie konczy sie od razu (nie blokuje slotu eventu).
/// </summary>
public class FireEvent : BaseGameEvent
{
    public override string DisplayName => "Pożar";
    public override float Duration => 0f;

    protected override void OnStart()
    {
        var rm = ResourceManager.Instance;
        int burned = 0;
        if (rm != null)
        {
            burned = Mathf.Min(rm.GetResourceAmount("drewno"), 30);
            if (burned > 0) rm.RemoveResource("drewno", burned);
        }
        if (PopulationManager.Instance != null) PopulationManager.Instance.ChangeMorale(-5f);
        NotificationBanner.Show($"Pożar! Spłonęło {burned} drewna (morale -5).", NotificationBanner.Bad);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
