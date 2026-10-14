using System.Collections.Generic;
using UnityEngine;

public class StaggeredGrid2D : MonoBehaviour
{
    [Header("网格配置")]
    public int width = 10;
    public int height = 8;
    public float cellSize = 1f;
    public GameObject cellPrefab; // 2D正方形预制体
    
    [Header("网格容器")]
    public Transform gridContainer;
    
    [Header("布局设置")]
    public float verticalSpacing = 0.866f; // 垂直间距系数
    public bool centerGrid = true; // 是否居中显示
    
    [Header("摄像机设置")]
    public Camera gridCamera;
    public float cameraDistance = 10f; // 摄像机与网格的距离
    
    [Header("调试设置")]
    public bool showCoordinates = true;
    public bool showNeighborLines = false;
    public Color evenCellColor = new Color(0.8f, 0.9f, 1f);
    public Color oddCellColor = new Color(0.9f, 0.95f, 1f);
    
    // 网格数据
    private HexCell2D[,] grid;
    private Vector2 gridOffset; // 网格偏移量，用于居中
    
    void Start()
    {
        // 如果没有指定摄像机，使用主摄像机
        if (gridCamera == null)
        {
            gridCamera = Camera.main;
        }
        
        // 设置摄像机位置（对于透视摄像机很重要）
        if (gridCamera != null && gridCamera.orthographic == false)
        {
            gridCamera.transform.position = new Vector3(0, 0, -cameraDistance);
        }
        
        GenerateGrid();
    }
    
    void Update()
    {
        // 调试显示
        if (showNeighborLines)
        {
            DrawNeighborConnections();
        }
        
        // 鼠标点击检测
        if (Input.GetMouseButtonDown(0))
        {
            HandleMouseClick();
        }
    }
    
