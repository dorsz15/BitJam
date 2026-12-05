using UnityEngine;

public class Wall_horisontal : Wall
{
    public void ApplyHorizontalOffsets()
    {
        SetOccupiedOffsets(new[]
        {
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0)
        });
    }

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        ApplyHorizontalOffsets();
    }

    private void OnValidate()
    {
        ApplyHorizontalOffsets();
    }
#endif
}