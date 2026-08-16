using UnityEngine;

public sealed class OneShotSpriteAnimation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 12f;
    [SerializeField] private bool destroyOnComplete = true;

    private float elapsed;
    private int currentFrame = -1;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        ApplyFrame(0);
    }

    private void Update()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0 || framesPerSecond <= 0f)
        {
            if (destroyOnComplete)
            {
                Destroy(gameObject);
            }

            return;
        }

        elapsed += Time.deltaTime;
        int frameIndex = Mathf.FloorToInt(elapsed * framesPerSecond);
        if (frameIndex >= frames.Length)
        {
            if (destroyOnComplete)
            {
                Destroy(gameObject);
            }
            else
            {
                ApplyFrame(frames.Length - 1);
                enabled = false;
            }

            return;
        }

        ApplyFrame(frameIndex);
    }

    private void ApplyFrame(int frameIndex)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        frameIndex = Mathf.Clamp(frameIndex, 0, frames.Length - 1);
        if (frameIndex == currentFrame)
        {
            return;
        }

        currentFrame = frameIndex;
        spriteRenderer.sprite = frames[frameIndex];
    }
}
