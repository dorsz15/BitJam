using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Player))]
public class GridPlayerMover : MonoBehaviour
{
    [Header("Animacje")]
    [SerializeField] private Animator animator;
    [SerializeField] private string isMovingBoolName = "IsMoving";
    [SerializeField] private string moveXFloatName = "MoveX";
    [SerializeField] private string moveYFloatName = "MoveY";
    [SerializeField] private string moveTriggerName = ""; // opcjonalnie

    [Header("Obrót postaci (dla modeli 3D)")]
    [SerializeField] private bool rotateTowardsMoveDirection = false;
    [SerializeField, Min(1f)] private float turnSpeed = 15f;

    [SerializeField] private AudioClip moveSound; // dźwięk ruchu postaci

    private Player _player;
    private int _isMovingHash;
    private int _moveXHash;
    private int _moveYHash;
    private int _moveTriggerHash;
    private Quaternion _targetRotation;

    private void Awake()
    {
        _player = GetComponent<Player>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (!string.IsNullOrWhiteSpace(isMovingBoolName))
            _isMovingHash = Animator.StringToHash(isMovingBoolName);

        if (!string.IsNullOrWhiteSpace(moveXFloatName))
            _moveXHash = Animator.StringToHash(moveXFloatName);

        if (!string.IsNullOrWhiteSpace(moveYFloatName))
            _moveYHash = Animator.StringToHash(moveYFloatName);

        if (!string.IsNullOrWhiteSpace(moveTriggerName))
            _moveTriggerHash = Animator.StringToHash(moveTriggerName);

        _targetRotation = transform.rotation;
    }

    private void OnEnable()
    {
        if (_player != null)
        {
            _player.OnMoveStarted += HandleMoveStarted;
            _player.OnMoveFinished += HandleMoveFinished;
        }
    }

    private void OnDisable()
    {
        if (_player != null)
        {
            _player.OnMoveStarted -= HandleMoveStarted;
            _player.OnMoveFinished -= HandleMoveFinished;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || _player == null)
            return;

        int dx = 0;
        int dz = 0;

        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            {dz = 1;
            SoundManager.Instance?.PlaySFX(moveSound);}
        else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {dz = -1;
            SoundManager.Instance?.PlaySFX(moveSound);}
        else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
           { dx = 1;
            SoundManager.Instance?.PlaySFX(moveSound);}
        else if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
           { dx = -1;
            SoundManager.Instance?.PlaySFX(moveSound);
        }

        if (dx != 0 || dz != 0)
        {
            _player.TryMoveBy(dx, dz);
        }

        if (rotateTowardsMoveDirection)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    private void HandleMoveStarted(int dx, int dz)
    {
        if (animator != null)
        {
            if (_moveXHash != 0)
                animator.SetFloat(_moveXHash, dx);

            if (_moveYHash != 0)
                animator.SetFloat(_moveYHash, dz);

            if (_isMovingHash != 0)
                animator.SetBool(_isMovingHash, true);

            if (_moveTriggerHash != 0)
                animator.SetTrigger(_moveTriggerHash);
        }

        if (rotateTowardsMoveDirection)
        {
            Vector3 dir = new Vector3(dx, 0f, dz);
            if (dir.sqrMagnitude > 0.001f)
            {
                _targetRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }
    }

    private void HandleMoveFinished()
    {
        if (_player != null && !_player.IsMoving && animator != null && _isMovingHash != 0)
        {
            animator.SetBool(_isMovingHash, false);
        }
    }
}