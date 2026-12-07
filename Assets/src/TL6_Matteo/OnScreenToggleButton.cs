using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

public class OnScreenToggleButton : OnScreenControl, IPointerDownHandler
{
    [InputControl(layout = "Button")]
    [SerializeField] private string _controlPath;

    private bool _isToggled;

    protected override string controlPathInternal
    {
        get => _controlPath;
        set => _controlPath = value;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isToggled = !_isToggled;
        SendValueToControl(_isToggled ? 1f : 0f);
    }

    protected override void OnDisable()
    {
        _isToggled = false;
        base.OnDisable();
    }
}