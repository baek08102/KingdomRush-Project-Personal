using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class GuardRallyGraphic : MaskableGraphic
{
    private const int Segments = 64;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        Vector2 center = rect.center;
        Vector2 radius = rect.size * 0.5f;
        Vector2 innerRadius = Vector2.Max(Vector2.zero, radius - Vector2.one * 1.5f);
        Color fill = new Color(color.r, color.g, color.b, color.a * 0.25f);

        mesh.AddVert(center, fill, Vector2.zero);
        for (int i = 0; i <= Segments; i++)
        {
            float angle = 2f * Mathf.PI * i / Segments;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(center + direction * radius, color, Vector2.zero);
            mesh.AddVert(center + direction * innerRadius, color, Vector2.zero);
            mesh.AddVert(center + direction * innerRadius, fill, Vector2.zero);

            if (i == 0) continue;
            int next = 1 + 3 * i;
            int previous = next - 3;
            mesh.AddTriangle(previous, next, next + 1);
            mesh.AddTriangle(previous, next + 1, previous + 1);
            mesh.AddTriangle(0, previous + 2, next + 2);
        }
    }
}
