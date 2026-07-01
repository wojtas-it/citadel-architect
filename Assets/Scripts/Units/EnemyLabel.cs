using UnityEngine;

/// <summary>
/// Phase 8 (08-01 T6, D-03) — world-space text label that follows an enemy, built from a legacy
/// <see cref="TextMesh"/> (zero package dependency; no TMP "Import Essentials" prompt). Mirrors the
/// UnitHealthBar follow pattern: parented under the owner so it dies with it, repositioned + re-sorted
/// in LateUpdate, text set ONCE on attach (no per-frame string alloc).
///
/// Added at runtime via <see cref="Attach"/> (AddComponent) by UnitSpawner.ApplyEnemyVisual — never
/// dragged in the inspector. Renderer choice (08-01 T6b): TextMesh is the zero-dependency default; swap
/// to world-space TMP later if crisper text is wanted (the project already imports TMPro elsewhere).
/// </summary>
public class EnemyLabel : MonoBehaviour
{
    Transform follow;
    Vector3 worldOffset = new Vector3(0f, 0.45f, 0f);   // ~half a cell above the body
    SpriteRenderer ownerRenderer;
    MeshRenderer meshRenderer;

    /// <summary>Build + attach a label child showing <paramref name="text"/> above <paramref name="owner"/>.</summary>
    public static EnemyLabel Attach(Unit owner, string text, SpriteRenderer ownerRenderer)
    {
        if (owner == null) return null;

        GameObject go = new GameObject("EnemyLabel");
        go.transform.SetParent(owner.transform, false);   // destroyed together with the enemy (no leak)

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.characterSize = 0.08f;
        tm.fontSize = 48;                    // high font size + small characterSize = crisp small text
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;

        var label = go.AddComponent<EnemyLabel>();
        label.follow = owner.transform;
        label.ownerRenderer = ownerRenderer;
        label.meshRenderer = go.GetComponent<MeshRenderer>();
        return label;
    }

    void LateUpdate()
    {
        if (follow == null) return;
        transform.position = follow.position + worldOffset;

        // Render just above the owner body (mirrors UnitHealthBar.sortingOrder = owner + N).
        if (meshRenderer != null && ownerRenderer != null)
        {
            meshRenderer.sortingLayerID = ownerRenderer.sortingLayerID;
            meshRenderer.sortingOrder = ownerRenderer.sortingOrder + 7;
        }
    }
}
