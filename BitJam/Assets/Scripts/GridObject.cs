using System.Collections;
using UnityEngine;

public class GridObject : MonoBehaviour
{
    [Header("Typ obiektu")]
    [SerializeField] private bool blocksMovement = false;

    [Header("Pozycjonowanie i ruch")]
    [SerializeField] private Grid targetGrid;
    [SerializeField] private bool useGridStartPosition = true;
    [SerializeField] private bool snapOnStart = true;
    [SerializeField] private float heightOffset = 0.5f;
    [SerializeField] private float moveDuration = 0.15f;

    private Coroutine _moveRoutine;

    public virtual bool IsPlayer => false;
    public virtual bool BlocksMovement => blocksMovement;
    public Grid TargetGrid => targetGrid;
    public float HeightOffset => heightOffset;

    public GridCell CurrentCell { get; private set; }
    public Grid CurrentGrid { get; private set; }

    protected virtual IEnumerator Start()
    {
        if (targetGrid == null)
        {
            targetGrid = FindAnyObjectByType<Grid>();
        }

        if (targetGrid == null)
            yield break;

        if (useGridStartPosition)
        {
            targetGrid.PlaceOccupantAtStart(this, snapOnStart, heightOffset);
        }
        else if (targetGrid.WorldToGrid(transform.position, out int x, out int y))
        {
            targetGrid.PlaceOccupantAt(this, x, y, snapOnStart, heightOffset);
        }
    }

    public void SetCurrentCell(GridCell cell, Grid grid)
    {
        CurrentCell = cell;
        CurrentGrid = grid;
        if (grid != null)
        {
            targetGrid = grid;
        }
        OnCellChanged();
    }

    protected virtual void OnCellChanged()
    {
    }

    public bool TryMoveBy(int dx, int dy)
    {
        Grid activeGrid = CurrentGrid != null ? CurrentGrid : targetGrid;
        if (activeGrid == null || CurrentCell == null)
            return false;

        int targetX = CurrentCell.X + dx;
        int targetY = CurrentCell.Y + dy;

        if (!activeGrid.IsValidCoord(targetX, targetY))
        {
            if (IsPlayer)
            {
                return TryTeleportToNeighborGrid(activeGrid, targetX, targetY, dx, dy);
            }
            return false;
        }

        GridCell targetCell = activeGrid.GetCell(targetX, targetY);
        if (targetCell == null || targetCell.BlocksMovement)
            return false;

        Vector3 destination = activeGrid.GetCellWorldCenter(targetX, targetY, heightOffset);

        activeGrid.PlaceOccupantAt(this, targetX, targetY, snapToCellCenter: false, yOffset: heightOffset);

        StartMoveTo(destination);
        return true;
    }

    private bool TryTeleportToNeighborGrid(Grid currentGrid, int targetX, int targetY, int dx, int dy)
    {
        Grid nextGrid = currentGrid.GetNeighborGrid(dx, dy);
        if (nextGrid == null)
            return false;

        nextGrid.EnsureInitialized();

        int nextX = targetX;
        int nextY = targetY;

        if (targetX >= currentGrid.Columns)
        {
            nextX = targetX - currentGrid.Columns;
        }
        else if (targetX < 0)
        {
            nextX = nextGrid.Columns + targetX;
        }

        if (targetY >= currentGrid.Rows)
        {
            nextY = targetY - currentGrid.Rows;
        }
        else if (targetY < 0)
        {
            nextY = nextGrid.Rows + targetY;
        }

        nextX = Mathf.Clamp(nextX, 0, Mathf.Max(0, nextGrid.Columns - 1));
        nextY = Mathf.Clamp(nextY, 0, Mathf.Max(0, nextGrid.Rows - 1));

        if (!nextGrid.IsValidCoord(nextX, nextY))
            return false;

        GridCell nextCell = nextGrid.GetCell(nextX, nextY);
        if (nextCell == null || nextCell.BlocksMovement)
            return false;

        Vector3 destination = nextGrid.GetCellWorldCenter(nextX, nextY, heightOffset);

        if (!nextGrid.PlaceOccupantAt(this, nextX, nextY, snapToCellCenter: false, yOffset: heightOffset))
            return false;

        StartMoveTo(destination);
        return true;
    }

    private void StartMoveTo(Vector3 destination)
    {
        if (_moveRoutine != null)
            StopCoroutine(_moveRoutine);

        if (moveDuration <= 0f)
        {
            transform.position = destination;
        }
        else
        {
            _moveRoutine = StartCoroutine(SmoothMoveTo(destination, moveDuration));
        }
    }

    private IEnumerator SmoothMoveTo(Vector3 destination, float duration)
    {
        Vector3 start = transform.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(start, destination, t);
            yield return null;
        }

        transform.position = destination;
        _moveRoutine = null;
    }

#if UNITY_EDITOR
    protected virtual void Reset()
    {
    }

    protected void SetBlocksMovementEditor(bool value)
    {
        blocksMovement = value;
    }
#endif
}