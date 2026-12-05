using System;

namespace Game.HealthSystem
{
    [Serializable]
    public class HealthBlock // pojedynczy kawałek ubytku na pasku
    {
        public DamageType Type { get; } // typ ubytku
        public float Amount { get; private set; } // wielkość bloku

        public HealthBlock(DamageType type, float amount) // tworzy blok z wartością >= 0
        {
            Type = type;
            Amount = Math.Max(0f, amount);
        }

        public void Add(float amount) // zwiększa blok o zadaną wartość
        {
            if (amount <= 0f) return;
            Amount += amount;
        }

        public void Reduce(float amount) // zmniejsza blok o zadaną wartość
        {
            if (amount <= 0f) return;
            Amount = Math.Max(0f, Amount - amount);
        }
    }
}