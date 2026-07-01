using UnityEngine;

/// <summary>
/// P4b — PLAGA SZCZUROW (kleska, negatywne). Szczury zjadaja czesc zapasow: do 25 zboza i do 15 chleba.
/// Natychmiastowe (Duration 0).
/// </summary>
public class RatPlagueEvent : BaseGameEvent
{
    public override string DisplayName => "Plaga szczurów";
    public override float Duration => 0f;

    protected override void OnStart()
    {
        var rm = ResourceManager.Instance;
        int grain = 0, bread = 0;
        if (rm != null)
        {
            grain = Mathf.Min(rm.GetResourceAmount("zboze"), 25);
            if (grain > 0) rm.RemoveResource("zboze", grain);
            bread = Mathf.Min(rm.GetResourceAmount("chleb"), 15);
            if (bread > 0) rm.RemoveResource("chleb", bread);
        }
        NotificationBanner.Show($"Plaga szczurów! Zjadły {grain} zboża i {bread} chleba.", NotificationBanner.Bad);
    }

    protected override void OnTick(float deltaTime) { }
    protected override void OnEnd() { }
}
