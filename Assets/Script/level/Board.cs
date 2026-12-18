using UnityEngine;
using UnityEngine.UI;

public enum GridEdge
{
    Up,
    Down,
    Left,
    Right
}

public class Board : MonoBehaviour
{
    [SerializeField] private RectTransform gridContainer;
    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private RectTransform startMarker;
    [SerializeField] private RectTransform finishMarker;

    [SerializeField] private Color cellColor = new Color(0.75f, 0.67f, 0.63f, 1f);

    [SerializeField] private float baseCellSize = 120f;
    [SerializeField] private float cellSpacing = 5f;
    [SerializeField] private float boardPadding = 50f;

    [SerializeField] private Vector2 startYarnSize = new Vector2(80f, 80f);
    [SerializeField] private float finishBallSize = 80f;
    [SerializeField] private Vector2 houseIconSize = new Vector2(120f, 120f);
    [SerializeField] private float houseSpacing = 100f;

    [SerializeField] private int minFrameRows = 3;
    [SerializeField] private int minFrameColumns = 3;
    [SerializeField] private float maxBoardSize = 920f;

    [SerializeField] private int rows = 3;
    [SerializeField] private int columns = 1;
    [SerializeField] private Vector2Int startCell = new Vector2Int(0, 0);
    [SerializeField] private GridEdge startEdge = GridEdge.Up;
    [SerializeField] private Vector2Int finishCell = new Vector2Int(2, 0);
    [SerializeField] private GridEdge finishEdge = GridEdge.Down;

    private RectTransform _frameRect;
    private GridLayoutGroup _gridLayout;

    public int Rows => rows;
    public int Columns => columns;
    public float CurrentCellSize { get; private set; }
    public float CellStep => CurrentCellSize + cellSpacing;
    public float CellSpacing => cellSpacing;
    public Vector2Int StartCell => startCell;
    public GridEdge StartEdge => startEdge;
    public Vector2Int FinishCell => finishCell;
    public GridEdge FinishEdge => finishEdge;

    private void OnValidate()
    {
        ApplyCellColorToExistingCells();
    }

    [ContextMenu("Test Generate Grid")]
    public void TestGenerateInEditor()
    {
        GenerateGrid(rows, columns, startCell, startEdge, finishCell, finishEdge);
    }

    public void GenerateGrid(
        int rowCount,
        int colCount,
        Vector2Int startPos,
        GridEdge sEdge,
        Vector2Int finishPos,
        GridEdge fEdge,
        int cellSizeLimit = 0)
    {
        if (gridContainer == null || cellPrefab == null) return;

        if (_frameRect == null) _frameRect = GetComponent<RectTransform>();
        if (_gridLayout == null) _gridLayout = gridContainer.GetComponent<GridLayoutGroup>();

        rows = Mathf.Max(1, rowCount);
        columns = Mathf.Max(1, colCount);
        startCell = startPos;
        startEdge = sEdge;
        finishCell = finishPos;
        finishEdge = fEdge;

        ClearGrid();
        CalculateCellSize(cellSizeLimit);
        BuildCells();
        ResizeFrame();

        PlaceMarker(startMarker, startCell, startEdge, true);
        PlaceMarker(finishMarker, finishCell, finishEdge, false);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(gridContainer);
    }

    public Vector2 GetCellLocalPosition(int row, int col)
    {
        float gridW = columns * CurrentCellSize + (columns - 1) * cellSpacing;
        float gridH = rows * CurrentCellSize + (rows - 1) * cellSpacing;

        float firstCellX = -gridW * 0.5f + CurrentCellSize * 0.5f;
        float firstCellY = gridH * 0.5f - CurrentCellSize * 0.5f;

        return new Vector2(
            firstCellX + col * CellStep,
            firstCellY - row * CellStep
        );
    }

    private void ClearGrid()
    {
        for (int i = gridContainer.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
                Destroy(gridContainer.GetChild(i).gameObject);
            else
                DestroyImmediate(gridContainer.GetChild(i).gameObject);
        }
    }

    private void CalculateCellSize(int cellSizeLimit)
    {
        int frameCols = Mathf.Max(minFrameColumns, columns);
        int frameRows = Mathf.Max(minFrameRows, rows);

        float maxCellW = (maxBoardSize - boardPadding * 2f - cellSpacing * (frameCols - 1)) / frameCols;
        float maxCellH = (maxBoardSize - boardPadding * 2f - cellSpacing * (frameRows - 1)) / frameRows;
        float allowedCellSize = cellSizeLimit > 0 ? Mathf.Min(baseCellSize, cellSizeLimit) : baseCellSize;
        CurrentCellSize = Mathf.Floor(Mathf.Min(allowedCellSize, Mathf.Min(maxCellW, maxCellH)));
    }

