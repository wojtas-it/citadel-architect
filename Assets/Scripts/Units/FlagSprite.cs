using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Proceduralny sprite FLAGI (maszt + proporzec) — zeby flaga zbiorki wygladala jak flaga, nie kwadrat.
/// Brazowy pionowy maszt + trojkatny proporzec w podanym kolorze (z ciemniejszym obrysem). Generowany w
/// kodzie (Texture2D), bez assetow. Cache per kolor. Pivot przy podstawie masztu (flaga "stoi" na komorce).
/// Uzywany przez RallyController (marker) i FlagPlacement (ghost).
/// </summary>
public static class FlagSprite
{
    static readonly Dictionary<Color, Sprite> cache = new Dictionary<Color, Sprite>();

    public static Sprite Build(Color cloth)
    {
        if (cache.TryGetValue(cloth, out var cached) && cached != null) return cached;

        const int W = 24, H = 32;
        var clear     = new Color(0f, 0f, 0f, 0f);
        var pole      = new Color(0.42f, 0.28f, 0.15f, 1f);          // maszt
        var poleShade = new Color(0.28f, 0.18f, 0.09f, 1f);          // cien masztu
        var clothCol  = new Color(cloth.r, cloth.g, cloth.b, 1f);    // proporzec ZAWSZE nieprzezroczysty
        var edge      = new Color(cloth.r * 0.55f, cloth.g * 0.55f, cloth.b * 0.55f, 1f); // obrys

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = clear;

        // maszt (pionowy slup) x = 3..5, cala wysokosc
        for (int y = 0; y < H; y++)
            for (int x = 3; x <= 5; x++)
                px[y * W + x] = (x == 3) ? poleShade : pole;

        // proporzec: trojkat wskazujacy w prawo, przy gornej czesci masztu
        int xL = 6, xR = W - 2;
        int yTop = H - 3, yBot = H - 16;
        int half = (yTop - yBot) / 2;
        for (int x = xL; x <= xR; x++)
        {
            float t = (float)(x - xL) / (xR - xL);   // 0 przy maszcie -> 1 na czubku
            int yt = Mathf.RoundToInt(yTop - t * half);
            int yb = Mathf.RoundToInt(yBot + t * half);
            for (int y = yb; y <= yt; y++)
            {
                bool border = (x == xL || x == xR || y == yt || y == yb);
                px[y * W + x] = border ? edge : clothCol;
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        // pivot przy podstawie masztu (x ~ srodek masztu, y ~ dol) -> flaga stoi na komorce
        var sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.17f, 0.06f), H);
        cache[cloth] = sprite;
        return sprite;
    }
}
