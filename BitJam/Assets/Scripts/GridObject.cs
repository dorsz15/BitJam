using Game.HealthSystem;
using System;
using System.Collections;
using System.Collections.Generic;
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

    [Header("Zajmowane pola (względem głównej komórki)")]
    [SerializeField] private List<Vector2Int> occupiedOffsets = new List<Vector2Int>();

    [Header("Debug / Konsola")]
    [SerializeField] private bool logHealthOnMove = false;
    [SerializeField] private PlayerHealth playerHealth;

    private Coroutine _moveRoutine;

    public virtual bool IsPlayer => false;
    public virtual bool BlocksMovement => blocksMovement;
    public bool IsMoving => _moveRoutine != null;
    public event Action<int, int> OnMoveStarted;
    public event Action OnMoveFinished;
    public Grid TargetGrid => targetGrid;
    public float HeightOffset => heightOffset;
    public IReadOnlyList<Vector2Int> OccupiedOffsets => occupiedOffsets;

    public GridCell CurrentCell { get; private set; }
    public Grid CurrentGrid { get; private set; }

    protected virtual void Awake()
    {
        if (playerHealth == null && IsPlayer)
        {
            playerHealth = GetComponent<PlayerHealth>();
            if (playerHealth == null)
                playerHealth = FindAnyObjectByType<PlayerHealth>();
        }
    }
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

    public void GetOccupiedCoords(int anchorX, int anchorY, List<Vector2Int> results)
    {
        if (results == null)
            return;

        results.Clear();
        Vector2Int anchor = new Vector2Int(anchorX, anchorY);
        results.Add(anchor);

        if (occupiedOffsets == null)
            return;

        for (int i = 0; i < occupiedOffsets.Count; i++)
        {
            Vector2Int coord = new Vector2Int(anchorX + occupiedOffsets[i].x, anchorY + occupiedOffsets[i].y);
            if (!results.Contains(coord))
            {
                results.Add(coord);
            }
        }
    }

    public bool TryMoveBy(int dx, int dy)
    {
        Grid activeGrid = CurrentGrid != null ? CurrentGrid : targetGrid;
        if (IsMoving) return false;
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

        if (!activeGrid.CanOccupyAt(this, targetX, targetY, checkBlocking: true))
            return false;

        Vector3 destination = activeGrid.GetCellWorldCenter(targetX, targetY, heightOffset);

        activeGrid.PlaceOccupantAt(this, targetX, targetY, snapToCellCenter: false, yOffset: heightOffset);
        NotifyDamageObjectsAtCurrentPosition(activeGrid, targetX, targetY);
        NotifyRecreateGridObjectsAtCurrentPosition(activeGrid, targetX, targetY);
        OnMoveStarted?.Invoke(dx, dy);
        StartMoveTo(destination);
        LogCurrentHealthOnMove();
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

        if (!nextGrid.CanOccupyAt(this, nextX, nextY, checkBlocking: true))
            return false;

        Vector3 destination = nextGrid.GetCellWorldCenter(nextX, nextY, heightOffset);

        if (!nextGrid.PlaceOccupantAt(this, nextX, nextY, snapToCellCenter: false, yOffset: heightOffset))
            return false;

        StartMoveTo(destination);
        NotifyDamageObjectsAtCurrentPosition(nextGrid, nextX, nextY);
        NotifyRecreateGridObjectsAtCurrentPosition(nextGrid, nextX, nextY);
        LogCurrentHealthOnMove();
        return true;
    }

    private void StartMoveTo(Vector3 destination)
    {
        if (_moveRoutine != null)
            StopCoroutine(_moveRoutine);

        if (moveDuration <= 0f)
        {
            transform.position = destination;
            _moveRoutine = null;
            OnMoveFinished?.Invoke();
        }
        else
        {
            _moveRoutine = StartCoroutine(SmoothMoveTo(destination, moveDuration));
        }
    }
    public void StopMove()
    {
        if (_moveRoutine != null)
        {
            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
        }
    }

    private void NotifyRecreateGridObjectsAtCurrentPosition(Grid grid, int anchorX, int anchorY)
    {
        if (grid == null || !IsPlayer)
            return;

        List<Vector2Int> coords = new List<Vector2Int>();
        GetOccupiedCoords(anchorX, anchorY, coords);

        for (int i = 0; i < coords.Count; i++)
        {
            IReadOnlyList<GridObject> occupants = grid.GetOccupantsAt(coords[i].x, coords[i].y);
            if (occupants == null)
                continue;

            for (int j = 0; j < occupants.Count; j++)
            {
                if (occupants[j] is RecreateGridObject recreateObj)
                {
                    StartCoroutine(WaitForMoveThenTriggerRecreate(recreateObj));
                }
            }
        }
    }

    private IEnumerator WaitForMoveThenTriggerRecreate(RecreateGridObject recreateObj)
    {
        while (IsMoving)
        {
            yield return null;
        }

        // Upewniamy się, że gracz jest na środku docelowej komórki przed resetem
        if (CurrentGrid != null && CurrentCell != null)
        {
            transform.position = CurrentGrid.GetCellWorldCenter(CurrentCell.X, CurrentCell.Y, heightOffset);
        }

        if (recreateObj != null)
        {
            recreateObj.TriggerRecreate();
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
        OnMoveFinished?.Invoke();
    }
    public void SetOccupiedOffsets(IEnumerable<Vector2Int> offsets)
    {
        occupiedOffsets.Clear();
        if (offsets == null)
            return;

        foreach (Vector2Int offset in offsets)
        {
            if (offset != Vector2Int.zero && !occupiedOffsets.Contains(offset))
            {
                occupiedOffsets.Add(offset);
            }
        }
    }
    private void NotifyDamageObjectsAtCurrentPosition(Grid grid, int anchorX, int anchorY)
    {
        if (grid == null || !IsPlayer)
            return;

        List<Vector2Int> coords = new List<Vector2Int>();
        GetOccupiedCoords(anchorX, anchorY, coords);

        for (int i = 0; i < coords.Count; i++)
        {
            IReadOnlyList<GridObject> occupants = grid.GetOccupantsAt(coords[i].x, coords[i].y);
            if (occupants == null)
                continue;

            for (int j = 0; j < occupants.Count; j++)
            {
                if (occupants[j] is DamageGridObject damageObj)
                {
                    damageObj.TryApplyEffectToOccupantsOnFootprint();
                }
            }
        }
    }

    private void LogCurrentHealthOnMove()
    {
        if (!logHealthOnMove || !IsPlayer)
            return;

        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
            if (playerHealth == null)
                playerHealth = FindAnyObjectByType<PlayerHealth>();
        }

        if (playerHealth != null)
        {
            Debug.Log($"[GridObject] Ruch wykonany | Aktualne zdrowie: {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}", this);
        }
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