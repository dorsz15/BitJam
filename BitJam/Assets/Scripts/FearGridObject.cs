using Game.HealthSystem;
using UnityEngine;

public class FearGridObject : DamageGridObject
{
#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        SetDamageTypeEditor(DamageType.Strach, 15f);
    }
#endif
}