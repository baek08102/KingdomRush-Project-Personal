using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TowerActionMenu : MonoBehaviour
{
    private static TowerActionMenu openMenu;
    private static int blockedInputFrame = -1;
    private static int lastActionFrame = -1;

    private TowerActionsView menu;
    private BoxCollider2D pressedAction;
    private BoxCollider2D hoveredAction;
    private Color upgradeLabelColor;
    private Color upgradeButtonColor;
    private AttackTower attackTower;
    private GuardTower guardTower;
    private SpriteRenderer towerArt;
    private Color normalTint;
    private bool hovered;
    private float hoverWeight;
    private int openedFrame;
    private GoldWallet menuWallet;

    internal static bool BlocksBuildInput =>
        openMenu != null || blockedInputFrame == Time.frameCount;

    private void Awake()
    {
        TryGetComponent(out attackTower);
        TryGetComponent(out guardTower);
        menu = GetComponentInChildren<TowerActionsView>(true);
        if (menu == null || menu.UpgradeButton == null || menu.UpgradeLabel == null ||
            menu.UpgradeHitbox == null || menu.SellHitbox == null || (guardTower != null && menu.RallyHitbox == null))
        {
            Debug.LogError("[TowerActionMenu] TowerActions 프리팹의 버튼과 라벨을 연결하세요.", this);
            enabled = false;
            return;
        }

        upgradeLabelColor = menu.UpgradeLabel.color;
        upgradeButtonColor = menu.UpgradeButton.color;
        menu.gameObject.SetActive(false);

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
    }

    private void OnMouseUpAsButton()
    {
        if (menu == null || GuardTower.BlocksWorldBuildInput || BattleHud.BlocksWorldInput ||
            lastActionFrame == Time.frameCount)
            return;

        Mouse mouse = Mouse.current;
        Camera camera = Camera.main;
        if (mouse != null && camera != null)
        {
            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (TowerBuildPointInput.BlocksTowerSelection(ray) ||
                (openMenu != null && openMenu.FindAction(ray) != null))
                return;
        }

        if (openMenu == this)
        {
            Close();
            return;
        }
        if (openMenu != null) openMenu.Close();

        openMenu = this;
        openedFrame = blockedInputFrame = Time.frameCount;
        GameManager manager = GameManager.FindForScene(gameObject.scene);
        menuWallet = manager != null ? manager.Wallet : null;
        if (menuWallet != null) menuWallet.BalanceChanged += OnBalanceChanged;
        RefreshUpgradeButton();
        menu.gameObject.SetActive(true);
        if (attackTower != null) attackTower.SetRangeSelected(true);
    }

    private void Update()
    {
        if (towerArt != null && (hovered || hoverWeight > 0f))
        {
            hoverWeight = GuardTower.BlocksWorldBuildInput || BattleHud.BlocksWorldInput ? 0f :
                Mathf.MoveTowards(hoverWeight, hovered ? 1f : 0f, Time.unscaledDeltaTime * 12f);
            Color hoverTint = new(1f, 0.85f, 0.48f, normalTint.a);
            towerArt.color = Color.Lerp(normalTint, hoverTint, hoverWeight);
        }

        if (openMenu != this || openedFrame == Time.frameCount || BattleHud.BlocksWorldInput)
        {
            hoveredAction = null;
            return;
        }

        Mouse mouse = Mouse.current;
        Camera camera = Camera.main;
        if (mouse == null || camera == null)
            return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            Close();
            return;
        }
        bool pressed = mouse.leftButton.wasPressedThisFrame;
        bool released = mouse.leftButton.wasReleasedThisFrame;

        Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
        BoxCollider2D action = FindAction(ray);
        if (action != hoveredAction)
        {
            hoveredAction = action;
            if (action != null) GameAudio.PlayHover(battleOnly: true);
        }

        if (pressed) pressedAction = action;
        if (!released) return;

        bool clickedAction = action != null && action == pressedAction;
        pressedAction = null;
        if (!clickedAction)
        {
            if (action == null) Close();
            return;
        }

        lastActionFrame = Time.frameCount;
        if (action == menu.UpgradeHitbox)
        {
            GameManager manager = GameManager.FindForScene(gameObject.scene);
            if (manager != null && manager.TryUpgradeTower(gameObject))
                RefreshUpgradeButton();
            return;
        }

        if (action == menu.SellHitbox)
        {
            GameManager manager = GameManager.FindForScene(gameObject.scene);
            if (manager == null || !manager.TrySellTower(gameObject)) return;

            Close();
            Destroy(gameObject);
            return;
        }

        Close();
        guardTower.BeginRallyPlacement();
    }

    private void OnBalanceChanged(int balance, int delta) => RefreshUpgradeButton();

    private void RefreshUpgradeButton()
    {
        bool canUpgrade = guardTower != null ? guardTower.CanUpgrade : attackTower.CanUpgrade;
        int level = guardTower != null ? guardTower.Level : attackTower.Level;
        TowerData data = guardTower != null ? guardTower.Data : attackTower.Data;
        bool isUnaffordable = canUpgrade && menuWallet != null && data != null &&
            menuWallet.Balance < data.GetLevelStats(level + 1).buildCost;
        menu.UpgradeLabel.text = canUpgrade ? $"↑ {level + 1}" : level == 3 ? "MAX" : $"Lv.{level}";
        menu.UpgradeLabel.color = canUpgrade && !isUnaffordable ? upgradeLabelColor : Color.gray;
        float brightness = isUnaffordable ? 0.45f : canUpgrade ? 1f : 0.66f;
        menu.UpgradeButton.color = upgradeButtonColor * new Color(brightness, brightness, brightness, 1f);
    }

    private void OnMouseEnter() => hovered = true;
    private void OnMouseExit() => hovered = false;

    private BoxCollider2D FindAction(Ray ray)
    {
        if (!new Plane(Vector3.forward, menu.transform.position).Raycast(ray, out float distance))
            return null;

        Vector2 point = ray.GetPoint(distance);
        if (ContainsPoint(menu.UpgradeHitbox, point)) return menu.UpgradeHitbox;
        if (ContainsPoint(menu.SellHitbox, point)) return menu.SellHitbox;
        if (guardTower != null && ContainsPoint(menu.RallyHitbox, point)) return menu.RallyHitbox;
        return null;
    }

    private static bool ContainsPoint(BoxCollider2D hitbox, Vector2 point) =>
        hitbox != null && hitbox.isActiveAndEnabled && hitbox.OverlapPoint(point);

    private void Close()
    {
        if (openMenu != this) return;

        openMenu = null;
        if (menuWallet != null) menuWallet.BalanceChanged -= OnBalanceChanged;
        menuWallet = null;
        pressedAction = null;
        hoveredAction = null;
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
