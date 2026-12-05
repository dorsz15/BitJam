using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.HealthSystem
{
    // TESTOWA KLASA UI do podglądu logiki paska zdrowia w edytorze
    // nie jest częścią finalnej gry, ale może być przydatna do testów
    public class PlayerHealthBarUI : MonoBehaviour // podpięcie logiki pod pasek w UI
    {
        [SerializeField] private float maxHealth = 100f; // max HP
        [SerializeField] private RectTransform barContainer; // kontener UI paska (tło)
        [SerializeField] private Image blockPrefab; // prefab pojedynczego bloku ubytku
        [SerializeField] private Color healthyBarColor = new Color(0.2f, 0.75f, 0.35f); // stały kolor paska zdrowia

        private HealthBarLogic _health; // instancja logiki
        private readonly List<Image> _uiBlocks = new List<Image>(); // pula kafelków w UI

        private void Awake() // inicjalizacja paska i zdarzeń
        {
            ApplyHealthyColor();

            _health = new HealthBarLogic(maxHealth);
            _health.OnChanged += RefreshUI;
            _health.OnEmpty += HandleEmpty;
            RefreshUI();
        }

        private void OnValidate() // podgląd koloru paska w edytorze
        {
            ApplyHealthyColor();
        }

        private void OnDestroy() // odpięcie zdarzeń
        {
            if (_health == null) return;
            _health.OnChanged -= RefreshUI;
            _health.OnEmpty -= HandleEmpty;
        }

        private void Update() // testy na klawiaturze (nowy Input System)
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame) _health.AddDamage(DamageType.Physical, 15f);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) _health.AddDamage(DamageType.Fatigue, 10f);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) _health.AddDamage(DamageType.Poison, 12f);
            if (Keyboard.current.digit4Key.wasPressedThisFrame) _health.AddDamage(DamageType.LostTime, 10f);
            if (Keyboard.current.rKey.wasPressedThisFrame) _health.HealAny(20f);
            if (Keyboard.current.tKey.wasPressedThisFrame) _health.HealType(DamageType.Poison, 25f);
        }

        private void ApplyHealthyColor() // ustawia kolor tła paska
        {
            if (barContainer == null) return;
            Image bg = barContainer.GetComponent<Image>();
            if (bg != null)
                bg.color = healthyBarColor;
        }

        private void HandleEmpty() // reakcja na brak dostępnego HP
        {
            Debug.Log("Pasek pełny — koniec życia.");
        }

        private Color GetColor(DamageType type) // kolor dla typu ubytku
        {
            switch (type)
            {
                case DamageType.Physical: return Color.red;
                case DamageType.Fatigue:  return Color.yellow;
                case DamageType.Poison:   return new Color(0.1f, 0.45f, 0.15f);
                case DamageType.LostTime: return new Color(0.6f, 0.2f, 0.9f);
                default:                  return Color.white;
            }
        }

        private void RefreshUI() // odświeża szerokości i kolory bloków
        {
            if (barContainer == null || blockPrefab == null) return;

            float fullWidth = barContainer.rect.width;

            while (_uiBlocks.Count < _health.Blocks.Count)
                _uiBlocks.Add(Instantiate(blockPrefab, barContainer));

            for (int i = 0; i < _uiBlocks.Count; i++)
            {
                if (i >= _health.Blocks.Count)
                {
                    _uiBlocks[i].gameObject.SetActive(false);
                    continue;
                }

                HealthBlock block = _health.Blocks[i];
                Image img = _uiBlocks[i];
                img.gameObject.SetActive(true);
                img.color = GetColor(block.Type);

                float width = (block.Amount / _health.MaxHealth) * fullWidth;
                float height = barContainer.rect.height;

                img.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                img.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

            }
        }
    }
}