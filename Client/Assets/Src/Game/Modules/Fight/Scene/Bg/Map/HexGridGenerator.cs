using UnityEngine;
using System.Collections.Generic;

public class HexGridGenerator : MonoBehaviour
{
    [Header("地图设置")]
    public GameObject hexPrefab; // 六边形预制体
    public int mapWidth = 10; // 地图宽度（x方向）
    public int mapHeight = 8; // 地图高度（y方向）
    public float hexSize = 1f; // 六边形大小
    public float spacing = 0.1f; // 格子间隔
    
    [Header("布局设置")]
    public HexLayout layout = HexLayout.PointyTop;
    public StaggerType staggerType = StaggerType.Even; // 错开类型
    public bool centerMap = true; // 是否居中显示
    
    [Header("调试设置")]
    public bool showCoordinates = true;
    
    private Dictionary<Vector2Int, GameObject> hexTiles = new Dictionary<Vector2Int, GameObject>();
    private Dictionary<Vector2Int, HexTileData> hexData = new Dictionary<Vector2Int, HexTileData>();
    private Vector2 mapSize; // 地图整体尺寸
    private Vector2 mapOffset; // 居中偏移量

    public enum HexLayout
    {
        PointyTop,  // 尖角朝上
        FlatTop     // 平面朝上
    }

    public enum StaggerType
    {
        Even,   // 偶数行错开
        Odd     // 奇数行错开
    }

    void Start()
    {
        if (hexPrefab == null)
        {
            Debug.LogError("请分配六边形预制体！");
            return;
        }
        GenerateHexGrid();
    }

