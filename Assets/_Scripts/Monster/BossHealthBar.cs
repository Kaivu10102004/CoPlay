using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossMonster boss;
    [SerializeField] private GameObject root;
    [SerializeField] private Image healthFill;

    private void Awake()
    {
        if (boss == null)
            boss = GetComponentInParent<BossMonster>();

        if (root != null)
            root.SetActive(false);
    }

    private void OnEnable()
    {
        if (boss == null) return;
        boss.OnActivated += HandleActivated;
        boss.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (boss == null) return;
        boss.OnActivated -= HandleActivated;
        boss.OnHealthChanged -= HandleHealthChanged;
    }

    private void HandleActivated()
    {
        if (root != null)
            root.SetActive(true);
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (healthFill != null)
            healthFill.fillAmount = max > 0f ? current / max : 0f;
    }
}
