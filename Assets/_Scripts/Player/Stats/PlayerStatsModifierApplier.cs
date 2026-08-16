using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public sealed class PlayerStatsModifierApplier : MonoBehaviour
{
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private string sourceId = PlayerStatConstants.DefaultModifierSourceId;
    [SerializeField] private PlayerStatModifierSet modifierSet;
    [SerializeField] private bool applyOnEnable = true;
    [SerializeField] private bool removeOnDisable = true;

    private bool isApplied;

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }
    }

    private void OnEnable()
    {
        if (!applyOnEnable)
        {
            return;
        }

        Apply();
    }

    private void OnDisable()
    {
        if (!removeOnDisable)
        {
            return;
        }

        Remove();
    }

    public void Apply()
    {
        if (isApplied || playerStats == null || modifierSet == null)
        {
            return;
        }

        PlayerStatModifierDefinition[] modifierDefinitions = modifierSet.Modifiers;
        for (int i = 0; i < modifierDefinitions.Length; i++)
        {
            PlayerStatModifierDefinition definition = modifierDefinitions[i];
            playerStats.AddModifier(definition.StatType, PlayerStatModifierFactory.Create(sourceId, definition));
        }

        isApplied = true;
    }

    public void Remove()
    {
        if (!isApplied || playerStats == null)
        {
            return;
        }

        playerStats.RemoveModifiersFromSource(sourceId);
        isApplied = false;
    }
}
