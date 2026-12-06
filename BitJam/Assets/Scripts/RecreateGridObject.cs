using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class RecreateGridObject : GridObject
{
    [Header("Odtwarzanie siatki")]
    [SerializeField] private RecreateGridObjects recreateGridController;
    [SerializeField] private bool onlyWhenPlayerEnters = true;
    [SerializeField] private bool triggerOnlyOnce = false;

    private bool _hasTriggered;

    protected override void OnCellChanged()
    {
        base.OnCellChanged();

        if (triggerOnlyOnce && _hasTriggered)
            return;

        if (CurrentGrid == null || CurrentCell == null)
            return;

        if (!onlyWhenPlayerEnters)
        {
            TriggerRecreate();
            return;
        }

        IReadOnlyList<GridObject> occupants = CurrentGrid.GetOccupantsAt(CurrentCell.X, CurrentCell.Y);
        if (occupants == null)
            return;

        for (int i = 0; i < occupants.Count; i++)
        {
            GridObject occupant = occupants[i];
            if (occupant != null && occupant != this && occupant.IsPlayer)
            {
                TriggerRecreate();
                break;
            }
        }
    }

    public void TriggerRecreate()
    {
        if (triggerOnlyOnce && _hasTriggered)
            return;

        if (recreateGridController == null)
            recreateGridController = FindAnyObjectByType<RecreateGridObjects>();

        if (recreateGridController == null)
        {
            Debug.LogWarning("[RecreateGridObject] Brak referencji do RecreateGridObjects.", this);
            return;
        }

        _hasTriggered = true;
        recreateGridController.Recreate();
    }
}