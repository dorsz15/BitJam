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

    [Header("Wizualizacja (Gizmos)")]
    [SerializeField] private Color startCellColor = new Color(0.1f, 0.75f, 1f, 0.55f);
    [SerializeField] private bool drawGizmos = true;
    [SerializeField] private Color gridLineColor = new Color(0.2f, 0.9f, 0.4f, 0.85f);
    [SerializeField] private Color occupiedCellColor = new Color(1f, 0.35f, 0.2f, 0.35f);

    private const float BasePlaneSize = 10f; // Standardowy Plane w Unity ma 10x10 jednostek przy skali 1

    private GridCell[,] _cells;
    private float _computedCellWidth;
    private float _computedCellHeight;
    private Vector3 _originWorld; // Lewy-dolny róg (min X, min Z) siatki w świecie

    public int Columns => gridColumns;
    public int Rows => gridRows;
    public float CellWidth => _computedCellWidth;
    public float CellHeight => _computedCellHeight;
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
    private void Awake()
    {
        RebuildGrid();
        ClampStartCoord();
    }
    private void Start()
    {
        if (startingOccupant != null)
        {
            PlaceOccupantAtStart(startingOccupant, snapToStartOnPlay, startHeightOffset);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        gridColumns = Mathf.Max(1, gridColumns);
        gridRows = Mathf.Max(1, gridRows);
        cellSize = Mathf.Max(0.1f, cellSize);
        startHeightOffset = Mathf.Max(0f, startHeightOffset);

        RebuildGrid();
        ClampStartCoord();
    }
#endif
    private void ClampStartCoord()
    {
        startX = Mathf.Clamp(startX, 0, Mathf.Max(0, gridColumns - 1));
        startY = Mathf.Clamp(startY, 0, Mathf.Max(0, gridRows - 1));
    }
    public bool PlaceOccupantAtStart(GridObject occupant, bool snapToCellCenter = true, float yOffset = 0f)
    {
        if (_cells == null)
            RebuildGrid();

        ClampStartCoord();
        return PlaceOccupantAt(occupant, startX, startY, snapToCellCenter, yOffset);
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

        // Środek Plane w przestrzeni świata
        Vector3 center = transform.position;
        Vector3 right = transform.right;
        Vector3 forward = transform.forward;

        float halfWidth = (gridColumns * _computedCellWidth) * 0.5f;
        float halfDepth = (gridRows * _computedCellHeight) * 0.5f;

        // Punkt startowy (kolumna 0, wiersz 0) w lokalnych osiach right/forward Plane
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
    }

    public bool IsValidCoord(int x, int y)
    {
        return _cells != null && x >= 0 && x < gridColumns && y >= 0 && y < gridRows;
    }

    public GridCell GetCell(int x, int y)
    {
        return IsValidCoord(x, y) ? _cells[x, y] : null;
    }

    /// <summary>
    /// Zwraca środek pola (x, y) w przestrzeni świata.
    /// </summary>
    public Vector3 GetCellWorldCenter(int x, int y, float yOffset = 0f)
    {
        Vector3 right = transform.right;
        Vector3 forward = transform.forward;

        Vector3 offset =
            right * ((x + 0.5f) * _computedCellWidth) +
            forward * ((y + 0.5f) * _computedCellHeight) +
            transform.up * yOffset;

        return _originWorld + offset;
    }

    /// <summary>
    /// Konwertuje pozycję w świecie na współrzędne siatki (x, y).
    /// </summary>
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

    /// <summary>
    /// Przypisuje obiekt do pola (x, y) i opcjonalnie ustawia jego pozycję na środku pola.
    /// </summary>
    public bool PlaceOccupantAt(GridObject occupant, int x, int y, bool snapToCellCenter = true, float yOffset = 0f)
    {
        if (occupant == null || !IsValidCoord(x, y))
            return false;

        if (occupant.CurrentCell != null)
        {
            occupant.CurrentCell.Remove(occupant);
        }

        GridCell targetCell = _cells[x, y];
        targetCell.Add(occupant);
        occupant.SetCurrentCell(targetCell, this);

        if (snapToCellCenter)
        {
            occupant.transform.position = GetCellWorldCenter(x, y, yOffset);
        }

        return true;
    }

    /// <summary>
    /// Przesuwa obiekt o wektor (dx, dy) względem bieżącego pola.
    /// </summary>
    public bool MoveOccupantBy(GridObject occupant, int dx, int dy, bool snapToCellCenter = true, float yOffset = 0f)
    {
        if (occupant == null || occupant.CurrentCell == null)
            return false;

        int targetX = occupant.CurrentCell.X + dx;
        int targetY = occupant.CurrentCell.Y + dy;

        if (!IsValidCoord(targetX, targetY))
            return false;

        GridCell targetCell = _cells[targetX, targetY];
        if (targetCell.BlocksMovement)
            return false;

        return PlaceOccupantAt(occupant, targetX, targetY, snapToCellCenter, yOffset);
    }

    public IReadOnlyList<GridObject> GetOccupantsAt(int x, int y)
    {
        return IsValidCoord(x, y) ? _cells[x, y].Occupants : null;
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmos)
            return;

        if (_cells == null || _cells.GetLength(0) != gridColumns || _cells.GetLength(1) != gridRows)
        {
            RebuildGrid();
        }

        if (_cells == null)
            return;

        ClampStartCoord();

        Vector3 right = transform.right;
        Vector3 forward = transform.forward;
        Vector3 upOffset = transform.up * 0.02f;

        for (int x = 0; x < gridColumns; x++)
        {
            for (int y = 0; y < gridRows; y++)
            {
                GridCell cell = _cells[x, y];
                Vector3 cellOrigin = _originWorld + right * (x * _computedCellWidth) + forward * (y * _computedCellHeight) + upOffset;

                Vector3 p0 = cellOrigin;
                Vector3 p1 = cellOrigin + right * _computedCellWidth;
                Vector3 p2 = cellOrigin + right * _computedCellWidth + forward * _computedCellHeight;
                Vector3 p3 = cellOrigin + forward * _computedCellHeight;
                Vector3 center = (p0 + p2) * 0.5f;

                if (x == startX && y == startY)
                {
                    Gizmos.color = startCellColor;
                    Vector3 startSize = new Vector3(_computedCellWidth * 0.9f, 0.04f, _computedCellHeight * 0.9f);
                    Gizmos.DrawCube(center, startSize);
                }
                else if (cell.HasAnyOccupant)
                {
                    Gizmos.color = occupiedCellColor;
                    Vector3 size = new Vector3(_computedCellWidth * 0.9f, 0.02f, _computedCellHeight * 0.9f);
                    Gizmos.DrawCube(center, size);
                }

                Gizmos.color = gridLineColor;
                Gizmos.DrawLine(p0, p1);
                Gizmos.DrawLine(p1, p2);
                Gizmos.DrawLine(p2, p3);
                Gizmos.DrawLine(p3, p0);
            }
        }
    }
}

[System.Serializable]
public class GridCell
{
    public int X { get; }
    public int Y { get; }
    public Vector3 WorldCenter { get; }

    private readonly List<GridObject> _occupants = new List<GridObject>();
    public IReadOnlyList<GridObject> Occupants => _occupants;

    public bool HasAnyOccupant => _occupants.Count > 0;
    public bool HasPlayer
    {
        get
        {
            for (int i = 0; i < _occupants.Count; i++)
            {
                if (_occupants[i] != null && _occupants[i].IsPlayer)
                    return true;
            }
            return false;
        }
    }

    public bool BlocksMovement
    {
        get
        {
            for (int i = 0; i < _occupants.Count; i++)
            {
                if (_occupants[i] != null && _occupants[i].BlocksMovement)
                    return true;
            }
            return false;
        }
    }

    public GridCell(int x, int y, Vector3 worldCenter)
    {
        X = x;
        Y = y;
        WorldCenter = worldCenter;
    }

    public void Add(GridObject occupant)
    {
        if (occupant != null && !_occupants.Contains(occupant))
        {
            _occupants.Add(occupant);
        }
    }

    public void Remove(GridObject occupant)
    {
        _occupants.Remove(occupant);
    }
}