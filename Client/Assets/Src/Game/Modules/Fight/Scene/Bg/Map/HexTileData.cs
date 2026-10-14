using UnityEngine;

[System.Serializable]
public class HexTileData
{
    public Vector2Int hexCoordinates; // 使用XY坐标
    public Vector3 worldPosition;
    public TileType tileType;
    public int movementCost;
    public bool isWalkable;
    public GameObject visualObject;

    public HexTileData(Vector2Int coords, Vector3 worldPos)
    {
        hexCoordinates = coords;
        worldPosition = worldPos;
        tileType = TileType.Plain;
        movementCost = 1;
        isWalkable = true;
    }

    public void SetTileType(TileType type)
    {
        tileType = type;
        
        // 根据类型设置移动成本
        switch (type)
        {
            case TileType.Plain:
                movementCost = 1;
                isWalkable = true;
                break;
            case TileType.Forest:
                movementCost = 2;
                isWalkable = true;
                break;
            case TileType.Mountain:
                movementCost = 3;
                isWalkable = false;
                break;
            case TileType.Water:
                movementCost = 99;
                isWalkable = false;
                break;
            case TileType.Desert:
                movementCost = 2;
                isWalkable = true;
                break;
        }
    }
}