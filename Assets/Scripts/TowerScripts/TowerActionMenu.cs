using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TowerActionMenu : MonoBehaviour
{
    private static TowerActionMenu openMenu;
    private static int blockedInputFrame = -1;
    private static int lastActionFrame = -1;
    private static readonly Vector2 ButtonSize = Vector2.one * 0.64f;
    private static readonly Color Gold = new(1f, 0.82f, 0.24f);

    private GuardTower guardTower;
    private Transform menu;
    private Transform sellButton;
    private Transform rallyButton;
    private int openedFrame;

    internal static bool BlocksBuildInput =>
        openMenu != null || blockedInputFrame == Time.frameCount;

    internal void Initialize(Sprite buttonSprite, Sprite ringSprite, Sprite rallyIcon,
        GuardTower guard)
    {
        guardTower = guard;
        if (buttonSprite == null)
        {
            Debug.LogError("[TowerActionMenu] 메뉴 버튼 스프라이트를 연결하세요.", this);
            enabled = false;
            return;
        }

        if (!TryGetComponent<Collider2D>(out _))
        {
            var hitbox = gameObject.AddComponent<BoxCollider2D>();
            Transform art = transform.Find("Sprite");
            if (art != null && art.TryGetComponent<SpriteRenderer>(out var renderer))
            {
                hitbox.offset = transform.InverseTransformPoint(renderer.bounds.center);
                hitbox.size = transform.InverseTransformVector(renderer.bounds.size);
            }
        }

        menu = new GameObject("Tower Actions").transform;
        menu.position = transform.position;
        menu.SetParent(transform, true);
        if (ringSprite != null)
        {
            SpriteRenderer ring = CreateSprite("Action Ring", menu, Vector2.zero, ringSprite, 140);
            ring.color = new Color(0.48f, 0.58f, 0.78f);
            AttackTower.FitWorldSprite(ring, Vector2.one * 2.25f);
        }

        sellButton = CreateButton("SELL", new Vector2(0f, -1.10f), buttonSprite);
        CreateLabel(sellButton.position, "$").transform.SetParent(menu, true);

        if (guardTower != null)
        {
            Vector2 position = new(0.83f, -0.72f);
            rallyButton = CreateButton("RALLY", position, buttonSprite);
            if (rallyIcon != null)
            {
                SpriteRenderer icon = CreateSprite("Rally Flag", menu, position, rallyIcon, 151);
                AttackTower.FitWorldSprite(icon, new Vector2(0.28f, 0.37f));
            }
            else
            {
                CreateLabel(rallyButton.position, "R").transform.SetParent(menu, true);
            }
        }
        menu.gameObject.SetActive(false);
    }

    private Transform CreateButton(string title, Vector2 position, Sprite sprite)
    {
        SpriteRenderer background = CreateSprite(title, menu, position, sprite, 150);
        AttackTower.FitWorldSprite(background, ButtonSize);
        return background.transform;
    }

    private static SpriteRenderer CreateSprite(string title, Transform parent, Vector2 position,
        Sprite sprite, int sortingOrder)
    {
        var visual = new GameObject(title, typeof(SpriteRenderer));
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = position;
        var renderer = visual.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private static TextMesh CreateLabel(Vector3 position, string title)
    {
        var label = new GameObject(title + " Label", typeof(TextMesh)).GetComponent<TextMesh>();
        label.transform.position = position;
        label.text = title;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 48;
        label.color = Gold;
        var renderer = label.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = label.font.material;
        renderer.sortingOrder = 151;
        Vector3 size = renderer.bounds.size;
        if (size.x > 0f && size.y > 0f)
            label.transform.localScale = Vector3.one * Mathf.Min(0.42f / size.x, 0.34f / size.y);
        return label;
    }

    private void OnMouseUpAsButton()
    {
        if (menu == null || GuardTower.BlocksWorldBuildInput || lastActionFrame == Time.frameCount)
            return;

        if (openMenu == this)
        {
            Close();
            return;
        }
        if (openMenu != null) openMenu.Close();

        openMenu = this;
        openedFrame = blockedInputFrame = Time.frameCount;
        menu.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (openMenu != this || openedFrame == Time.frameCount)
            return;

        Mouse mouse = Mouse.current;
        Camera camera = Camera.main;
        if (mouse == null || camera == null)
            return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            Close();
            return;
        }
        if (!mouse.leftButton.wasReleasedThisFrame)
            return;

        Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!new Plane(Vector3.forward, menu.position).Raycast(ray, out float distance))
            return;

        Vector2 point = ray.GetPoint(distance);
        bool sellSelected = ContainsPoint(sellButton, point);
        bool rallySelected = ContainsPoint(rallyButton, point);
        Close();
        if (!sellSelected && !rallySelected)
            return;

        lastActionFrame = Time.frameCount;
        if (sellSelected) Destroy(gameObject);
        else guardTower.BeginRallyPlacement();
    }

    private static bool ContainsPoint(Transform button, Vector2 point) =>
        button != null &&
        new Rect((Vector2)button.position - ButtonSize * 0.5f, ButtonSize).Contains(point);

    private void Close()
    {
        if (openMenu != this) return;

        openMenu = null;
        blockedInputFrame = Time.frameCount;
        menu.gameObject.SetActive(false);
    }

    private void OnDisable() => Close();
}
