using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 地图背景
/// 长工
/// 2025-11-07 19:52
/// </summary>
public class FightBgBox : BaseUI
{
    //
    [Header("地图设置")]
    public GameObject cellPrefab; // 六边形预制体
    public int width = 10; // 地图宽度（x方向）
    public int height = 8; // 地图高度（y方向）
    public float cellSize = 1f; // 六边形大小
    public float spacingX = 0.1f; // 格子间隔
    public float spacingY = 0.1f; // 格子间隔

    [Header("网格容器")]
    private Transform gridContainer;
    // private HexCell2D[,] grid;
    private Vector2 gridOffset; // 网格偏移量，用于居中
    public List<FightBgItemData> itemDatas;
    public List<FightBgItem> items;
    //
    public ERoleCamp camp;

    public override void Init()
    {
        base.Init();
        this.gridContainer = this.transform;
        this.itemDatas = new List<FightBgItemData>();
        this.items = new List<FightBgItem>();
        this.InitItems();

    }
    public override void Show()
    {
        base.Show();
        foreach (var item in this.items)
        {
            item.Show();
        }

    }
    public override void Hide()
    {
        base.Hide();
        foreach (var item in this.items)
        {
            item.Hide();
        }

    }
    /// <summary>
    /// 
    /// </summary>
    // private void Start()
    // {
    // }
    /// <summary>
    /// 
    /// </summary>
    private void InitItems()
    {
        // 清理现有网格
        ClearGrid();

        // 创建新网格
        // grid = new HexCell2D[width, height];

        // 计算网格总尺寸和居中偏移量
        CalculateGridOffset();
        this.itemDatas.Clear();
        this.items.Clear();
        FightBgItemData itemData;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // 计算世界坐标（错开排列并居中）
                Vector3 worldPosition = CalculateWorldPosition(x, y);

                // 实例化格子
                GameObject cellObject = Instantiate(cellPrefab, worldPosition, Quaternion.identity, gridContainer);
                cellObject.transform.localPosition = worldPosition;
                cellObject.name = $"Cell_{x}_{y}";

                // 设置HexCell组件
                // HexCell2D cell = cellObject.GetComponent<HexCell2D>();
                // if (cell == null)
                // {
                //     cell = cellObject.AddComponent<HexCell2D>();
                // }

                // cell.x = x;
                // cell.y = y;
                // grid[x, y] = cell;

                // 设置格子显示
                SetupCellVisual(cellObject, x, y);
                FightBgItem item = cellObject.GetComponent<FightBgItem>();
                if (item == null)
                {
                    item = cellObject.AddComponent<FightBgItem>();
                }
                item.Init();
                itemData = new FightBgItemData();
                itemData.XY.x = x;
                itemData.XY.y = y;
                itemData.pos = cellObject.transform.position;
                Transform tf = cellObject.transform.Find("Points");
                Transform tf1;
                int length = tf.childCount;
                for (int i = 0; i < length; i++)
                {
                    tf1 = tf.GetChild(i);
                    itemData.pointss.Add(new List<Vector3>());
                    // itemData.points.Add(tf.GetChild(i).position);
                    for (int j = 0; j < tf1.childCount; j++)
                    {
                        itemData.pointss[i].Add(tf1.GetChild(j).position);
                    }
                }
                itemData.camp = this.camp;
                item.itemData = itemData;
                this.itemDatas.Add(item.itemData);

                if (this.camp == ERoleCamp.A)
                {
                    item.InitItemDrag();
                }
                this.items.Add(item);
            }
        }

        // 设置邻居关系
        // SetupNeighbors();

        Debug.Log($"2D错位网格生成完成！尺寸: {width}x{height}，已居中显示");
        // Debug.Log($"摄像机类型: {(gridCamera.orthographic ? "正交" : "透视")}");
    }
    // 设置格子视觉效果
    private void SetupCellVisual(GameObject cellObject, int x, int y)
    {
        // 设置精灵颜色（交替颜色以便区分）
        // SpriteRenderer renderer = cellObject.GetComponent<SpriteRenderer>();
        // if (renderer != null)
        // {
        //     Color cellColor = ((x + y) % 2 == 0) ? evenCellColor : oddCellColor;
        //     renderer.color = cellColor;
        // }

        // 添加坐标文本显示
        // if (showCoordinates)
        // {
        //     GameObject textObject = new GameObject("CoordinateText");
        //     textObject.transform.SetParent(cellObject.transform);
        //     textObject.transform.localPosition = Vector3.zero;

        //     TextMesh textMesh = textObject.AddComponent<TextMesh>();
        //     textMesh.text = $"{x},{y}";
        //     textMesh.fontSize = 20;
        //     textMesh.characterSize = 0.1f;
        //     textMesh.anchor = TextAnchor.MiddleCenter;
        //     textMesh.alignment = TextAlignment.Center;
        //     textMesh.color = Color.black;
        // }

        // 调整正方形大小
        cellObject.transform.localScale = new Vector3(cellSize, cellSize, 1);
    }

    // 计算网格总尺寸和居中偏移量
    private void CalculateGridOffset()
    {
        // if (!centerGrid)
        // {
        //     gridOffset = Vector2.zero;
        //     return;
        // }

        // 计算网格的总宽度和高度
        float totalWidth = width * cellSize + (width - 1) * spacingX;
        float totalHeight = height * cellSize + (height - 1) * spacingY;

        // 奇数行会多出半个格子的宽度
        // if (height > 1)
        // {
        //     totalWidth += cellSize * 0.5f;
        // }

        // 计算偏移量，让网格在原点居中
        gridOffset = new Vector2(-totalWidth * 0.5f + cellSize * 0.5f, -totalHeight * 0.5f + cellSize * 0.5f);
    }

    // 计算世界坐标（错开排列并居中）
    private Vector3 CalculateWorldPosition(int x, int y)
    {
        float posX = x * (cellSize + spacingX);
        float posY = y * (cellSize + spacingY);

        // 奇数行向右偏移半个格子宽度
        // if (y % 2 == 1)
        // {
        //     posX += cellSize * 0.5f;
        // }

        // 应用居中偏移
        // if (centerGrid)
        {
            posX += gridOffset.x;
            posY += gridOffset.y;
        }

        return new Vector3(posX, posY, 0);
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

        // grid = null;
    }
    public void OnStartArrange()
    {
        foreach (var item in this.items)
        {
            item.OnStartDrag();
            item.OnShowItem();

        }

    }
    public void OnStopArrange()
    {
        foreach (var item in this.items)
        {
            item.OnStopDrag();
            // item.OnUseCard();
        }
    }
    public void OnStartAttack()
    {
        // foreach (var item in this.items)
        // {
        //     item.OnHideItem();
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItem OnStartNextCard()
    {
        int length = this.items.Count;
        FightBgItem item;
        for (int i = length - 1; i >= 0; i--)
        {
            item = this.items[i];
            if (item.itemData.isUseCard)
            {
                continue;
            }
            if (!item.itemData.HasCard())
            {
                continue;
            }
            if (!item.itemData.IsEmpty())
            {
                continue;
            }
            return item;
        }
        // foreach (var item in this.items)
        // {
        //     if (!item.itemData.HasCard())
        //     {
        //         continue;
        //     }
        //     if (!item.itemData.IsEmpty())
        //     {
        //         continue;
        //     }
        //     return item;
        // }
        return null;
    }
    public void OnHideCard()
    {
        foreach (var item in this.items)
        {
            item.OnHideItem();
        }
    }

    // 设置邻居关系
    // private void SetupNeighbors()
    // {
    //     for (int y = 0; y < height; y++)
    //     {
    //         for (int x = 0; x < width; x++)
    //         {
    //             HexCell2D cell = grid[x, y];
    //             bool isOddRow = y % 2 == 1;

    //             // 设置六个方向的邻居
    //             cell.SetNeighbor(HexDirection.NorthEast, GetCellAt(x + (isOddRow ? 1 : 0), y - 1));
    //             cell.SetNeighbor(HexDirection.East, GetCellAt(x + 1, y));
    //             cell.SetNeighbor(HexDirection.SouthEast, GetCellAt(x + (isOddRow ? 1 : 0), y + 1));
    //             cell.SetNeighbor(HexDirection.SouthWest, GetCellAt(x - (isOddRow ? 0 : 1), y + 1));
    //             cell.SetNeighbor(HexDirection.West, GetCellAt(x - 1, y));
    //             cell.SetNeighbor(HexDirection.NorthWest, GetCellAt(x - (isOddRow ? 0 : 1), y - 1));
    //         }
    //     }
    // }


}