using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Grid))]
public class GridGizmoDrawer : MonoBehaviour
{
    [Header("Wizualizacja (Gizmos)")]
    [SerializeField] private bool drawGizmos = true;
    [SerializeField] private Color startCellColor = new Color(0.1f, 0.75f, 1f, 0.55f);
    [SerializeField] private Color gridLineColor = new Color(0.2f, 0.9f, 0.4f, 0.85f);
    [SerializeField] private Color occupiedCellColor = new Color(1f, 0.35f, 0.2f, 0.35f);
    [SerializeField] private Color blockingCellColor = new Color(1f, 0f, 0f, 0.55f);

    private Grid _grid;
    private readonly List<GridObject> _editorObjects = new List<GridObject>();
    private readonly List<Vector2Int> _objectCoords = new List<Vector2Int>();

    private void OnDrawGizmos()
    {
        if (!drawGizmos)
            return;

        if (_grid == null)
            _grid = GetComponent<Grid>();

        if (_grid == null)
            return;

        _grid.EnsureInitialized();
        _grid.ClampStartCoord();

        int cols = _grid.Columns;
        int rows = _grid.Rows;
        bool[,] hasOccupant = new bool[cols, rows];
        bool[,] hasBlocking = new bool[cols, rows];

        PopulateOccupancyPreview(cols, rows, hasOccupant, hasBlocking);

        Vector3 right = transform.right;
        Vector3 forward = transform.forward;
        Vector3 upOffset = transform.up * 0.02f;
        Vector2Int startCoord = _grid.StartCoord;

        float cellWidth = _grid.CellWidth;
        float cellHeight = _grid.CellHeight;

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Vector3 cellOrigin = _grid.OriginWorld + right * (x * cellWidth) + forward * (y * cellHeight) + upOffset;

                Vector3 p0 = cellOrigin;
                Vector3 p1 = cellOrigin + right * cellWidth;
                Vector3 p2 = cellOrigin + right * cellWidth + forward * cellHeight;
                Vector3 p3 = cellOrigin + forward * cellHeight;
                Vector3 center = (p0 + p2) * 0.5f;

                if (x == startCoord.x && y == startCoord.y)
                {
                    Gizmos.color = startCellColor;
                    Vector3 startSize = new Vector3(cellWidth * 0.9f, 0.04f, cellHeight * 0.9f);
                    Gizmos.DrawCube(center, startSize);
                }
                else if (hasBlocking[x, y])
                {
                    DrawBlockingCellGizmo(center, cellWidth, cellHeight);
                }
                else if (hasOccupant[x, y])
                {
                    Gizmos.color = occupiedCellColor;
                    Vector3 size = new Vector3(cellWidth * 0.9f, 0.02f, cellHeight * 0.9f);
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

    private void PopulateOccupancyPreview(int cols, int rows, bool[,] hasOccupant, bool[,] hasBlocking)
    {
        if (Application.isPlaying)
        {
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    GridCell cell = _grid.GetCell(x, y);
                    if (cell == null)
                        continue;

                    hasOccupant[x, y] = cell.HasAnyOccupant;
                    hasBlocking[x, y] = cell.BlocksMovement;
                }
            }
        }

        _grid.CollectEditorObjects(_editorObjects);
        for (int i = 0; i < _editorObjects.Count; i++)
        {
            GridObject obj = _editorObjects[i];
            if (obj == null)
                continue;

            int gx;
            int gy;

            if (Application.isPlaying && obj.CurrentCell != null)
            {
                gx = obj.CurrentCell.X;
                gy = obj.CurrentCell.Y;
            }
            else if (!_grid.WorldToGrid(obj.transform.position, out gx, out gy))
            {
                continue;
            }

            obj.GetOccupiedCoords(gx, gy, _objectCoords);
            for (int c = 0; c < _objectCoords.Count; c++)
            {
                int cx = _objectCoords[c].x;
                int cy = _objectCoords[c].y;

                if (cx >= 0 && cx < cols && cy >= 0 && cy < rows)
                {
                    hasOccupant[cx, cy] = true;
                    if (obj.BlocksMovement)
                    {
                        hasBlocking[cx, cy] = true;
                    }
                }
            }
        }
    }

    private void DrawBlockingCellGizmo(Vector3 center, float cellWidth, float cellHeight)
    {
        Gizmos.color = blockingCellColor;
        Vector3 blockingSize = new Vector3(cellWidth * 0.9f, 0.03f, cellHeight * 0.9f);
        Gizmos.DrawCube(center, blockingSize);
    }
}