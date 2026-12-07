using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerCombatInputHandler : MonoBehaviour, IPlayerCombatInput
{
    private PlayerInput _playerInput;

    private InputAction _fireAction;
    private InputAction _aimPointerAction;
    private InputAction _aimStickAction;

    [SerializeField, Range(0f, 1f)]
    private float _aimDeadzone = 0.2f;

    public Vector2 AimScreenPosition { get; private set; }
    public Vector2 AimStickDirection { get; private set; }

    public bool FireHeld { get; private set; }
    public bool IsUsingGamepad { get; private set; }

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();

        _fireAction = _playerInput.actions.FindAction("Fire");
        _aimPointerAction = _playerInput.actions.FindAction("AimPointer");
        _aimStickAction = _playerInput.actions.FindAction("AimStick");
    }

    private void Update()
    {
        IsUsingGamepad = _playerInput.currentControlScheme == "Gamepad";

        if (IsUsingGamepad)
        {
            UpdateGamepadInput();
        }
        else
        {
            UpdateKeyboardMouseInput();
        }
    }

    private void UpdateGamepadInput()
    {
        Vector2 stickInput = _aimStickAction != null
            ? _aimStickAction.ReadValue<Vector2>()
            : Vector2.zero;

        FireHeld = stickInput.sqrMagnitude >
                   _aimDeadzone * _aimDeadzone;

        // Preserve the last valid direction when released.
        if (FireHeld)
        {
            AimStickDirection = stickInput.normalized;
        }
    }

    private void UpdateKeyboardMouseInput()
    {
        FireHeld = _fireAction != null &&
                   _fireAction.IsPressed();

        if (_aimPointerAction != null)
        {
            AimScreenPosition =
                _aimPointerAction.ReadValue<Vector2>();
        }
    }

    private void OnDisable()
    {
        FireHeld = false;
        AimStickDirection = Vector2.zero;
        IsUsingGamepad = false;
    }
}