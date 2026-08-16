using UnityEngine;

/// <summary>
/// Keeps this GameObject's local scale X always positive,
/// preventing it from flipping when a parent's scale is negated for facing direction.
/// </summary>
[DisallowMultipleComponent]
public class PreventFlip : MonoBehaviour
{
    private void LateUpdate()
    {
        // lossyScale is the world-space scale. If it's negative on X,
        // the parent has flipped us — counteract it by flipping localScale.x.
        if (transform.lossyScale.x < 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = -scale.x;
            transform.localScale = scale;
        }
    }
}
