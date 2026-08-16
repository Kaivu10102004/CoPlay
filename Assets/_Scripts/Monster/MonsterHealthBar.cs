using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MonsterHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonsterBase monster;
    [SerializeField] private Image healthFillImage;

    [Header("Settings")]
    [Tooltip("Show the health bar immediately when this monster spawns.")]
    [SerializeField] private bool showOnStart;
    [Tooltip("The root GameObject of the health bar.")]
    [SerializeField] private GameObject root;

    private void Awake()
    {
        if (monster == null)
        {
            monster = GetComponentInParent<MonsterBase>();
        }

        if (root != null)
        {
            root.SetActive(showOnStart);
        }
    }

    private void OnEnable()
    {
        if (monster != null)
        {
            monster.OnHealthChanged += HandleHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (monster != null)
        {
            monster.OnHealthChanged -= HandleHealthChanged;
        }
    }

    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        if (root != null && !root.activeSelf)
        {
            root.SetActive(true);
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        }
    }
}
