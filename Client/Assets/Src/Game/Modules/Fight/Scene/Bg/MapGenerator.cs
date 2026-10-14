using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    [Header("地图设置")]
    public int mapSizeX = 40;
    public int mapSizeY = 40;
    public float cellSize = 1f;

    [Header("格子预制体")]
    public GameObject cell1x1Prefab;
    public GameObject cell1x2Prefab;
    public GameObject cell2x2Prefab;

    [Header("颜色设置")]
    public Color color1x1 = Color.red;
    public Color color1x2 = Color.green;
    public Color color2x2 = Color.blue;

    private bool[,] gridOccupied;
    private List<GameObject> spawnedCells = new List<GameObject>();
    //
    private float changeX;
    private float changeY;

    void Start()
    {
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

    public void GenerateMap()
    {
        this.changeX = this.mapSizeX / 2f * cellSize;
        this.changeY = this.mapSizeY / 2f * cellSize;
        ClearMap();
        InitializeGrid();
        FillMapWithCells();
    }

    void InitializeGrid()
    {
        gridOccupied = new bool[mapSizeX, mapSizeY];
        for (int x = 0; x < mapSizeX; x++)
        {
            for (int y = 0; y < mapSizeY; y++)
            {
                gridOccupied[x, y] = false;
            }
        }
    }

    void FillMapWithCells()
    {
        int maxAttempts = mapSizeX * mapSizeY * 10; // 防止无限循环
        int attempts = 0;

        while (HasEmptySpace() && attempts < maxAttempts)
        {
            attempts++;

            // 随机选择格子类型
            CellType cellType = GetRandomCellType();

            // 尝试找到可以放置的位置
            Vector2Int? position = FindValidPosition(cellType);

            if (position.HasValue)
            {
                PlaceCell(cellType, position.Value);
            }
        }

        Debug.Log($"地图生成完成！尝试次数: {attempts}");
        Debug.Log($"剩余空位: {CountEmptySpaces()}");

        // 如果有剩余空位，尝试用1x1格子填充
        FillRemainingWith1x1();
    }

    void FillRemainingWith1x1()
    {
        int filledCount = 0;
        for (int x = 0; x < mapSizeX; x++)
        {
            for (int y = 0; y < mapSizeY; y++)
            {
                if (!gridOccupied[x, y])
                {
                    PlaceCell(CellType.Cell1x1, new Vector2Int(x, y));
                    filledCount++;
                }
            }
        }

        if (filledCount > 0)
        {
            Debug.Log($"用1x1格子填充了 {filledCount} 个剩余空位");
        }
    }

    CellType GetRandomCellType()
    {
        float randomValue = Random.value;
        if (randomValue < 0.5f) return CellType.Cell1x1;   // 50% 概率
        if (randomValue < 0.8f) return CellType.Cell1x2;   // 30% 概率
        return CellType.Cell2x2;                           // 20% 概率
    }

    Vector2Int? FindValidPosition(CellType cellType)
    {
        List<Vector2Int> availablePositions = new List<Vector2Int>();

        int width = GetCellWidth(cellType);
        int height = GetCellHeight(cellType);

        // 收集所有可用的位置
        for (int x = 0; x <= mapSizeX - width; x++)
        {
            for (int y = 0; y <= mapSizeY - height; y++)
            {
                if (CanPlaceCell(x, y, width, height))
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
                if (gridOccupied[x, y])
                    return false;
            }
        }
        return true;
    }

    void PlaceCell(CellType cellType, Vector2Int position)
    {
        int width = GetCellWidth(cellType);
        int height = GetCellHeight(cellType);

        // 标记网格为已占用
        for (int x = position.x; x < position.x + width; x++)
        {
            for (int y = position.y; y < position.y + height; y++)
            {
                gridOccupied[x, y] = true;
            }
        }

        // 创建格子对象
        GameObject cellObject = CreateCellObject(cellType, position);
        spawnedCells.Add(cellObject);
    }

    GameObject CreateCellObject(CellType cellType, Vector2Int position)
    {
        GameObject prefab = GetPrefabForCellType(cellType);
        Color color = GetColorForCellType(cellType);

        // 使用X,Y坐标，Z轴为0
        Vector3 worldPosition = new Vector3(
            position.x * cellSize + GetCellWidth(cellType) * cellSize * 0.5f - this.changeX,
            position.y * cellSize + GetCellHeight(cellType) * cellSize * 0.5f - this.changeY,
            0
        );

        GameObject cellObject = Instantiate(prefab, worldPosition, Quaternion.identity, transform);

        // 设置2D尺寸
        cellObject.transform.localScale = new Vector3(
            GetCellWidth(cellType) * cellSize,
            GetCellHeight(cellType) * cellSize,
            0.1f  // 保持一定的厚度以便显示
        );

        // 设置颜色
        Renderer renderer = cellObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = color;
        }

        // 设置显示文本
        TextMesh textMesh = cellObject.GetComponentInChildren<TextMesh>();
        if (textMesh != null)
        {
            textMesh.text = $"{GetCellWidth(cellType)}x{GetCellHeight(cellType)}";
        }

        return cellObject;
    }

    GameObject GetPrefabForCellType(CellType cellType)
    {
        switch (cellType)
        {
            case CellType.Cell1x1: return cell1x1Prefab;
            case CellType.Cell1x2: return cell1x2Prefab;
            case CellType.Cell2x2: return cell2x2Prefab;
            default: return cell1x1Prefab;
        }
    }

    Color GetColorForCellType(CellType cellType)
    {
        switch (cellType)
        {
            case CellType.Cell1x1: return color1x1;
            case CellType.Cell1x2: return color1x2;
            case CellType.Cell2x2: return color2x2;
            default: return Color.white;
        }
    }

    int GetCellWidth(CellType cellType)
    {
        return cellType == CellType.Cell2x2 ? 2 : 1;
    }

    int GetCellHeight(CellType cellType)
    {
        return cellType == CellType.Cell1x1 ? 1 : 2;
    }

    bool HasEmptySpace()
    {
        for (int x = 0; x < mapSizeX; x++)
        {
            for (int y = 0; y < mapSizeY; y++)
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
        for (int x = 0; x < mapSizeX; x++)
        {
            for (int y = 0; y < mapSizeY; y++)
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

    // 在Scene视图中绘制2D网格
    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.gray;
        for (int x = 0; x <= mapSizeX; x++)
        {
            Vector3 start = new Vector3(x * cellSize - this.changeX, -this.changeY, 0);
            Vector3 end = new Vector3(x * cellSize - this.changeX, mapSizeY * cellSize - this.changeY, 0);
            Gizmos.DrawLine(start, end);
        }

        for (int y = 0; y <= mapSizeY; y++)
        {
            Vector3 start = new Vector3(-this.changeX, y * cellSize - this.changeY, 0);
            Vector3 end = new Vector3(mapSizeX * cellSize - this.changeX, y * cellSize - this.changeY, 0);
            Gizmos.DrawLine(start, end);
        }
    }
}

public enum CellType
{
    Cell1x1,
    Cell1x2,
    Cell2x2
}