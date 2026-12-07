using UnityEngine;

public interface IPlayerCombatInput
{
    Vector2 AimScreenPosition { get; }
    Vector2 AimStickDirection { get; }

    bool FireHeld { get; }
    bool IsUsingGamepad { get; }
}