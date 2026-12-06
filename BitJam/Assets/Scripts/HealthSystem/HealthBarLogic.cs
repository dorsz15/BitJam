using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.HealthSystem
{
    public class HealthBarLogic // logika paska bez UI
    {
        private readonly List<HealthBlock> _blocks = new List<HealthBlock>(); // chroniona lista bloków

        public float MaxHealth { get; } // maksymalne HP
        public IReadOnlyList<HealthBlock> Blocks => _blocks; // bezpieczny podgląd bloków

        public event Action OnChanged; // zmiana stanu paska
        public event Action OnEmpty; // brak dostępnego HP

        public HealthBarLogic(float maxHealth) // ustawia startowe max HP
        {
            if (maxHealth <= 0f)
                throw new ArgumentOutOfRangeException(nameof(maxHealth));

            MaxHealth = maxHealth;
        }

        public float GetTotalDamage() // sumuje wszystkie ubytki z limitem do MaxHealth
        {
            float sum = 0f;
            foreach (HealthBlock block in _blocks)
                sum += block.Amount;

            return Mathf.Clamp(sum, 0f, MaxHealth);
        }
        public void ResetHealth() // czyści wszystkie bloki obrażeń i przywraca pełne HP
        {
            if (_blocks.Count == 0)
                return;

            _blocks.Clear();
            OnChanged?.Invoke();
        }
        public float GetCurrentHealth() // zwraca dostępne zdrowie
        {
            return Mathf.Max(0f, MaxHealth - GetTotalDamage());
        }

        public void AddDamage(DamageType type, float amount) // grupuje wszystkie ubytki tego samego typu w jeden blok
{
    if (amount <= 0f) return;

    float toAdd = Mathf.Min(amount, GetCurrentHealth()); // nie wychodzimy poza MaxHealth
    if (toAdd <= 0f) return;

    HealthBlock existing = null;
    foreach (HealthBlock block in _blocks) // szukamy czy dany typ już istnieje na pasku
    {
        if (block.Type == type)
        {
            existing = block;
            break;
        }
    }

    if (existing != null)
    {
        existing.Add(toAdd); // dopisujemy do istniejącego bloku tego typu zamiast tworzyć nowy
    }
    else
    {
        _blocks.Add(new HealthBlock(type, toAdd)); // pierwszy blok tego typu na pasku
    }

    OnChanged?.Invoke();

    if (GetCurrentHealth() <= 0f)
        OnEmpty?.Invoke();
}

        public void HealType(DamageType type, float amount, bool allowLostTime = false) // leczy konkretny typ
        {
            if (amount <= 0f || _blocks.Count == 0) return;

            float left = amount;

            for (int i = _blocks.Count - 1; i >= 0 && left > 0f; i--)
            {
                if (_blocks[i].Type != type) continue;

                float removed = Mathf.Min(_blocks[i].Amount, left);
                _blocks[i].Reduce(removed);
                left -= removed;

                if (_blocks[i].Amount <= 0f)
                    _blocks.RemoveAt(i);
            }

            OnChanged?.Invoke();
        }

        public void HealAny(float amount, bool allowLostTime = false) // ogólne leczenie od najnowszych bloków
        {
            if (amount <= 0f || _blocks.Count == 0) return;

            float left = amount;

            for (int i = _blocks.Count - 1; i >= 0 && left > 0f; i--)
            {


                float removed = Mathf.Min(_blocks[i].Amount, left);
                _blocks[i].Reduce(removed);
                left -= removed;

                if (_blocks[i].Amount <= 0f)
                    _blocks.RemoveAt(i);
            }

            OnChanged?.Invoke();
        }
    }
}