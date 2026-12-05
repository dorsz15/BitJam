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

    private Grid _grid;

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

        Vector3 right = transform.right;
        Vector3 forward = transform.forward;
        Vector3 upOffset = transform.up * 0.02f;
        Vector2Int startCoord = _grid.StartCoord;

        float cellWidth = _grid.CellWidth;
        float cellHeight = _grid.CellHeight;

        for (int x = 0; x < _grid.Columns; x++)
        {
            for (int y = 0; y < _grid.Rows; y++)
            {
                GridCell cell = _grid.GetCell(x, y);
                if (cell == null)
                    continue;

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
                else if (cell.HasAnyOccupant)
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
}