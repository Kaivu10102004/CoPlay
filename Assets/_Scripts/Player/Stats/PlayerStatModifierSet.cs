using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStatModifierSet", menuName = "Game/Player/Stat Modifier Set")]
public sealed class PlayerStatModifierSet : ScriptableObject
{
    [SerializeField] private PlayerStatModifierDefinition[] modifiers = new PlayerStatModifierDefinition[0];

    public PlayerStatModifierDefinition[] Modifiers => modifiers;
}
