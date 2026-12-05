using UnityEngine;

public class Wall : GridObject
{
    public override bool BlocksMovement => true;

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        SetBlocksMovementEditor(true);
    }
#endif
}