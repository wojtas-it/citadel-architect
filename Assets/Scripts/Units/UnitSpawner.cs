using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static factory for runtime unit creation. Generates a single shared 32×32 white sprite
/// (Sprite.Create + Texture2D — same pattern as GridDebugDisplay.cs:199-214) and reuses it
/// across all spawned units. Per-unit color comes from SpriteRenderer.color = unit.UnitColor.
/// Phase 8 may swap to PNG assets in Resources/UnitSprites/ — for now zero-asset runtime gen.
///
/// Phase 8 (08-01 T5/T6) adds per-enemy-type VISUALS: a runtime procedural shape sprite (cached per
/// shape+color) + a world-space text label following the unit (D-03). All enemies stay RED; the shape
/// + label differentiate types. ApplyEnemyVisual(Enemy, EnemyData) is the single entry point, called by
/// RaidEvent after Spawn/Configure.
/// </summary>
public static class UnitSpawner
{
    static Sprite cachedSprite;

    // Phase 8 (T5): cache generated shape sprites per (shape, color) so each combo's texture is built once.
    static readonly Dictionary<(EnemyShape, Color), Sprite> shapeCache = new Dictionary<(EnemyShape, Color), Sprite>();

    // PixelLab.ai 8-direction visual sets (Assets/Resources/UnitVisuals/, built by Editor/UnitVisualImporter.cs).
    // Loaded lazily; null if not yet generated/imported, in which case units keep their procedural shape sprite.
    static UnitVisualSet villagerVisuals;
    static UnitVisualSet wolfVisuals;
    static UnitVisualSet warriorVisuals;
    static UnitVisualSet archerVisuals;
    static UnitVisualSet swordsmanVisuals;
    static bool visualsLoaded;

    static void LoadVisualsIfNeeded()
    {
        if (visualsLoaded) return;
        visualsLoaded = true;
        villagerVisuals = Resources.Load<UnitVisualSet>("UnitVisuals/Villager");
        wolfVisuals = Resources.Load<UnitVisualSet>("UnitVisuals/Wolf");
        warriorVisuals = Resources.Load<UnitVisualSet>("UnitVisuals/Warrior");
        archerVisuals = Resources.Load<UnitVisualSet>("UnitVisuals/Archer");
        swordsmanVisuals = Resources.Load<UnitVisualSet>("UnitVisuals/Swordsman");
    }

    /// <summary>
    /// Spawn a unit of type T at the given grid cell. Returns the Unit (already initialized
    /// + registered in GridManager.unitOccupancy). Returns null + warning if target cell is
    /// building-occupied or out-of-bounds (UNIT-05).
    /// </summary>
    public static T Spawn<T>(int gridX, int gridY) where T : Unit
    {
        if (GridManager.Instance == null)
        {
            Debug.LogError("UnitSpawner.Spawn: GridManager.Instance == null — scena nie załadowana?");
            return null;
        }

        if (GridManager.Instance.IsCellOccupied(gridX, gridY))
        {
            Debug.LogWarning($"UnitSpawner: komórka ({gridX},{gridY}) zajęta przez budynek — nie spawnowano");
            return null;
        }

        // Fix 2: reject cells already taken by another unit, so spawning never CLOBBERS an existing unit's
        // registration in GridManager.unitOccupancy (RegisterUnit only warned + overwrote). All callers
        // (SettlerRegistry spiral, RaidEvent edge/deploy cells) already pre-pick free cells, so this only
        // rejects genuine collisions instead of silently stacking two units on one cell.
        if (GridManager.Instance.IsCellOccupiedByUnit(new Vector2Int(gridX, gridY)))
        {
            Debug.LogWarning($"UnitSpawner: komórka ({gridX},{gridY}) zajęta przez jednostkę -- nie spawnowano");
            return null;
        }

        // Build GameObject: SpriteRenderer first so Unit.Awake() can cache it
        GameObject go = new GameObject(typeof(T).Name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetUnitSprite();

        // AddComponent<T> triggers T.Awake() which sets HP placeholders + base.Awake caches SpriteRenderer
        T unit = go.AddComponent<T>();
        unit.Initialize(gridX, gridY);

        // Civilians/Warriors get their PixelLab.ai 8-direction sprite set if it's been imported. Enemy
        // visuals (wolf/archer/swordsman) are applied separately via ApplyEnemyVisual/ApplyEnemyFallbackVisual.
        LoadVisualsIfNeeded();
        if (unit is Civilian && villagerVisuals != null)
            unit.SetVisualSet(villagerVisuals);
        else if (unit is Warrior && warriorVisuals != null)
            unit.SetVisualSet(warriorVisuals);

        return unit;
    }

    /// <summary>
    /// Cached white 32×32 sprite. Color is applied per-unit via SpriteRenderer.color
    /// (in Unit.Initialize) — no per-type texture needed.
    /// </summary>
    static Sprite GetUnitSprite()
    {
        if (cachedSprite != null) return cachedSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.filterMode = FilterMode.Point;  // crisp pixel look (matches GridDebugDisplay convention)
        tex.Apply();                         // Pitfall 6 — required or sprite renders transparent

        // Pivot center, 32 pixels per unit world unit → sprite matches one grid cell visually
        cachedSprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            32f
        );
        return cachedSprite;
    }

