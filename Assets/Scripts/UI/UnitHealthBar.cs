using UnityEngine;

/// <summary>
/// Reusable, runtime-instantiated, world-space HP bar (D-01). Binds to ANY <see cref="IDamageable"/> —
/// a <see cref="Unit"/> in Phase 3, and the Citadel's <see cref="Health"/> in Phase 7 (CIT-03) — and shrinks
/// its fill when the bound target's HP changes. Built entirely in code (no scene authoring, no Canvas, no TMP):
/// two world-space <see cref="SpriteRenderer"/> quads (dark background + colored fill) using a shared cached
/// white sprite.
///
/// Allocation discipline: the children + the sprite are created ONCE (in <see cref="Create"/>); per-change
/// work is a localScale set + a color tint (event-driven via <c>OnHealthChanged</c>, no per-frame polling,
/// no per-frame <c>new</c>). LateUpdate only repositions/re-sorts (cheap int/vector sets).
/// </summary>
public class UnitHealthBar : MonoBehaviour
{
    const float BarWidth = 0.8f;    // world units (matches ~one grid cell of the placeholder square)
    const float BarHeight = 0.12f;

    static Sprite cachedSprite;     // shared across ALL bars — zero per-bar texture allocation

    IDamageable target;
    Transform follow;               // the owner transform the bar hovers above
    Vector3 worldOffset;
    SpriteRenderer ownerRenderer;   // to render the bar just above the owner body (sorting order)

    SpriteRenderer background;
    SpriteRenderer fill;
    bool hidden = false;   // Phase 4.2: pasek ukryty razem z jednostką (wejście do budynku)

    // Kolory wypelnienia: pelne HP -> fillFull, niskie -> fillEmpty (Lerp wg ratio). Domyslnie zielony->czerwony
    // (obroncy). Wrogowie ustawiaja czerwony->ciemnoczerwony przez SetFillColors (rozroznienie wizualne).
    Color fillFull = Color.green;
    Color fillEmpty = Color.red;

    /// <summary>
    /// Phase 4.2 — pokaż/ukryj pasek HP razem z jednostką (wejście/wyjście z budynku). Pasek to osobne
    /// dziecko (2 quady), więc Unit.SetVisible(spriteRenderer) sam go nie chował → zostawał wiszący nad
    /// pustą komórką. Togglujemy renderery obu quadów; LateUpdate i tak omija pozycjonowanie gdy ukryty.
    /// </summary>
    public void SetVisible(bool visible)
    {
        hidden = !visible;
        if (background != null) background.enabled = visible;
        if (fill != null) fill.enabled = visible;
    }

    /// <summary>
    /// Factory: build a bar bound to <paramref name="dmg"/>, hovering at <paramref name="offset"/> above
    /// <paramref name="followTransform"/>. <paramref name="ownerRenderer"/> (optional) is used to keep the
    /// bar's sorting order just above the owner sprite. Reusable over the Citadel: pass its Health + transform.
    /// </summary>
    public static UnitHealthBar Create(IDamageable dmg, Transform followTransform, Vector3 offset, SpriteRenderer ownerRenderer)
    {
        GameObject go = new GameObject("HealthBar");
        // Parent under the owner so the bar is destroyed together with it (no orphaned bar / no leak).
        if (followTransform != null)
            go.transform.SetParent(followTransform, false);
        var bar = go.AddComponent<UnitHealthBar>();
        bar.Build(dmg, followTransform, offset, ownerRenderer);
        return bar;
    }

    void Build(IDamageable dmg, Transform followTransform, Vector3 offset, SpriteRenderer owner)
    {
        target = dmg;
        follow = followTransform;
        worldOffset = offset;
        ownerRenderer = owner;

        // Background quad (dark, full width) + fill quad (colored, scaled by HP ratio). Both are siblings
        // under this bar root, sharing its origin; the fill is left-anchored in Refresh() via localPosition.
        background = MakeQuad("HealthBar_BG", new Color(0.1f, 0.1f, 0.1f, 0.85f), BarWidth);
        fill = MakeQuad("HealthBar_Fill", Color.green, BarWidth);

        Refresh();

        if (target != null)
            target.OnHealthChanged += Refresh;
    }

    SpriteRenderer MakeQuad(string childName, Color color, float width)
    {
        GameObject q = new GameObject(childName);
        q.transform.SetParent(transform, false);
        var sr = q.AddComponent<SpriteRenderer>();
        sr.sprite = GetBarSprite();
        sr.color = color;
        q.transform.localScale = new Vector3(width, BarHeight, 1f);
        return sr;
    }

    /// <summary>Shrink the fill to currentHP/maxHP, left-anchored so it depletes rightward; tint by ratio.</summary>
    void Refresh()
    {
        if (fill == null || target == null) return;

        int max = target.MaxHP <= 0 ? 1 : target.MaxHP;
        float ratio = Mathf.Clamp01((float)target.CurrentHP / max);

        // Left-anchor: scale X by ratio, then shift left by half the lost width so the bar empties to the right.
        fill.transform.localScale = new Vector3(BarWidth * ratio, BarHeight, 1f);
        fill.transform.localPosition = new Vector3(-BarWidth * (1f - ratio) * 0.5f, 0f, 0f);

        // Cheap fillEmpty -> fillFull tint by remaining HP (no allocation). Obroncy: zielony->czerwony;
        // wrogowie: czerwony->ciemnoczerwony (SetFillColors).
        fill.color = Color.Lerp(fillEmpty, fillFull, ratio);
    }

    /// <summary>
    /// Ustaw kolory wypelnienia paska (pelne HP -> <paramref name="full"/>, niskie -> <paramref name="empty"/>).
    /// Wrogowie wolaja to z odcieniami czerwieni, by ich paski byly CZERWONE (rozroznienie od obroncow).
    /// </summary>
    public void SetFillColors(Color full, Color empty)
    {
        fillFull = full;
        fillEmpty = empty;
        Refresh();
    }

    void LateUpdate()
    {
        if (follow == null) return;

        transform.position = follow.position + worldOffset;

        // Keep the bar above the owner body. Owner sprite uses sortingOrder = 1000 + (gw+gh) - (x+y);
        // +5 / +6 puts BG/fill safely above it without per-frame allocation.
        if (ownerRenderer != null)
        {
            if (background != null) background.sortingOrder = ownerRenderer.sortingOrder + 5;
            if (fill != null) fill.sortingOrder = ownerRenderer.sortingOrder + 6;
        }
    }

    void OnDestroy()
    {
        if (target != null)
            target.OnHealthChanged -= Refresh;   // symmetric unsubscribe — no leak (Pitfall 4 analogue)
    }

    /// <summary>Shared cached white sprite (mirrors UnitSpawner.GetUnitSprite) — one texture for all bars.</summary>
    static Sprite GetBarSprite()
    {
        if (cachedSprite != null) return cachedSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();   // required or the sprite renders transparent (UnitSpawner Pitfall 6)

        // 1 pixel-per-unit so localScale maps directly to world units.
        cachedSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return cachedSprite;
    }
}
