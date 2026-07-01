using UnityEngine;

/// <summary>Wróg — czerwony, HP=20/dmg=8 (stats placeholder — Phase 13). Phase 8 replaces this with EnemyData SO + 3 types (Wilk/Łucznik/Miecznik).</summary>
public class Enemy : Unit
{
    public override Color UnitColor => data != null ? data.color : Color.red;
    public override string TypeName => data != null ? data.enemyName : "Wróg";

    [Header("Dane typu (08-01 D-07 — ustawiane przez RaidEvent.Configure przy spawnie)")]
    [SerializeField] EnemyData data;

    /// <summary>Przypisany typ wroga (null = uzywa fallbackow z Awake). Tylko-odczyt.</summary>
    public EnemyData Data => data;

    protected override void Awake()
    {
        base.Awake();

        if (data != null)
        {
            // Prefab/instancja z przypisanym EnemyData w inspektorze — zastosuj od razu (D-07).
            Configure(data);
        }
        else
        {
            // Fallback (brak EnemyData) — placeholdery, bez NRE. Nadpisywane gdy RaidEvent wola Configure.
            maxHP = 20;
            currentHP = 20;
            damage = 8;             // D-07 placeholder (balance: Phase 13 / BAL-01)
            attackInterval = 1.0f;  // D-07 placeholder
        }
    }

    /// <summary>
    /// Phase 8 (08-01 T3, D-07) — POJEDYNCZY punkt wstrzykniecia statystyk z EnemyData. Wolany przez
    /// RaidEvent.SpawnWave po Spawn/Initialize i po AddComponent&lt;EnemyAI&gt;. Ustawia statystyki Unit
    /// (HP/dmg/atk), predkosc ruchu (Unit.SetSecondsPerCell) i przekazuje zasieg/isRanged do EnemyAI
    /// (zachowanie ranged = Phase 9 — tu tylko dane). Odswieza pasek HP wedlug nowego maxHP.
    /// </summary>
    public void Configure(EnemyData d)
    {
        if (d == null) return;
        data = d;

        maxHP = d.maxHP;
        currentHP = d.maxHP;
        damage = d.damage;
        attackInterval = d.attackInterval;

        SetSecondsPerCell(d.speed);                 // T2 — wilk szybszy, tank wolniejszy
        GetComponent<EnemyAI>()?.ApplyData(d);      // T4 — null-safe (EnemyAI AddComponent-owane przed Configure)

        // Pasek HP zbudowano w Initialize na domyslnym maxHP — odswiez po ustawieniu maxHP z danych (RESEARCH 7).
        RefreshHealth();
    }
}
