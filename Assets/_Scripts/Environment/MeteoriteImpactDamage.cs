using System.Collections;
using UnityEngine;

public sealed class MeteoriteImpactDamage : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float damage = 15f;
    [SerializeField] private float impactDelay = 0.45f;
    [SerializeField] private float hitRadius = 0.75f;

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, impactDelay));
        TryDamagePlayer();
    }

    private void TryDamagePlayer()
    {
        PlayerVitality playerVitality = FindPlayerVitality();
        if (playerVitality == null)
        {
            return;
        }

        if (Vector2.Distance(transform.position, playerVitality.transform.position) > hitRadius)
        {
            return;
        }

        playerVitality.TakeDamage(new DamageContext(damage));
    }

    private PlayerVitality FindPlayerVitality()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null && playerObject.TryGetComponent(out PlayerVitality taggedVitality))
        {
            return taggedVitality;
        }

        return FindFirstObjectByType<PlayerVitality>();
    }
}