    /// <summary>
    /// Maps an EnemyData/fallback label to its PixelLab visual set: "wilk" -&gt; wolf, "lucznik" -&gt; archer,
    /// "tank" (Miecznik) -&gt; swordsman. Returns null if unmapped or not yet imported (caller falls back
    /// to the procedural shape sprite). Call LoadVisualsIfNeeded() first.
    /// </summary>
    static UnitVisualSet EnemyVisualsForLabel(string label)
    {
        switch (label)
        {
            case "wilk": return wolfVisuals;
            case "łucznik": return archerVisuals;
            case "tank": return swordsmanVisuals;
            default: return null;
        }
    }

    // === Phase 8 (08-01 T6) — per-type visual entry point: shape sprite + world-space label (D-03) ===

    /// <summary>
    /// Apply the per-type placeholder visual to a spawned enemy: swap its SpriteRenderer to the type's
    /// shape sprite (or EnemyData.spriteOverride if set) and add a world-space text label above it.
    /// All enemies stay RED (data.color); shape + label differentiate types. Called by RaidEvent after
    /// Spawn + Configure. Null-safe.
    /// </summary>
    public static void ApplyEnemyVisual(Enemy enemy, EnemyData data)
    {
        if (enemy == null || data == null) return;

        var sr = enemy.GetComponent<SpriteRenderer>();

        LoadVisualsIfNeeded();
        var visuals = EnemyVisualsForLabel(data.label);
        if (visuals != null)
        {
            enemy.SetVisualSet(visuals);
        }
        else if (sr != null)
        {
            sr.sprite = data.spriteOverride != null
                ? data.spriteOverride
                : MakeShapeSprite(data.shape, data.color);
            sr.color = data.color;   // keep tint consistent with the type color (red by default)
        }

        if (!string.IsNullOrEmpty(data.label))
            EnemyLabel.Attach(enemy, data.label, sr);
    }

    /// <summary>
    /// Fix 1 -- last-resort visual when NO EnemyData exists (no RaidConfig / empty mixSchedule / null
    /// fallbackType). Applies a generated shape sprite + color + label DIRECTLY (no SO needed), so a
    /// spawned enemy never reads as a shapeless white square / civilian. Mirrors ApplyEnemyVisual but
    /// takes raw values. Null-safe.
    /// </summary>
    public static void ApplyEnemyFallbackVisual(Enemy enemy, EnemyShape shape, Color color, string label)
    {
        if (enemy == null) return;

        var sr = enemy.GetComponent<SpriteRenderer>();

        LoadVisualsIfNeeded();
        var visuals = EnemyVisualsForLabel(label);
        if (visuals != null)
        {
            enemy.SetVisualSet(visuals);
        }
        else if (sr != null)
        {
            sr.sprite = MakeShapeSprite(shape, color);
            sr.color = color;   // force RED tint so it reads as an enemy regardless of Unit.UnitColor timing
        }

        if (!string.IsNullOrEmpty(label))
            EnemyLabel.Attach(enemy, label, sr);
    }

