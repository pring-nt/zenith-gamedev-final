using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class PlayerInput : MonoBehaviour
{
    [Header("Keybinds")]
    public Key jumpKey = Key.Space;
    public Key sprintKey = Key.LeftShift;
    public Key crouchKey = Key.LeftCtrl;
    public Key interactKey = Key.E;
    public Key throwKey = Key.Q;

    public Vector2 Move { get; private set; }

    public bool JumpHeld { get; private set; }
    public bool JumpPressed { get; private set; }

    public bool SprintHeld { get; private set; }
    public bool SprintPressed { get; private set; }

    public bool CrouchHeld { get; private set; }
    public bool CrouchPressed { get; private set; }

    public bool AttackPressed { get; private set; }
    public bool ThrowPressed { get; private set; }
    public bool ParryPressed { get; private set; }
    public bool InteractPressed { get; private set; }

    private void Update()
    {
        Keyboard kb = Keyboard.current;

        // input is dropped while paused so queued forces don't fire on resume
        if (kb == null || Time.timeScale == 0f)
        {
            ClearInput();
            return;
        }

        float x = 0f;
        float y = 0f;

        if (kb.dKey.isPressed) x += 1f;
        if (kb.aKey.isPressed) x -= 1f;
        if (kb.wKey.isPressed) y += 1f;
        if (kb.sKey.isPressed) y -= 1f;

        Move = new Vector2(x, y);

        JumpHeld = kb[jumpKey].isPressed;
        JumpPressed = kb[jumpKey].wasPressedThisFrame;

        SprintHeld = kb[sprintKey].isPressed;
        SprintPressed = kb[sprintKey].wasPressedThisFrame;

        CrouchHeld = kb[crouchKey].isPressed;
        CrouchPressed = kb[crouchKey].wasPressedThisFrame;

        InteractPressed = kb[interactKey].wasPressedThisFrame;

        Mouse mouse = Mouse.current;
        AttackPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
        ParryPressed = mouse != null && mouse.rightButton.wasPressedThisFrame;
        ThrowPressed = kb[throwKey].wasPressedThisFrame;
    }

    private void ClearInput()
    {
        Move = Vector2.zero;
        JumpHeld = JumpPressed = false;
        SprintHeld = SprintPressed = false;
        CrouchHeld = CrouchPressed = false;
        AttackPressed = ThrowPressed = ParryPressed = InteractPressed = false;
    }
}