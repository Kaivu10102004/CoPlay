using System;
using UnityEngine;

public class TargetingArrow : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public RectTransform arrowhead;
    public int segmentCount = 20; 

    public void UpdatePath(Vector3 start, Vector3 end)
    {
        Vector3 controlPoint = CalculateControlPoint(start, end);
        Vector3[] points = new Vector3[segmentCount];

        for (int i = 0; i < segmentCount; i++)
        {
            float t = i / (float)(segmentCount - 1);
            points[i] = CalculateBezierPoint(t, start, controlPoint, end);
        }

        lineRenderer.positionCount = segmentCount;
        lineRenderer.SetPositions(points);

        arrowhead.position = end;
        RotateArrowhead(points[segmentCount - 2], end);
    }
    private Vector3 CalculateBezierPoint(float t, Vector3 start, Vector3 controlPoint, Vector3 end)
    {
        return start * Mathf.Pow((1 - t), 2) + 2 * (1 - t) * t * controlPoint + Mathf.Pow(t,2) * end;
    }

    private Vector3 CalculateControlPoint(Vector3 start, Vector3 end)
    {
        Vector3 midPoint = (start + end) / 2f;
        return new Vector3(midPoint.x, midPoint.y + 200f, midPoint.z); 
    }

    private void RotateArrowhead(Vector3 lastPoint, Vector3 end)
    {
        Vector3 direction = end - lastPoint;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        arrowhead.rotation = Quaternion.Euler(0, 0, angle - 90); 
    }
}
