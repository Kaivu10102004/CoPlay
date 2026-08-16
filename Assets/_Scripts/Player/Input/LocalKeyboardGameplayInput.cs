using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Local multiplayer: each slot uses a disjoint key set so two keyboard players do not steer each other.
/// Slot0 — move: WASD. Actions: Space (death), J (attack), K (skill).
/// Slot1 — move: arrow keys. Actions: Right Shift (death), Numpad 1 (attack), Numpad 2 (skill).
/// </summary>
[DisallowMultipleComponent]
public sealed class LocalKeyboardGameplayInput : MonoBehaviour, IGameplayInput
{
    public enum LocalPlayerSlot
    {
        Slot0 = 0,
        Slot1 = 1
    }

    [SerializeField] private LocalPlayerSlot playerSlot = LocalPlayerSlot.Slot0;

    public LocalPlayerSlot PlayerSlot => playerSlot;

    public void SetPlayerSlot(LocalPlayerSlot slot)
    {
        playerSlot = slot;
    }

    public Vector2 ReadMoveAxisNormalized()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return Vector2.zero;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (playerSlot == LocalPlayerSlot.Slot0)
        {
            if (keyboard.aKey.isPressed)
            {
                horizontal -= 1f;
            }

            if (keyboard.dKey.isPressed)
            {
                horizontal += 1f;
            }

            if (keyboard.sKey.isPressed)
            {
                vertical -= 1f;
            }

            if (keyboard.wKey.isPressed)
            {
                vertical += 1f;
            }
        }
        else
        {
            if (keyboard.leftArrowKey.isPressed)
            {
                horizontal -= 1f;
            }

            if (keyboard.rightArrowKey.isPressed)
            {
                horizontal += 1f;
            }

            if (keyboard.downArrowKey.isPressed)
            {
                vertical -= 1f;
            }

            if (keyboard.upArrowKey.isPressed)
            {
                vertical += 1f;
            }
        }

        return new Vector2(horizontal, vertical).normalized;
    }

    public bool WasDeathPressedThisFrame()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return false;
        }

        return playerSlot == LocalPlayerSlot.Slot0
            ? keyboard.spaceKey.wasPressedThisFrame
            : keyboard.rightShiftKey.wasPressedThisFrame;
    }

    public bool WasAttackPressedThisFrame()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return false;
        }

        return playerSlot == LocalPlayerSlot.Slot0
            ? keyboard.jKey.wasPressedThisFrame
            : keyboard.numpad1Key.wasPressedThisFrame;
    }

    public bool WasSkillPressedThisFrame()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return false;
        }

        return playerSlot == LocalPlayerSlot.Slot0
            ? keyboard.kKey.wasPressedThisFrame
            : keyboard.numpad2Key.wasPressedThisFrame;
    }
}
