using UnityEngine;

public class Wall_vertical : Wall
{
    public void ApplyVerticalOffsets()
    {
        SetOccupiedOffsets(new[]
        {
            new Vector2Int(0, -1),
            new Vector2Int(0, 1)
        });
    }

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        ApplyVerticalOffsets();
    }

    private void OnValidate()
    {
        ApplyVerticalOffsets();
    }
#endif
}