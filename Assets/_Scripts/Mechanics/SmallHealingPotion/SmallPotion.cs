using System.Collections;
using UnityEngine;

public class SmallPotion : MonoBehaviour
{
    public float healAmount = 2f;
    public float tickRate = 1f; 

    public ParticleSystem healParticles;

    private float timer;
    public bool SlowedDown = false;

    public bool Healthable = false;

    private GameObject Player;
    void Start()
    {
        Player = GameObject.FindWithTag("Player");
        Destroy(gameObject, 10.35f);
        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        rb.linearVelocity = Vector2.zero - new Vector2(0, 15);
        StartCoroutine(Dropped());
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= tickRate)
        {
            ApplyHealingTick();
            timer = 0;
        }
    }
    private void ApplyHealingTick()
    {
        if (Healthable)
        {
            // Trigger the visual burst
            if (healParticles != null) healParticles.Play();

               // Player.GetComponent<PlayerHealth>().Heal(healAmount);
        }
    }

    IEnumerator Dropped()
    {
        yield return new WaitForSeconds(0.5f);
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        SlowedDown = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && SlowedDown)
        {
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health != null)
            {
                Healthable = true;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && SlowedDown)
        {
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health != null)
            {
                Healthable = false;
            }
        }
    }
}
