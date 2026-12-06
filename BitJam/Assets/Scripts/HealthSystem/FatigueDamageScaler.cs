using Game.HealthSystem;
using UnityEngine;

[DisallowMultipleComponent]
public class FatigueDamageScaler : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private DamageType fatigueType = DamageType.Zmęczenie;   // Podmień na swój enum
    [SerializeField] private DamageType bonusDamageType = DamageType.Obrażenia; // Podmień na swój typ obrażeń

    [Header("Progi zmęczenia i bonusowe obrażenia")]
    [SerializeField] private float tier1Threshold = 10f;
    [SerializeField] private float tier1BonusDamage = 1f;

    [SerializeField] private float tier2Threshold = 20f;
    [SerializeField] private float tier2BonusDamage = 2f;

    [SerializeField] private float tier3Threshold = 30f;
    [SerializeField] private float tier3BonusDamage = 3f;

    private PlayerHealth _subscribedHealth;
    private float _prevFatigue;
    private bool _hasSnapshot;
    private bool _isApplyingBonusDamage;

    private void OnEnable()
    {
        TryBind();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void TryBind()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();

        if (playerHealth == null || _subscribedHealth == playerHealth)
            return;

        Unbind();
        _subscribedHealth = playerHealth;
        _subscribedHealth.OnChanged += HandleHealthChanged;
        _prevFatigue = GetCurrentFatigue();
        _hasSnapshot = true;
    }

    private void Unbind()
    {
        if (_subscribedHealth == null)
            return;

        _subscribedHealth.OnChanged -= HandleHealthChanged;
        _subscribedHealth = null;
    }

    private void HandleHealthChanged()
    {
        Debug.Log($"obserwowane={GetCurrentFatigue()} prev={_prevFatigue}");
        if (_isApplyingBonusDamage || _subscribedHealth == null || _subscribedHealth.Logic == null)
            return;

        float currentFatigue = GetCurrentFatigue();

        if (!_hasSnapshot)
        {
            _prevFatigue = currentFatigue;
            _hasSnapshot = true;
            return;
        }

        // Reagujemy tylko gdy zmęczenie wzrosło
        bool fatigueIncreased = currentFatigue > _prevFatigue + 0.0001f;
        _prevFatigue = currentFatigue;

        if (!fatigueIncreased)
            return;

        float bonusDamage = GetBonusDamageForFatigue(currentFatigue);
        if (bonusDamage <= 0.0001f)
            return;

        ApplyBonusDamage(bonusDamage);
    }

    private float GetBonusDamageForFatigue(float fatigue)
    {
        if (fatigue > tier3Threshold)
            return tier3BonusDamage; // > 30 -> +3 dmg

        if (fatigue >= tier2Threshold)
            return tier2BonusDamage; // 20..30 -> +2 dmg

        if (fatigue >= tier1Threshold)
            return tier1BonusDamage; // 10..20 -> +1 dmg

        return 0f; // < 10 -> +0 dmg
    }

    private float GetCurrentFatigue()
    {
        if (_subscribedHealth == null || _subscribedHealth.Logic == null)
            return 0f;

        float sum = 0f;
        foreach (var block in _subscribedHealth.Logic.Blocks)
        {
            if (block.Type == fatigueType)
                sum += block.Amount;
        }
        return sum;
    }

    private void ApplyBonusDamage(float amount)
    {
        if (amount <= 0.0001f || _subscribedHealth == null || _subscribedHealth.Logic == null)
            return;

        _isApplyingBonusDamage = true;
        try
        {
            _subscribedHealth.Logic.AddDamage(bonusDamageType, amount);
        }
        finally
        {
            _isApplyingBonusDamage = false;
            _prevFatigue = GetCurrentFatigue();
        }
    }
}