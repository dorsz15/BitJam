using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class GridCameraFollow : MonoBehaviour
{
    [Header("Cel śledzenia")]
    [SerializeField] private Transform target;
    [SerializeField] private bool autoFindPlayer = true;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Kąt i odległość (60 stopni)")]
    [SerializeField, Range(10f, 89f)] private float pitchAngle = 60f;
    [SerializeField] private float yawAngle = 0f;
    [SerializeField, Min(1f)] private float distance = 12f;

    [Header("Płynność i opcjonalny zoom")]
    [SerializeField, Min(0f)] private float smoothTime = 0.12f;
    [SerializeField] private bool allowScrollZoom = true;
    [SerializeField] private float minDistance = 5f;
    [SerializeField] private float maxDistance = 25f;
    [SerializeField] private float zoomSensitivity = 2f;

    [Header("Zbliżenie przy śmierci")]
    [SerializeField] private bool enableDeathZoom = true;
    [SerializeField, Min(0.5f)] private float deathDistance = 3.5f;
    [SerializeField, Range(5f, 89f)] private float deathPitchAngle = 35f;
    [SerializeField, Min(0.01f)] private float deathSmoothTime = 0.25f;

    public bool FollowEnabled { get; set; } = true;

    private Vector3 _currentVelocity;
    private bool _isDeadZoom;
    private Transform _deathTarget;

    private void Awake()
    {
        if (target == null && autoFindPlayer)
        {
            Player player = FindAnyObjectByType<Player>();
            if (player != null)
            {
                target = player.transform;
            }
        }
    }

    private void OnEnable()
    {
        ApplyRotationImmediate(pitchAngle);
        if (target != null)
        {
            transform.position = CalculateDesiredPosition(target, distance, pitchAngle);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        pitchAngle = Mathf.Clamp(pitchAngle, 10f, 89f);
        distance = Mathf.Max(1f, distance);
        minDistance = Mathf.Max(0.5f, minDistance);
        maxDistance = Mathf.Max(minDistance, maxDistance);
        smoothTime = Mathf.Max(0f, smoothTime);
        deathDistance = Mathf.Max(0.5f, deathDistance);
        deathPitchAngle = Mathf.Clamp(deathPitchAngle, 5f, 89f);
        deathSmoothTime = Mathf.Max(0.01f, deathSmoothTime);

        if (!Application.isPlaying)
        {
            ApplyRotationImmediate(pitchAngle);
            if (target != null)
            {
                transform.position = CalculateDesiredPosition(target, distance, pitchAngle);
            }
        }
    }
#endif

    private void Update()
    {
        if (!FollowEnabled || _isDeadZoom || !allowScrollZoom)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        float scrollY = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scrollY) > 0.01f)
        {
            float direction = Mathf.Sign(scrollY);
            distance = Mathf.Clamp(distance - direction * zoomSensitivity, minDistance, maxDistance);
        }
    }

    private void LateUpdate()
    {
        if (!FollowEnabled)
            return;

        Transform activeTarget = _isDeadZoom && _deathTarget != null ? _deathTarget : target;

        if (activeTarget == null)
        {
            if (!autoFindPlayer)
                return;

            Player player = FindAnyObjectByType<Player>();
            if (player == null)
                return;

            target = player.transform;
            activeTarget = target;
        }

        float activePitch = _isDeadZoom ? deathPitchAngle : pitchAngle;
        float activeDistance = _isDeadZoom ? deathDistance : distance;
        float activeSmoothTime = _isDeadZoom ? deathSmoothTime : smoothTime;

        ApplyRotationImmediate(activePitch);
        Vector3 desiredPosition = CalculateDesiredPosition(activeTarget, activeDistance, activePitch);

        if (activeSmoothTime <= 0f)
        {
            transform.position = desiredPosition;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _currentVelocity,
                activeSmoothTime
            );
        }
    }

    public void StartDeathZoom(Transform focusTarget = null)
    {
        if (!enableDeathZoom)
            return;

        FollowEnabled = true;
        _deathTarget = focusTarget != null ? focusTarget : target;
        _currentVelocity = Vector3.zero;
        _isDeadZoom = true;
    }

    public void ResetDeathZoom()
    {
        _isDeadZoom = false;
        _deathTarget = null;
        _currentVelocity = Vector3.zero;
    }

    private void ApplyRotationImmediate(float pitch)
    {
        transform.rotation = Quaternion.Euler(pitch, yawAngle, 0f);
    }

    private Vector3 CalculateDesiredPosition(Transform focus, float dist, float pitch)
    {
        Vector3 focusPoint = focus.position + targetOffset;
        Quaternion rot = Quaternion.Euler(pitch, yawAngle, 0f);
        Vector3 backDirection = rot * Vector3.back;
        return focusPoint + backDirection * dist;
    }

    public void SetTarget(Transform newTarget, bool snapImmediate = false)
    {
        target = newTarget;
        if (snapImmediate && target != null)
        {
            _currentVelocity = Vector3.zero;
            ApplyRotationImmediate(pitchAngle);
            transform.position = CalculateDesiredPosition(target, distance, pitchAngle);
        }
    }
}