using System.Collections;
using Game.HealthSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class RecreateGridObjects : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private CreateGridObjects targetGridCreator;
    [SerializeField] private Grid targetGrid;
    [SerializeField] private GridObject playerGridObject;
    [SerializeField] private GridCameraFollow cameraFollow;
    [SerializeField] private PlayerHealth playerHealth;

    // DODANE: UI licznika poziomu
    [Header("UI Levelu")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private string levelPrefix = "Level ";
    [SerializeField] private int startLevel = 1;

    [Header("Kontener obiektów siatki")]
    [Tooltip("Nazwa osobnego obiektu-kontenera, w którym będą spawnowane obiekty siatki.")]
    [SerializeField] private string gridContainerName = "GridObjects";
    [SerializeField] private Transform gridContainer;

    [Header("Reset gracza przy odtwarzaniu siatki")]
    [SerializeField] private bool resetPlayerToStartPosition = true;
    [SerializeField] private bool snapPlayerToCellCenter = true;
    [SerializeField] private bool resetCameraDeathZoom = false;
    [SerializeField] private bool resetPlayerHealth = true;

    [Header("Klawisz ponownego generowania")]
    [SerializeField] private bool enableKeyTrigger = true;

    private bool _isRecreating;
    private int _currentLevel;

    private void Awake()
    {
        _currentLevel = Mathf.Max(0, startLevel);
        ResolveReferences();
        EnsureGridContainer();
        CreateGridObjects.SpawnParent = gridContainer;
        UpdateLevelUI();
    }

    private void Update()
    {
        if (!enableKeyTrigger || _isRecreating)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.yKey.wasPressedThisFrame)
        {
            Recreate();
        }
        
    }

    public void Recreate()
    {
        if (_isRecreating)
            return;

        StartCoroutine(RecreateRoutine());
    }

    private IEnumerator RecreateRoutine()
    {
        _isRecreating = true;
        ResolveReferences();

        if (targetGridCreator == null)
        {
            Debug.LogWarning("[RecreateGridObjects] Nie znaleziono CreateGridObjects na scenie.");
            _isRecreating = false;
            yield break;
        }

        // 1. Usuń stary obiekt GridObjects wraz ze wszystkimi dziećmi
        if (gridContainer != null)
        {
            if (Application.isPlaying)
                Destroy(gridContainer.gameObject);
            else
                DestroyImmediate(gridContainer.gameObject);

            gridContainer = null;
        }

        // Czekamy do końca klatki, aby Destroy(...) zdążyło faktycznie usunąć obiekt
        yield return null;

        // 2. Utwórz nowy pusty kontener GridObjects i podepnij go pod SpawnParent
        EnsureGridContainer();
        CreateGridObjects.SpawnParent = gridContainer;

        // 3. Ponownie uruchom generowanie w CreateGridObjects
        targetGridCreator.enabled = false;
        targetGridCreator.enabled = true;
        targetGridCreator.SendMessage("Start", SendMessageOptions.DontRequireReceiver);

        // 4. Ustaw gracza na StartPosition wskazanego Gridu
        PlacePlayerOnGridStart();
        if (resetPlayerHealth && playerHealth != null)
        {
            playerHealth.ResetHealth();
        }

        _currentLevel++;
        UpdateLevelUI();

        _isRecreating = false;
    }

    private void UpdateLevelUI()
    {
        if (levelText != null)
            levelText.text = $"{levelPrefix}{_currentLevel}";
    }

    public void PlacePlayerOnGridStart()
    {
        if (!resetPlayerToStartPosition)
            return;

        ResolveReferences();

        if (targetGrid == null || playerGridObject == null)
            return;

        playerGridObject.StopMove();

        float yOffset = playerGridObject.HeightOffset;
        bool placed = targetGrid.PlaceOccupantAtStart(
            playerGridObject,
            snapToCellCenter: true,
            yOffset: yOffset
        );

        if (!placed)
        {
            Debug.LogWarning("[RecreateGridObjects] Nie udało się ustawić gracza na StartPosition Gridu.", this);
            return;
        }

        // Gwarantuje, że sam obiekt/model gracza stoi dokładnie na środku pola startowego
        playerGridObject.transform.position = targetGrid.GetCellWorldCenter(
            targetGrid.StartCoord.x,
            targetGrid.StartCoord.y,
            yOffset
        );

        if (cameraFollow != null)
        {
            if (resetCameraDeathZoom)
                cameraFollow.ResetDeathZoom();

            cameraFollow.SetTarget(playerGridObject.transform, snapImmediate: true);
        }
    }

    private void ResolveReferences()
    {
        if (targetGridCreator == null)
            targetGridCreator = GetComponent<CreateGridObjects>();
        if (targetGridCreator == null)
            targetGridCreator = FindAnyObjectByType<CreateGridObjects>();

        if (targetGrid == null)
            targetGrid = FindAnyObjectByType<Grid>();
        if (playerHealth == null)
        {
            if (playerGridObject != null)
                playerHealth = playerGridObject.GetComponent<PlayerHealth>();

            if (playerHealth == null)
                playerHealth = FindAnyObjectByType<PlayerHealth>();
        }
        if (playerGridObject == null)
        {
            Player player = FindAnyObjectByType<Player>();
            if (player != null)
                playerGridObject = player.GetComponent<GridObject>();

            if (playerGridObject == null)
            {
                GridObject[] allGridObjects = FindObjectsByType<GridObject>(FindObjectsSortMode.None);
                for (int i = 0; i < allGridObjects.Length; i++)
                {
                    if (allGridObjects[i] != null && allGridObjects[i].IsPlayer)
                    {
                        playerGridObject = allGridObjects[i];
                        break;
                    }
                }
            }
        }

        if (cameraFollow == null)
            cameraFollow = FindAnyObjectByType<GridCameraFollow>();
    }

    private void EnsureGridContainer()
    {
        if (gridContainer != null)
            return;

        GameObject existing = GameObject.Find(gridContainerName);
        if (existing != null)
        {
            gridContainer = existing.transform;
            return;
        }

        GameObject created = new GameObject(gridContainerName);
        gridContainer = created.transform;
    }
}