    /// <summary>
    /// Phase 8 (T5) — runtime procedural sprite for an enemy shape, filled with <paramref name="color"/>.
    /// Pixels outside the shape are transparent. Cached per (shape, color) so each combo is generated once
    /// (≤ 5 shapes × few colors). Square reuses a full fill; other shapes use point-in-shape tests.
    /// </summary>
    public static Sprite MakeShapeSprite(EnemyShape shape, Color color, int px = 32)
    {
        var key = (shape, color);
        if (shapeCache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        Texture2D tex = new Texture2D(px, px);
        tex.filterMode = FilterMode.Point;

        Color[] pixels = new Color[px * px];
        Color clear = new Color(0f, 0f, 0f, 0f);
        float n = px - 1;   // normalize denominator
        float cx = n * 0.5f;
        float cy = n * 0.5f;
        float r = n * 0.5f;

        for (int y = 0; y < px; y++)
        {
            for (int x = 0; x < px; x++)
            {
                bool inside;
                switch (shape)
                {
                    case EnemyShape.Triangle:
                        // Upward triangle: base at bottom, apex at top-center. Width shrinks with height.
                        {
                            float t = y / n;                  // 0 bottom .. 1 top
                            float halfWidth = (1f - t) * 0.5f * n;
                            inside = Mathf.Abs(x - cx) <= halfWidth;
                        }
                        break;
                    case EnemyShape.Diamond:
                        // |dx| + |dy| <= r  (L1 ball)
                        inside = (Mathf.Abs(x - cx) + Mathf.Abs(y - cy)) <= r;
                        break;
                    case EnemyShape.Hexagon:
                        // Flat-top hexagon via point-in-regular-polygon (6 sides) test.
                        inside = InRegularPolygon(x, y, cx, cy, r, 6, 90f);
                        break;
                    case EnemyShape.Circle:
                        {
                            float dx = x - cx, dy = y - cy;
                            inside = (dx * dx + dy * dy) <= (r * r);
                        }
                        break;
                    default:   // Square — full fill (matches the existing placeholder look)
                        inside = true;
                        break;
                }
                pixels[y * px + x] = inside ? color : clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();   // Pitfall 6 — required or sprite renders transparent

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), px);
        shapeCache[key] = sprite;
        return sprite;
    }

    /// <summary>Point-in-regular-polygon (radius r, centered at cx,cy, given side count + start angle deg).</summary>
    static bool InRegularPolygon(float x, float y, float cx, float cy, float r, int sides, float startDeg)
    {
        // Inside iff the point is on the inner side of every edge (convex polygon).
        Vector2 p = new Vector2(x, y);
        Vector2 prev = PolygonVertex(cx, cy, r, sides, sides - 1, startDeg);
        for (int i = 0; i < sides; i++)
        {
            Vector2 cur = PolygonVertex(cx, cy, r, sides, i, startDeg);
            // Cross product of edge (prev->cur) and (prev->p): same sign for all edges => inside.
            float cross = (cur.x - prev.x) * (p.y - prev.y) - (cur.y - prev.y) * (p.x - prev.x);
            if (cross < 0f) return false;
            prev = cur;
        }
        return true;
    }

    static Vector2 PolygonVertex(float cx, float cy, float r, int sides, int i, float startDeg)
    {
        float ang = Mathf.Deg2Rad * (startDeg + 360f * i / sides);
        return new Vector2(cx + r * Mathf.Cos(ang), cy + r * Mathf.Sin(ang));
    }
}
