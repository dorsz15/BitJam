using System.Collections.Generic;
using UnityEngine;

public class GridCell
{
    public int X { get; }
    public int Y { get; }
    public Vector3 WorldCenter { get; }

    private readonly List<GridObject> _occupants = new List<GridObject>();
    public IReadOnlyList<GridObject> Occupants => _occupants;

    public bool HasAnyOccupant => _occupants.Count > 0;

    public bool HasPlayer
    {
        get
        {
            for (int i = 0; i < _occupants.Count; i++)
            {
                if (_occupants[i] != null && _occupants[i].IsPlayer)
                    return true;
            }
            return false;
        }
    }

    public bool BlocksMovement
    {
        get
        {
            for (int i = 0; i < _occupants.Count; i++)
            {
                if (_occupants[i] != null && _occupants[i].BlocksMovement)
                    return true;
            }
            return false;
        }
    }

    public GridCell(int x, int y, Vector3 worldCenter)
    {
        X = x;
        Y = y;
        WorldCenter = worldCenter;
    }

    public void Add(GridObject occupant)
    {
        if (occupant != null && !_occupants.Contains(occupant))
        {
            _occupants.Add(occupant);
        }
    }

    public void Remove(GridObject occupant)
    {
        _occupants.Remove(occupant);
    }
}