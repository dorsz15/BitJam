using Game.HealthSystem;
using UnityEngine;

public class InjuryGridObject : DamageGridObject
{
#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        SetDamageTypeEditor(DamageType.Obrażenia, 12f);
    }
#endif
}