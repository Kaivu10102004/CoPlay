using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class MonsterHitEffect : MonoBehaviour
{
    [Header("Flash")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 4f;
    [SerializeField] private string playerTag = "Player";

    private MonsterBase monster;
    private Rigidbody2D rb;
    private Color originalColor;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        monster = GetComponent<MonsterBase>();
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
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
        TriggerFlash();
        TriggerKnockback();
    }

    private void TriggerFlash()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        // Stop any ongoing flash before starting a new one
        // so rapid hits don't stack and leave the wrong color.
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private void TriggerKnockback()
    {
        if (rb == null)
        {
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject == null)
        {
            return;
        }

        // Push the monster away from the player using an instant impulse.
        Vector2 knockbackDirection = ((Vector2)transform.position - (Vector2)playerObject.transform.position).normalized;
        rb.AddForce(knockbackDirection * knockbackForce, ForceMode2D.Impulse);
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = originalColor;
        flashCoroutine = null;
    }
}
