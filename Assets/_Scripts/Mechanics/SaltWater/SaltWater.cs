using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SaltWater : MonoBehaviour
{
    public float damagePerTick = 5f;
    public float tickRate = 0.5f;
    public ParticleSystem damageParticles;

    private float timer;
    private List<EnemyBase> targetsInArea = new List<EnemyBase>();

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= tickRate)
        {
            ApplyDamageTick();
            timer = 0;
        }
    }

    private void ApplyDamageTick()
    {
        if (targetsInArea.Count == 0) return;

        if (damageParticles != null) damageParticles.Play();

        for (int i = targetsInArea.Count - 1; i >= 0; i--)
        {
            targetsInArea[i].TakeDamage(targetsInArea[i].transform.position, damagePerTick);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.name.Contains("slime") || other.name.Contains("Slime"))
        {
            if (!targetsInArea.Contains(other.GetComponent<EnemyBase>()))
            {
                targetsInArea.Add(other.GetComponent<EnemyBase>());
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent<EnemyBase>(out EnemyBase target))
        {
            targetsInArea.Remove(target);
        }
    }
}