using UnityEngine;

public sealed class GuardRallyRoad : MonoBehaviour
{
    [SerializeField] private Vector2[] outline;

    public bool Contains(Vector2 worldPosition)
    {
        if (outline == null || outline.Length < 3)
            return false;

        return ContainsLocal(transform.InverseTransformPoint(worldPosition));
    }

    private bool ContainsLocal(Vector2 point)
    {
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

    public bool ContainsSegment(Vector2 worldStart, Vector2 worldEnd)
    {
        if (outline == null || outline.Length < 3)
            return false;

        Vector2 start = transform.InverseTransformPoint(worldStart);
        Vector2 end = transform.InverseTransformPoint(worldEnd);
        if (!ContainsLocal(start) || !ContainsLocal(end))
            return false;

        for (int i = 0, previous = outline.Length - 1; i < outline.Length; previous = i++)
        {
            if (SegmentsIntersect(start, end, outline[previous], outline[i]))
                return false;
        }
        return true;
    }

    private static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        if (Mathf.Max(a.x, b.x) < Mathf.Min(c.x, d.x) || Mathf.Max(c.x, d.x) < Mathf.Min(a.x, b.x) ||
            Mathf.Max(a.y, b.y) < Mathf.Min(c.y, d.y) || Mathf.Max(c.y, d.y) < Mathf.Min(a.y, b.y))
            return false;

        float cSide = Cross(b - a, c - a);
        float dSide = Cross(b - a, d - a);
        float aSide = Cross(d - c, a - c);
        float bSide = Cross(d - c, b - c);
        return cSide * dSide <= 0f && aSide * bSide <= 0f;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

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
