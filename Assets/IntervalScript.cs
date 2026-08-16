using UnityEngine;

public class IntervalScript : MonoBehaviour
{
    [Header("Particle Settings")]
    public ParticleSystem particleEffect;   // Drag your Particle System here in Inspector
    public float playDuration = 5f;         // How long the particle plays
    public float stopDuration = 5f;         // How long the particle is stopped

    void Start()
    {
        if (particleEffect == null)
        {
            // If no particle system is assigned, try to get one on this GameObject
            particleEffect = GetComponent<ParticleSystem>();
        }

        if (particleEffect != null)
        {
            StartCoroutine(ParticleLoop());
        }
        else
        {
            Debug.LogError("No ParticleSystem found! Please assign one in the Inspector.");
        }
    }

    private System.Collections.IEnumerator ParticleLoop()
    {
        while (true) // Loop forever
        {
            // --- PLAY PHASE ---
            particleEffect.Play();
            //Debug.Log("Particle Started");
            yield return new WaitForSeconds(playDuration);

            // --- STOP PHASE ---
            particleEffect.Stop();
            //Debug.Log("Particle Stopped");
            yield return new WaitForSeconds(stopDuration);
        }
    }
}