using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TowerBuildPointInput : MonoBehaviour
{
    private static TowerBuildPointInput openBuildMenu;
    private static int consumedInputFrame = -1;

    [System.Serializable]
    private sealed class PointerVisual
    {
        [SerializeField] private Collider2D hitbox;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite hoveredSprite;
        [SerializeField] private Sprite pressedSprite;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private Color hoveredTint = Color.white;
        [SerializeField] private Color pressedTint = Color.white;
        [SerializeField] private Color selectedTint = Color.white;

        private Sprite normalSprite;
        private Color normalTint;
        private SpriteRenderer[] buttonRenderers;
        private Color[] buttonColors;
        private Vector2 visualSize;
        private Vector2 visualCenter;

        public Collider2D Hitbox => hitbox;
        public bool IsUnaffordable { get; set; }

        public void Initialize(bool darkenButton = false)
        {
            if (darkenButton)
            {
                buttonRenderers = visual.transform.parent.GetComponentsInChildren<SpriteRenderer>(true);
                buttonColors = new Color[buttonRenderers.Length];
                for (int i = 0; i < buttonRenderers.Length; i++)
                    buttonColors[i] = buttonRenderers[i].color;
                return;
            }

            normalSprite = visual.sprite;
            normalTint = visual.color;
            Bounds bounds = visual.localBounds;
            Vector2 scale = visual.transform.localScale;
            visualSize = (Vector2)bounds.size * scale;
            visualCenter = (Vector2)visual.transform.localPosition + (Vector2)bounds.center * scale;
        }

        public void SetAvailable(bool available)
        {
            hitbox.enabled = available;
            visual.enabled = available;
        }

        public void Refresh(Collider2D hovered, Collider2D pressed, bool selected)
        {
            bool isHovered = hovered == hitbox;
            bool isPressed = isHovered && pressed == hitbox;
            Color tint = IsUnaffordable ? new Color(0.45f, 0.45f, 0.45f, 1f) :
                isPressed ? pressedTint : selected ? selectedTint : isHovered ? hoveredTint : Color.white;
            if (buttonRenderers != null)
            {
                for (int i = 0; i < buttonRenderers.Length; i++)
                    buttonRenderers[i].color = buttonColors[i] * tint;
                return;
            }

            Sprite desiredSprite = isPressed ? pressedSprite : selected ? selectedSprite : isHovered ? hoveredSprite : null;
            if (desiredSprite == null) desiredSprite = normalSprite;

            if (desiredSprite != null && visual.sprite != desiredSprite)
            {
                visual.sprite = desiredSprite;
                Vector2 fit = visualSize / (Vector2)desiredSprite.bounds.size;
                visual.transform.localScale = new Vector3(fit.x, fit.y, 1f);
                visual.transform.localPosition = visualCenter - (Vector2)desiredSprite.bounds.center * fit;
            }

            visual.color = normalTint * tint;
        }
    }

    [SerializeField] private TowerBuildPoint towerBuildSpot;
    [SerializeField] private PointerVisual buildPoint;
    [SerializeField] private GameObject buildRing;
    [SerializeField] private CapsuleCollider2D ringBackground;
    [SerializeField] private PointerVisual archerButton;
    [SerializeField] private PointerVisual barracksButton;
    [SerializeField] private PointerVisual mageButton;
    [SerializeField] private PointerVisual cannonButton;

    private PointerVisual[] choices;
    private Collider2D pressed;
    private Collider2D hoveredButton;
    private GoldWallet menuWallet;
    private readonly List<RaycastHit2D> pointerHits = new(6);

    private void Awake()
    {
        choices = new[] { archerButton, barracksButton, mageButton, cannonButton };
        buildPoint.Initialize();
        foreach (PointerVisual choice in choices)
            choice.Initialize(darkenButton: true);

        CloseRing();
        RefreshAvailability();
    }

    private void Update()
    {
        RefreshAvailability();
        if (GuardTower.BlocksWorldBuildInput || TowerActionMenu.BlocksBuildInput || BattleHud.BlocksWorldInput)
        {
            CloseRing();
            hoveredButton = null;
            buildPoint.Refresh(null, null, false);
            return;
        }

        Camera worldCamera = Camera.main;
        Mouse mouse = Mouse.current;
        if (worldCamera == null || mouse == null) return;

        Ray pointerRay = worldCamera.ScreenPointToRay(mouse.position.ReadValue());
        UpdatePointer(pointerRay, mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);
    }

    private void OnDisable()
    {
        CloseRing();
        hoveredButton = null;
        buildPoint.SetAvailable(false);
    }

    internal void UpdatePointer(Ray pointerRay, bool pointerDown, bool pointerUp)
    {
        if (!towerBuildSpot.CanBuild) return;

        if (openBuildMenu != this && BlocksTowerSelection(pointerRay))
        {
            pressed = null;
            hoveredButton = null;
            buildPoint.Refresh(null, null, false);
            return;
        }

        Collider2D hovered = FindHovered(pointerRay);
        Collider2D button = hovered == ringBackground ? null : hovered;
        if (button != hoveredButton)
        {
            hoveredButton = button;
            if (button != null) GameAudio.PlayHover(battleOnly: true);
        }

        if (pointerDown)
        {
            pressed = hovered;
            if (buildRing.activeSelf && hovered != buildPoint.Hitbox && hovered != ringBackground &&
                GetChoice(hovered) == null)
                CloseRing();
        }

        if (pointerUp)
        {
            if (hovered != null && hovered == pressed)
            {
                if (hovered == buildPoint.Hitbox)
                {
                    consumedInputFrame = Time.frameCount;
                    if (buildRing.activeSelf)
                        CloseRing();
                    else
                    {
                        if (openBuildMenu != null) openBuildMenu.CloseRing();
                        OpenRing();
                    }
                }
                else if (buildRing.activeSelf && GetChoice(hovered) is TowerType type && towerBuildSpot.BuildTower(type))
                {
                    consumedInputFrame = Time.frameCount;
                    CloseRing();
                }
            }
            pressed = null;
            RefreshAvailability();
        }

        buildPoint.Refresh(hovered, pressed, buildRing.activeSelf);
        foreach (PointerVisual choice in choices)
            choice.Refresh(hovered, pressed, false);
    }

    internal static bool BlocksTowerSelection(Ray ray)
    {
        if (consumedInputFrame == Time.frameCount)
            return true;
        if (openBuildMenu == null)
            return false;

        return openBuildMenu.FindHovered(ray) != null;
    }

    private Collider2D FindHovered(Ray pointerRay)
    {
        int hitCount = Physics2D.GetRayIntersection(pointerRay, Mathf.Infinity, pointerHits);
        Collider2D closestChoice = null;
        Collider2D fieldHit = null;
        float closestDistance = float.PositiveInfinity;
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = pointerHits[i];
            Collider2D collider = hit.collider;
            if (buildRing.activeSelf && GetChoice(collider).HasValue)
            {
                Vector2 pointerPosition = pointerRay.GetPoint(hit.distance);
                float distance = (pointerPosition - (Vector2)collider.bounds.center).sqrMagnitude;
                if (distance >= closestDistance) continue;

                closestChoice = collider;
                closestDistance = distance;
            }
            else if (collider == buildPoint.Hitbox || (collider == ringBackground && fieldHit == null))
            {
                fieldHit = collider;
            }
        }
        return closestChoice != null ? closestChoice : fieldHit;
    }

    private TowerType? GetChoice(Collider2D hit)
    {
        if (hit == archerButton.Hitbox) return TowerType.Arrow;
        if (hit == barracksButton.Hitbox) return TowerType.Guard;
        if (hit == mageButton.Hitbox) return TowerType.Magic;
        if (hit == cannonButton.Hitbox) return TowerType.Bomb;
        return null;
    }

    private void RefreshAvailability()
    {
        bool canBuild = towerBuildSpot.CanBuild;
        if (buildPoint.Hitbox.enabled == canBuild) return;

        buildPoint.SetAvailable(canBuild);
        if (!canBuild)
        {
            CloseRing();
            hoveredButton = null;
        }
    }

    private void OpenRing()
    {
        openBuildMenu = this;
        GameManager manager = GameManager.FindForScene(gameObject.scene);
        menuWallet = manager != null ? manager.Wallet : null;
        if (menuWallet != null) menuWallet.BalanceChanged += OnBalanceChanged;
        RefreshChoices();
        buildRing.SetActive(true);
    }

    private void OnBalanceChanged(int balance, int delta) => RefreshChoices();

    private void RefreshChoices()
    {
        foreach (PointerVisual choice in choices)
        {
            TowerType? type = GetChoice(choice.Hitbox);
            TowerData data = type.HasValue ? towerBuildSpot.GetTowerData(type.Value) : null;
            choice.IsUnaffordable = menuWallet != null && data != null && menuWallet.Balance < data.BuildCost;
            choice.Refresh(null, null, false);
        }
    }

    private void CloseRing()
    {
        if (openBuildMenu == this) openBuildMenu = null;
        if (menuWallet != null) menuWallet.BalanceChanged -= OnBalanceChanged;
        menuWallet = null;
        pressed = null;
        if (hoveredButton != buildPoint.Hitbox) hoveredButton = null;
        buildRing.SetActive(false);
    }
}
