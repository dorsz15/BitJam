using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class Grid : MonoBehaviour
{
    public enum GridSizingMode
    {
        FixedGridCount, // Podział na określoną liczbę kolumn i wierszy
        FixedCellSize   // Stały rozmiar pojedynczego pola w metrach/jednostkach
    }

    [Header("Ustawienia siatki")]
    [SerializeField] private GridSizingMode sizingMode = GridSizingMode.FixedGridCount;
    [SerializeField, Min(1)] private int gridColumns = 10;
    [SerializeField, Min(1)] private int gridRows = 10;
    [SerializeField, Min(0.1f)] private float cellSize = 1f;

    [Header("Pozycja startowa (StartPosition)")]
    [SerializeField, Min(0)] private int startX = 0;
    [SerializeField, Min(0)] private int startY = 0;
    [SerializeField] private bool snapToStartOnPlay = true;
    [SerializeField] private float startHeightOffset = 0.5f;
    [SerializeField] private GridObject startingOccupant;

    [Header("Pozycja końcowa (EndPosition)")]
    [SerializeField, Min(0)] private int endX = 9;
    [SerializeField, Min(0)] private int endY = 9;
    [SerializeField] private bool snapToEndOnPlay = true;
    [SerializeField] private float endHeightOffset = 0.5f;
    [SerializeField] private GridObject endingOccupant;

    [Header("Sąsiednie siatki (przejścia między Gridami)")]
    [SerializeField] private Grid gridUp;    // kierunek +Y
    [SerializeField] private Grid gridDown;  // kierunek -Y
    [SerializeField] private Grid gridRight; // kierunek +X
    [SerializeField] private Grid gridLeft;  // kierunek -X

    private const float BasePlaneSize = 10f; // Standardowy Plane w Unity ma 10x10 jednostek przy skali 1

    private GridCell[,] _cells;
    private float _computedCellWidth;
    private float _computedCellHeight;
    private Vector3 _originWorld;
    private readonly List<Vector2Int> _tempCoords = new List<Vector2Int>();

    public event Action OnGridRebuilt;

    public int Columns => gridColumns;
    public int Rows => gridRows;
    public float CellWidth => _computedCellWidth;
    public float CellHeight => _computedCellHeight;
    public Vector3 OriginWorld => _originWorld;

    public Vector2Int StartCoord
    {
        get => new Vector2Int(startX, startY);
        set
        {
            startX = Mathf.Clamp(value.x, 0, Mathf.Max(0, gridColumns - 1));
            startY = Mathf.Clamp(value.y, 0, Mathf.Max(0, gridRows - 1));
        }
    }

    public Vector3 StartPosition => GetCellWorldCenter(startX, startY, startHeightOffset);
    public GridCell StartCell => GetCell(startX, startY);

    public Vector2Int EndCoord
    {
        get => new Vector2Int(endX, endY);
        set
        {
            endX = Mathf.Clamp(value.x, 0, Mathf.Max(0, gridColumns - 1));
            endY = Mathf.Clamp(value.y, 0, Mathf.Max(0, gridRows - 1));
        }
    }

    public Vector3 EndPosition => GetCellWorldCenter(endX, endY, endHeightOffset);
    public GridCell EndCell => GetCell(endX, endY);

    public Grid GetNeighborGrid(int dx, int dy)
    {
        if (dy > 0) return gridUp;
        if (dy < 0) return gridDown;
        if (dx > 0) return gridRight;
        if (dx < 0) return gridLeft;
        return null;
    }

    private void Awake()
    {
        RebuildGrid();
        ClampStartCoord();
        ClampEndCoord();
    }

    protected virtual void Start()
    {
        if (startingOccupant != null)
        {
            PlaceOccupantAtStart(startingOccupant, snapToStartOnPlay, startHeightOffset);
        }

        if (endingOccupant != null)
        {
            PlaceOccupantAtEnd(endingOccupant, snapToEndOnPlay, endHeightOffset);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        gridColumns = Mathf.Max(1, gridColumns);
        gridRows = Mathf.Max(1, gridRows);
        cellSize = Mathf.Max(0.1f, cellSize);
        startHeightOffset = Mathf.Max(0f, startHeightOffset);
        endHeightOffset = Mathf.Max(0f, endHeightOffset);

        RebuildGrid();
        ClampStartCoord();
        ClampEndCoord();
    }
#endif

    public void ClampStartCoord()
    {
        startX = Mathf.Clamp(startX, 0, Mathf.Max(0, gridColumns - 1));
        startY = Mathf.Clamp(startY, 0, Mathf.Max(0, gridRows - 1));
    }

    public void ClampEndCoord()
    {
        endX = Mathf.Clamp(endX, 0, Mathf.Max(0, gridColumns - 1));
        endY = Mathf.Clamp(endY, 0, Mathf.Max(0, gridRows - 1));
    }

    public void EnsureInitialized()
    {
        if (_cells == null || _cells.GetLength(0) != gridColumns || _cells.GetLength(1) != gridRows)
        {
            RebuildGrid();
        }
    }

    /// <summary>
    /// Buduje lub przelicza siatkę na podstawie aktualnych wymiarów Plane.
    /// </summary>
    public void RebuildGrid()
    {
        float worldWidth = Mathf.Abs(transform.lossyScale.x) * BasePlaneSize;
        float worldDepth = Mathf.Abs(transform.lossyScale.z) * BasePlaneSize;

        if (worldWidth <= 0.0001f || worldDepth <= 0.0001f)
            return;

        if (sizingMode == GridSizingMode.FixedGridCount)
        {
            _computedCellWidth = worldWidth / gridColumns;
            _computedCellHeight = worldDepth / gridRows;
        }
        else
        {
            _computedCellWidth = cellSize;
            _computedCellHeight = cellSize;
            gridColumns = Mathf.Max(1, Mathf.FloorToInt(worldWidth / _computedCellWidth));
            gridRows = Mathf.Max(1, Mathf.FloorToInt(worldDepth / _computedCellHeight));
        }

        Vector3 center = transform.position;
        Vector3 right = transform.right;
        Vector3 forward = transform.forward;

        float halfWidth = (gridColumns * _computedCellWidth) * 0.5f;
        float halfDepth = (gridRows * _computedCellHeight) * 0.5f;

        _originWorld = center - right * halfWidth - forward * halfDepth;

        _cells = new GridCell[gridColumns, gridRows];
        for (int x = 0; x < gridColumns; x++)
        {
            for (int y = 0; y < gridRows; y++)
            {
                Vector3 cellCenter = GetCellWorldCenter(x, y);
                _cells[x, y] = new GridCell(x, y, cellCenter);
            }
        }

        OnGridRebuilt?.Invoke();
    }

    public bool IsValidCoord(int x, int y)
    {
        return _cells != null && x >= 0 && x < gridColumns && y >= 0 && y < gridRows;
    }

    public GridCell GetCell(int x, int y)
    {
        return IsValidCoord(x, y) ? _cells[x, y] : null;
    }

    public Vector3 GetCellWorldCenter(int x, int y, float yOffset = 0f)
    {
        Vector3 offset =
            transform.right * ((x + 0.5f) * _computedCellWidth) +
            transform.forward * ((y + 0.5f) * _computedCellHeight) +
            transform.up * yOffset;

        return _originWorld + offset;
    }

    public bool WorldToGrid(Vector3 worldPosition, out int x, out int y)
    {
        if (_cells == null || _computedCellWidth <= 0f || _computedCellHeight <= 0f)
            RebuildGrid();

        Vector3 delta = worldPosition - _originWorld;
        float localX = Vector3.Dot(delta, transform.right);
        float localZ = Vector3.Dot(delta, transform.forward);

        x = Mathf.FloorToInt(localX / _computedCellWidth);
        y = Mathf.FloorToInt(localZ / _computedCellHeight);

        return IsValidCoord(x, y);
    }

    public bool PlaceOccupantAtStart(GridObject occupant, bool snapToCellCenter = true, float yOffset = 0f)
    {
        EnsureInitialized();
        ClampStartCoord();
        return PlaceOccupantAt(occupant, startX, startY, snapToCellCenter, yOffset);
    }

    public bool PlaceOccupantAtEnd(GridObject occupant, bool snapToCellCenter = true, float yOffset = 0f)
    {
        EnsureInitialized();
        ClampEndCoord();
        return PlaceOccupantAt(occupant, endX, endY, snapToCellCenter, yOffset);
    }

    public bool PlaceOccupantAt(GridObject occupant, int x, int y, bool snapToCellCenter = true, float yOffset = 0f)
    {
        if (occupant == null)
            return false;

        EnsureInitialized();
        occupant.GetOccupiedCoords(x, y, _tempCoords);

        for (int i = 0; i < _tempCoords.Count; i++)
        {
            if (!IsValidCoord(_tempCoords[i].x, _tempCoords[i].y))
                return false;
        }

        // Usuwamy obiekt ze wszystkich dotychczasowych komórek (w tym z poprzedniego Grid)
        if (occupant.CurrentGrid != null && occupant.CurrentGrid != this)
        {
            occupant.CurrentGrid.ClearOccupantFromCells(occupant);
        }
        ClearOccupantFromCells(occupant);

        for (int i = 0; i < _tempCoords.Count; i++)
        {
            int cx = _tempCoords[i].x;
            int cy = _tempCoords[i].y;
            _cells[cx, cy].Add(occupant);
        }

        GridCell anchorCell = _cells[x, y];
        occupant.SetCurrentCell(anchorCell, this);

        if (snapToCellCenter)
        {
            occupant.transform.position = GetCellWorldCenter(x, y, yOffset);
        }

        return true;
    }

    public bool MoveOccupantBy(GridObject occupant, int dx, int dy, bool snapToCellCenter = true, float yOffset = 0f)
    {
        if (occupant == null || occupant.CurrentCell == null)
            return false;

        int targetX = occupant.CurrentCell.X + dx;
        int targetY = occupant.CurrentCell.Y + dy;

        if (!CanOccupyAt(occupant, targetX, targetY, checkBlocking: true))
            return false;

        return PlaceOccupantAt(occupant, targetX, targetY, snapToCellCenter, yOffset);
    }

    public void CollectEditorObjects(List<GridObject> results)
    {
        if (results == null)
            return;

        results.Clear();
        GetComponentsInChildren(includeInactive: true, results);

        GridObject[] allInScene = FindObjectsByType<GridObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allInScene.Length; i++)
        {
            GridObject obj = allInScene[i];
            if (obj == null || results.Contains(obj))
                continue;

            if (obj.TargetGrid == this || obj.CurrentGrid == this)
            {
                results.Add(obj);
            }
        }
    }

    public IReadOnlyList<GridObject> GetOccupantsAt(int x, int y)
    {
        return IsValidCoord(x, y) ? _cells[x, y].Occupants : null;
    }

    public void ClearOccupantFromCells(GridObject occupant)
    {
        if (occupant == null || _cells == null)
            return;

        for (int x = 0; x < gridColumns; x++)
        {
            for (int y = 0; y < gridRows; y++)
            {
                _cells[x, y]?.Remove(occupant);
            }
        }
    }

    public bool CanOccupyAt(GridObject occupant, int anchorX, int anchorY, bool checkBlocking = true)
    {
        if (occupant == null)
            return false;

        EnsureInitialized();
        occupant.GetOccupiedCoords(anchorX, anchorY, _tempCoords);

        for (int i = 0; i < _tempCoords.Count; i++)
        {
            int cx = _tempCoords[i].x;
            int cy = _tempCoords[i].y;

            if (!IsValidCoord(cx, cy))
                return false;

            if (checkBlocking)
            {
                GridCell cell = _cells[cx, cy];
                if (cell == null)
                    return false;

                for (int j = 0; j < cell.Occupants.Count; j++)
                {
                    GridObject other = cell.Occupants[j];
                    if (other != null && other != occupant && other.BlocksMovement)
                        return false;
                }
            }
        }

        return true;
    }
}