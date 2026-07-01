using UnityEngine;

public class Building : MonoBehaviour
{
    [Header("Building Data")]
    public BuildingData buildingData;

    [Header("Grid Position")]
    public int gridX;
    public int gridY;
    public Vector2Int gridSize = new Vector2Int(1, 1);

    [Header("Population (deprecated - używaj buildingData)")]
    public int populationRequired = 0;
    public int populationProvided = 0;

    [Header("Legacy")]
    public string buildingName = "Building";

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Nowa metoda - inicjalizacja z BuildingData
    public void Initialize(int x, int y, BuildingData data)
    {
        gridX = x;
        gridY = y;
        buildingData = data;

        if (data != null)
        {
            buildingName = data.buildingName;
            gridSize = data.gridSize;
            populationProvided = data.populationProvided;
            populationRequired = data.workersRequired;

            if (spriteRenderer != null && data.sprite != null)
            {
                spriteRenderer.sprite = data.sprite;
                spriteRenderer.color = Color.white;

                // Sprawdź pivot sprite'a
                Vector2 pivot = data.sprite.pivot;
                Vector2 textureSize = new Vector2(data.sprite.texture.width, data.sprite.texture.height);
                Vector2 pivotNormalized = new Vector2(pivot.x / textureSize.x, pivot.y / textureSize.y);

                Debug.Log($"🎨 Sprite '{data.sprite.name}': pivot = ({pivot.x}, {pivot.y}), rozmiar = ({textureSize.x}, {textureSize.y}), pivot% = ({pivotNormalized.x:F2}, {pivotNormalized.y:F2})");

                if (Mathf.Abs(pivotNormalized.x - 0.5f) > 0.1f || Mathf.Abs(pivotNormalized.y - 0.5f) > 0.1f)
                {
                    Debug.LogWarning($"⚠️ Sprite '{data.sprite.name}' ma pivot NIE W CENTRUM! To powoduje źle centrowanie. Ustaw pivot na Center w Sprite Editor.");
                }

                // Użyj spriteScale z BuildingData
                float baseScale = Mathf.Max(gridSize.x, gridSize.y);
                transform.localScale = Vector3.one * baseScale * data.spriteScale;
            }
        }
    }

    // Stara metoda - backward compatibility
    public void Initialize(int x, int y, Sprite sprite)
    {
        gridX = x;
        gridY = y;

        if (spriteRenderer != null && sprite != null)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
        }
    }
}
