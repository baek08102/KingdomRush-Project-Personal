using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class HeroMoveInput : MonoBehaviour
{
    [SerializeField] private HeroUnit hero;
    [SerializeField] private SpriteRenderer heroSprite;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private GameManager gameManager;

    private InputAction pointerPositionAction;
    private InputAction selectHeroAction;
    private InputAction orderHeroMoveAction;
    private bool selectRequested;
    private bool moveRequested;
    private bool selected;
    private Color unselectedColor;

    private void Awake()
    {
        unselectedColor = heroSprite.color;
    }

    private void OnEnable()
    {
        InputActionAsset actions = InputSystem.actions;
        pointerPositionAction = actions?.FindAction("Battle/PointerPosition");
        selectHeroAction = actions?.FindAction("Battle/SelectHero");
        orderHeroMoveAction = actions?.FindAction("Battle/OrderHeroMove");
        if (pointerPositionAction == null || selectHeroAction == null || orderHeroMoveAction == null)
        {
            Debug.LogError("[HeroMoveInput] Input Actions의 Battle 맵에 영웅 입력을 설정하세요.", this);
            enabled = false;
            return;
        }

        selectHeroAction.performed += OnSelectHero;
        orderHeroMoveAction.performed += OnOrderHeroMove;
    }

    private void OnSelectHero(InputAction.CallbackContext _) => selectRequested = true;

    private void OnOrderHeroMove(InputAction.CallbackContext _) => moveRequested = true;

    private void LateUpdate()
    {
        bool selectPressed = selectRequested;
        bool movePressed = selected && moveRequested;
        selectRequested = false;
        moveRequested = false;

        if (hero.isDead || gameManager.IsFinished)
        {
            if (selected) SetSelected(false);
            return;
        }

        if ((!selectPressed && !movePressed) || pointerPositionAction.controls.Count == 0 ||
            Time.timeScale <= 0f || BattleHud.BlocksWorldInput ||
            GuardTower.BlocksWorldBuildInput || TowerActionMenu.BlocksBuildInput ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            return;

        Ray ray = worldCamera.ScreenPointToRay(pointerPositionAction.ReadValue<Vector2>());
        Plane plane = new Plane(Vector3.forward, hero.WorldPosition);
        if (!plane.Raycast(ray, out float distance)) return;

        Vector3 point = ray.GetPoint(distance);
        if (selectPressed)
        {
            Bounds bounds = heroSprite.bounds;
            point.z = bounds.center.z;
            SetSelected(bounds.Contains(point));
            if (selected)
                GameAudio.PlayBattle(BattleSound.HeroSelected, hero.WorldPosition);
        }
        else if (hero.TryMoveTo(point))
        {
            GameAudio.PlayBattle(BattleSound.HeroMoveOrdered, hero.WorldPosition);
        }
    }

    private void OnDisable()
    {
        if (selectHeroAction != null)
            selectHeroAction.performed -= OnSelectHero;
        if (orderHeroMoveAction != null)
            orderHeroMoveAction.performed -= OnOrderHeroMove;

        selectRequested = false;
        moveRequested = false;
        if (selected) SetSelected(false);
    }

    private void SetSelected(bool value)
    {
        selected = value;
        heroSprite.color = selected ? unselectedColor * new Color(0.68f, 1f, 0.78f, 1f) : unselectedColor;
    }
}
