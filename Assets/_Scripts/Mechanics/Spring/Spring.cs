using UnityEngine;
using System.Collections;

public class Spring : MonoBehaviour
{
    [SerializeField] private float bounceVelocity = 20f;
    [SerializeField] private float airTime = 0.5f;

    private void OnTriggerEnter2D(Collider2D collision)
    {

        if (collision.CompareTag("Player"))
        {

            PlayerMovement moveScript = collision.GetComponent<PlayerMovement>();
            Rigidbody2D rb = collision.GetComponent<Rigidbody2D>();

            if (moveScript != null && rb != null)
            {
                if (GetComponent<Animator>() != null)
                    GetComponent<Animator>().SetTrigger("Spring");

                StartCoroutine(LaunchRoutine(moveScript, rb));
            }
        }
    }

    private IEnumerator LaunchRoutine(PlayerMovement moveScript, Rigidbody2D rb)
    {
        moveScript.enabled = false;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceVelocity);


        yield return new WaitForSeconds(airTime);

        moveScript.enabled = true;
    }
}