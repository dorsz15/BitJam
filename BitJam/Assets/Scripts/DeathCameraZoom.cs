using UnityEngine;

[DisallowMultipleComponent]
public class DeathCameraZoom : MonoBehaviour
{
    [Header("Cele")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private Behaviour[] scriptsToDisableOnDeath;

    [Header("Pozycja i zbliżenie")]
    [Tooltip("Przesunięcie kamery względem pozycji postaci po zbliżeniu.")]
    [SerializeField] private Vector3 deathOffset = new Vector3(0f, 1.4f, -2.2f);
    [SerializeField] private bool lookAtTarget = true;
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 0.5f, 0f);
    [SerializeField] private float zoomSpeed = 5f;

    [Header("Opcjonalny FOV (dla kamery Perspective)")]
    [SerializeField] private bool adjustFov = false;
    [SerializeField] private float deathFov = 42f;
    [SerializeField] private float fovSpeed = 5f;

    private bool _isZooming;
    private Vector3 _desiredPosition;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    public void BeginDeathZoom(Transform characterTransform = null)
    {
        if (characterTransform != null)
            targetCharacter = characterTransform;

        if (targetCharacter == null)
            return;

        if (scriptsToDisableOnDeath != null)
        {
            for (int i = 0; i < scriptsToDisableOnDeath.Length; i++)
            {
                if (scriptsToDisableOnDeath[i] != null)
                    scriptsToDisableOnDeath[i].enabled = false;
            }
        }

        _desiredPosition = targetCharacter.position + deathOffset;
        _isZooming = true;
    }

    private void LateUpdate()
    {
        if (!_isZooming || targetCharacter == null)
            return;

        float dt = Time.unscaledDeltaTime;
        _desiredPosition = targetCharacter.position + deathOffset;

        transform.position = Vector3.Lerp(transform.position, _desiredPosition, 1f - Mathf.Exp(-zoomSpeed * dt));

        if (lookAtTarget)
        {
            Vector3 lookPoint = targetCharacter.position + lookAtOffset;
            Quaternion targetRot = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-zoomSpeed * dt));
        }

        if (adjustFov && targetCamera != null && !targetCamera.orthographic)
        {
            targetCamera.fieldOfView = Mathf.Lerp(
                targetCamera.fieldOfView,
                deathFov,
                1f - Mathf.Exp(-fovSpeed * dt)
            );
        }
    }
}