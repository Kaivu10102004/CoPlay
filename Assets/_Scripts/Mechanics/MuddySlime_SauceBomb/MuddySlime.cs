using System.Collections;
using UnityEngine;

public class MuddySlime : MonoBehaviour
{
    public bool SlowedDown = false;

    public float SlowedSpeed;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, 5f);
        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        rb.linearVelocity = Vector2.zero - new Vector2(0,11);
        StartCoroutine(Dropped());
    }

    // Update is called once per frame
    void Update()
    {
        
    }


    IEnumerator Dropped()
    {
        yield return new WaitForSeconds(1.1f);
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        SlowedDown = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (SlowedDown && collision.CompareTag("Player"))
        {
          //  collision.GetComponent<PlayerMovement>().moveSpeed = SlowedSpeed;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (SlowedDown && collision.CompareTag("Player"))
        {
       //     collision.GetComponent<PlayerMovement>().moveSpeed = 10f;
        }
    }
}
