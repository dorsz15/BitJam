using System.Collections.Generic;
using Game.HealthSystem;
using UnityEngine;

public class DamageGridObject : GridObject
{
    [Header("Efekt DamageType")]
    [SerializeField] private DamageType damageType = DamageType.Strach;
    [SerializeField, Min(0f)] private float damageAmount = 15f;
    [SerializeField, Min(0f)] private float cooldownSeconds = 0.0f;
    [SerializeField] private bool healInsteadOfDamage = false;

    private readonly List<Vector2Int> _footprintCache = new List<Vector2Int>();
    private float _lastTriggerTime = -999f;
    private GridCell _lastTriggeredCell;

    public DamageType DamageType => damageType;
    public float DamageAmount => damageAmount;

    protected void SetDamageTypeEditor(DamageType type, float amount)
    {
        damageType = type;
        damageAmount = Mathf.Max(0f, amount);
    }

    protected override void OnCellChanged()
    {
        base.OnCellChanged();
        TryApplyEffectToOccupantsOnFootprint();
    }

    private void Update()
    {
        if (cooldownSeconds <= 0f) return;
        if (Time.time - _lastTriggerTime >= cooldownSeconds)
        {
            TryApplyEffectToOccupantsOnFootprint();
        }
    }

    public void TryApplyEffectToOccupantsOnFootprint()
    {
        Grid grid = CurrentGrid != null ? CurrentGrid : TargetGrid;
        if (grid == null || CurrentCell == null) return;

        if (Time.time - _lastTriggerTime < cooldownSeconds)
            return;

        GetOccupiedCoords(CurrentCell.X, CurrentCell.Y, _footprintCache);

        for (int i = 0; i < _footprintCache.Count; i++)
        {
            int cx = _footprintCache[i].x;
            int cy = _footprintCache[i].y;
            IReadOnlyList<GridObject> occupants = grid.GetOccupantsAt(cx, cy);
            if (occupants == null) continue;

            for (int j = 0; j < occupants.Count; j++)
            {
                GridObject occupant = occupants[j];
                if (occupant == null || occupant == this || !occupant.IsPlayer)
                    continue;

                PlayerHealth health = occupant.GetComponent<PlayerHealth>();
                if (health == null)
                    health = occupant.GetComponentInChildren<PlayerHealth>();
                if (health == null)
                    health = FindAnyObjectByType<PlayerHealth>();

                if (health == null) continue;

                if (healInsteadOfDamage)
                    health.HealType(damageType, damageAmount);
                else
                {
                    health.AddDamage(damageType, damageAmount);

                    PlayTileSound();
                }

                _lastTriggerTime = Time.time;
                _lastTriggeredCell = CurrentCell;
                return;
            }
        }
    }

    private void PlayTileSound()
    {
        if (SoundManager.Instance == null)
            return;

        if (damageType == DamageType.Zmêczenie)
            SoundManager.Instance.PlayNormalTile();
        else
            SoundManager.Instance.PlayBadTile();
    }
}