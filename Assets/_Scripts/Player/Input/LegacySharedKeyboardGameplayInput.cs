using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Single-player fallback: same bindings as the original PlayerMovement (WASD + arrows, J/K/Space). Use when no <see cref="LocalKeyboardGameplayInput"/> is on the object.
/// </summary>
public sealed class LegacySharedKeyboardGameplayInput : IGameplayInput
{
    public Vector2 ReadMoveAxisNormalized()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return Vector2.zero;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            horizontal -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            horizontal += 1f;
        }

        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
        {
            vertical -= 1f;
        }

        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
        {
            vertical += 1f;
        }

        return new Vector2(horizontal, vertical).normalized;
    }

    public bool WasDeathPressedThisFrame()
    {
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
    }

    public bool WasAttackPressedThisFrame()
    {
        return Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
    }

    public bool WasSkillPressedThisFrame()
    {
        return Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;
    }
}
