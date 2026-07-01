using UnityEngine;

/// <summary>
/// Phase 12 (TRAIN-04, D-05): world-space etykieta "L1/L2/L3" nad wojownikiem.
///
/// Mirror EnemyLabel: legacy <see cref="TextMesh"/> (zero package dependency), parented pod wlascicielem
/// (umiera razem z nim), repozycjonowana + re-sortowana w LateUpdate nad sprite'em jednostki.
/// Poziom czytany NA ZYWO z Warrior.SourceKoszary.Level (lub Warrior.Level gdy brak zrodlowych Koszar),
/// wiec po treningu/awansie label sam sie aktualizuje. Dolaczane przez <see cref="Attach"/> (jak EnemyLabel.Attach).
/// </summary>
public class WarriorLabel : MonoBehaviour
{
    Warrior warrior;
    Transform follow;
    Vector3 worldOffset = new Vector3(0f, 0.6f, 0f);
    SpriteRenderer ownerRenderer;
    TextMesh textMesh;
    MeshRenderer meshRenderer;
    int lastShownLevel = -1;

    /// <summary>Build + attach a level label child above <paramref name="owner"/>. Mirror EnemyLabel.Attach.</summary>
    public static WarriorLabel Attach(Warrior owner, SpriteRenderer ownerRenderer)
    {
        if (owner == null) return null;

        WarriorLabel existing = owner.GetComponentInChildren<WarriorLabel>();
        if (existing != null) return existing;

        GameObject go = new GameObject("WarriorLabel");
        go.transform.SetParent(owner.transform, false);   // destroyed together with the warrior (no leak)

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = "L1";
        tm.characterSize = 0.08f;
        tm.fontSize = 48;                    // high font size + small characterSize = crisp small text
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;

        var label = go.AddComponent<WarriorLabel>();
        label.warrior = owner;
        label.follow = owner.transform;
        label.ownerRenderer = ownerRenderer;
        label.textMesh = tm;
        label.meshRenderer = go.GetComponent<MeshRenderer>();
        label.Refresh();
        return label;
    }

    void Awake()
    {
        if (warrior == null) warrior = GetComponentInParent<Warrior>();
        if (follow == null && warrior != null) follow = warrior.transform;
        if (textMesh == null) textMesh = GetComponent<TextMesh>();
        if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
        if (ownerRenderer == null && warrior != null) ownerRenderer = warrior.GetComponent<SpriteRenderer>();
    }

    int CurrentLevel()
    {
        if (warrior == null) return 1;
        if (warrior.SourceKoszary != null) return warrior.SourceKoszary.Level;
        return Mathf.Max(1, warrior.Level);
    }

    void Refresh()
    {
        int lvl = CurrentLevel();
        if (lvl == lastShownLevel) return;
        lastShownLevel = lvl;
        if (textMesh != null) textMesh.text = "L" + lvl;
    }

    void LateUpdate()
    {
        if (follow == null && warrior != null) follow = warrior.transform;
        if (follow == null) return;

        transform.position = follow.position + worldOffset;
        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;

        // Render just above the owner body (mirror EnemyLabel / UnitHealthBar sorting).
        if (meshRenderer != null && ownerRenderer != null)
        {
            meshRenderer.sortingLayerID = ownerRenderer.sortingLayerID;
            meshRenderer.sortingOrder = ownerRenderer.sortingOrder + 7;
        }

        Refresh();
    }
}
