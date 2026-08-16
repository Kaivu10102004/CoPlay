using UnityEngine;
using UnityEngine.UI;

public class BossActivationZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossMonster boss;

    [Header("Settings")]
    [SerializeField] private float activationTime = 30f;
    [SerializeField] private bool hideBossUntilActivated = true;

    [Header("UI (Optional)")]
    [SerializeField] private GameObject progressBarRoot;
    [SerializeField] private Image progressFill;

    private float timer;
    private bool activated;

    private void Awake()
    {
        if (boss != null && hideBossUntilActivated)
        {
            boss.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (activated) return;

        timer += Time.deltaTime;
        UpdateProgressBar(activationTime > 0f ? timer / activationTime : 1f);

        if (timer >= activationTime)
            TriggerActivation();
    }

    private void TriggerActivation()
    {
        activated = true;
        timer = activationTime;
        UpdateProgressBar(1f);

        if (boss != null)
        {
            if (hideBossUntilActivated && !boss.gameObject.activeSelf)
            {
                boss.gameObject.SetActive(true);
            }

            boss.Activate();
        }

        if (progressBarRoot != null)
            progressBarRoot.SetActive(false);
    }

    private void UpdateProgressBar(float fill)
    {
        if (progressBarRoot != null && !progressBarRoot.activeSelf && fill > 0f)
            progressBarRoot.SetActive(true);

        if (progressFill != null)
            progressFill.fillAmount = fill;
    }
}
