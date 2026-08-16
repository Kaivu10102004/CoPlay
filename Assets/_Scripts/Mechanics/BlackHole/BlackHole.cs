using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class BlackHoleEffect : MonoBehaviour
{
    [Header("Forces")]
    public float pullStrength = 15f;
    public float radius = 10f;
    public float pulseInterval = 0.5f; 
    public float duration = 5f;

    void Start()
    {
        StartCoroutine(SuckPulse());
        Destroy(gameObject, duration);
    }

    IEnumerator SuckPulse()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            ApplySuckForce();

            yield return new WaitForSeconds(pulseInterval);
            elapsed += pulseInterval;
        }
    }

    void ApplySuckForce()
    {
        Collider2D[] targets = Physics2D.OverlapCircleAll(transform.position, radius);

        foreach (Collider2D obj in targets)
        {
            Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();

            if (rb != null && obj.gameObject != gameObject)
            {
                Vector2 direction = (Vector2)transform.position - (Vector2)obj.transform.position;
                float distance = direction.magnitude;

                if (distance <= radius)
                {
                    float strength = (1 - (distance / radius)) * pullStrength;

                    rb.AddForce(direction.normalized * strength, ForceMode2D.Impulse);
                }
            }
        }
    }
}