    // 生成网格
    public void GenerateGrid()
    {
        // 清理现有网格
        ClearGrid();
        
        // 创建新网格
        grid = new HexCell2D[width, height];
        
        // 计算网格总尺寸和居中偏移量
        CalculateGridOffset();
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // 计算世界坐标（错开排列并居中）
                Vector3 worldPosition = CalculateWorldPosition(x, y);
                
                // 实例化格子
                GameObject cellObject = Instantiate(cellPrefab, worldPosition, Quaternion.identity, gridContainer);
                cellObject.name = $"Cell_{x}_{y}";
                
                // 设置HexCell组件
                HexCell2D cell = cellObject.GetComponent<HexCell2D>();
                if (cell == null)
                {
                    cell = cellObject.AddComponent<HexCell2D>();
                }
                
                cell.x = x;
                cell.y = y;
                grid[x, y] = cell;
                
                // 设置格子显示
                SetupCellVisual(cellObject, x, y);
            }
        }
        
        // 设置邻居关系
        SetupNeighbors();
        
        Debug.Log($"2D错位网格生成完成！尺寸: {width}x{height}，已居中显示");
        Debug.Log($"摄像机类型: {(gridCamera.orthographic ? "正交" : "透视")}");
    }
    
    // 计算网格总尺寸和居中偏移量
    private void CalculateGridOffset()
    {
        if (!centerGrid)
        {
            gridOffset = Vector2.zero;
            return;
        }
        
        // 计算网格的总宽度和高度
        float totalWidth = width * cellSize;
        float totalHeight = height * cellSize * verticalSpacing;
        
        // 奇数行会多出半个格子的宽度
        if (height > 1)
        {
            totalWidth += cellSize * 0.5f;
        }
        
        // 计算偏移量，让网格在原点居中
        gridOffset = new Vector2(-totalWidth * 0.5f + cellSize * 0.5f, -totalHeight * 0.5f + cellSize * verticalSpacing * 0.5f);
    }
    
    // 计算世界坐标（错开排列并居中）
    private Vector3 CalculateWorldPosition(int x, int y)
    {
        float posX = x * cellSize;
        float posY = y * cellSize * verticalSpacing;
        
        // 奇数行向右偏移半个格子宽度
        if (y % 2 == 1)
        {
            posX += cellSize * 0.5f;
        }
        
        // 应用居中偏移
        if (centerGrid)
        {
            posX += gridOffset.x;
            posY += gridOffset.y;
        }
        
        return new Vector3(posX, posY, 0);
    }
    
    // 设置邻居关系
    private void SetupNeighbors()
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                HexCell2D cell = grid[x, y];
                bool isOddRow = y % 2 == 1;
                
                // 设置六个方向的邻居
                cell.SetNeighbor(HexDirection.NorthEast, GetCellAt(x + (isOddRow ? 1 : 0), y - 1));
                cell.SetNeighbor(HexDirection.East, GetCellAt(x + 1, y));
                cell.SetNeighbor(HexDirection.SouthEast, GetCellAt(x + (isOddRow ? 1 : 0), y + 1));
                cell.SetNeighbor(HexDirection.SouthWest, GetCellAt(x - (isOddRow ? 0 : 1), y + 1));
                cell.SetNeighbor(HexDirection.West, GetCellAt(x - 1, y));
                cell.SetNeighbor(HexDirection.NorthWest, GetCellAt(x - (isOddRow ? 0 : 1), y - 1));
            }
        }
    }
    
    // 获取指定坐标的格子
    public HexCell2D GetCellAt(int x, int y)
    {
        if (x >= 0 && x < width && y >= 0 && y < height)
        {
            return grid[x, y];
        }
        return null;
    }
    
    // 通过世界坐标获取格子
    public HexCell2D GetCellAtWorldPosition(Vector3 worldPos)
    {
        // 先减去居中偏移量
        Vector3 adjustedPos = worldPos;
        if (centerGrid)
        {
            adjustedPos.x -= gridOffset.x;
            adjustedPos.y -= gridOffset.y;
        }
        
        // 将世界坐标转换为网格坐标
        int gridY = Mathf.RoundToInt(adjustedPos.y / (cellSize * verticalSpacing));
        bool isOddRow = gridY % 2 == 1;
        
        float adjustedX = adjustedPos.x;
        if (isOddRow)
        {
            adjustedX -= cellSize * 0.5f;
        }
        
        int gridX = Mathf.RoundToInt(adjustedX / cellSize);
        
        return GetCellAt(gridX, gridY);
    }
    
    // 通过屏幕坐标获取格子（修复透视摄像机问题）
    public HexCell2D GetCellAtScreenPosition(Vector2 screenPos)
    {
        if (gridCamera == null)
            return null;
        
        // 对于透视摄像机，需要指定一个与网格平面相交的射线
        Ray ray = gridCamera.ScreenPointToRay(screenPos);
        
        // 创建与网格平面（Z=0）相交的平面
        Plane gridPlane = new Plane(Vector3.forward, Vector3.zero);
        
        // 计算射线与平面的交点
        float enter;
        if (gridPlane.Raycast(ray, out enter))
        {
            Vector3 worldPos = ray.GetPoint(enter);
            return GetCellAtWorldPosition(worldPos);
        }
        
        return null;
    }
    
    // 设置格子视觉效果
    private void SetupCellVisual(GameObject cellObject, int x, int y)
    {
        // 设置精灵颜色（交替颜色以便区分）
        SpriteRenderer renderer = cellObject.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            Color cellColor = ((x + y) % 2 == 0) ? evenCellColor : oddCellColor;
            renderer.color = cellColor;
        }
        
        // 添加坐标文本显示
        if (showCoordinates)
        {
            GameObject textObject = new GameObject("CoordinateText");
            textObject.transform.SetParent(cellObject.transform);
            textObject.transform.localPosition = Vector3.zero;
            
            TextMesh textMesh = textObject.AddComponent<TextMesh>();
            textMesh.text = $"{x},{y}";
            textMesh.fontSize = 20;
            textMesh.characterSize = 0.1f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = Color.black;
        }
        
        // 调整正方形大小
        cellObject.transform.localScale = new Vector3(cellSize, cellSize, 1);
    }
    
    // 绘制邻居连接线（调试用）
    private void DrawNeighborConnections()
    {
        foreach (HexCell2D cell in grid)
        {
            if (cell != null)
            {
                Vector3 fromPos = cell.transform.position;
                foreach (HexCell2D neighbor in cell.GetValidNeighbors())
                {
                    if (neighbor != null)
                    {
                        Vector3 toPos = neighbor.transform.position;
                        Debug.DrawLine(fromPos, toPos, Color.red, 0.1f);
                    }
                }
            }
        }
    }
    
    // 处理鼠标点击
    private void HandleMouseClick()
    {
        Vector3 mousePos = Input.mousePosition;
        HexCell2D clickedCell = GetCellAtScreenPosition(mousePos);
        
        if (clickedCell != null)
        {
            Debug.Log($"点击格子: ({clickedCell.x}, {clickedCell.y})");
            HighlightCell(clickedCell);
            ShowNeighbors(clickedCell);
        }
        else
        {
            Debug.Log("点击位置没有找到格子");
        }
    }
    
    // 高亮格子
    private void HighlightCell(HexCell2D cell)
    {
        // 重置所有格子颜色
        foreach (HexCell2D gridCell in grid)
        {
            if (gridCell != null)
            {
                SpriteRenderer renderer = gridCell.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    Color originalColor = ((gridCell.x + gridCell.y) % 2 == 0) ? evenCellColor : oddCellColor;
                    renderer.color = originalColor;
                }
            }
        }
        
        // 高亮被点击的格子
        SpriteRenderer clickedRenderer = cell.GetComponent<SpriteRenderer>();
        if (clickedRenderer != null)
        {
            clickedRenderer.color = Color.yellow;
        }
    }
    
    // 显示邻居
    private void ShowNeighbors(HexCell2D cell)
    {
        List<HexCell2D> neighbors = cell.GetValidNeighbors();
        Debug.Log($"格子({cell.x}, {cell.y})有 {neighbors.Count} 个邻居:");
        
        foreach (HexCell2D neighbor in neighbors)
        {
            Debug.Log($"  - 邻居: ({neighbor.x}, {neighbor.y})");
            
            // 高亮邻居格子
            SpriteRenderer neighborRenderer = neighbor.GetComponent<SpriteRenderer>();
            if (neighborRenderer != null)
            {
                neighborRenderer.color = Color.green;
            }
        }
    }
    
    // 清理网格
    public void ClearGrid()
    {
        if (gridContainer != null)
        {
            foreach (Transform child in gridContainer)
            {
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }
        
        grid = null;
    }
    
    // 获取网格边界（用于调试显示）
    public void OnDrawGizmos()
    {
        if (!Application.isPlaying || grid == null || !centerGrid) return;
        
        // 绘制网格边界框
        Gizmos.color = Color.white;
        
        float totalWidth = width * cellSize;
        float totalHeight = height * cellSize * verticalSpacing;
        
        if (height > 1)
        {
            totalWidth += cellSize * 0.5f;
        }
        
        Vector3 center = new Vector3(gridOffset.x + totalWidth * 0.5f, gridOffset.y + totalHeight * 0.5f, 0);
        Vector3 size = new Vector3(totalWidth, totalHeight, 0.1f);
        
        Gizmos.DrawWireCube(center, size);
    }
    
    // 在Inspector中修改参数时重新生成网格
    void OnValidate()
    {
        if (Application.isPlaying && gridContainer != null)
        {
            GenerateGrid();
        }
    }
}