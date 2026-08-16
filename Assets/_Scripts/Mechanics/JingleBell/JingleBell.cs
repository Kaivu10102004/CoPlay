using UnityEngine;

public class JingleBell : MonoBehaviour
{
    [Header("Settings")]
    public float distractionRadius = 5f;
    public float duration = 5f;
    public LayerMask enemyLayer;

    void Start()
    {
        Destroy(gameObject, duration);
    }

    void Update()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, distractionRadius, enemyLayer);

        foreach (var hit in hits)
        {
            MonsterBase monster = hit.GetComponent<MonsterBase>();

            if (monster != null)
            {
                monster.SetDistraction(this.transform);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distractionRadius);
    }
}