using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PlayerHitEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerVitality playerVitality;
    [SerializeField] private Image flashOverlay;

    [Header("Settings")]
    [SerializeField] private float flashInDuration = 0.05f;
    [SerializeField] private float flashOutDuration = 0.25f;
    [SerializeField] private float maxAlpha = 0.35f;

    private float previousHealth;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        if (playerVitality == null)
        {
            playerVitality = FindObjectOfType<PlayerVitality>();
        }

        // Start fully transparent.
        SetAlpha(0f);
    }

    private void OnEnable()
    {
        if (playerVitality != null)
        {
            previousHealth = playerVitality.CurrentHealth;
            playerVitality.OnHealthChanged += HandleHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (playerVitality != null)
        {
            playerVitality.OnHealthChanged -= HandleHealthChanged;
        }
    }

    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        // Only flash when health actually decreases (damage), not on heal.
        if (currentHealth < previousHealth)
        {
            Debug.Log($"[PlayerHitEffect] Player hit — health: {currentHealth}/{maxHealth} (lost {previousHealth - currentHealth})");
            TriggerFlash();
        }

        previousHealth = currentHealth;
    }

    private void TriggerFlash()
    {
        if (flashOverlay == null)
        {
            return;
        }

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        // Fade in quickly.
        float timer = 0f;
        while (timer < flashInDuration)
        {
            timer += Time.deltaTime;
            SetAlpha(Mathf.Lerp(0f, maxAlpha, timer / flashInDuration));
            yield return null;
        }

        // Fade out slowly.
        timer = 0f;
        while (timer < flashOutDuration)
        {
            timer += Time.deltaTime;
            SetAlpha(Mathf.Lerp(maxAlpha, 0f, timer / flashOutDuration));
            yield return null;
        }

        SetAlpha(0f);
        flashCoroutine = null;
    }

    private void SetAlpha(float alpha)
    {
        if (flashOverlay == null)
        {
            return;
        }

        Color color = flashOverlay.color;
        color.a = alpha;
        flashOverlay.color = color;
    }
}
