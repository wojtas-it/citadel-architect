using UnityEngine;

/// <summary>
/// P4b — SNIEZYCA (kleska zimowa, negatywne). Mroz scina morale (-10) i kaze zuzyc dodatkowe zapasy chleba
/// (do 10). Scheduler odpala ja tylko zima. Krotki czas trwania (efekt nakladany w OnStart).
/// </summary>
public class BlizzardEvent : BaseGameEvent
{
    public override string DisplayName => "Śnieżyca";
    public override float Duration => 30f;

    protected override void OnStart()
    {
        if (PopulationManager.Instance != null) PopulationManager.Instance.ChangeMorale(-10f);

        var rm = ResourceManager.Instance;
        int eaten = 0;
        if (rm != null)
        {
            eaten = Mathf.Min(rm.GetResourceAmount("chleb"), 10);
            if (eaten > 0) rm.RemoveResource("chleb", eaten);
        }
        NotificationBanner.Show($"Śnieżyca! Mróz ścina morale (-10), zjedzono {eaten} chleba.", NotificationBanner.Bad);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
