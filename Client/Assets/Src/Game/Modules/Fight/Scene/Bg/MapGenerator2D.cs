using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CellTypeConfig
{
    public string name;
    public int width = 1;
    public int height = 1;
    public Color color = Color.white;
    [Range(0, 100)]
    public int spawnWeight = 10;
}

public class MapGenerator2D : MonoBehaviour
{
    [Header("地图设置")]
    public int mapSize = 40;
    public float cellSize = 1f;
    
    [Header("格子预制体")]
    public GameObject cellPrefab; // 统一的预制体
    
    [Header("格子类型配置")]
    public List<CellTypeConfig> cellTypeConfigs = new List<CellTypeConfig>();
    
    private bool[,] gridOccupied;
    private List<GameObject> spawnedCells = new List<GameObject>();
    private Vector3 mapCenterOffset;

    void Start()
    {
        CalculateMapCenterOffset();
        InitializeDefaultConfigs();
        GenerateMap();
    }
    
    void Update()
    {
        // 按R键重新生成地图
        if (Input.GetKeyDown(KeyCode.R))
        {
            RegenerateMap();
        }
        
        // 按空格键重新生成地图
        if (Input.GetKeyDown(KeyCode.Space))
        {
            RegenerateMap();
        }
    }
    
    void CalculateMapCenterOffset()
    {
        // 计算地图中心偏移，使整个地图在场景中心显示
        float totalWidth = mapSize * cellSize;
        float totalHeight = mapSize * cellSize;
        mapCenterOffset = new Vector3(-totalWidth * 0.5f, -totalHeight * 0.5f, 0);
    }
    
    void InitializeDefaultConfigs()
    {
        // 如果配置为空，初始化默认的1x1到4x4配置
        if (cellTypeConfigs.Count == 0)
        {
            cellTypeConfigs = new List<CellTypeConfig>();
            
            int index = 0;
            Color[] defaultColors = new Color[]
            {
                Color.red, Color.green, Color.blue, Color.yellow,
                Color.cyan, Color.magenta, Color.gray, Color.white,
                new Color(1, 0.5f, 0), new Color(0.5f, 0, 1), new Color(0, 1, 0.5f), new Color(1, 0, 0.5f),
                new Color(0.5f, 1, 0), new Color(0, 0.5f, 1), new Color(1, 1, 0.5f), new Color(0.5f, 1, 1)
            };
            
            for (int width = 1; width <= 4; width++)
            {
                for (int height = 1; height <= 4; height++)
                {
                    CellTypeConfig config = new CellTypeConfig();
                    config.name = $"{width}x{height}";
                    config.width = width;
                    config.height = height;
                    config.color = defaultColors[index % defaultColors.Length];
                    config.spawnWeight = Mathf.Max(1, 17 - (width * height)); // 面积越大权重越低
                    
                    cellTypeConfigs.Add(config);
                    index++;
                }
            }
        }
    }
    
    public void GenerateMap()
    {
        ClearMap();
        CalculateMapCenterOffset();
        InitializeGrid();
        FillMapWithCells();
    }
    