    void GenerateHexGrid()
    {
        // 清除现有地图
        ClearGrid();
        
        // 计算地图整体尺寸和偏移量
        CalculateMapSizeAndOffset();
        
        // 生成六边形网格
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                Vector2Int hexCoords = new Vector2Int(x, y);
                CreateHexTile(hexCoords);
            }
        }
    }

    void CalculateMapSizeAndOffset()
    {
        if (layout == HexLayout.PointyTop)
        {
            // 尖角朝上的布局尺寸计算
            float hexWidth = Mathf.Sqrt(3f) * hexSize;
            float hexHeight = 2f * hexSize;
            
            // 计算实际宽度（考虑错开）
            float actualWidth = (mapWidth - 1) * hexWidth;
            if (mapHeight > 1)
            {
                // 错开行会额外增加半个六边形的宽度
                actualWidth += hexWidth * 0.5f;
            }
            
            // 计算实际高度
            float actualHeight = (mapHeight - 1) * hexHeight * 0.75f + hexHeight;
            
            mapSize = new Vector2(actualWidth, actualHeight);
            
            // 计算偏移量（让地图在中心）
            if (centerMap)
            {
                // 找到最左边和最右边的格子位置来计算正确的偏移
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                float minY = float.MaxValue;
                float maxY = float.MinValue;
                
                for (int y = 0; y < mapHeight; y++)
                {
                    for (int x = 0; x < mapWidth; x++)
                    {
                        Vector2Int coords = new Vector2Int(x, y);
                        Vector3 pos = CalculateRawWorldPosition(coords);
                        minX = Mathf.Min(minX, pos.x);
                        maxX = Mathf.Max(maxX, pos.x);
                        minY = Mathf.Min(minY, pos.y);
                        maxY = Mathf.Max(maxY, pos.y);
                    }
                }
                
                float centerX = (minX + maxX) * 0.5f;
                float centerY = (minY + maxY) * 0.5f;
                mapOffset = new Vector2(centerX, centerY);
            }
            else
            {
                mapOffset = Vector2.zero;
            }
        }
        else
        {
            // 平面朝上的布局尺寸计算
            float hexWidth = 2f * hexSize;
            float hexHeight = Mathf.Sqrt(3f) * hexSize;
            
            // 计算实际宽度
            float actualWidth = (mapWidth - 1) * hexWidth * 0.75f + hexWidth;
            
            // 计算实际高度（考虑错开）
            float actualHeight = (mapHeight - 1) * hexHeight;
            if (mapWidth > 1)
            {
                // 错开列会额外增加半个六边形的高度
                actualHeight += hexHeight * 0.5f;
            }
            
            mapSize = new Vector2(actualWidth, actualHeight);
            
            // 计算偏移量
            if (centerMap)
            {
                // 找到最左边和最右边的格子位置来计算正确的偏移
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                float minY = float.MaxValue;
                float maxY = float.MinValue;
                
                for (int y = 0; y < mapHeight; y++)
                {
                    for (int x = 0; x < mapWidth; x++)
                    {
                        Vector2Int coords = new Vector2Int(x, y);
                        Vector3 pos = CalculateRawWorldPosition(coords);
                        minX = Mathf.Min(minX, pos.x);
                        maxX = Mathf.Max(maxX, pos.x);
                        minY = Mathf.Min(minY, pos.y);
                        maxY = Mathf.Max(maxY, pos.y);
                    }
                }
                
                float centerX = (minX + maxX) * 0.5f;
                float centerY = (minY + maxY) * 0.5f;
                mapOffset = new Vector2(centerX, centerY);
            }
            else
            {
                mapOffset = Vector2.zero;
            }
        }
    }

    Vector3 CalculateRawWorldPosition(Vector2Int hexCoords)
    {
        float x, y;
        float hexWidth, hexHeight;
        
        if (layout == HexLayout.PointyTop)
        {
            // 尖角朝上的布局
            hexWidth = Mathf.Sqrt(3f) * hexSize;
            hexHeight = 2f * hexSize;
            
            // 计算基础位置
            x = hexCoords.x * hexWidth;
            y = hexCoords.y * hexHeight * 0.75f;
            
            // 应用错开效果
            if (staggerType == StaggerType.Even)
            {
                // 偶数行错开
                if (hexCoords.y % 2 == 0)
                {
                    x += hexWidth * 0.5f;
                }
            }
            else
            {
                // 奇数行错开
                if (hexCoords.y % 2 == 1)
                {
                    x += hexWidth * 0.5f;
                }
            }
        }
        else
        {
            // 平面朝上的布局
            hexWidth = 2f * hexSize;
            hexHeight = Mathf.Sqrt(3f) * hexSize;
            
            // 计算基础位置
            x = hexCoords.x * hexWidth * 0.75f;
            y = hexCoords.y * hexHeight;
            
            // 应用错开效果
            if (staggerType == StaggerType.Even)
            {
                // 偶数列错开
                if (hexCoords.x % 2 == 0)
                {
                    y += hexHeight * 0.5f;
                }
            }
            else
            {
                // 奇数列错开
                if (hexCoords.x % 2 == 1)
                {
                    y += hexHeight * 0.5f;
                }
            }
        }
        
        return new Vector3(x, y, 0);
    }

    void CreateHexTile(Vector2Int hexCoords)
    {
        // 计算原始世界坐标
        Vector3 worldPos = CalculateRawWorldPosition(hexCoords);
        
        // 应用居中偏移
        if (centerMap)
        {
            worldPos -= new Vector3(mapOffset.x, mapOffset.y, 0);
        }
        
        // 实例化预制体
        GameObject hexTile = Instantiate(hexPrefab, worldPos, Quaternion.identity, transform);
        hexTile.name = $"Hex_{hexCoords.x}_{hexCoords.y}";
        
        // 设置缩放（考虑间隔）
        hexTile.transform.localScale = Vector3.one * (hexSize - spacing);
        
        // 存储引用
        hexTiles[hexCoords] = hexTile;
        
        // 添加或获取HexTile组件
        HexTile hexTileComponent = hexTile.GetComponent<HexTile>();
        if (hexTileComponent == null)
        {
            hexTileComponent = hexTile.AddComponent<HexTile>();
        }
        hexTileComponent.Initialize(hexCoords);
        
        // 存储数据
        hexData[hexCoords] = new HexTileData(hexCoords, worldPos);
        
        // 调试信息
        if (showCoordinates)
        {
            AddCoordinateText(hexTile, hexCoords);
        }
    }

    Vector3 HexToWorld(Vector2Int hexCoords)
    {
        Vector3 worldPos = CalculateRawWorldPosition(hexCoords);
        
        // 应用居中偏移
        if (centerMap)
        {
            worldPos -= new Vector3(mapOffset.x, mapOffset.y, 0);
        }
        
        return worldPos;
    }

    // 获取相邻的六边形坐标（考虑错开布局）
    public Vector2Int[] GetNeighbors(Vector2Int hexCoords)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();
        
        if (layout == HexLayout.PointyTop)
        {
            // 尖角朝上的相邻方向
            Vector2Int[] directions;
            
            if (staggerType == StaggerType.Even)
            {
                // 偶数行错开时的方向
                directions = hexCoords.y % 2 == 0 ? 
                    new Vector2Int[] {
                        new Vector2Int(1, 0),   // 右
                        new Vector2Int(0, -1),  // 右下
                        new Vector2Int(-1, -1), // 左下
                        new Vector2Int(-1, 0),  // 左
                        new Vector2Int(-1, 1),  // 左上
                        new Vector2Int(0, 1)    // 右上
                    } :
                    new Vector2Int[] {
                        new Vector2Int(1, 0),   // 右
                        new Vector2Int(1, -1),  // 右下
                        new Vector2Int(0, -1),  // 左下
                        new Vector2Int(-1, 0),  // 左
                        new Vector2Int(0, 1),   // 左上
                        new Vector2Int(1, 1)    // 右上
                    };
            }
            else
            {
                // 奇数行错开时的方向
                directions = hexCoords.y % 2 == 1 ? 
                    new Vector2Int[] {
                        new Vector2Int(1, 0),   // 右
                        new Vector2Int(0, -1),  // 右下
                        new Vector2Int(-1, -1), // 左下
                        new Vector2Int(-1, 0),  // 左
                        new Vector2Int(-1, 1),  // 左上
                        new Vector2Int(0, 1)    // 右上
                    } :
                    new Vector2Int[] {
                        new Vector2Int(1, 0),   // 右
                        new Vector2Int(1, -1),  // 右下
                        new Vector2Int(0, -1),  // 左下
                        new Vector2Int(-1, 0),  // 左
                        new Vector2Int(0, 1),   // 左上
                        new Vector2Int(1, 1)    // 右上
                    };
            }
            
            foreach (var dir in directions)
            {
                Vector2Int neighbor = hexCoords + dir;
                if (IsValidCoordinate(neighbor))
                {
                    neighbors.Add(neighbor);
                }
            }
        }
        else
        {
            // 平面朝上的相邻方向
            Vector2Int[] directions;
            
            if (staggerType == StaggerType.Even)
            {
                // 偶数列错开时的方向
                directions = hexCoords.x % 2 == 0 ? 
                    new Vector2Int[] {
                        new Vector2Int(0, 1),    // 上
                        new Vector2Int(1, 0),    // 右上
                        new Vector2Int(1, -1),   // 右下
                        new Vector2Int(0, -1),   // 下
                        new Vector2Int(-1, -1),  // 左下
                        new Vector2Int(-1, 0)    // 左上
                    } :
                    new Vector2Int[] {
                        new Vector2Int(0, 1),    // 上
                        new Vector2Int(1, 1),    // 右上
                        new Vector2Int(1, 0),    // 右下
                        new Vector2Int(0, -1),   // 下
                        new Vector2Int(-1, 0),   // 左下
                        new Vector2Int(-1, 1)    // 左上
                    };
            }
            else
            {
                // 奇数列错开时的方向
                directions = hexCoords.x % 2 == 1 ? 
                    new Vector2Int[] {
                        new Vector2Int(0, 1),    // 上
                        new Vector2Int(1, 0),    // 右上
                        new Vector2Int(1, -1),   // 右下
                        new Vector2Int(0, -1),   // 下
                        new Vector2Int(-1, -1),  // 左下
                        new Vector2Int(-1, 0)    // 左上
                    } :
                    new Vector2Int[] {
                        new Vector2Int(0, 1),    // 上
                        new Vector2Int(1, 1),    // 右上
                        new Vector2Int(1, 0),    // 右下
                        new Vector2Int(0, -1),   // 下
                        new Vector2Int(-1, 0),   // 左下
                        new Vector2Int(-1, 1)    // 左上
                    };
            }
            
            foreach (var dir in directions)
            {
                Vector2Int neighbor = hexCoords + dir;
                if (IsValidCoordinate(neighbor))
                {
                    neighbors.Add(neighbor);
                }
            }
        }
        
        return neighbors.ToArray();
    }

    bool IsValidCoordinate(Vector2Int coords)
    {
        return coords.x >= 0 && coords.x < mapWidth && 
               coords.y >= 0 && coords.y < mapHeight;
    }

    void ClearGrid()
    {
        foreach (var tile in hexTiles.Values)
        {
            if (tile != null)
                DestroyImmediate(tile);
        }
        hexTiles.Clear();
        hexData.Clear();
    }

    void AddCoordinateText(GameObject hexTile, Vector2Int coords)
    {
        // 添加3D文本显示坐标
        GameObject textObj = new GameObject("CoordinateText");
        textObj.transform.SetParent(hexTile.transform);
        textObj.transform.localPosition = new Vector3(0, 0, -0.5f);
        
        TextMesh textMesh = textObj.AddComponent<TextMesh>();
        textMesh.text = $"({coords.x},{coords.y})";
        textMesh.fontSize = 20;
        textMesh.characterSize = 0.1f;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
    }

    // 在编辑器中显示地图边界
    void OnDrawGizmosSelected()
    {
        if (centerMap && Application.isPlaying)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position, new Vector3(mapSize.x, mapSize.y, 0.1f));
            
            // 显示中心点
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position, 0.2f);
        }
    }

    [ContextMenu("重新生成网格")]
    void RegenerateGrid()
    {
        GenerateHexGrid();
    }

    [ContextMenu("清除网格")]
    void ClearGridContext()
    {
        ClearGrid();
    }
}