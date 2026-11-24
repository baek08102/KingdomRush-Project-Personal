using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TowerActionMenu : MonoBehaviour
{
    private static TowerActionMenu openMenu;
    private static int blockedInputFrame = -1;
    private static int lastActionFrame = -1;
    private static readonly Vector2 ButtonSize = Vector2.one * 0.64f;
    private static readonly Vector2[] ButtonPositions =
    {
        new(0f, 1.10f),
        new(0f, -1.10f),
        new(0.83f, -0.72f)
    };
    private static readonly Color Gold = new(1f, 0.82f, 0.24f);
    private const string UpgradeIcon = "\u2191";

    private AttackTower attackTower;
    private GuardTower guardTower;
    private Transform menu;
    private SpriteRenderer[] buttons;
    private TextMesh upgradeLabel;
    private int openedFrame;

    internal static bool BlocksBuildInput =>
        openMenu != null || blockedInputFrame == Time.frameCount;

    internal void Initialize(Sprite buttonSprite, Sprite ringSprite, Sprite rallyIcon,
        AttackTower attack, GuardTower guard)
    {
        attackTower = attack;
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

        string[] actions = guardTower != null ? new[] { "UPGRADE", "SELL", "RALLY" } : new[] { "UPGRADE", "SELL" };
        buttons = new SpriteRenderer[actions.Length];
        for (int i = 0; i < actions.Length; i++)
        {
            Vector2 position = ButtonPositions[i];
            SpriteRenderer background = CreateSprite(actions[i], menu, position, buttonSprite, 150);
            AttackTower.FitWorldSprite(background, ButtonSize);
            buttons[i] = background;

            if (i == 2 && rallyIcon != null)
            {
                SpriteRenderer icon = CreateSprite("Rally Flag", menu, position, rallyIcon, 151);
                AttackTower.FitWorldSprite(icon, new Vector2(0.28f, 0.37f));
                continue;
            }

            string symbol = i == 0 ? UpgradeIcon : i == 1 ? "$" : "R";
            TextMesh label = CreateLabel(background.transform.position, symbol);
            label.transform.SetParent(menu, true);
            if (i == 0) upgradeLabel = label;
        }
        menu.gameObject.SetActive(false);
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
        FitLabel(label);
        return label;
    }

    private static void FitLabel(TextMesh label)
    {
        label.transform.localScale = Vector3.one;
        Vector3 size = label.GetComponent<MeshRenderer>().bounds.size;
        if (size.x > 0f && size.y > 0f)
            label.transform.localScale = Vector3.one * Mathf.Min(0.42f / size.x, 0.34f / size.y);
    }

    private bool CanUpgrade => attackTower != null ? attackTower.CanUpgrade : guardTower.CanUpgrade;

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
        buttons[0].color = CanUpgrade ? Color.white : Color.gray;
        upgradeLabel.text = CanUpgrade ? UpgradeIcon : "MAX";
        FitLabel(upgradeLabel);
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
        for (int i = 0; i < buttons.Length; i++)
        {
            if (!new Rect((Vector2)buttons[i].transform.position - ButtonSize * 0.5f, ButtonSize).Contains(point))
                continue;

            SelectAction(i);
            return;
        }
        Close();
    }

    private void SelectAction(int index)
    {
        if (index == 0 && !CanUpgrade)
            return;

        lastActionFrame = Time.frameCount;
        Close();
        switch (index)
        {
            case 0:
                if (attackTower != null) attackTower.Upgrade();
                else guardTower.Upgrade();
                break;
            case 1:
                Destroy(gameObject);
                break;
            case 2:
                guardTower.BeginRallyPlacement();
                break;
        }
    }

    private void Close()
    {
        if (openMenu != this) return;

        openMenu = null;
        blockedInputFrame = Time.frameCount;
        menu.gameObject.SetActive(false);
    }

    private void OnDisable() => Close();
}
