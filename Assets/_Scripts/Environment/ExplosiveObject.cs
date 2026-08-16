using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExplosiveObject : MonoBehaviour
{
    [Serializable]
    public struct MonsterSpawnEntry
    {
        public bool enabled;
        public GameObject monsterPrefab;
        [Min(0)] public int count;
    }

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Collider2D objectCollider;
    [SerializeField] private Sprite[] explosionFrames;
    [SerializeField] private float frameDuration = 0.08f;

    [Header("Explosion")]
    [SerializeField] private float explosionRadius = 2f;
    [SerializeField] private float explosionDamage = 15f;
    [SerializeField] private bool damagePlayers = true;
    [SerializeField] private bool damageMonsters = true;

    [Header("Monster Spawn")]
    [SerializeField] private MonsterSpawnEntry[] monsterSpawns;
    [SerializeField] private float monsterSpawnRadius = 0.7f;
    [SerializeField] private Transform monsterSpawnParent;

    private bool exploded;
    private Sprite intactSprite;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (objectCollider == null)
        {
            objectCollider = GetComponent<Collider2D>();
        }

        if (spriteRenderer != null)
        {
            intactSprite = spriteRenderer.sprite;
        }
    }

    private void OnEnable()
    {
        if (exploded)
        {
            return;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            if (spriteRenderer.sprite == null && intactSprite != null)
            {
                spriteRenderer.sprite = intactSprite;
            }
        }

        if (objectCollider != null)
        {
            objectCollider.enabled = true;
        }
    }

    public void TakeDamage(float damage)
    {
        if (exploded || damage <= 0f)
        {
            return;
        }

        Explode();
    }

    private void Explode()
    {
        if (exploded)
        {
            return;
        }

        exploded = true;

        if (objectCollider != null)
        {
            objectCollider.enabled = false;
        }

        DealExplosionDamage();
        SpawnMonsters();
        StartCoroutine(ExplosionAnimationRoutine());
    }

    private void DealExplosionDamage()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        HashSet<MonsterBase> damagedMonsters = new HashSet<MonsterBase>();
        HashSet<PlayerVitality> damagedPlayers = new HashSet<PlayerVitality>();

        foreach (Collider2D hit in hits)
        {
            if (damageMonsters)
            {
                MonsterBase monster = hit.GetComponentInParent<MonsterBase>();
                if (monster != null && damagedMonsters.Add(monster))
                {
                    monster.TakeDamage(explosionDamage);
                }
            }

            if (damagePlayers)
            {
                PlayerVitality playerVitality = hit.GetComponentInParent<PlayerVitality>();
                if (playerVitality != null && damagedPlayers.Add(playerVitality))
                {
                    playerVitality.TakeDamage(new DamageContext(explosionDamage));
                }
            }
        }
    }

    private void SpawnMonsters()
    {
        if (monsterSpawns == null)
        {
            return;
        }

        for (int i = 0; i < monsterSpawns.Length; i++)
        {
            MonsterSpawnEntry entry = monsterSpawns[i];
            if (!entry.enabled || entry.monsterPrefab == null || entry.count <= 0)
            {
                continue;
            }

            for (int count = 0; count < entry.count; count++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * monsterSpawnRadius;
                Vector3 spawnPosition = transform.position + new Vector3(offset.x, offset.y, 0f);
                Instantiate(entry.monsterPrefab, spawnPosition, Quaternion.identity, monsterSpawnParent);
            }
        }
    }

    private IEnumerator ExplosionAnimationRoutine()
    {
        if (spriteRenderer != null && explosionFrames != null && explosionFrames.Length > 0)
        {
            for (int i = 0; i < explosionFrames.Length; i++)
            {
                if (explosionFrames[i] != null)
                {
                    spriteRenderer.sprite = explosionFrames[i];
                }

                yield return new WaitForSeconds(frameDuration);
            }
        }

        Destroy(gameObject);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
#endif
}
