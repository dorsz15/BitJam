using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GridObject))]
public class GridPlayerMover : MonoBehaviour
{
    private GridObject _occupant;

    private void Awake()
    {
        _occupant = GetComponent<GridObject>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            _occupant.TryMoveBy(0, 1);
        else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            _occupant.TryMoveBy(0, -1);
        else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            _occupant.TryMoveBy(1, 0);
        else if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            _occupant.TryMoveBy(-1, 0);
    }
}