    private void BuildCells()
    {
        gridContainer.anchoredPosition = Vector2.zero;
        _gridLayout.padding = new RectOffset(0, 0, 0, 0);
        _gridLayout.spacing = new Vector2(cellSpacing, cellSpacing);
        _gridLayout.cellSize = new Vector2(CurrentCellSize, CurrentCellSize);
        _gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _gridLayout.constraintCount = columns;

        for (int i = 0; i < rows * columns; i++)
        {
            GameObject cell = Instantiate(cellPrefab, gridContainer);
            cell.name = $"Cell_{i / columns}_{i % columns}";
            SetCellColor(cell, cellColor);
        }
    }

    private void ApplyCellColorToExistingCells()
    {
        if (gridContainer == null) return;

        for (int i = 0; i < gridContainer.childCount; i++)
        {
            SetCellColor(gridContainer.GetChild(i).gameObject, cellColor);
        }
    }

    private void SetCellColor(GameObject cell, Color color)
    {
        if (cell == null) return;

        Image img = cell.GetComponent<Image>();
        if (img == null)
            img = cell.GetComponentInChildren<Image>();

        if (img != null)
            img.color = color;
    }

    private void ResizeFrame()
    {
        int frameCols = Mathf.Max(minFrameColumns, columns);
        int frameRows = Mathf.Max(minFrameRows, rows);

        float frameWidth = frameCols * CurrentCellSize + (frameCols - 1) * cellSpacing + boardPadding * 2f;
        float frameHeight = frameRows * CurrentCellSize + (frameRows - 1) * cellSpacing + boardPadding * 2f;
        _frameRect.sizeDelta = new Vector2(frameWidth, frameHeight);
    }

    private void PlaceMarker(RectTransform marker, Vector2Int cell, GridEdge edge, bool isStartYarn)
    {
        if (marker == null) return;

        float scaleRatio = CurrentCellSize / baseCellSize;
        Vector2 cellCenter = GetCellLocalPosition(cell.x, cell.y);
        float halfCell = CurrentCellSize * 0.5f;

        if (isStartYarn)
        {
            float yarnW = Mathf.Round(startYarnSize.x * scaleRatio);
            float yarnH = Mathf.Round(startYarnSize.y * scaleRatio);
            marker.sizeDelta = new Vector2(yarnW, yarnH);

            Vector2 pos = cellCenter;
            switch (edge)
            {
                case GridEdge.Up:
                    pos.y += halfCell + (yarnH * 0.5f);
                    break;
                case GridEdge.Down:
                    pos.y -= halfCell + (yarnH * 0.5f);
                    break;
                case GridEdge.Left:
                    pos.x -= halfCell + (yarnW * 0.5f);
                    break;
                case GridEdge.Right:
                    pos.x += halfCell + (yarnW * 0.5f);
                    break;
            }

            marker.anchoredPosition = pos;
            marker.localEulerAngles = Vector3.zero;
        }
        else
        {
            float ballSize = Mathf.Round(finishBallSize * scaleRatio);
            marker.sizeDelta = new Vector2(ballSize, ballSize);

            float outwardDist = halfCell + (ballSize * 0.5f);
            Vector2 pos = cellCenter;
            Vector2 houseOffset = Vector2.zero;
            float dist = Mathf.Round(houseSpacing * scaleRatio);

            switch (edge)
            {
                case GridEdge.Up:
                    pos.y += outwardDist;
                    houseOffset = new Vector2(0f, dist);
                    break;
                case GridEdge.Down:
                    pos.y -= outwardDist;
                    houseOffset = new Vector2(0f, -dist);
                    break;
                case GridEdge.Left:
                    pos.x -= outwardDist;
                    houseOffset = new Vector2(-dist, 0f);
                    break;
                case GridEdge.Right:
                    pos.x += outwardDist;
                    houseOffset = new Vector2(dist, 0f);
                    break;
            }

            marker.anchoredPosition = pos;
            marker.localEulerAngles = Vector3.zero;

            if (marker.childCount > 0 && marker.GetChild(0) is RectTransform houseIcon)
            {
                houseIcon.sizeDelta = new Vector2(
                    Mathf.Round(houseIconSize.x * scaleRatio),
                    Mathf.Round(houseIconSize.y * scaleRatio)
                );
                houseIcon.anchoredPosition = houseOffset;
                houseIcon.rotation = Quaternion.identity;
            }
        }
    }
}
