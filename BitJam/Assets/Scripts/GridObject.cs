using System.Collections;
using UnityEngine;

public class GridObject : MonoBehaviour
{
    [Header("Typ obiektu")]
    [SerializeField] private bool isPlayer = false;
    [SerializeField] private bool blocksMovement = false;

    [Header("Pozycjonowanie i ruch")]
    [SerializeField] private Grid targetGrid;
    [SerializeField] private bool useGridStartPosition = true;
    [SerializeField] private bool snapOnStart = true;
    [SerializeField] private float heightOffset = 0.5f; // np. połowa wysokości kostki/postaci
    [SerializeField] private float moveDuration = 0.15f; // 0 = natychmiastowy skok

    private Coroutine _moveRoutine;

    public bool IsPlayer => isPlayer;
    public bool BlocksMovement => blocksMovement;
    public Grid Grid => targetGrid;
    public GridCell CurrentCell { get; private set; }

    private void Start()
    {
        if (targetGrid == null)
        {
            targetGrid = FindAnyObjectByType<Grid>();
        }

        if (targetGrid == null)
            return;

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
        targetGrid = grid;
    }

    /// <summary>
    /// Przesuwa obiekt o (dx, dy) komórek po siatce.
    /// </summary>
    public bool TryMoveBy(int dx, int dy)
    {
        if (targetGrid == null || CurrentCell == null)
            return false;

        int targetX = CurrentCell.X + dx;
        int targetY = CurrentCell.Y + dy;

        if (!targetGrid.IsValidCoord(targetX, targetY))
            return false;

        GridCell targetCell = targetGrid.GetCell(targetX, targetY);
        if (targetCell.BlocksMovement)
            return false;

        Vector3 destination = targetGrid.GetCellWorldCenter(targetX, targetY, heightOffset);

        // Aktualizujemy rezerwację pola od razu, żeby inne obiekty widziały zajętość
        targetGrid.PlaceOccupantAt(this, targetX, targetY, snapToCellCenter: false, yOffset: heightOffset);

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