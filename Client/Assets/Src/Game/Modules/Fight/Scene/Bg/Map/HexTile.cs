using UnityEngine;

public class HexTile : MonoBehaviour
{
    [Header("格子信息")]
    public Vector2Int hexCoordinates; // 使用XY坐标
    public TileType tileType = TileType.Plain;
    public int movementCost = 1;
    public bool isWalkable = true;
    
    [Header("视觉效果")]
    public Renderer tileRenderer;
    public Color normalColor = Color.white;
    public Color highlightedColor = Color.yellow;
    public Color selectedColor = Color.blue;

    private Material originalMaterial;
    private Color originalColor;

    public void Initialize(Vector2Int coords)
    {
        hexCoordinates = coords;
        
        if (tileRenderer == null)
            tileRenderer = GetComponent<Renderer>();
            
        if (tileRenderer != null)
        {
            originalMaterial = tileRenderer.material;
            originalColor = tileRenderer.material.color;
        }
    }

    public void Highlight()
    {
        if (tileRenderer != null)
            tileRenderer.material.color = highlightedColor;
    }

    public void Select()
    {
        if (tileRenderer != null)
            tileRenderer.material.color = selectedColor;
    }

    public void ResetAppearance()
    {
        if (tileRenderer != null)
            tileRenderer.material.color = originalColor;
    }

    void OnMouseEnter()
    {
        Highlight();
    }

    void OnMouseExit()
    {
        ResetAppearance();
    }

    void OnMouseDown()
    {
        Select();
        Debug.Log($"点击六边形: ({hexCoordinates.x},{hexCoordinates.y}), 类型: {tileType}");
    }
}

public enum TileType
{
    Plain,      // 平原
    Forest,     // 森林
    Mountain,   // 山脉
    Water,      // 水域
    Desert      // 沙漠
}