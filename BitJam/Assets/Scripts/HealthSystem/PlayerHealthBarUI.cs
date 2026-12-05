using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.HealthSystem
{
    public class PlayerHealthBarUI : MonoBehaviour
    {
        [Header("Źródło zdrowia")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private float fallbackMaxHealth = 100f;

        [Header("Elementy UI paska")]
        [SerializeField] private RectTransform barContainer;
        [SerializeField] private Image blockPrefab;
        [SerializeField] private Color healthyBarColor = new Color(0.2f, 0.75f, 0.35f);

        [Header("Kolory typów ubytku")]
        [SerializeField] private Color fearColor = Color.red;
        [SerializeField] private Color fatigueColor = Color.yellow;
        [SerializeField] private Color injuryColor = new Color(0.1f, 0.45f, 0.15f);

        private HealthBarLogic _health;
        private bool _ownsHealthLogic;
        private readonly List<Image> _uiBlocks = new List<Image>();

        private void Awake()
        {
            ApplyHealthyColor();
            BindHealthSource();
            RefreshUI();
        }

        private void OnValidate()
        {
            ApplyHealthyColor();
        }

        private void OnDestroy()
        {
            UnbindHealthSource();
        }

        private void Update()
        {
            if (Keyboard.current == null || _health == null) return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame) _health.AddDamage(DamageType.Strach, 15f);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) _health.AddDamage(DamageType.Zmęczenie, 10f);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) _health.AddDamage(DamageType.Obrażenia, 12f);
            if (Keyboard.current.rKey.wasPressedThisFrame) _health.HealAny(20f);
        }

        private void BindHealthSource()
        {
            UnbindHealthSource();

            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealth>();
            }

            if (playerHealth != null)
            {
                if (playerHealth.Logic == null)
                {
                    playerHealth.InitializeLogic();
                }

                _health = playerHealth.Logic;
                _ownsHealthLogic = false;
            }
            else
            {
                _health = new HealthBarLogic(fallbackMaxHealth);
                _ownsHealthLogic = true;
            }

            if (_health != null)
            {
                _health.OnChanged += RefreshUI;
                _health.OnEmpty += HandleEmpty;
            }
        }

        private void UnbindHealthSource()
        {
            if (_health != null)
            {
                _health.OnChanged -= RefreshUI;
                _health.OnEmpty -= HandleEmpty;
            }

            if (_ownsHealthLogic)
            {
                _health = null;
            }
        }

        private void ApplyHealthyColor()
        {
            if (barContainer == null) return;
            Image bg = barContainer.GetComponent<Image>();
            if (bg != null)
                bg.color = healthyBarColor;
        }

        private void HandleEmpty()
        {
            Debug.Log("Pasek pełny — koniec życia.");
        }

        private Color GetColor(DamageType type)
        {
            switch (type)
            {
                case DamageType.Strach: return fearColor;
                case DamageType.Zmęczenie: return fatigueColor;
                case DamageType.Obrażenia: return injuryColor;
                default: return Color.white;
            }
        }

        private void RefreshUI()
        {
            if (barContainer == null || blockPrefab == null || _health == null) return;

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