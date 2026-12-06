using System;
using System.Collections.Generic;
using Game.HealthSystem;
using JetBrains.Annotations;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerAnimationController : MonoBehaviour
{
    [Serializable]
    public struct StatusHitThreshold
    {
        public string label;
        public DamageType damageType;
        [Tooltip("Animacja Hit odpali się, gdy wartość tego statusu wzrośnie do lub powyżej tej wartości.")]
        public float riseAboveThreshold;
    }

    [Header("Referencje")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GridPlayerMover playerMover;
    [SerializeField] private GridCameraFollow gridCameraFollow;
    [SerializeField] private GameObject RestartButton;
    [SerializeField] private RecreateGridObjects ObjectRecreator;
    [Header("Nazwy parametrów w Animatorze")]
    [SerializeField] private string hitTriggerName = "Hit";
    [SerializeField] private string isDeadBoolName = "IsDead";

    [Header("Progi dla animacji Hit (rosnące statusy)")]
    [SerializeField] private bool checkTotalHpThreshold = false;
    [SerializeField] private float totalHpBelowThreshold = 25f;
    [SerializeField] private List<StatusHitThreshold> statusThresholds = new List<StatusHitThreshold>();

    private int _hitHash;
    private int _isDeadHash;
    private PlayerHealth _subscribedHealth;

    private bool _hasSnapshot;
    private float _prevTotalHp;
    private readonly Dictionary<DamageType, float> _prevStatusAmounts = new Dictionary<DamageType, float>();
    private bool _isDead;
    Transform characterVisual;
    public bool IsDead => _isDead;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerMover == null)
            playerMover = GetComponent<GridPlayerMover>();

        if (!string.IsNullOrWhiteSpace(hitTriggerName))
            _hitHash = Animator.StringToHash(hitTriggerName);

        if (!string.IsNullOrWhiteSpace(isDeadBoolName))
            _isDeadHash = Animator.StringToHash(isDeadBoolName);
    }

    private void OnEnable()
    {
        TryBindHealth();
    }

    private void OnDisable()
    {
        UnbindHealth();
    }

    private void Update()
    {
        if (_subscribedHealth == null)
            TryBindHealth();

        
    }

    private void TryBindHealth()
    {
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();

        if (playerHealth == null || _subscribedHealth == playerHealth)
            return;

        UnbindHealth();
        _subscribedHealth = playerHealth;
        _subscribedHealth.OnChanged += HandleHealthChanged;
        CaptureSnapshot(out _, out _);
    }

    private void UnbindHealth()
    {
        if (_subscribedHealth == null)
            return;

        _subscribedHealth.OnChanged -= HandleHealthChanged;
        _subscribedHealth = null;
    }

    private void HandleHealthChanged()
    {
        if (_subscribedHealth == null || _subscribedHealth.Logic == null)
            return;

        CaptureSnapshot(out float currentTotalHp, out Dictionary<DamageType, float> currentStatuses);

        float maxHealth = _subscribedHealth.Logic.MaxHealth;

        // 1. Śmierć, gdy pasek osiągnie MaxHealth
        if (!_isDead && maxHealth > 0f && currentTotalHp >= maxHealth - 0.001f)
        {
            TriggerDead();
            SaveSnapshot(currentTotalHp, currentStatuses);
            return;
        }

        if (_isDead)
        {
            SaveSnapshot(currentTotalHp, currentStatuses);
            return;
        }

        // 2. Animacja Hit tylko gdy dany status przekroczy próg w górę
        if (_hasSnapshot)
        {
            bool shouldHit = false;

            if (checkTotalHpThreshold && _prevTotalHp >= totalHpBelowThreshold && currentTotalHp < totalHpBelowThreshold)
            {
                shouldHit = true;
            }

            if (!shouldHit && statusThresholds != null)
            {
                for (int i = 0; i < statusThresholds.Count; i++)
                {
                    StatusHitThreshold rule = statusThresholds[i];
                    float prevVal = _prevStatusAmounts.TryGetValue(rule.damageType, out float p) ? p : 0f;
                    float currVal = currentStatuses.TryGetValue(rule.damageType, out float c) ? c : 0f;

                    if (prevVal < rule.riseAboveThreshold && currVal >= rule.riseAboveThreshold)
                    {
                        shouldHit = true;
                        break;
                    }
                }
            }

            if (shouldHit && animator != null && _hitHash != 0)
            {
                animator.SetTrigger(_hitHash);
            }
        }

        SaveSnapshot(currentTotalHp, currentStatuses);
    }

    private void TriggerDead()
    {
        _isDead = true;

        if (animator != null && _isDeadHash != 0)
        {
            animator.SetBool(_isDeadHash, true);
        }
        if (RestartButton != null)
    {
        RestartButton.SetActive(true); // pokazujemy przycisk na Canvasie po śmierci gracza
    }

        if (playerMover != null)
        {
            playerMover.enabled = false;
        }
        if (gridCameraFollow != null)
        {
            Transform focusTarget = characterVisual != null ? characterVisual : transform;
            gridCameraFollow.StartDeathZoom(focusTarget);
        }


    }
    public void TriggerRevive()
    {
        _isDead = false;

        if (animator != null && _isDeadHash != 0)
        {
            animator.SetBool(_isDeadHash, false);
        }

        if (playerMover != null)
        {
            playerMover.enabled = true;
        }
        ObjectRecreator.PlacePlayerOnGridStart();
        RestartButton.SetActive(false); // ukrywamy przycisk na Canvasie po odrodzeniu gracza
        gridCameraFollow.ResetDeathZoom();
        playerHealth.ResetHealth(); // przywracamy pełne zdrowie gracza
    }

    private void CaptureSnapshot(out float totalHp, out Dictionary<DamageType, float> statuses)
    {
        statuses = new Dictionary<DamageType, float>();
        totalHp = 0f;

        if (_subscribedHealth == null || _subscribedHealth.Logic == null)
            return;

        foreach (var block in _subscribedHealth.Logic.Blocks)
        {
            if (statuses.TryGetValue(block.Type, out float existing))
                statuses[block.Type] = existing + block.Amount;
            else
                statuses[block.Type] = block.Amount;

            totalHp += block.Amount;
        }
    }

    private void SaveSnapshot(float totalHp, Dictionary<DamageType, float> statuses)
    {
        _prevTotalHp = totalHp;
        _prevStatusAmounts.Clear();
        foreach (var pair in statuses)
        {
            _prevStatusAmounts[pair.Key] = pair.Value;
        }
        _hasSnapshot = true;
    }
}