using UnityEngine;

/// <summary>
/// Ksztalt placeholder-sprite'a wroga (D-03). Wszyscy wrogowie sa CZERWONI;
/// rozroznienie typow = ksztalt + etykieta nad jednostka.
/// </summary>
public enum EnemyShape { Square, Triangle, Diamond, Hexagon, Circle }

/// <summary>
/// Phase 8 (08-01, D-01) — dane typu wroga (ScriptableObject). Definiuje statystyki bojowe,
/// predkosc ruchu i wyglad placeholder. Tworzone przez Assets > Create > Citadel > Enemy Data.
/// Wzorzec: BuildingData (ten sam root menu "Citadel/").
///
/// Przechowuje TYLKO maxHP — biezace HP zyje na instancji Unit (jak u kazdej jednostki).
/// Enemy.Configure(EnemyData) wstrzykuje te wartosci do Unit + EnemyAI w czasie spawnu (D-07).
/// attackRange / isRanged sa TYLKO przechowywane w Phase 8 — zachowanie ranged = Phase 9 (D-08).
/// </summary>
[CreateAssetMenu(fileName = "NewEnemy", menuName = "Citadel/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identyfikacja")]
    public string enemyName = "Wilk";

    [Tooltip("Tekst world-space nad jednostką (D-03): wilk / lucznik / tank.")]
    public string label = "wilk";

    [Header("Walka")]
    public int maxHP = 15;
    public int damage = 3;

    [Tooltip("Sekundy między atakami.")]
    public float attackInterval = 1f;

    [Tooltip("Zasięg ataku w komórkach (1 = melee). Phase 8 tylko przechowuje; ranged = Phase 9.")]
    public int attackRange = 1;

    [Tooltip("Czy jednostka strzela z dystansu. Phase 8 tylko przechowuje; pocisk = Phase 9 (D-08).")]
    public bool isRanged = false;

    [Header("Ruch")]
    [Tooltip("SEKUNDY NA KOMÓRKĘ — NIŻSZE = SZYBSZE. Wilk 0.4 (szybki), Tank 0.8 (wolny).")]
    public float speed = 0.4f;

    [Header("Wygląd (placeholder — wszyscy CZERWONI, D-03)")]
    public Color color = Color.red;
    public EnemyShape shape = EnemyShape.Square;

    [Tooltip("Opcjonalny sprite (escape hatch na docelową grafikę). Nadpisuje generowany kształt.")]
    public Sprite spriteOverride;

    /// <summary>Obrazenia na minute — uzywane przez miekki limit dmg/min budzetu (D-06).</summary>
    public float DamagePerMinute => attackInterval > 0f ? damage * (60f / attackInterval) : 0f;
}
