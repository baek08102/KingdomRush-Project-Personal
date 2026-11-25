using UnityEngine;

public sealed class GuardRallyRoad : MonoBehaviour
{
    [SerializeField] private Vector2[] outline;

    public bool Contains(Vector2 worldPosition)
    {
        if (outline == null || outline.Length < 3)
            return false;

        Vector2 point = transform.InverseTransformPoint(worldPosition);
        bool inside = false;
        for (int i = 0, previous = outline.Length - 1; i < outline.Length; previous = i++)
        {
            Vector2 a = outline[previous];
            Vector2 b = outline[i];
            if ((a.y > point.y) == (b.y > point.y))
                continue;

            float edgeX = a.x + (point.y - a.y) * (b.x - a.x) / (b.y - a.y);
            if (point.x < edgeX)
                inside = !inside;
        }
        return inside;
    }

    private void OnDrawGizmosSelected()
    {
        if (outline == null || outline.Length < 3)
            return;

        Gizmos.color = new Color(1f, 0.7f, 0.15f);
        for (int i = 0; i < outline.Length; i++)
        {
            Vector3 from = transform.TransformPoint(outline[i]);
            Vector3 to = transform.TransformPoint(outline[(i + 1) % outline.Length]);
            Gizmos.DrawLine(from, to);
        }
    }
}
