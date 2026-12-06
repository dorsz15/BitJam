using System;
using UnityEngine;

namespace Game.HealthSystem
{
    [DisallowMultipleComponent]
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Ustawienia zdrowia")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        private HealthBarLogic _logic;

        public HealthBarLogic Logic
        {
            get
            {
                if (_logic == null)
                    InitializeLogic();

                return _logic;
            }
        }

        public float MaxHealth => Logic != null ? Logic.MaxHealth : maxHealth;
        public float CurrentHealth => Logic != null ? Logic.GetCurrentHealth() : maxHealth;
        public float TotalDamage => Logic != null ? Logic.GetTotalDamage() : 0f;

        public event Action OnChanged;
        public event Action OnEmpty;

        private void Awake()
        {
            InitializeLogic();
        }

        private void OnDestroy()
        {
            if (_logic == null)
                return;

            _logic.OnChanged -= HandleChanged;
            _logic.OnEmpty -= HandleEmpty;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
        }
#endif

        public void InitializeLogic()
        {
            if (_logic != null)
                return;

            _logic = new HealthBarLogic(maxHealth);
            _logic.OnChanged += HandleChanged;
            _logic.OnEmpty += HandleEmpty;
        }

        public void AddDamage(DamageType type, float amount)
        {
            Logic?.AddDamage(type, amount);
        }

        public void HealType(DamageType type, float amount, bool allowLostTime = false)
        {
            Logic?.HealType(type, amount, allowLostTime);
        }

        public void HealAny(float amount, bool allowLostTime = false)
        {
            Logic?.HealAny(amount, allowLostTime);
        }

        private void HandleChanged()
        {
            OnChanged?.Invoke();
        }
        public float GetDamageAmount(DamageType type)
        {
            if (Logic == null)
                return 0f;

            for (int i = 0; i < Logic.Blocks.Count; i++)
            {
                if (Logic.Blocks[i].Type == type)
                    return Logic.Blocks[i].Amount;
            }

            return 0f;
        }
        private void HandleEmpty()
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayDead();

            OnEmpty?.Invoke();
        }
        public void ResetHealth()
        {
            Logic?.ResetHealth();
        }
    }
}