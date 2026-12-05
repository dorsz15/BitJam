using Game.HealthSystem;
using UnityEngine;
public class FatigueGridObject : DamageGridObject
{
#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        SetDamageTypeEditor(DamageType.Zmęczenie, 10f);
    }
#endif
}