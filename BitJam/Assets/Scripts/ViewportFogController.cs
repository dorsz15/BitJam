using System.Collections.Generic;
using Game.HealthSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class ViewportFogController : MonoBehaviour
{
    [System.Serializable]
    public struct FogSizePreset
    {
        public string label;
        [Min(0.1f)] public float revealCellsRadius;
        [Range(0.02f, 1f)] public float fallbackViewportRadius;
        [Range(0.005f, 0.5f)] public float edgeSoftness;
    }

    [System.Serializable]
    public struct FearThreshold
    {
        [Min(0f)] public float minFearAmount;
        [Min(0)] public int sizePresetIndex;
    }

    [Header("Cel, zdrowie i kamera")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private GridObject playerObject;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Materiał mgły na viewport")]
    [SerializeField] private Material fogMaterial;
    [SerializeField] private RawImage optionalFullScreenRawImage;

    [Header("Rozmiary odkrycia (0 = największy lub najmniejszy — wg Twojej kolejności)")]
    [SerializeField]
    private List<FogSizePreset> sizePresets = new List<FogSizePreset>
    {
        new FogSizePreset { label = "Spokojny (szerokie pole)", revealCellsRadius = 5.5f, fallbackViewportRadius = 0.34f, edgeSoftness = 0.10f },
        new FogSizePreset { label = "Niepokój (średnie pole)", revealCellsRadius = 3.8f, fallbackViewportRadius = 0.24f, edgeSoftness = 0.08f },
        new FogSizePreset { label = "Przerażenie (wąskie pole)", revealCellsRadius = 2.4f, fallbackViewportRadius = 0.16f, edgeSoftness = 0.06f },
        new FogSizePreset { label = "Panika (bardzo wąskie pole)", revealCellsRadius = 1.4f, fallbackViewportRadius = 0.10f, edgeSoftness = 0.04f }
    };

    [Header("Progi strachu -> indeks rozmiaru")]
    [SerializeField] private bool driveByFearThresholds = true;
    [SerializeField]
    private List<FearThreshold> fearThresholds = new List<FearThreshold>
    {
        new FearThreshold { minFearAmount = 0f, sizePresetIndex = 0 },
        new FearThreshold { minFearAmount = 20f, sizePresetIndex = 1 },
        new FearThreshold { minFearAmount = 45f, sizePresetIndex = 2 },
        new FearThreshold { minFearAmount = 70f, sizePresetIndex = 3 }
    };

    [SerializeField] private int currentSizeIndex = 0;
    [SerializeField, Min(0.01f)] private float sizeTransitionSpeed = 6f;
    [SerializeField] private bool scaleRadiusWithGridCell = true;

    [Header("Opcjonalne testy klawiszami (F1 / F2 / F3 / F4)")]
    [SerializeField] private bool enableDebugHotkeys = false;

    private static readonly int PlayerViewportPosId = Shader.PropertyToID("_PlayerViewportPos");
    private static readonly int RevealRadiusId = Shader.PropertyToID("_RevealRadius");
    private static readonly int SoftnessId = Shader.PropertyToID("_Softness");
    private static readonly int AspectRatioId = Shader.PropertyToID("_AspectRatio");

    private float _currentRadius;
    private float _currentSoftness;
    private bool _hasInitializedValues;
    private PlayerHealth _subscribedHealth;

    public int CurrentSizeIndex => currentSizeIndex;
    public int PresetCount => sizePresets != null ? sizePresets.Count : 0;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (optionalFullScreenRawImage != null && fogMaterial != null)
            optionalFullScreenRawImage.material = fogMaterial;

        ClampIndex();
    }

    private void OnEnable()
    {
        TryBindPlayerHealth();
        UpdateSizeFromFear(instant: true);
    }

    private void OnDisable()
    {
        UnbindPlayerHealth();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        ClampIndex();
    }
#endif

    private void Update()
    {
        if (_subscribedHealth == null)
            TryBindPlayerHealth();

        if (!enableDebugHotkeys || Keyboard.current == null)
            return;

        if (Keyboard.current.f1Key.wasPressedThisFrame) SetSizeIndex(0);
        if (Keyboard.current.f2Key.wasPressedThisFrame) SetSizeIndex(1);
        if (Keyboard.current.f3Key.wasPressedThisFrame) SetSizeIndex(2);
        if (Keyboard.current.f4Key.wasPressedThisFrame) SetSizeIndex(3);
    }

    private void LateUpdate()
    {
        if (fogMaterial == null)
            return;

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
            return;

        if (playerObject == null)
        {
            GridObject[] allObjects = FindObjectsByType<GridObject>(FindObjectsSortMode.None);
            for (int i = 0; i < allObjects.Length; i++)
            {
                if (allObjects[i] != null && allObjects[i].IsPlayer)
                {
                    playerObject = allObjects[i];
                    break;
                }
            }
        }

        if (playerObject == null)
            return;

        FogSizePreset activePreset = GetActivePreset();

        Vector3 vp = targetCamera.WorldToViewportPoint(playerObject.transform.position);
        float aspect = Mathf.Max(0.01f, (float)Screen.width / Mathf.Max(1, Screen.height));

        float targetRadius = activePreset.fallbackViewportRadius;
        if (scaleRadiusWithGridCell)
        {
            Grid activeGrid = playerObject.CurrentGrid != null ? playerObject.CurrentGrid : playerObject.TargetGrid;
            if (activeGrid != null && activeGrid.CellWidth > 0.0001f)
            {
                Vector3 rightEdgeWorld = playerObject.transform.position +
                    activeGrid.transform.right * (activeGrid.CellWidth * activePreset.revealCellsRadius);
                Vector3 rightEdgeVp = targetCamera.WorldToViewportPoint(rightEdgeWorld);
                float dxVp = Mathf.Abs(rightEdgeVp.x - vp.x) * aspect;
                targetRadius = Mathf.Clamp(dxVp, 0.02f, 0.95f);
            }
        }

        float targetSoftness = activePreset.edgeSoftness;

        if (!_hasInitializedValues)
        {
            _currentRadius = targetRadius;
            _currentSoftness = targetSoftness;
            _hasInitializedValues = true;
        }
        else
        {
            float t = 1f - Mathf.Exp(-sizeTransitionSpeed * Time.deltaTime);
            _currentRadius = Mathf.Lerp(_currentRadius, targetRadius, t);
            _currentSoftness = Mathf.Lerp(_currentSoftness, targetSoftness, t);
        }

        fogMaterial.SetVector(PlayerViewportPosId, new Vector4(vp.x, vp.y, vp.z, 0f));
        fogMaterial.SetFloat(RevealRadiusId, _currentRadius);
        fogMaterial.SetFloat(SoftnessId, _currentSoftness);
        fogMaterial.SetFloat(AspectRatioId, aspect);
    }

    private void TryBindPlayerHealth()
    {
        if (playerHealth == null && playerObject != null)
            playerHealth = playerObject.GetComponent<PlayerHealth>();

        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();

        if (playerHealth == null || _subscribedHealth == playerHealth)
            return;

        UnbindPlayerHealth();
        _subscribedHealth = playerHealth;
        _subscribedHealth.OnChanged += HandleHealthChanged;
        UpdateSizeFromFear(instant: true);
    }

    private void UnbindPlayerHealth()
    {
        if (_subscribedHealth == null)
            return;

        _subscribedHealth.OnChanged -= HandleHealthChanged;
        _subscribedHealth = null;
    }

    private void HandleHealthChanged()
    {
        UpdateSizeFromFear(instant: false);
    }

    public void UpdateSizeFromFear(bool instant = false)
    {
        if (!driveByFearThresholds || _subscribedHealth == null || fearThresholds == null || fearThresholds.Count == 0)
            return;

        float currentFear = _subscribedHealth.GetDamageAmount(DamageType.Strach);
        int chosenPreset = currentSizeIndex;
        float highestMatchedThreshold = -1f;

        for (int i = 0; i < fearThresholds.Count; i++)
        {
            FearThreshold threshold = fearThresholds[i];
            if (currentFear >= threshold.minFearAmount && threshold.minFearAmount >= highestMatchedThreshold)
            {
                highestMatchedThreshold = threshold.minFearAmount;
                chosenPreset = threshold.sizePresetIndex;
            }
        }

        SetSizeIndex(chosenPreset, instant);
    }

    public void SetSizeIndex(int index, bool instant = false)
    {
        if (sizePresets == null || sizePresets.Count == 0)
            return;

        currentSizeIndex = Mathf.Clamp(index, 0, sizePresets.Count - 1);

        if (instant)
            _hasInitializedValues = false;
    }

    private void ClampIndex()
    {
        if (sizePresets == null || sizePresets.Count == 0)
        {
            currentSizeIndex = 0;
            return;
        }

        currentSizeIndex = Mathf.Clamp(currentSizeIndex, 0, sizePresets.Count - 1);
    }

    private FogSizePreset GetActivePreset()
    {
        if (sizePresets == null || sizePresets.Count == 0)
        {
            return new FogSizePreset
            {
                label = "Domyślny",
                revealCellsRadius = 3.5f,
                fallbackViewportRadius = 0.22f,
                edgeSoftness = 0.08f
            };
        }

        ClampIndex();
        return sizePresets[currentSizeIndex];
    }
}