using UnityEngine;
using UnityEngine.Rendering.Universal; 
using System.Collections;

public class LightFlicker : MonoBehaviour
{
    [Header("Settings")]
    public Light2D globalLight;
    public float duration = 2f;
    public float flickerSpeed = 0.05f;

    [Header("Intensity")]
    public float minIntensity = 0.2f;
    public float maxIntensity = 1.2f;

    private float originalIntensity;

    void Start()
    {
        Destroy(this.gameObject, duration + 0.01f);
        Light2D[] all2DLights = Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        foreach (var light in all2DLights)
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                globalLight = light;
            }
        }
        if (globalLight != null)
            originalIntensity = globalLight.intensity;
        TriggerFlicker();
    }

    public void TriggerFlicker()
    {
        StopAllCoroutines();
        StartCoroutine(FlickerRoutine());
    }

    private IEnumerator FlickerRoutine()
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            globalLight.intensity = Random.Range(minIntensity, maxIntensity);

            yield return new WaitForSeconds(flickerSpeed);

            elapsed += flickerSpeed;
        }

        globalLight.intensity = originalIntensity;
    }
}