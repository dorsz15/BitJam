using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class RecreateGridObjects : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private CreateGridObjects targetGridCreator;
    [Tooltip("Nazwa osobnego obiektu-kontenera, w którym będą spawnowane obiekty siatki.")]
    [SerializeField] private string gridContainerName = "GridObjects";
    [SerializeField] private Transform gridContainer;

    [Header("Klawisz ponownego generowania")]
    [SerializeField] private bool enableKeyTrigger = true;

    private bool _isRecreating;

    private void Awake()
    {
        if (targetGridCreator == null)
            targetGridCreator = GetComponent<CreateGridObjects>();
        if (targetGridCreator == null)
            targetGridCreator = FindAnyObjectByType<CreateGridObjects>();

        EnsureGridContainer();
        CreateGridObjects.SpawnParent = gridContainer;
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

        if (targetGridCreator == null)
            targetGridCreator = FindAnyObjectByType<CreateGridObjects>();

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

        _isRecreating = false;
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