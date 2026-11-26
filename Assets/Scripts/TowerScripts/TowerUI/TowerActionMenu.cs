using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TowerActionMenu : MonoBehaviour
{
    private static TowerActionMenu openMenu;
    private static int blockedInputFrame = -1;
    private static int lastActionFrame = -1;
    private static readonly Vector2 ButtonSize = Vector2.one * 0.64f;
    private static readonly Color Gold = new(1f, 0.82f, 0.24f);

    private AttackTower attackTower;
    private GuardTower guardTower;
    private SpriteRenderer towerArt;
    private Color normalTint;
    private bool hovered;
    private float hoverWeight;
    private Transform menu;
    private Transform upgradeButton;
    private TextMesh upgradeLabel;
    private Transform sellButton;
    private Transform rallyButton;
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

        Transform art = transform.Find("Sprite");
        if (art != null && art.TryGetComponent(out towerArt))
            normalTint = towerArt.color;

        if (!TryGetComponent<Collider2D>(out _))
        {
            var hitbox = gameObject.AddComponent<BoxCollider2D>();
            if (towerArt != null)
            {
                hitbox.offset = transform.InverseTransformPoint(towerArt.bounds.center);
                hitbox.size = transform.InverseTransformVector(towerArt.bounds.size);
            }
        }

        menu = new GameObject("Tower Actions").transform;
        menu.position = transform.position;
        menu.SetParent(transform, true);
        if (ringSprite != null)
        {
            SpriteRenderer ring = CreateSprite("Action Ring", menu, Vector2.zero, ringSprite, 140);
            AttackTower.FitWorldSprite(ring, Vector2.one * 2.25f);
        }

        if (attackTower != null || guardTower != null)
        {
            upgradeButton = CreateButton("UPGRADE", new Vector2(0f, 1.10f), buttonSprite);
            upgradeLabel = CreateLabel(upgradeButton.position, "MAX");
            upgradeLabel.transform.SetParent(menu, true);
            RefreshUpgradeButton();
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
        if (menu == null || GuardTower.BlocksWorldBuildInput || BattleHud.BlocksWorldInput ||
            lastActionFrame == Time.frameCount)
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
        if (attackTower != null) attackTower.SetRangeSelected(true);
    }

    private void Update()
    {
        if (towerArt != null && (hovered || hoverWeight > 0f))
        {
            hoverWeight = Mathf.MoveTowards(hoverWeight, hovered ? 1f : 0f, Time.unscaledDeltaTime * 12f);
            Color hoverTint = new(1f, 0.85f, 0.48f, normalTint.a);
            towerArt.color = Color.Lerp(normalTint, hoverTint, hoverWeight);
        }

        if (openMenu != this || openedFrame == Time.frameCount || BattleHud.BlocksWorldInput)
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
        if (ContainsPoint(upgradeButton, point))
        {
            lastActionFrame = Time.frameCount;
            if (guardTower != null) guardTower.Upgrade();
            else attackTower.Upgrade();
            RefreshUpgradeButton();
            return;
        }

        bool sellSelected = ContainsPoint(sellButton, point);
        bool rallySelected = ContainsPoint(rallyButton, point);
        Close();
        if (!sellSelected && !rallySelected)
            return;

        lastActionFrame = Time.frameCount;
        if (sellSelected)
        {
            GameManager manager = GameManager.FindForScene(gameObject.scene);
            if (manager == null || manager.TrySellTower(gameObject))
                Destroy(gameObject);
        }
        else guardTower.BeginRallyPlacement();
    }

    private void RefreshUpgradeButton()
    {
        bool canUpgrade = guardTower != null ? guardTower.CanUpgrade : attackTower.CanUpgrade;
        int level = guardTower != null ? guardTower.Level : attackTower.Level;
        upgradeLabel.text = canUpgrade ? $"↑ {level + 1}" : level == 3 ? "MAX" : $"Lv.{level}";
        upgradeLabel.color = canUpgrade ? Gold : Color.gray;
        upgradeButton.GetComponent<SpriteRenderer>().color = canUpgrade ? Color.white : new Color(0.66f, 0.66f, 0.66f);
    }

    private void OnMouseEnter() => hovered = true;
    private void OnMouseExit() => hovered = false;

    private static bool ContainsPoint(Transform button, Vector2 point) =>
        button != null &&
        new Rect((Vector2)button.position - ButtonSize * 0.5f, ButtonSize).Contains(point);

    private void Close()
    {
        if (openMenu != this) return;

        openMenu = null;
        blockedInputFrame = Time.frameCount;
        menu.gameObject.SetActive(false);
        if (attackTower != null) attackTower.SetRangeSelected(false);
    }

    private void OnDisable()
    {
        Close();
        hovered = false;
        hoverWeight = 0f;
        if (towerArt != null) towerArt.color = normalTint;
    }
}
