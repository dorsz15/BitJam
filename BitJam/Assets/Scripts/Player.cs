using System.Collections;
using UnityEngine;

public class Player : GridObject
{
    public override bool IsPlayer => true;

    protected override IEnumerator Start()
    {
        yield return base.Start();
    }

    protected override void OnCellChanged()
    {
        base.OnCellChanged();
    }
}