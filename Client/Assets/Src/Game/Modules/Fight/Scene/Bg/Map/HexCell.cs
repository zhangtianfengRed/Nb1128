using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class HexCell : MonoBehaviour
{
    [Header("坐标信息")]
    public int x;
    public int y;
    
    [Header("相邻格子")]
    public HexCell[] neighbors = new HexCell[6]; // 0:右上, 1:右, 2:右下, 3:左下, 4:左, 5:左上
    
    [Header("格子属性")]
    public string cellType = "Plain";
    public bool isWalkable = true;
    public int movementCost = 1;
    
    // 设置邻居
    public void SetNeighbor(HexDirection direction, HexCell cell)
    {
        neighbors[(int)direction] = cell;
        // 设置双向连接
        if (cell != null)
        {
            cell.neighbors[(int)direction.Opposite()] = this;
        }
    }
    
    // 获取邻居
    public HexCell GetNeighbor(HexDirection direction)
    {
        return neighbors[(int)direction];
    }
    
    // 获取所有有效的邻居
    public List<HexCell> GetValidNeighbors()
    {
        List<HexCell> validNeighbors = new List<HexCell>();
        foreach (HexCell neighbor in neighbors)
        {
            if (neighbor != null)
            {
                validNeighbors.Add(neighbor);
            }
        }
        return validNeighbors;
    }
}

// 六边形方向枚举
public enum HexDirection
{
    NorthEast,  // 右上
    East,       // 右
    SouthEast,  // 右下
    SouthWest,  // 左下
    West,       // 左
    NorthWest   // 左上
}

// 扩展方法
public static class HexDirectionExtensions
{
    public static HexDirection Opposite(this HexDirection direction)
    {
        return (int)direction < 3 ? (direction + 3) : (direction - 3);
    }
}