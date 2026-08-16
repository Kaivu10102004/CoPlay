using UnityEngine;
using System.Collections;

public class MeteorRain : MonoBehaviour
{
    public float damagePerHit = 5f;
    public float impactDelay = 2f;
    public float radius = 3f;
    public LayerMask enemyLayer;

    [Header("Visuals")]
    public ParticleSystem impactEffect;
    public SpriteRenderer warningCircle; 

    void Start()
    {

        StartCoroutine(ExecuteMeteorStrike());
    }

    IEnumerator ExecuteMeteorStrike()
    {
        float elapsed = 0f;
        while (elapsed < impactDelay)
        {
            if (warningCircle != null)
            {
                warningCircle.enabled =! warningCircle.enabled;

                float blinkSpeed = Mathf.Lerp(0.3f, 0.05f, elapsed / impactDelay);
                yield return new WaitForSeconds(blinkSpeed);
                elapsed += blinkSpeed;
            }
            else
            {
                yield return new WaitForSeconds(impactDelay);
                elapsed = impactDelay;
            }
        }

        if (warningCircle != null) warningCircle.enabled = false;
        yield return new WaitForSeconds(0f);
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, radius, enemyLayer);

        for (int i = 0; i < 3; i++)
        {
            foreach (Collider2D collider in hitEnemies)
            {
                EnemyBase enemy = collider.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    enemy.TakeDamage(transform.position, damagePerHit);
                }
            }
            yield return new WaitForSeconds(0.02f);
        }

        if (impactEffect != null)
        {
            Instantiate(impactEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject, 0.1f);
    }
}