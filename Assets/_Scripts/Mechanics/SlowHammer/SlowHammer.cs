using UnityEngine;
using System.Collections;

public class SlowHammer : MonoBehaviour
{
    public float fadeDuration = 1f;
    private SpriteRenderer sr;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 10f);

        Vector3 worldCenter = Camera.main.ScreenToWorldPoint(screenCenter);

        transform.position = new Vector3(worldCenter.x, worldCenter.y, 0f);


        MonsterBase[] allEnemies = Object.FindObjectsByType<MonsterBase>(FindObjectsSortMode.None);

        foreach (MonsterBase enemy in allEnemies)
        {
            StartCoroutine(DecreaseSpeed(enemy));
        }
    }

    IEnumerator DecreaseSpeed(MonsterBase enemy)
    {
       // enemy.moveSpeed *= 0.9f;
        yield return new WaitForSeconds(10f);
       // enemy.moveSpeed *= 10f / 9f;
    }

    public void StartFadeOut()
    {
        StartCoroutine(FadeRoutine());
    }

    private IEnumerator FadeRoutine()
    {
        if (sr == null) yield break;

        float elapsed = 0f;
        Color startColor = sr.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float newAlpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);

            sr.color = new Color(startColor.r, startColor.g, startColor.b, newAlpha);

            yield return null;
        }

        sr.color = new Color(startColor.r, startColor.g, startColor.b, 0f);

    }
}
