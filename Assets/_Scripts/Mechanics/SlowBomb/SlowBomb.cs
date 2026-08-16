using System.Collections;
using System.Timers;
using UnityEngine;
using UnityEngine.InputSystem;

public class TargetingBomb2D : MonoBehaviour
{
    [Header("Explosion Stats")]
    public float radius = 3f;
    public float force = 10f;
    public GameObject explosionEffect;

    [Header("Visuals")]
    [SerializeField] private LineRenderer line;
    public int curveSegments = 25;
    public float archHeight = 150f;


    void Start()
    {
        GetComponent<Animator>().SetTrigger("Explode");
    }



    public void Explode2D()
    {
        StartCoroutine(ScaleLarger());
        Collider2D[] targets = Physics2D.OverlapCircleAll(transform.position, radius);
        foreach (Collider2D obj in targets)
        {
            Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 direction = (Vector2)obj.transform.position - (Vector2)transform.position;
                float distance = direction.magnitude;
                float strength = (1 - (distance / radius)) * force;

                rb.AddForce(direction.normalized * strength, ForceMode2D.Impulse);
            }
        }
        Destroy(gameObject, 0.15f);
    }
    IEnumerator ScaleLarger()
    {
        float timed = 0;
        while (timed < 1.5f)
        {
            timed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 4, timed/1.5f);
            yield return null;
        }
        transform.localScale = Vector3.one * 10f;
    }
}