    void InitializeGrid()
    {
        gridOccupied = new bool[mapSize, mapSize];
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < mapSize; y++)
            {
                gridOccupied[x, y] = false;
            }
        }
    }
    
    void FillMapWithCells()
    {
        int maxAttempts = mapSize * mapSize * 20; // 防止无限循环
        int attempts = 0;
        int placedCells = 0;
        
        // 先尝试放置大格子
        while (HasEmptySpace() && attempts < maxAttempts)
        {
            attempts++;
            
            // 随机选择格子类型
            CellTypeConfig config = GetRandomCellTypeConfig();
            
            if (config == null) continue;
            
            // 尝试找到可以放置的位置
            Vector2Int? position = FindValidPosition(config);
            
            if (position.HasValue)
            {
                PlaceCell(config, position.Value);
                placedCells++;
            }
        }
        
        Debug.Log($"第一阶段完成！放置了 {placedCells} 个格子，尝试次数: {attempts}");
        
        // 第二阶段：用1x1格子填充剩余空位
        FillRemainingWithSmallest();
    }
    
    void FillRemainingWithSmallest()
    {
        // 找到最小的格子配置（通常是1x1）
        CellTypeConfig smallestConfig = GetSmallestCellConfig();
        if (smallestConfig == null) return;
        
        int filledCount = 0;
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < mapSize; y++)
            {
                if (!gridOccupied[x, y])
                {
                    if (CanPlaceCell(x, y, smallestConfig.width, smallestConfig.height))
                    {
                        PlaceCell(smallestConfig, new Vector2Int(x, y));
                        filledCount++;
                    }
                }
            }
        }
        
        if (filledCount > 0)
        {
            Debug.Log($"用{smallestConfig.name}格子填充了 {filledCount} 个剩余空位");
        }
        
        Debug.Log($"地图生成完成！剩余空位: {CountEmptySpaces()}");
    }
    
    CellTypeConfig GetRandomCellTypeConfig()
    {
        if (cellTypeConfigs.Count == 0) return null;
        
        // 计算总权重
        int totalWeight = 0;
        foreach (var config in cellTypeConfigs)
        {
            totalWeight += config.spawnWeight;
        }
        
        if (totalWeight <= 0) return cellTypeConfigs[Random.Range(0, cellTypeConfigs.Count)];
        
        // 根据权重随机选择
        int randomValue = Random.Range(0, totalWeight);
        int currentWeight = 0;
        
        foreach (var config in cellTypeConfigs)
        {
            currentWeight += config.spawnWeight;
            if (randomValue < currentWeight)
            {
                return config;
            }
        }
        
        return cellTypeConfigs[0];
    }
    
    CellTypeConfig GetSmallestCellConfig()
    {
        if (cellTypeConfigs.Count == 0) return null;
        
        CellTypeConfig smallest = cellTypeConfigs[0];
        foreach (var config in cellTypeConfigs)
        {
            if (config.width * config.height < smallest.width * smallest.height)
            {
                smallest = config;
            }
        }
        return smallest;
    }
    
    Vector2Int? FindValidPosition(CellTypeConfig config)
    {
        List<Vector2Int> availablePositions = new List<Vector2Int>();
        
        // 收集所有可用的位置
        for (int x = 0; x <= mapSize - config.width; x++)
        {
            for (int y = 0; y <= mapSize - config.height; y++)
            {
                if (CanPlaceCell(x, y, config.width, config.height))
                {
                    availablePositions.Add(new Vector2Int(x, y));
                }
            }
        }
        
        if (availablePositions.Count == 0)
            return null;
            
        // 随机选择一个可用位置
        return availablePositions[Random.Range(0, availablePositions.Count)];
    }
    
    bool CanPlaceCell(int startX, int startY, int width, int height)
    {
        for (int x = startX; x < startX + width; x++)
        {
            for (int y = startY; y < startY + height; y++)
            {
                if (x >= mapSize || y >= mapSize || gridOccupied[x, y])
                    return false;
            }
        }
        return true;
    }
    
    void PlaceCell(CellTypeConfig config, Vector2Int position)
    {
        // 标记网格为已占用
        for (int x = position.x; x < position.x + config.width; x++)
        {
            for (int y = position.y; y < position.y + config.height; y++)
            {
                if (x < mapSize && y < mapSize)
                {
                    gridOccupied[x, y] = true;
                }
            }
        }
        
        // 创建格子对象
        GameObject cellObject = CreateCellObject(config, position);
        if (cellObject != null)
        {
            spawnedCells.Add(cellObject);
        }
    }
    
    GameObject CreateCellObject(CellTypeConfig config, Vector2Int position)
    {
        if (cellPrefab == null)
        {
            Debug.LogError("格子预制体未设置！");
            return null;
        }
        
        // 计算格子的中心位置（相对于地图中心）
        Vector3 worldPosition = new Vector3(
            position.x * cellSize + config.width * cellSize * 0.5f,
            position.y * cellSize + config.height * cellSize * 0.5f,
            0
        );
        
        // 应用地图中心偏移，使整个地图居中
        worldPosition += mapCenterOffset;
        
        GameObject cellObject = Instantiate(cellPrefab, worldPosition, Quaternion.identity, transform);
        
        // 设置2D尺寸
        cellObject.transform.localScale = new Vector3(
            config.width * cellSize,
            config.height * cellSize,
            0.1f  // 保持一定的厚度以便显示
        );
        
        // 设置颜色
        Renderer renderer = cellObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = config.color;
        }
        
        // 设置显示文本
        TextMesh textMesh = cellObject.GetComponentInChildren<TextMesh>();
        if (textMesh != null)
        {
            textMesh.text = config.name;
            textMesh.color = GetContrastColor(config.color);
            
            // 调整文本位置到格子中心
            textMesh.transform.localPosition = new Vector3(0, 0, -0.1f);
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
        }
        
        return cellObject;
    }
    
    Color GetContrastColor(Color backgroundColor)
    {
        // 计算亮度，决定使用黑色还是白色文字
        float brightness = (backgroundColor.r * 0.299f + backgroundColor.g * 0.587f + backgroundColor.b * 0.114f);
        return brightness > 0.5f ? Color.black : Color.white;
    }
    
    bool HasEmptySpace()
    {
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < mapSize; y++)
            {
                if (!gridOccupied[x, y])
                    return true;
            }
        }
        return false;
    }
    
    int CountEmptySpaces()
    {
        int count = 0;
        for (int x = 0; x < mapSize; x++)
        {
            for (int y = 0; y < mapSize; y++)
            {
                if (!gridOccupied[x, y])
                    count++;
            }
        }
        return count;
    }
    
    void ClearMap()
    {
        foreach (GameObject cell in spawnedCells)
        {
            if (cell != null)
                Destroy(cell);
        }
        spawnedCells.Clear();
    }
    
    void RegenerateMap()
    {
        GenerateMap();
    }
    
    // 在Scene视图中绘制2D网格（居中）
    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        
        CalculateMapCenterOffset();
        
        Gizmos.color = Color.gray;
        for (int x = 0; x <= mapSize; x++)
        {
            Vector3 start = new Vector3(x * cellSize, 0, 0) + mapCenterOffset;
            Vector3 end = new Vector3(x * cellSize, mapSize * cellSize, 0) + mapCenterOffset;
            Gizmos.DrawLine(start, end);
        }
        
        for (int y = 0; y <= mapSize; y++)
        {
            Vector3 start = new Vector3(0, y * cellSize, 0) + mapCenterOffset;
            Vector3 end = new Vector3(mapSize * cellSize, y * cellSize, 0) + mapCenterOffset;
            Gizmos.DrawLine(start, end);
        }
        
        // 绘制地图边界
        Gizmos.color = Color.black;
        Vector3 mapBoundsMin = mapCenterOffset;
        Vector3 mapBoundsMax = new Vector3(mapSize * cellSize, mapSize * cellSize, 0) + mapCenterOffset;
        
        Gizmos.DrawLine(mapBoundsMin, new Vector3(mapBoundsMax.x, mapBoundsMin.y, 0));
        Gizmos.DrawLine(new Vector3(mapBoundsMax.x, mapBoundsMin.y, 0), mapBoundsMax);
        Gizmos.DrawLine(mapBoundsMax, new Vector3(mapBoundsMin.x, mapBoundsMax.y, 0));
        Gizmos.DrawLine(new Vector3(mapBoundsMin.x, mapBoundsMax.y, 0), mapBoundsMin);
    }
    
    // 编辑器方法：快速添加常用格子类型
    [ContextMenu("添加1x1到4x4所有类型")]
    void AddAllCellTypes()
    {
        cellTypeConfigs.Clear();
        InitializeDefaultConfigs();
    }
    
    [ContextMenu("清空所有配置")]
    void ClearAllConfigs()
    {
        cellTypeConfigs.Clear();
    }
    
    // 在Inspector中修改地图大小时重新计算居中
    void OnValidate()
    {
        CalculateMapCenterOffset();
    }
}