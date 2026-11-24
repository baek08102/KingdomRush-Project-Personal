using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class MonsterOverlay : MonoBehaviour
{
    [SerializeField] private Camera worldCamera;
    [SerializeField] private MonsterSpawner spawner;
    [SerializeField] private SplineComputer route;

    internal Camera WorldCamera => worldCamera;

    private readonly List<(SpriteRenderer source, Image view)> views = new();
    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
    }

    [ContextMenu("Spawn Monster With Overlay")]
    public void SpawnMonster()
    {
        if (!Application.isPlaying) return;

        if (worldCamera == null || spawner == null || route == null || route.pointCount < 2)
        {
            Debug.LogWarning("Assign the camera and spawner, and add at least two points to the enemy route.", this);
            return;
        }

        MonsterUnit monster = spawner.Spawn();
        if (monster == null) return;

        SpriteRenderer source = monster.GetComponentInChildren<SpriteRenderer>();
        if (source == null) return;

        GameObject viewObject = new GameObject(monster.name, typeof(RectTransform), typeof(Image));
        Image view = viewObject.GetComponent<Image>();
        view.rectTransform.SetParent(transform, false);
        view.rectTransform.anchorMin = view.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        view.useSpriteMesh = true;
        view.raycastTarget = false;
        views.Add((source, view));
        UpdateView(source, view);
    }

    private void LateUpdate()
    {
        for (int i = views.Count - 1; i >= 0; i--)
        {
            var (source, view) = views[i];
            if (source == null)
            {
                Destroy(view.gameObject);
                views.RemoveAt(i);
            }
            else
            {
                UpdateView(source, view);
            }
        }
    }

    private void UpdateView(SpriteRenderer source, Image view)
    {
        Sprite sprite = source.sprite;
        Vector3 screenPosition = worldCamera.WorldToScreenPoint(source.transform.position);
        bool visible = source.enabled && source.gameObject.activeInHierarchy && sprite != null && screenPosition.z > 0f;
        view.enabled = visible;
        if (!visible) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, screenPosition, null, out Vector2 canvasPosition);

        Vector2 spriteSize = sprite.rect.size;
        Vector3 worldRight = source.transform.TransformPoint(Vector3.right * (spriteSize.x / sprite.pixelsPerUnit));
        Vector3 worldUp = source.transform.TransformPoint(Vector3.up * (spriteSize.y / sprite.pixelsPerUnit));
        float width = Vector2.Distance(screenPosition, worldCamera.WorldToScreenPoint(worldRight));
        float height = Vector2.Distance(screenPosition, worldCamera.WorldToScreenPoint(worldUp));

        view.sprite = sprite;
        view.color = source.color;
        view.rectTransform.pivot = new Vector2(sprite.pivot.x / spriteSize.x, sprite.pivot.y / spriteSize.y);
        view.rectTransform.sizeDelta = new Vector2(width, height) / canvas.scaleFactor;
        view.rectTransform.anchoredPosition = canvasPosition;
        view.rectTransform.localScale = new Vector3(source.flipX ? -1f : 1f, source.flipY ? -1f : 1f, 1f);
    }
}
