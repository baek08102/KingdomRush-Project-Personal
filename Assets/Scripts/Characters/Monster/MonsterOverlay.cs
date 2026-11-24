using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class MonsterOverlay : MonoBehaviour
{
    private const float ReferenceAspect = 16f / 9f;

    [SerializeField] private Camera worldCamera;
    [SerializeField] private MonsterSpawner spawner;
    [SerializeField] private RectTransform field;

    internal bool IsConfigured => worldCamera != null && worldCamera.orthographic && field != null;

    private Vector2 ReferenceWorldSize => 2f * worldCamera.orthographicSize * new Vector2(ReferenceAspect, 1f);

    // [ContextMenu("Spawn Monster With Overlay")]
    public void SpawnMonster()
    {
        if (spawner != null) spawner.Spawn();
    }

    internal Vector2 WorldToFieldPosition(Vector3 worldPosition)
    {
        Vector2 cameraPosition = worldCamera.transform.InverseTransformPoint(worldPosition);
        return cameraPosition / ReferenceWorldSize + Vector2.one * 0.5f;
    }

    internal void Place(RectTransform view, Vector2 fieldPosition, Vector2 worldSize)
    {
        Rect bounds = field.rect;
        view.sizeDelta = bounds.size * (worldSize / ReferenceWorldSize);
        view.position = field.TransformPoint(bounds.min + bounds.size * fieldPosition);
    }
}
