using UnityEngine;

[DisallowMultipleComponent]
public class StartObject : GridObject
{
    [Header("Ustawienia pola startowego")]
    [SerializeField] private bool logOnPlayerEnter = false;

    protected override void OnCellChanged()
    {
        base.OnCellChanged();

        if (!logOnPlayerEnter || CurrentGrid == null || CurrentCell == null)
            return;

        var occupants = CurrentGrid.GetOccupantsAt(CurrentCell.X, CurrentCell.Y);
        if (occupants == null)
            return;

        for (int i = 0; i < occupants.Count; i++)
        {
            GridObject occupant = occupants[i];
            if (occupant != null && occupant != this && occupant.IsPlayer)
            {
                Debug.Log($"[StartObject] Gracz na polu startowym ({CurrentCell.X}, {CurrentCell.Y}).", this);
                break;
            }
        }
    }
}