using UnityEngine;

/// <summary>
/// Abstraction for locomotion and combat actions. Lets local split-keyboard, gamepads, or future network input plug in without changing movement code.
/// </summary>
public interface IGameplayInput
{
    Vector2 ReadMoveAxisNormalized();

    bool WasDeathPressedThisFrame();

    bool WasAttackPressedThisFrame();

    bool WasSkillPressedThisFrame();
}
