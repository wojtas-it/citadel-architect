using UnityEngine;

/// <summary>
/// Phase 9 (09-01, RANGE-01/02) — lekki, generyczny helper strzalu z dystansu. Trzymany per-jednostka
/// (jedna instancja na lucznika, tworzona w runtime przez EnemyAI). NIE jest MonoBehaviour — to plain
/// class, by uniknac narzutu GameObject/komponentu przy 20-30 lucznikach (RESEARCH §3.3, OQ-9).
///
/// Odpowiedzialnosci:
///   - <see cref="InRange"/>: test zasiegu w komorkach (Chebyshev — spojne z aggroRadius/melee, RESEARCH §2).
///   - <see cref="Shoot"/>: INSTANT HIT — <c>target.TakeDamage(damage)</c> przez <see cref="IDamageable"/>
///     (kontrakt nie zna stronnictwa — Unit i Health oba go implementuja, gotowe pod ranged gracza w v2/ADV-03)
///     + linia <see cref="LineRenderer"/> ~0.3s + opcjonalny particle-burst.
///   - <see cref="Tick"/>: chowa linie po uplynieciu czasu (timer-in-Update, NIE coroutine — zero GC/strzal).
///
/// LineRenderer tworzony LAZY przy pierwszym strzale i REUZYWANY (zero alokacji/strzal). sortingOrder=2000
/// (> Unit 1000+, RESEARCH §3.1) by linia byla nad jednostkami. Material serializowany przez wolajacego
/// z runtime-fallbackiem "Sprites/Default" (URP-safe, bez magenty — RESEARCH §3.4, OQ-4).
///
/// v1: wolany TYLKO z <see cref="EnemyAI"/> gdy enemy.isRanged. Cooldown gatuje wolajacy (EnemyAI shotTimer).
/// </summary>
public class RangedAttack
{
    const float LineWidth = 0.05f;
    const int LineSortingOrder = 2000;   // > Unit (1000 + ...) — linia nad jednostkami (RESEARCH §3.1)

    readonly Transform owner;            // parent dla GO linii (porzadek w hierarchii + auto-Destroy z lucznikiem)
    readonly float lineDuration;         // ile sekund linia jest widoczna po strzale (D-02 ~0.3s)
    readonly Material lineMaterial;      // serializowany przez wolajacego; null => runtime fallback
    readonly Color lineColor;            // red = wrog (konfigurowalny pod v2)
    readonly ParticleSystem impact;      // opcjonalna, reuzywana instancja burstu (null => sama linia)

    LineRenderer line;                   // lazy + reuse (jedna na lucznika)
    float lineHideAt;                    // Time.time, po ktorym linie chowamy
    bool lineShown;                      // czy linia jest aktualnie widoczna (unikamy enabled set co frame)

    /// <summary>
    /// Distance check (Chebyshev, w komorkach gridu) — spojne z EnemyAI.aggroRadius i melee 8-adjacency.
    /// RESEARCH §2: gra jest grid-based, NIE physics raycast / world Vector2.Distance.
    /// </summary>
    public static int Cheb(int ax, int ay, int bx, int by)
        => Mathf.Max(Mathf.Abs(ax - bx), Mathf.Abs(ay - by));

    public RangedAttack(Transform owner, float lineDuration, Material lineMaterial, Color lineColor,
                        ParticleSystem impact = null)
    {
        this.owner = owner;
        this.lineDuration = Mathf.Max(0.01f, lineDuration);
        this.lineMaterial = lineMaterial;
        this.lineColor = lineColor;
        this.impact = impact;
    }

    /// <summary>Czy cel jest w zasiegu (Chebyshev &lt;= range) liczac w komorkach gridu.</summary>
    public bool InRange(int selfX, int selfY, int targetX, int targetY, int range)
        => Cheb(selfX, selfY, targetX, targetY) <= range;

    /// <summary>
    /// INSTANT HIT: zadaj <paramref name="damage"/> celowi (IDamageable) i narysuj linie strzalu.
    /// Null-safe — null target = no-op (brak NRE). Wolajacy odpowiada za zasieg + cooldown.
    /// </summary>
    public void Shoot(IDamageable target, int damage, Vector3 from, Vector3 to)
    {
        if (target == null) return;        // cel zniknal/zginal miedzy decyzja a strzalem — nic nie rob (D-03)

        target.TakeDamage(damage);         // jednolity kontrakt z melee/Cytadela (RANGE-01)
        FireLine(from, to);                // wizual (RANGE-02)

        if (impact != null)                // opcjonalny burst na pozycji celu (T5, skip-friendly)
        {
            impact.transform.position = to;
            impact.Play();
        }
    }

    /// <summary>Wywolywac co klatke z EnemyAI.Update — chowa linie po lineDuration (timer-in-Update, zero GC).</summary>
    public void Tick()
    {
        if (lineShown && Time.time >= lineHideAt)
        {
            lineShown = false;
            if (line != null) line.enabled = false;
        }
    }

    /// <summary>Pokaz linie od-do na lineDuration. Lazy-tworzy LineRenderer raz, potem reuzywa (zero alokacji/strzal).</summary>
    void FireLine(Vector3 from, Vector3 to)
    {
        EnsureLine();
        if (line == null) return;          // owner zniszczony — nic nie rysuj

        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.enabled = true;
        lineShown = true;
        lineHideAt = Time.time + lineDuration;
    }

    void EnsureLine()
    {
        if (line != null) return;
        if (owner == null) return;         // lucznik zniszczony przed pierwszym strzalem — pomijamy

        var go = new GameObject("ShotLine");
        go.transform.SetParent(owner, false);

        line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth = LineWidth;
        line.endWidth = LineWidth;
        line.useWorldSpace = true;
        line.numCapVertices = 0;
        line.alignment = LineAlignment.View;
        // Material: serializowany (URP-safe) z runtime fallbackiem na Sprites/Default (bez magenty — RESEARCH §3.4).
        line.material = lineMaterial != null ? lineMaterial : new Material(Shader.Find("Sprites/Default"));
        line.startColor = lineColor;
        line.endColor = lineColor;
        line.sortingOrder = LineSortingOrder;   // nad jednostkami (Unit uzywa 1000+)
        line.enabled = false;
    }
}
