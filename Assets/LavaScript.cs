using UnityEngine;

public class LavaTile : MonoBehaviour
{
    [Header("Timing")]
    public float idleDuration = 10f;
    public float lavaDuration = 5f;
    public float transitionDuration = 2f;

    [Header("Visuals")]
    public Material crackedMaterial;
    public Material lavaMaterial;
    private Material runtimeMaterial; // a copy so we don't edit the original
    private Renderer tileRenderer;

    [Header("Lava Glow Colors")]
    public Color crackedColor = Color.gray;
    public Color lavaColor = new Color(1f, 0.3f, 0f); // deep orange-red

    [Header("Damage")]
    public float damageAmount = 10f;
    public string playerTag = "Player";

    private bool isLava = false;

    void Start()
    {
        tileRenderer = GetComponent<Renderer>();

        // Make a runtime copy of the material so we don't affect other tiles
        runtimeMaterial = new Material(crackedMaterial);
        tileRenderer.material = runtimeMaterial;

        StartCoroutine(TileCycle());
    }

    private System.Collections.IEnumerator TileCycle()
    {
        while (true)
        {
            // --- IDLE PHASE ---
            isLava = false;
            runtimeMaterial.color = crackedColor;
            Debug.Log("Tile: IDLE");
            yield return new WaitForSeconds(idleDuration);

            // --- TRANSITION PHASE ---
            Debug.Log("Tile: CRACKING...");
            yield return StartCoroutine(TransitionToLava());

            // --- LAVA PHASE ---
            isLava = true;
            runtimeMaterial.color = lavaColor;
            Debug.Log("Tile: LAVA - Danger!");
            yield return new WaitForSeconds(lavaDuration);

            // --- TRANSITION BACK PHASE ---
            Debug.Log("Tile: COOLING DOWN...");
            yield return StartCoroutine(TransitionToCracked());
        }
    }

    private System.Collections.IEnumerator TransitionToLava()
    {
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;

            // SmoothStep gives an S-curve: slow start → fast middle → slow end
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

            runtimeMaterial.color = Color.Lerp(crackedColor, lavaColor, t);

            // Bonus: slightly scale up the tile as it heats up
            

            yield return null;
        }
    }

    private System.Collections.IEnumerator TransitionToCracked()
    {
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;

            // SmoothStep on the way back too
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

            runtimeMaterial.color = Color.Lerp(lavaColor, crackedColor, t);

            // Scale back down as it cools
            

            yield return null;
        }

        // Reset completely once cooled
        isLava = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (isLava && other.CompareTag(playerTag))
        {
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damageAmount * Time.deltaTime);
                Debug.Log("Player is taking lava damage!");
            }
        }
    }

    // Cleanup the runtime material when the object is destroyed
    void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }
}