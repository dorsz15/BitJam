using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class MainGrid : Grid
{
    [Serializable]
    public struct SubGridSource
    {
        public Grid sourceGrid;
        public Vector2Int offset;
        public bool snapToCellCenter;

        public SubGridSource(Grid grid, Vector2Int offset, bool snapToCellCenter = true)
        {
            sourceGrid = grid;
            this.offset = offset;
            this.snapToCellCenter = snapToCellCenter;
        }
    }

    [Header("Mniejsze siatki źródłowe (np. 4x 64x64 -> 128x128)")]
    [SerializeField]
    private List<SubGridSource> subGrids = new List<SubGridSource>
    {
        new SubGridSource(null, new Vector2Int(0, 0)),
        new SubGridSource(null, new Vector2Int(64, 0)),
        new SubGridSource(null, new Vector2Int(0, 64)),
        new SubGridSource(null, new Vector2Int(64, 64))
    };

    [SerializeField] private bool transferOnStart = true;

    private readonly List<GridObject> _transferBuffer = new List<GridObject>();

    protected virtual void Start()
    {
        if (transferOnStart)
        {
            TransferAllFromSubGrids();
        }
    }

    /// <summary>
    /// Przepisuje obiekty ze wszystkich skonfigurowanych mniejszych siatek na ten MainGrid.
    /// </summary>
    public int TransferAllFromSubGrids()
    {
        EnsureInitialized();

        int totalMoved = 0;
        for (int i = 0; i < subGrids.Count; i++)
        {
            SubGridSource entry = subGrids[i];
            if (entry.sourceGrid == null)
                continue;

            totalMoved += TransferObjectsFrom(
                entry.sourceGrid,
                entry.offset.x,
                entry.offset.y,
                entry.snapToCellCenter
            );
        }

        return totalMoved;
    }

    /// <summary>
    /// Przepisuje obiekty z pojedynczej mniejszej siatki z przesunięciem (offsetX, offsetY).
    /// </summary>
    public int TransferObjectsFrom(Grid sourceGrid, int offsetX, int offsetY, bool snapToCellCenter = true)
    {
        if (sourceGrid == null)
            return 0;

        sourceGrid.EnsureInitialized();
        EnsureInitialized();

        int movedCount = 0;

        for (int x = 0; x < sourceGrid.Columns; x++)
        {
            for (int y = 0; y < sourceGrid.Rows; y++)
            {
                GridCell sourceCell = sourceGrid.GetCell(x, y);
                if (sourceCell == null || !sourceCell.HasAnyOccupant)
                    continue;

                _transferBuffer.Clear();
                for (int i = 0; i < sourceCell.Occupants.Count; i++)
                {
                    GridObject obj = sourceCell.Occupants[i];
                    if (obj != null)
                    {
                        _transferBuffer.Add(obj);
                    }
                }

                int targetX = x + offsetX;
                int targetY = y + offsetY;

                for (int i = 0; i < _transferBuffer.Count; i++)
                {
                    GridObject obj = _transferBuffer[i];
                    if (PlaceOccupantAt(obj, targetX, targetY, snapToCellCenter, obj.HeightOffset))
                    {
                        movedCount++;
                    }
                }
            }
        }

        _transferBuffer.Clear();
        return movedCount;
    }
}