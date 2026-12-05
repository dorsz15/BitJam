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
    public bool BlocksMovement => blocksMovement;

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
            return false;

        GridCell targetCell = activeGrid.GetCell(targetX, targetY);
        if (targetCell == null || targetCell.BlocksMovement)
            return false;

        Vector3 destination = activeGrid.GetCellWorldCenter(targetX, targetY, heightOffset);

        activeGrid.PlaceOccupantAt(this, targetX, targetY, snapToCellCenter: false, yOffset: heightOffset);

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

        return true;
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
}