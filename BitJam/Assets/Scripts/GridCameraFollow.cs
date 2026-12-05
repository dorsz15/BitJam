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

    private Vector3 _currentVelocity;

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
        ApplyRotationImmediate();
        if (target != null)
        {
            transform.position = CalculateDesiredPosition();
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

        if (!Application.isPlaying)
        {
            ApplyRotationImmediate();
            if (target != null)
            {
                transform.position = CalculateDesiredPosition();
            }
        }
    }
#endif

    private void Update()
    {
        if (!allowScrollZoom)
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
        if (target == null)
        {
            if (!autoFindPlayer)
                return;

            Player player = FindAnyObjectByType<Player>();
            if (player == null)
                return;

            target = player.transform;
        }

        ApplyRotationImmediate();
        Vector3 desiredPosition = CalculateDesiredPosition();

        if (smoothTime <= 0f)
        {
            transform.position = desiredPosition;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _currentVelocity,
                smoothTime
            );
        }
    }

    private void ApplyRotationImmediate()
    {
        transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
    }

    private Vector3 CalculateDesiredPosition()
    {
        Vector3 focusPoint = target.position + targetOffset;
        Quaternion rot = Quaternion.Euler(pitchAngle, yawAngle, 0f);
        Vector3 backDirection = rot * Vector3.back;
        return focusPoint + backDirection * distance;
    }

    public void SetTarget(Transform newTarget, bool snapImmediate = false)
    {
        target = newTarget;
        if (snapImmediate && target != null)
        {
            _currentVelocity = Vector3.zero;
            ApplyRotationImmediate();
            transform.position = CalculateDesiredPosition();
        }
    }
}